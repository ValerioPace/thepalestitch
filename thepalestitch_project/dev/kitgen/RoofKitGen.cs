using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using ThePaleStitch.Render;
using Num = System.Numerics;

namespace ThePaleStitch.Dev;

/// <summary>
/// Generator of the dressing of the roofs (M2.17, CR-068, D-20), on the model of
/// <see cref="KitGen"/>. It measures the scenes and writes what it draws on them:
/// <list type="bullet">
/// <item>buildings and bands of tiles (<c>Roofs/Edges</c>) from
/// <c>rooftops_visual.tscn</c>;</item>
/// <item>cover and planks from the colliders of <c>rooftops.tscn</c> (read
/// only): the drawn box is the one that stops the player and the arrows;</item>
/// <item>one mesh per element in <see cref="Folder"/> and the scene
/// <see cref="ScenePath"/>, with the strips for <see cref="SlopeFooting"/>.</item>
/// </list>
/// No position is written here: move a building, a band or a cover in the
/// scenes and run it again with <c>tools/kitgen/roofs.sh</c> or
/// <c>roofs.ps1</c> (<c>-- --seed=N</c>, default
/// <see cref="RoofMesher.DefaultSeed"/>). Quits when done.
/// </summary>
public partial class RoofKitGen : Node
{
    public const string VisualScene = "res://levels/prologue/rooftops_visual.tscn";
    public const string GameScene = "res://levels/prologue/rooftops.tscn";
    public const string Folder = "res://levels/prologue/rooftops_dressing";
    public const string ScenePath = "res://levels/prologue/rooftops_dressing_visual.tscn";
    public const string MaterialPath = "res://shared/render/roof_dressing.tres";
    private const string FootingScript = "res://shared/render/SlopeFooting.cs";

    /// <summary>The farm buildings: boards and shingles; every other building is a house of the town.</summary>
    private static readonly string[] Farm = { "BaleShed", "TitheBarn" };

    /// <summary>Buildings nobody walks on: the scene has no bands for them, the tiles go all round and no foot needs their strips.</summary>
    private static readonly string[] Unwalked = { "MerchantHouse" };

    /// <summary>One element to draw: its mesh and where it stands.</summary>
    public sealed record Element(string Group, string Name, RoofMesher.MeshData Mesh, Vector3 Position);

    /// <summary>Everything measured and built from the two scenes.</summary>
    public sealed record Dressing(List<Element> Elements, List<RoofStrip> Strips);

    public override void _Ready()
    {
        int seed = RoofMesher.DefaultSeed;
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--seed=")) seed = arg["--seed=".Length..].ToInt();

        Dressing dressing = Build(seed);
        int failures = 0, triangles = 0;
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(Folder));
        var material = GD.Load<Material>(MaterialPath);
        foreach (Element e in dressing.Elements)
        {
            ArrayMesh mesh = ToArrayMesh(e.Mesh);
            // The planks keep the materials of the scene: their tint is information.
            if (e.Group != "Planks") mesh.SurfaceSetMaterial(0, material);
            Error saved = ResourceSaver.Save(mesh, MeshPath(e), ResourceSaver.SaverFlags.Compress);
            if (saved != Error.Ok) failures++;
            triangles += e.Mesh.Triangles;
            GD.Print($"roofs: {e.Group}/{e.Name}: {e.Mesh.Triangles} triangles, {saved}");
        }
        if (!WriteScene(dressing)) failures++;
        GD.Print($"roofs: {triangles} triangles in {dressing.Elements.Count} meshes, {dressing.Strips.Count} strips; "
            + (failures == 0 ? "done" : $"{failures} files not written"));
        GetTree().Quit(failures == 0 ? 0 : 1);
    }

    /// <summary>File of an element's mesh.</summary>
    public static string MeshPath(Element e) => $"{Folder}/{(e.Group == "Cornice" ? "cornice_" : "")}{e.Name.ToSnakeCase()}.res";

    // ------------------------------------------------------------ measures

    /// <summary>Measures the two scenes and builds every mesh for a seed.</summary>
    public static Dressing Build(int seed)
    {
        var elements = new List<Element>();
        var strips = new List<RoofStrip>();
        List<SceneBox> visual = Boxes(VisualScene), game = Boxes(GameScene);
        List<SceneBox> bands = visual.Where(b => b.Path.StartsWith("Roofs/Edges/")).ToList();
        List<SceneBox> planks = game.Where(b => IsChildOf(b, "Roofs/Planks")).ToList();
        int used = 0;
        foreach (SceneBox house in visual.Where(b => IsChildOf(b, "World") || IsChildOf(b, "Roofs")))
        {
            Vector3 lo = house.Centre - house.Size / 2f, hi = house.Centre + house.Size / 2f;
            var own = bands.Where(b => Mathf.Abs(b.Centre.Y - b.Size.Y / 2f - hi.Y) < 0.02f
                && b.Centre.X > lo.X && b.Centre.X < hi.X && b.Centre.Z > lo.Z && b.Centre.Z < hi.Z).ToList();
            if (own.Count == 0) continue;
            used += own.Count;
            var roof = new RoofMesher.Roof(new RoofMesher.Rect(lo.X, lo.Z, hi.X, hi.Z), hi.Y);
            var rects = own.Select(b => new RoofMesher.Rect(b.Centre.X - b.Size.X / 2f, b.Centre.Z - b.Size.Z / 2f,
                b.Centre.X + b.Size.X / 2f, b.Centre.Z + b.Size.Z / 2f)).ToList();
            strips.AddRange(RoofMesher.Strips(roof, rects));
            elements.Add(new Element("Buildings", house.Name, RoofMesher.Building(roof, rects,
                planks.SelectMany(p => Walkways(p, roof)).ToList(), Farm.Contains(house.Name) ? RoofMesher.Style.Farm : RoofMesher.Style.House, seed + elements.Count), Vector3.Zero));
        }
        if (used != bands.Count) throw new InvalidOperationException($"{bands.Count - used} bands of tiles lie on no building");

        foreach (SceneBox cover in game.Where(b => IsChildOf(b, "Roofs/Cover")))
        {
            var size = new Num.Vector3(cover.Size.X, cover.Size.Y, cover.Size.Z);
            int own = seed + elements.Count;
            elements.Add(new Element("Cover", cover.Name,
                cover.Name.Contains("Ridge") ? RoofMesher.TileCover(size, own) : RoofMesher.StoneCover(size, own), cover.Centre));
        }
        foreach (SceneBox cornice in game.Where(b => IsChildOf(b, "Roofs/Cornice")))
            elements.Add(new Element("Cornice", cornice.Name,
                RoofMesher.StoneCover(new Num.Vector3(cornice.Size.X, cornice.Size.Y, cornice.Size.Z), seed + elements.Count), cornice.Centre));
        foreach (SceneBox plank in planks)
        {
            RoofMesher.BoardState state = plank.Hold < 0 ? RoofMesher.BoardState.Sound
                : plank.Hold > 0 ? RoofMesher.BoardState.Yielding : RoofMesher.BoardState.Rotten;
            elements.Add(new Element("Planks", plank.Name,
                RoofMesher.Boards(new Num.Vector3(plank.Size.X, plank.Size.Y, plank.Size.Z), state, seed + elements.Count), plank.Centre));
        }
        // Last, so that the seeds of the others do not depend on them.
        foreach (SceneBox house in visual.Where(b => IsChildOf(b, "World") && Unwalked.Contains(b.Name)))
        {
            Vector3 lo = house.Centre - house.Size / 2f, hi = house.Centre + house.Size / 2f;
            const float W = RoofSlope.Width;
            var round = new List<RoofMesher.Rect>
            {
                new(lo.X, lo.Z, hi.X, lo.Z + W), new(lo.X, hi.Z - W, hi.X, hi.Z),
                new(lo.X, lo.Z + W, lo.X + W, hi.Z - W), new(hi.X - W, lo.Z + W, hi.X, hi.Z - W),
            };
            var roof = new RoofMesher.Roof(new RoofMesher.Rect(lo.X, lo.Z, hi.X, hi.Z), hi.Y);
            elements.Add(new Element("Buildings", house.Name,
                RoofMesher.Building(roof, round, new List<RoofMesher.Rect>(), RoofMesher.Style.House, seed + elements.Count), Vector3.Zero));
        }
        return new Dressing(elements, strips);
    }

    /// <summary>
    /// Where a plank rests on a roof: as wide as the plank, from the edge to
    /// just behind the strip of tiles it interrupts.
    /// </summary>
    private static IEnumerable<RoofMesher.Rect> Walkways(SceneBox plank, RoofMesher.Roof roof)
    {
        const float Depth = RoofSlope.Width + 0.1f, Near = 0.15f;
        RoofMesher.Rect p = roof.Plan;
        bool alongX = plank.Size.X >= plank.Size.Z;
        float half = (alongX ? plank.Size.Z : plank.Size.X) / 2f;
        Vector3 reach = alongX ? plank.Basis.X * (plank.Size.X / 2f) : plank.Basis.Z * (plank.Size.Z / 2f);
        foreach (Vector3 end in new[] { plank.Centre - reach, plank.Centre + reach })
        {
            if (Mathf.Abs(end.Y - roof.Top) > 0.3f) continue;
            if (alongX && end.Z > p.Z0 && end.Z < p.Z1)
            {
                if (Mathf.Abs(end.X - p.X0) < Near) yield return new RoofMesher.Rect(p.X0, end.Z - half, p.X0 + Depth, end.Z + half);
                if (Mathf.Abs(end.X - p.X1) < Near) yield return new RoofMesher.Rect(p.X1 - Depth, end.Z - half, p.X1, end.Z + half);
            }
            if (!alongX && end.X > p.X0 && end.X < p.X1)
            {
                if (Mathf.Abs(end.Z - p.Z0) < Near) yield return new RoofMesher.Rect(end.X - half, p.Z0, end.X + half, p.Z0 + Depth);
                if (Mathf.Abs(end.Z - p.Z1) < Near) yield return new RoofMesher.Rect(end.X - half, p.Z1 - Depth, end.X + half, p.Z1);
            }
        }
    }

    /// <summary>A box of a scene: a mesh, a CSG box, or a static body with its <c>Shape</c>.</summary>
    private sealed record SceneBox(string Path, Vector3 Centre, Basis Basis, Vector3 Size, double Hold)
    {
        public string Name => Path[(Path.LastIndexOf('/') + 1)..];
    }

    private static bool IsChildOf(SceneBox box, string parent) =>
        box.Path.StartsWith(parent + "/") && !box.Path[(parent.Length + 1)..].Contains('/');

    /// <summary>The boxes of a scene read from its packed state: nothing is instanced, no script runs.</summary>
    private static List<SceneBox> Boxes(string path)
    {
        SceneState state = GD.Load<PackedScene>(path).GetState();
        var nodes = new Dictionary<string, Dictionary<string, Variant>>();
        for (int i = 0; i < state.GetNodeCount(); i++)
        {
            var props = new Dictionary<string, Variant>();
            for (int k = 0; k < state.GetNodePropertyCount(i); k++)
                props[state.GetNodePropertyName(i, k)] = state.GetNodePropertyValue(i, k);
            nodes[state.GetNodePath(i).ToString().TrimPrefix("./")] = props;
        }

        var boxes = new List<SceneBox>();
        foreach (var (node, props) in nodes)
        {
            Vector3? size = null;
            if (props.TryGetValue("mesh", out Variant mesh) && mesh.AsGodotObject() is BoxMesh box) size = box.Size;
            else if (props.TryGetValue("size", out Variant csg) && csg.VariantType == Variant.Type.Vector3) size = csg.AsVector3();
            else if (nodes.TryGetValue(node + "/Shape", out var shape) && shape.TryGetValue("shape", out Variant s) && s.AsGodotObject() is BoxShape3D solid)
                size = solid.Size;
            if (size is not { } measured) continue;
            Transform3D at = props.TryGetValue("transform", out Variant t) ? t.AsTransform3D() : Transform3D.Identity;
            boxes.Add(new SceneBox(node, at.Origin, at.Basis, measured, props.TryGetValue("HoldSeconds", out Variant hold) ? hold.AsDouble() : -1.0));
        }
        return boxes;
    }

    // ------------------------------------------------------------ files

    /// <summary>One flat-shaded, vertex-coloured surface.</summary>
    public static ArrayMesh ToArrayMesh(RoofMesher.MeshData data)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = data.Vertices.Select(v => new Vector3(v.X, v.Y, v.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = data.Normals.Select(v => new Vector3(v.X, v.Y, v.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Color] = data.Colors.Select(v => new Color(v.X, v.Y, v.Z)).ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    private static bool WriteScene(Dressing dressing)
    {
        List<Element> drawn = dressing.Elements.Where(e => e.Group != "Planks").ToList();
        var text = new StringBuilder("[gd_scene format=3]\n\n");
        text.Append($"[ext_resource type=\"Script\" path=\"{FootingScript}\" id=\"footing\"]\n");
        foreach (Element e in drawn)
            text.Append($"[ext_resource type=\"ArrayMesh\" path=\"{MeshPath(e)}\" id=\"{e.Name}\"]\n");
        text.Append("\n[node name=\"RooftopsDressing\" type=\"Node3D\"]\n");
        text.Append("editor_description = \"Dressing of the roofs (M2.17, generated by dev/kitgen/RoofKitGen: do not edit, run tools/kitgen/roofs again). Same names as the boxes it covers in rooftops_visual.tscn. The meshes of the planks are used by rooftops_visual.tscn itself, where RooftopsLevel hides them.\"\n");
        foreach (string group in new[] { "Buildings", "Cover", "Cornice" })
        {
            text.Append($"\n[node name=\"{group}\" type=\"Node3D\" parent=\".\"]\n");
            foreach (Element e in drawn.Where(e => e.Group == group))
            {
                text.Append($"\n[node name=\"{e.Name}\" type=\"MeshInstance3D\" parent=\"{group}\"]\n");
                if (e.Position != Vector3.Zero)
                    text.Append($"transform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {Number(e.Position.X)}, {Number(e.Position.Y)}, {Number(e.Position.Z)})\n");
                text.Append($"mesh = ExtResource(\"{e.Name}\")\n");
            }
        }
        text.Append("\n[node name=\"SlopeFooting\" type=\"Node\" parent=\".\"]\n");
        text.Append("script = ExtResource(\"footing\")\n");
        text.Append($"Strips = PackedFloat32Array({string.Join(", ", RoofSlope.Pack(dressing.Strips).Select(Number))})\n");
        using var file = FileAccess.Open(ScenePath, FileAccess.ModeFlags.Write);
        if (file == null) return false;
        file.StoreString(text.ToString());
        return true;
    }

    private static string Number(float value) => MathF.Round(value, 4).ToString("0.####", CultureInfo.InvariantCulture);
}

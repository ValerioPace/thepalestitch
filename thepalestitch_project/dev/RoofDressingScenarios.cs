using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Character;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;
using ThePaleStitch.Render;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the dressing of the roofs (M2.17, CR-068): the saved meshes are
/// the ones the generator builds from the scenes and hide nothing of the game
/// (A4); the feet follow the drawn tiles and the game does not notice (A5, R5);
/// frame time with a window (A6).
/// </summary>
public static partial class Scenarios
{
    /// <summary>
    /// A4. The saved meshes and strips are those of a new build (run
    /// <c>tools/kitgen/roofs.sh</c> again after moving something on the roofs);
    /// every building keeps the plan and the height of its collider, every cover
    /// the box of its own plus 5 cm at most; the drawn strips are the
    /// <see cref="SlipEdge"/> bands of the game, one by one.
    /// </summary>
    private static async Task RoofsDressingMatchesScenes(ScenarioContext c)
    {
        RooftopsLevel level = await LoadRoofs(c, "cutpurse");
        c.Check("the roofs are loaded", level != null);
        if (level == null) return;
        Node dressing = level.GetNodeOrNull("Visual/Dressing");
        c.Check("the visual scene has its dressing", dressing != null);
        if (dressing == null) return;

        RoofKitGen.Dressing fresh = RoofKitGen.Build(RoofMesher.DefaultSeed);
        int triangles = 0;
        foreach (RoofKitGen.Element e in fresh.Elements)
        {
            bool plank = e.Group == "Planks";
            var drawn = level.GetNodeOrNull<MeshInstance3D>(plank ? $"Visual/Roofs/Planks/{e.Name}" : $"Visual/Dressing/{e.Group}/{e.Name}");
            c.Check($"{e.Group}/{e.Name}: drawn", drawn is { Mesh: ArrayMesh } && drawn.IsVisibleInTree());
            if (drawn?.Mesh is not ArrayMesh mesh) continue;
            Vector3[] a = mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            Vector3[] b = RoofKitGen.ToArrayMesh(e.Mesh).SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            c.Check($"{e.Group}/{e.Name}: the saved mesh is the generator's", a.SequenceEqual(b), $"{a.Length} / {b.Length} vertices");
            triangles += a.Length / 3;

            string body = e.Group switch
            {
                "Buildings" => level.HasNode($"World/{e.Name}") ? $"World/{e.Name}" : $"Roofs/{e.Name}",
                _ => $"Roofs/{e.Group}/{e.Name}",
            };
            var shape = level.GetNode<CollisionShape3D>($"{body}/Shape");
            if (plank)
            {
                c.Check($"{e.Name}: lies where its collider is", drawn.GlobalTransform.IsEqualApprox(shape.GlobalTransform), $"{drawn.GlobalPosition}");
                continue;
            }
            Vector3 size = ((BoxShape3D)shape.Shape).Size, lo = shape.GlobalPosition - size / 2f, hi = shape.GlobalPosition + size / 2f;
            Aabb box = drawn.GlobalTransform * mesh.GetAabb();
            float[] sides = { lo.X - box.Position.X, lo.Z - box.Position.Z, box.End.X - hi.X, box.End.Z - hi.Z };
            // Walls and roofs may stick out for timbers and eaves, the cover for its cap; none is smaller than its collider.
            float over = box.End.Y - hi.Y, most = e.Group == "Buildings" ? 0.06f : RoofMesher.CapOverhang;
            c.Check($"{e.Name}: the plan of its collider", sides.All(s => s > -0.001f && s <= most + 0.001f), string.Join("; ", sides.Select(s => $"{s:0.000}")));
            c.Check($"{e.Name}: the height of its collider", over > -0.001f && over < (e.Group == "Buildings" ? 0.045f : 0.001f), $"{over:0.000} m over");
        }

        var footing = level.GetNodeOrNull<SlopeFooting>("Visual/Dressing/SlopeFooting");
        RoofStrip[] strips = RoofSlope.Unpack(footing?.Strips);
        c.Check("the strips of the feet are the generator's", strips.Zip(fresh.Strips).All(p => p.First.Side == p.Second.Side
            && Mathf.Abs(p.First.Lo - p.Second.Lo) < 1e-3f && Mathf.Abs(p.First.Hi - p.Second.Hi) < 1e-3f && Mathf.Abs(p.First.Edge - p.Second.Edge) < 1e-3f)
            && strips.Length == fresh.Strips.Count, $"{strips.Length} / {fresh.Strips.Count}");
        var missing = new List<string>();
        List<SlipEdge> edges = level.GetNode("Roofs/Edges").GetChildren().OfType<SlipEdge>().ToList();
        foreach (SlipEdge edge in edges)
        {
            // The middle of the band falls the way the game pushes.
            float top = edge.GlobalPosition.Y - 0.35f;
            RoofSlope.DropAt(strips, edge.GlobalPosition.X, edge.GlobalPosition.Z, top, out int at);
            if (at < 0) { missing.Add($"{edge.Name}: flat"); continue; }
            RoofStrip s = strips[at];
            Vector3 falls = s.AlongX ? new Vector3(0, 0, s.Outward) : new Vector3(s.Outward, 0, 0);
            if (falls.Dot(edge.Direction) < 0.999f) missing.Add($"{edge.Name}: falls {falls}, pushes {edge.Direction}");
        }
        c.Check("every band that slips is drawn as a slope towards the void", missing.Count == 0 && edges.Count == strips.Length,
            $"{edges.Count} bands, {strips.Length} strips; {string.Join("; ", missing)}");
        c.Note($"dressing of the roofs: {triangles} triangles in {fresh.Elements.Count} meshes");
    }

    /// <summary>One physics step of the player on the roof, as the game has it and as it is drawn.</summary>
    private readonly record struct FootStep(Vector3 Feet, Vector3 Velocity, bool OnFloor, float Drawn);

    /// <summary>
    /// A5, R5. The player walks and creeps down the tiles, runs and jumps from
    /// them, crosses a corner: standing, the drawn soles stay within 5 cm of the
    /// highest triangle under them; in the air the lowering never jumps; and
    /// step by step position and velocity are those of the same walk without
    /// <see cref="SlopeFooting"/>. With <c>--negative</c> the node is removed in
    /// both walks: the first check must fail.
    /// </summary>
    private static async Task RoofsFeetFollowTheTiles(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            RoofKitGen.Dressing built = RoofKitGen.Build(RoofMesher.DefaultSeed);
            RoofMesher.MeshData roof = built.Elements.Single(e => e.Name == "HouseEast").Mesh;
            List<RoofStrip> strips = built.Strips;
            foreach (var (name, from, to, run, jumpAt) in new[]
                     {
                         ("walking over the south edge", new Vector3(10f, 5.05f, -5.5f), new Vector3(10f, 5.05f, -1f), false, float.NaN),
                         ("walking over the north edge", new Vector3(9f, 5.05f, -8.5f), new Vector3(9f, 5.05f, -13f), false, float.NaN),
                         ("across the south-east corner", new Vector3(13f, 5.05f, -5f), new Vector3(17f, 5.05f, -1f), false, float.NaN),
                         ("running and jumping from the tiles", new Vector3(10f, 5.05f, -7.5f), new Vector3(10f, 5.05f, -1f), true, -3.7f),
                         ("jumping onto the tiles", new Vector3(10f, 5.05f, -7f), new Vector3(10f, 5.05f, -3.3f), false, -6.3f),
                     })
            {
                List<FootStep> with = await WalkTheTiles(c, from, to, run, jumpAt, footing: !ScenarioContext.Negative);
                List<FootStep> without = await WalkTheTiles(c, from, to, run, jumpAt, footing: false);
                c.Check($"{name}: the game does not notice", with.Count == without.Count
                    && with.Zip(without).All(p => p.First.Feet == p.Second.Feet && p.First.Velocity == p.Second.Velocity), $"{with.Count} / {without.Count} steps");

                float worst = 0f, step = 0f;
                int stood = 0;
                Vector3 where = Vector3.Zero;
                for (int i = 0; i < with.Count; i++)
                {
                    FootStep s = with[i];
                    if (i > 0) step = Mathf.Max(step, Mathf.Abs(s.Drawn - with[i - 1].Drawn));
                    if (!s.OnFloor || s.Feet.Z > -3f || s.Feet.Z < -11f || s.Feet.X > 15f) continue;
                    if (RoofSlope.DropAt(strips, s.Feet.X, s.Feet.Z, 5f, out int strip) <= 0f || strip < 0) continue;
                    stood++;
                    float gap = s.Feet.Y + s.Drawn - TopUnder(roof, s.Feet.X, s.Feet.Z);
                    if (Mathf.Abs(gap) > Mathf.Abs(worst)) (worst, where) = (gap, s.Feet);
                }
                c.Check($"{name}: the soles within 5 cm of the tiles", stood > 0 && Mathf.Abs(worst) <= 0.05f,
                    FormattableString.Invariant($"{worst:0.000} m at ({where.X:0.00}; {where.Z:0.00}), {stood} steps on the tiles"));
                c.Check($"{name}: no jump in height", step < 0.151f, FormattableString.Invariant($"{step:0.000} m in one step at most"));
            }
        }
        finally
        {
            ReleaseMovement();
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    private static async Task<List<FootStep>> WalkTheTiles(ScenarioContext c, Vector3 from, Vector3 to, bool run, float jumpAt, bool footing)
    {
        RooftopsLevel level = await LoadRoofs(c, "cutpurse");
        if (!footing) level.GetNode("Visual/Dressing/SlopeFooting").Free();
        PutOnRoof(c, from);
        await c.Frames(10);
        var bot = new RoofBot(c, level);
        PlayerController player = bot.Player;
        var steps = new List<FootStep>();
        bool jumped = float.IsNaN(jumpAt);
        while (bot.Time < 3.0 && !bot.Over)
        {
            bot.Run(run);
            bot.Steer(to);
            if (!jumped && player.GlobalPosition.Z >= jumpAt)
            {
                jumped = true;
                bot.PressJump();
            }
            await bot.Tick();
            if (!bot.Over) steps.Add(new FootStep(player.GlobalPosition, player.Velocity, player.IsOnFloor(), player.Visual.Position.Y));
        }
        bot.Stop();
        Input.ActionRelease(InputActions.Jump);
        await SettleRouter(c);
        return steps;
    }

    /// <summary>Highest triangle of a mesh over a point of the plan.</summary>
    private static float TopUnder(RoofMesher.MeshData mesh, float x, float z)
    {
        float top = float.MinValue;
        for (int i = 0; i < mesh.Vertices.Count; i += 3)
        {
            var (a, b, d) = (mesh.Vertices[i], mesh.Vertices[i + 1], mesh.Vertices[i + 2]);
            float area = (b.Z - d.Z) * (a.X - d.X) + (d.X - b.X) * (a.Z - d.Z);
            if (Mathf.Abs(area) < 1e-9f) continue;
            float u = ((b.Z - d.Z) * (x - d.X) + (d.X - b.X) * (z - d.Z)) / area;
            float v = ((d.Z - a.Z) * (x - d.X) + (a.X - d.X) * (z - d.Z)) / area;
            if (u < 0f || v < 0f || u + v > 1f) continue;
            top = Mathf.Max(top, u * a.Y + v * b.Y + (1f - u - v) * d.Y);
        }
        return top;
    }

    /// <summary>
    /// A6. Frame time on the roofs with a window, dressed and with the boxes of
    /// the graybox put back, in the same place: the difference is the cost of
    /// the dressing (0.5 ms at most on the client's PC). Headless: a note.
    /// </summary>
    private static async Task RoofsFrameTime(ScenarioContext c)
    {
        if (DisplayServer.GetName() == "headless")
        {
            c.Note("roofs_frame_time needs a window: run it on the PC without --headless and without --fixed-fps (Guide §30).");
            return;
        }
        RooftopsLevel level = await LoadRoofs(c, "cutpurse");
        PutOnRoof(c, new Vector3(-2f, 6.05f, -6.5f));
        DisplayServer.VSyncMode vsync = DisplayServer.WindowGetVsyncMode();
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        try
        {
            double grey = 0, dressed = 0;
            const int Rounds = 3;
            for (int round = 0; round < Rounds; round++)
            {
                ShowDressing(level, false);
                grey += await FrameMilliseconds(c) / Rounds;
                ShowDressing(level, true);
                dressed += await FrameMilliseconds(c) / Rounds;
            }
            c.Note(FormattableString.Invariant($"roofs frame time: graybox {grey:0.00} ms, dressed {dressed:0.00} ms, difference {dressed - grey:0.00} ms; {RenderingServer.GetVideoAdapterName()}, {DisplayServer.WindowGetSize()}"));
            c.Check("the dressing costs 0.5 ms at most (A6)", dressed - grey <= 0.5, FormattableString.Invariant($"{dressed - grey:0.00} ms"));
        }
        finally
        {
            DisplayServer.WindowSetVsyncMode(vsync);
        }
    }

    private static void ShowDressing(RooftopsLevel level, bool on)
    {
        foreach (string group in new[] { "Buildings", "Cover", "Cornice" }) level.GetNode<Node3D>($"Visual/Dressing/{group}").Visible = on;
        foreach (string grey in new[] { "World/HouseWest", "World/HouseMid", "World/HouseEast", "World/MerchantHouse", "Roofs/BaleShed", "Roofs/TitheBarn", "Roofs/Chandlery", "Roofs/Cover", "Roofs/Cornice", "Roofs/Edges" })
            level.GetNode<Node3D>($"Visual/{grey}").Visible = !on;
    }

    private static async Task<double> FrameMilliseconds(ScenarioContext c)
    {
        await c.Wait(1.0);
        ulong start = Time.GetTicksUsec();
        long frames = Engine.GetFramesDrawn();
        await c.Wait(3.0);
        return (Time.GetTicksUsec() - start) / 1000.0 / Math.Max(Engine.GetFramesDrawn() - frames, 1);
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.Render;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the visible interiors in graybox (M2.11, CR-001, D-01): the
/// roofs that lift on the grey <c>StandardMaterial3D</c> blocks as well as on
/// the hatched ones. Rendering only: they read node properties and the light
/// sensor, never a game number.
/// </summary>
public static partial class Scenarios
{
    /// <summary>
    /// M2.11 step 1, A5: a grey block (plain <c>StandardMaterial3D</c>) under a
    /// <see cref="RoofReveal"/> reaches <c>Transparency</c> 1 inside the box and
    /// goes back to 0 outside; the hatched roof of the lookdev scene keeps
    /// <c>Transparency</c> 0 and fades through its <c>fade</c> parameter only.
    /// Negative: the reveal under test is disabled.
    /// </summary>
    private static async Task RoofRevealFadesGreyBlocks(ScenarioContext c)
    {
        await c.Load(LookdevScene);
        // After the engraving look's first frame: the grey block stays a StandardMaterial3D.
        await c.Frames(10);
        var hatchedReveal = c.Scene.GetNode<RoofReveal>("RoofReveal");

        var group = new Node3D { Name = "GreyBlockGroup", Position = new Vector3(11f, 6f, 1f) };
        var block = new MeshInstance3D
        {
            Name = "GreyBlock",
            Mesh = new BoxMesh { Size = new Vector3(1f, 1f, 1f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.4f, 0.4f, 0.4f) },
        };
        group.AddChild(block);
        c.Scene.AddChild(group);
        var reveal = new RoofReveal
        {
            Name = "GreyReveal",
            Position = hatchedReveal.Position,
            Size = hatchedReveal.Size,
            Lifted = new Godot.Collections.Array<NodePath> { new NodePath("../GreyBlockGroup") },
        };
        c.Scene.AddChild(reveal);
        if (ScenarioContext.Negative) reveal.ProcessMode = Node.ProcessModeEnum.Disabled;
        await c.Frames(2);

        await PlacePlayer(c, LookdevPoints[0], 0.3);
        c.Check("outside, the grey block is opaque", block.Transparency == 0f, $"transparency {block.Transparency:0.00}");
        c.Check("the grey block is still a StandardMaterial3D", block.MaterialOverride is StandardMaterial3D);
        await PlacePlayer(c, new Vector3(11f, 0.05f, 1.2f), 0.4);
        c.Check("inside, the grey block reaches transparency 1 within 0.4 s", reveal.Inside && block.Transparency == 1f,
            $"transparency {block.Transparency:0.00}");
        c.Check("the grey block casts no shadow itself (shadow-only twin)", block.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off
            && block.GetChildren().OfType<MeshInstance3D>().Any(m => m.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly));
        var hatched = hatchedReveal.Faded.ToList();
        c.Check("the hatched roof fades through its parameter, not through transparency", hatchedReveal.Fade == 1f
            && hatched.Count > 0 && hatched.All(g => g.Transparency == 0f && (float)g.GetInstanceShaderParameter("fade") == 1f),
            $"{hatched.Count} hatched meshes, fade {hatchedReveal.Fade:0.00}");
        await PlacePlayer(c, new Vector3(7.5f, 0.05f, 1f), 0.4);
        c.Check("outside again, the grey block is opaque", !reveal.Inside && block.Transparency == 0f,
            $"transparency {block.Transparency:0.00}");
    }

    // ------------------------------------------------ the merchant's house (M2.11 step 2)

    private const string HouseVisual = "Visual/World/MerchantHouse";
    private static readonly Vector3 RevealStreet = new(22f, 0.05f, -5.5f);       // in front of the merchant's door
    private static readonly Vector3 RevealStoreroom = new(23f, 0.05f, -12f);     // the storeroom (fondaco)
    private static readonly Vector3 RevealStair = new(25.75f, 1.8f, -12.2f);     // half way up the stairs (falls on the ramp)
    private static readonly Vector3 RevealCorridor = new(22f, 3.05f, -14.5f);    // the corridor, at the keyhole
    private static readonly Vector3 RevealChamber = new(19f, 3.05f, -12f);       // the chamber

    /// <summary>Transparency of every faded geometry of the groups, (min, max).</summary>
    private static (float Min, float Max) GroupTransparency(IEnumerable<GeometryInstance3D> all, Node group)
    {
        var mine = all.Where(g => group.IsAncestorOf(g)).Select(g => g.Transparency).ToList();
        return mine.Count == 0 ? (-1f, -1f) : (mine.Min(), mine.Max());
    }

    /// <summary>
    /// M2.11 step 2, A2, A3, A4: in the prologue the player is carried into the
    /// storeroom, onto the stairs, into the corridor and the chamber. On the
    /// ground floor the first floor, attic and roof are gone (in 0.25 s), on the
    /// first floor the attic and roof; in the street nothing is faded. The
    /// colliders stay, the light sensor reads the same in three points of the
    /// house with the roof in place and with it gone (the moon stays out), and
    /// the player's meshes carry the silhouette. Negative: the reveals and the
    /// silhouette applier are disabled.
    /// </summary>
    private static async Task PrologueHouseReveal(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        var ground = c.Scene.GetNode<RoofReveal>($"{HouseVisual}/RevealGround");
        var first = c.Scene.GetNode<RoofReveal>($"{HouseVisual}/RevealFirst");
        var applier = c.Scene.GetNode<SilhouetteApplier>("Visual/SilhouetteApplier");
        if (ScenarioContext.Negative)
            foreach (Node n in new Node[] { ground, first, applier }) n.ProcessMode = Node.ProcessModeEnum.Disabled;
        await c.Frames(6);
        Node groundGroup = c.Scene.GetNode($"{HouseVisual}/Ground");
        Node firstGroup = c.Scene.GetNode($"{HouseVisual}/First");
        Node atticGroup = c.Scene.GetNode($"{HouseVisual}/Attic");
        Node roofGroup = c.Scene.GetNode($"{HouseVisual}/Roof");
        var faded = ground.Faded.Concat(first.Faded).Distinct().ToList();
        var groundMeshes = groundGroup.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<GeometryInstance3D>().ToList();
        var bodies = c.Scene.GetNode("World/MerchantHouse").FindChildren("*", nameof(StaticBody3D), true, false).Cast<StaticBody3D>().ToList();
        c.Check("the reveals collect the upper floors, attic and roof", ground.Faded.Count > 0 && first.Faded.Count > 0
            && first.Faded.All(g => ground.Faded.Contains(g)), $"ground {ground.Faded.Count}, first {first.Faded.Count}");

        // The facades cut to 1 m (step 3, S1) are checked by prologue_facades_cut: left out here.
        var cutUppers = new HashSet<GeometryInstance3D>(new[] { ground, first }.SelectMany(r => r.CutWalls.SelectMany(w => r.UpperParts(w))));
        string Describe() =>
            $"ground {ground.Fade:0.00}/{(ground.Inside ? "in" : "out")}, first {first.Fade:0.00}/{(first.Inside ? "in" : "out")}, "
            + $"G {GroupTransparency(groundMeshes.Where(g => !cutUppers.Contains(g)), groundGroup).Max:0.00} F {GroupTransparency(faded, firstGroup).Min:0.00}-{GroupTransparency(faded, firstGroup).Max:0.00} "
            + $"A {GroupTransparency(faded, atticGroup).Min:0.00} R {GroupTransparency(faded, roofGroup).Min:0.00}, y {c.Player.GlobalPosition.Y:0.00}";
        bool All(Node group, float value)
        {
            var t = GroupTransparency(faded.Where(g => value == 1f || !cutUppers.Contains(g)), group);
            return t.Min == value && t.Max == value;
        }
        bool GroundOpaque() => groundMeshes.All(g => cutUppers.Contains(g) || g.Transparency == 0f);

        Put(c, RevealStreet);
        await c.Wait(0.4);
        c.Check("in the street nothing is faded", !ground.Inside && !first.Inside && ground.Fade == 0f && first.Fade == 0f
            && faded.All(g => g.Transparency == 0f) && GroundOpaque(), Describe());

        Put(c, RevealStoreroom);
        await c.Wait(0.125);
        float half = ground.Fade;
        await c.Wait(0.175);
        c.Check("in the storeroom: first floor, attic and roof gone in 0.25 s", half > 0f && half < 1f && ground.Inside && ground.Fade == 1f
            && All(firstGroup, 1f) && All(atticGroup, 1f) && All(roofGroup, 1f) && GroundOpaque(), $"half way {half:0.00}; {Describe()}");

        Put(c, RevealStair);
        await c.Wait(0.4);
        c.Check("on the stairs (below the first floor): first floor, attic and roof gone", c.Player.GlobalPosition.Y < 2.9f && ground.Inside
            && All(firstGroup, 1f) && All(atticGroup, 1f) && All(roofGroup, 1f) && GroundOpaque(), Describe());

        Put(c, RevealCorridor);
        await c.Wait(0.4);
        c.Check("in the corridor: attic and roof gone, first floor back", first.Inside && !ground.Inside
            && All(firstGroup, 0f) && All(atticGroup, 1f) && All(roofGroup, 1f) && GroundOpaque(), Describe());

        Put(c, RevealChamber);
        await c.Wait(0.4);
        c.Check("in the chamber: attic and roof gone, first floor in place", first.Inside && !ground.Inside
            && All(firstGroup, 0f) && All(atticGroup, 1f) && All(roofGroup, 1f) && GroundOpaque(), Describe());

        Put(c, RevealStreet);
        await c.Wait(0.4);
        c.Check("back in the street, the house is whole", !ground.Inside && !first.Inside && faded.All(g => g.Transparency == 0f), Describe());

        c.Check("the house's colliders stay", bodies.Count > 0 && bodies.All(b => b.IsInsideTree() && b.CollisionLayer != 0), $"{bodies.Count} bodies");
        var twins = faded.OfType<MeshInstance3D>().ToList();
        int withTwin = twins.Count(m => m.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off
            && m.GetChildren().OfType<MeshInstance3D>().Any(t => t.Mesh == m.Mesh && t.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly));
        c.Check("every faded mesh keeps its shadow (shadow-only twin)", twins.Count > 0 && withTwin == twins.Count, $"{withTwin}/{twins.Count}");

        // A3: the sensor reads the same with the roof in place and with it gone (the moon stays out).
        var reveals = new[] { ground, first };
        foreach (var (name, at) in new[] { ("storeroom", RevealStoreroom), ("corridor", RevealCorridor), ("chamber", RevealChamber) })
        {
            // Out in the street first, so the roof is back before the reveals are frozen.
            Put(c, RevealStreet);
            await c.Wait(0.4);
            foreach (var r in reveals) r.ProcessMode = Node.ProcessModeEnum.Disabled;
            Put(c, at);
            await c.Wait(1.5);
            var before = Enumerable.Range(0, c.Player.Sensor.PointCount).Select(c.Player.Sensor.PointLight).ToArray();
            bool roofInPlace = reveals.All(r => r.Fade == 0f);
            if (!ScenarioContext.Negative) foreach (var r in reveals) r.ProcessMode = Node.ProcessModeEnum.Inherit;
            await c.Wait(1.5);
            var after = Enumerable.Range(0, c.Player.Sensor.PointCount).Select(c.Player.Sensor.PointLight).ToArray();
            bool lifted = reveals.Any(r => r.Fade == 1f);
            float gap = before.Zip(after, (a, b) => Mathf.Abs(a - b)).Max();
            c.Check($"{name}: same light with the roof in place and gone (A3)", roofInPlace && lifted && gap <= 0.01f,
                $"max gap {gap:0.000}; before {string.Join(" ", before.Select(v => v.ToString("0.000")))}, after {string.Join(" ", after.Select(v => v.ToString("0.000")))}");
        }

        // A4: the silhouette on the player's meshes (not on the guards').
        var playerMeshes = c.Player.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>().ToList();
        c.Check("the player's meshes carry the silhouette", playerMeshes.Count > 0 && applier.Applied == playerMeshes.Count
            && playerMeshes.All(m => m.MaterialOverlay is ShaderMaterial s && s.Shader.ResourcePath.EndsWith("silhouette.gdshader")),
            $"{applier.Applied}/{playerMeshes.Count} meshes");
        var guardMeshes = c.Tree.GetNodesInGroup(ThePaleStitch.Actors.Watchman.Group).Cast<Node>()
            .SelectMany(g => g.FindChildren("*", nameof(MeshInstance3D), true, false)).Cast<MeshInstance3D>().ToList();
        c.Check("the guards have no silhouette", guardMeshes.All(m => m.MaterialOverlay == null), $"{guardMeshes.Count} meshes");
    }

    // ------------------------------------------------ facades cut to 1 m (M2.11 step 3, S1)

    /// <summary>The rooms measured: floor rectangle (x0, x1, z0, z1) from the InteriorZones, floor height.</summary>
    private static readonly (string Name, float X0, float X1, float Z0, float Z1, float Y)[] RevealRooms =
    {
        ("kitchen", 17.5f, 20.5f, -15.5f, -8.5f, 0f),
        ("storeroom", 21f, 25f, -15.5f, -8.5f, 0f),
        ("chamber", 17.5f, 20.5f, -15.5f, -8.5f, 3f),
        ("study", 21f, 24.5f, -13f, -8.5f, 3f),
        ("corridor", 21f, 26.5f, -15.5f, -14f, 3f),
    };

    /// <summary>Spacing of the floor samples (m).</summary>
    private const float CoverStep = 0.25f;

    /// <summary>
    /// Share of the room's floor hidden from the camera: from points on a 25 cm
    /// grid, a ray towards the (orthographic) camera against the boxes of the
    /// visual meshes that are drawn and not faded. With <paramref name="uncut"/>
    /// the facades of <paramref name="reveal"/> count whole and its low copies
    /// not (the house of step 2).
    /// </summary>
    private static float FloorCovered(ScenarioContext c, (string Name, float X0, float X1, float Z0, float Z1, float Y) room,
        RoofReveal reveal, Vector3 toCamera, bool uncut, Node allWallsOf = null)
    {
        var uppers = new HashSet<MeshInstance3D>(reveal.CutWalls.SelectMany(w => reveal.UpperParts(w)));
        var lows = new HashSet<MeshInstance3D>(reveal.CutWalls.SelectMany(w => reveal.LowParts(w)));
        var boxes = new List<Aabb>();
        var faces = new List<Vector3[]>();
        foreach (MeshInstance3D m in c.Scene.GetNode("Visual").FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>())
        {
            if (m.Mesh == null || m.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly) continue;
            bool drawn = uncut
                ? (uppers.Contains(m) ? !reveal.Faded.Contains(m) || reveal.Fade == 0f : !lows.Contains(m) && m.IsVisibleInTree() && m.Transparency < 0.5f)
                : m.IsVisibleInTree() && m.Transparency < 0.5f;
            if (!drawn) continue;
            Aabb whole = m.GlobalTransform * m.Mesh.GetAabb();
            if (allWallsOf != null && allWallsOf.IsAncestorOf(m) && whole.Size.Y >= 2f)
            {
                // What if every wall of the floor, inner ones too, were cut to 1 m (a box is enough for a wall).
                float top = room.Y + 1f;
                if (whole.Position.Y >= top) continue;
                boxes.Add(new Aabb(whole.Position, new Vector3(whole.Size.X, top - whole.Position.Y, whole.Size.Z)));
                faces.Add(null);
                continue;
            }
            boxes.Add(whole);
            Vector3[] tris = m.Mesh.GetFaces();
            for (int i = 0; i < tris.Length; i++) tris[i] = m.GlobalTransform * tris[i];
            faces.Add(tris);
        }
        int samples = 0, covered = 0;
        for (float x = room.X0 + CoverStep / 2f; x < room.X1; x += CoverStep)
            for (float z = room.Z0 + CoverStep / 2f; z < room.Z1; z += CoverStep)
            {
                var from = new Vector3(x, room.Y + 0.02f, z);
                samples++;
                for (int b = 0; b < boxes.Count; b++)
                {
                    // The box first, then the mesh's own triangles (a ramp is not its box).
                    if (boxes[b].HasPoint(from) || !RayHits(boxes[b], from, toCamera)) continue;
                    if (faces[b] == null || HitsTriangles(faces[b], from, toCamera)) { covered++; break; }
                }
            }
        return samples == 0 ? 0f : (float)covered / samples;
    }

    /// <summary>Whether the ray meets one of the triangles beyond a few millimetres (not the face it starts on).</summary>
    private static bool HitsTriangles(Vector3[] tris, Vector3 from, Vector3 dir)
    {
        Vector3 start = from + dir * 0.005f;
        for (int i = 0; i + 2 < tris.Length; i += 3)
            if (Geometry3D.RayIntersectsTriangle(start, dir, tris[i], tris[i + 1], tris[i + 2]).VariantType != Variant.Type.Nil)
                return true;
        return false;
    }

    /// <summary>Slab test: whether the ray from <paramref name="from"/> along <paramref name="dir"/> enters the box.</summary>
    private static bool RayHits(Aabb box, Vector3 from, Vector3 dir)
    {
        float near = 0f, far = float.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            float o = from[i], d = dir[i], lo = box.Position[i], hi = box.End[i];
            if (Mathf.Abs(d) < 1e-6f)
            {
                if (o < lo || o > hi) return false;
                continue;
            }
            float t1 = (lo - o) / d, t2 = (hi - o) / d;
            if (t1 > t2) (t1, t2) = (t2, t1);
            near = Mathf.Max(near, t1);
            far = Mathf.Min(far, t2);
            if (near > far) return false;
        }
        return true;
    }

    /// <summary>
    /// M2.11 step 3, S1, A6: in each room the outer walls of the player's floor
    /// that face the camera are cut to 1 m (upper part faded, low copy shown,
    /// its own shadow kept by the twin), the others stay whole; after a quarter
    /// turn of the camera the cut walls change; in the street nothing is cut;
    /// the colliders stay. Measures the share of each room's floor hidden from
    /// the camera before and after the cut. Negative: the reveals are disabled.
    /// </summary>
    private static async Task PrologueFacadesCut(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        var ground = c.Scene.GetNode<RoofReveal>($"{HouseVisual}/RevealGround");
        var first = c.Scene.GetNode<RoofReveal>($"{HouseVisual}/RevealFirst");
        if (ScenarioContext.Negative)
            foreach (Node n in new Node[] { ground, first }) n.ProcessMode = Node.ProcessModeEnum.Disabled;
        await c.Frames(6);
        var camera = c.Scene.GetNode<Camera3D>("CameraRig/IsoCamera");
        var bodies = c.Scene.GetNode("World/MerchantHouse").FindChildren("*", nameof(StaticBody3D), true, false).Cast<StaticBody3D>().ToList();
        int OuterWalls(RoofReveal r) => r.CutWalls.Count(w => !r.IsInner(w));
        c.Check("each floor has its outer walls to cut", OuterWalls(ground) == 18 && OuterWalls(first) == 18,
            $"ground {OuterWalls(ground)}, first {OuterWalls(first)}");

        // The state of one reveal's walls: facing walls cut (upper faded, low shown), the others whole.
        (int Facing, int Whole, bool Ok) Walls(RoofReveal r)
        {
            int facing = 0, whole = 0;
            bool ok = true;
            foreach (Node3D w in r.CutWalls)
            {
                if (r.Facing(w))
                {
                    facing++;
                    ok &= r.UpperParts(w).All(m => m.Transparency == 1f) && r.LowParts(w).All(m => m.Visible);
                }
                else
                {
                    whole++;
                    ok &= r.UpperParts(w).All(m => m.Transparency == 0f || (r == first && ground.Fade > 0f)) && r.LowParts(w).All(m => !m.Visible);
                }
            }
            return (facing, whole, ok);
        }

        Put(c, RevealStreet);
        await c.Wait(0.5);
        bool nothingCut = new[] { ground, first }.All(r => r.CutWalls.All(w => r.LowParts(w).All(m => !m.Visible) && r.UpperParts(w).All(m => m.Transparency == 0f)));
        c.Check("in the street no facade is cut", nothingCut);

        Vector3 toCamera = camera.GlobalBasis.Z.Normalized();
        float sumBefore = 0f, sumAfter = 0f;
        var lines = new List<string>();
        foreach (var room in RevealRooms)
        {
            RoofReveal r = room.Y < 1f ? ground : first;
            Put(c, new Vector3((room.X0 + room.X1) / 2f, room.Y + 0.05f, (room.Z0 + room.Z1) / 2f));
            await c.Wait(0.4);
            var (facing, whole, ok) = Walls(r);
            c.Check($"{room.Name}: the facades facing the camera are cut to 1 m, the others whole", r.Inside && facing > 0 && whole > 0 && ok,
                $"{facing} cut, {whole} whole");
            float before = FloorCovered(c, room, r, toCamera, uncut: true);
            float after = FloorCovered(c, room, r, toCamera, uncut: false);
            float allWalls = FloorCovered(c, room, r, toCamera, uncut: false, c.Scene.GetNode($"{HouseVisual}/{(room.Y < 1f ? "Ground" : "First")}"));
            sumBefore += before;
            sumAfter += after;
            lines.Add($"{room.Name} {before * 100f:0}% → {after * 100f:0}% (inner walls too: {allWalls * 100f:0}%)");
            c.Check($"{room.Name}: less floor hidden with the cut", after <= before,
                $"hidden {before * 100f:0.0}% before, {after * 100f:0.0}% after");
        }
        c.Note($"Floor hidden from the camera (yaw 45°), before → after the cut (and, as a what-if, with the inner walls of the floor cut too): {string.Join("; ", lines)}");
        c.Check("overall, the cut shows more floor", sumAfter < sumBefore, $"mean hidden {sumBefore / RevealRooms.Length * 100f:0.0}% → {sumAfter / RevealRooms.Length * 100f:0.0}%");

        // A quarter turn of the camera: the cut follows it.
        Put(c, new Vector3(23f, 0.05f, -12f));
        await c.Wait(0.4);
        var facingBefore = ground.CutWalls.Where(ground.Facing).ToHashSet();
        await c.Tap(InputActions.CameraRight);
        await c.Wait(1.0);
        var facingAfter = ground.CutWalls.Where(ground.Facing).ToHashSet();
        var (_, _, turnedOk) = Walls(ground);
        c.Check("after a quarter turn of the camera other facades are cut", facingAfter.Count > 0 && !facingAfter.SetEquals(facingBefore) && turnedOk,
            $"{facingBefore.Count} → {facingAfter.Count} cut, {facingAfter.Intersect(facingBefore).Count()} in common");
        await c.Tap(InputActions.CameraLeft);
        await c.Wait(1.0);

        // First person (and the keyhole, another perspective camera): the house is whole, the view unchanged.
        var rig = c.Scene.GetNode<ThePaleStitch.Player.CameraRig>("CameraRig");
        rig.EnterFirstPerson(null, scripted: false);
        await c.Frames(3);
        bool wholeInFirstPerson = !ground.Inside && ground.Fade == 0f
            && ground.Faded.All(g => g.Transparency == 0f) && ground.CutWalls.All(w => ground.LowParts(w).All(m => !m.Visible));
        rig.ExitFirstPerson();
        await c.Wait(0.4);
        c.Check("in first person the house is whole at once, back in the isometric view it opens again", wholeInFirstPerson && ground.Inside && ground.Fade == 1f,
            $"fade back {ground.Fade:0.00}");

        c.Check("the house's colliders stay", bodies.Count > 0 && bodies.All(b => b.IsInsideTree() && b.CollisionLayer != 0), $"{bodies.Count} bodies");
        var lowsAll = new[] { ground, first }.SelectMany(r => r.CutWalls.SelectMany(w => r.LowParts(w))).ToList();
        c.Check("the low copies cast no shadow (the twins keep the whole wall's)", lowsAll.Count > 0
            && lowsAll.All(m => m.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off), $"{lowsAll.Count} low copies");
    }
}

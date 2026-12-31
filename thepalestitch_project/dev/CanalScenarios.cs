using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;
using ThePaleStitch.Render;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the abbey channel (M2.16, CR-065, Design n. 9 §3 and §4).
/// Coordinates are those of <c>levels/prologue/canal.tscn</c>.
/// </summary>
public static partial class Scenarios
{
    private const float CanalFloor = -4f;

    /// <summary>The nodes of the channel, from the shaft to the dam (order M2.16 §2).</summary>
    private static readonly (string Name, Vector3 At)[] CanalNodes =
    {
        ("H0", new(-55f, CanalFloor, -13f)), ("H1", new(-66f, CanalFloor, -4f)), ("H2", new(-74f, CanalFloor, 8f)),
        ("H3", new(-84f, CanalFloor, 14f)), ("H4", new(-94f, CanalFloor, 22f)),
    };

    /// <summary>The far ends of the branches and of the pipe tunnels.</summary>
    private static readonly (string Name, Vector3 At)[] CanalEnds =
    {
        ("the church's end", new(-46.8f, CanalFloor, -18.5f)), ("the kitchen's end", new(-62.3f, CanalFloor, -19f)),
        ("the infirmary's end", new(-47f, CanalFloor, 2f)), ("the west pipes", new(-80f, CanalFloor, -6f)), ("the south pipes", new(-86f, CanalFloor, 4f)),
        ("the blind west end", new(-89f, CanalFloor, -9.6f)), ("the bend of the blind pipes", new(-62f, CanalFloor, 12f)),
        ("the blind south end", new(-60.2f, CanalFloor, 21f)), ("the niche", new(-73.75f, CanalFloor, 10.5f)),
    };

    private static readonly Rect2 CanalBounds = new(-98f, -24f, 56f, 51f);

    /// <summary>Loads the channel at one of its sections; quiet, nobody comes down the shaft and no rat wakes: one danger at a time.</summary>
    private static async Task<CanalLevel> LoadCanal(ScenarioContext c, string section, int seed = ScenarioContext.DefaultSeed, bool quiet = true)
    {
        await SettleRouter(c);
        int order = section == CanalLevel.SectionCanal ? 0 : section == CanalLevel.SectionBasin ? 1 : 2;
        await c.LoadAtSection(CanalLevel.ScenePath, section, order, seed);
        await c.Frames(6);
        if (quiet && c.Scene is CanalLevel level)
        {
            level.GetNode<RoofPursuit>("Pursuit").Halt();
            level.GetNode<MeleeRing>("Fight").Halt();
        }
        return c.Scene as CanalLevel;
    }

    private static void PutInCanal(ScenarioContext c, Vector3 at)
    {
        c.Player.GlobalPosition = at with { Y = CanalFloor + 0.05f };
        c.Player.Velocity = Vector3.Zero;
        c.Player.ResetPhysicsInterpolation();
    }

    /// <summary>Opens the dam by hand, from wherever he is (the scenarios of the save).</summary>
    private static async Task OpenDam(ScenarioContext c)
    {
        PutInCanal(c, CanalNodes[4].At);
        await c.Frames(4);
        RoofBot.Interact(true);
        for (int i = 0; i < 300 && c.Scene is CanalLevel { Escaped: false }; i++) await c.Frames(1);
        RoofBot.Interact(false);
        await c.Frames(6);
    }

    // ------------------------------------------------ canal_is_closed

    /// <summary>
    /// A5. From the shaft every node, branch and tunnel is reached and led back
    /// from, and nothing else is; with the basin shut the dam is out of
    /// reach: no way round it. Whoever pushes against the walls all along stays
    /// in. With <c>--negative</c> two walls are taken away: the checks must fail.
    /// </summary>
    private static async Task CanalIsClosed(ScenarioContext c)
    {
        CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
        c.Check("the channel is loaded", level != null);
        if (level == null) return;
        var world = level.GetNode<Node3D>("World");
        if (ScenarioContext.Negative)
            foreach (string name in new[] { "WallH31", "WallChurch1" }) world.GetNode(name).Free();
        Vector3 start = CanalNodes[0].At;
        var map = new ReachabilityMap();
        await map.Build(level, world, start, CanalBounds, CanalFloor);
        foreach ((string name, Vector3 at) in CanalNodes.Concat(CanalEnds))
            c.Check($"{name}: there and back", map.CanReach(start, at) && map.CanReach(at, start));
        const float area = 350f;
        c.Check("walkable ground as designed", Mathf.Abs(map.AreaSquareMetres - area) <= 8f, FormattableString.Invariant($"{map.AreaSquareMetres:0.#} m² (expected {area} ± 8)"));
        foreach (string png in map.SavePictures(c.ReportDir, "canal_reachability")) c.Note($"Map: {png}");

        // The basin filled in: the dam must be cut off.
        var plug = new StaticBody3D { CollisionLayer = PhysicsLayers.World, Position = new Vector3(-84f, CanalFloor + 1f, 14f) };
        plug.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 2f, 6f) } });
        world.AddChild(plug);
        var shut = new ReachabilityMap();
        await shut.Build(level, world, start, CanalBounds, CanalFloor);
        c.Check("no way to the dam but through the basin", shut.CanReach(start, CanalNodes[2].At) && !shut.CanReach(start, CanalNodes[4].At));
        shut.Free();
        plug.Free();

        // Pushing outwards, from every cell row of the walkable ground, in eight directions.
        int outside = 0, pushes = 0;
        for (int i = 0; i < CanalNodes.Length + CanalEnds.Length; i++)
        {
            (string _, Vector3 from) = i < CanalNodes.Length ? CanalNodes[i] : CanalEnds[i - CanalNodes.Length];
            for (int k = 0; k < 8; k++)
            {
                PutInCanal(c, from);
                Input.ActionPress(InputActions.Run);
                PressTowards(Vector3.Forward.Rotated(Vector3.Up, k * Mathf.Pi / 4f));
                await c.Frames(70);
                pushes++;
                if (!map.Holds(c.Player.GlobalPosition) || c.Player.GlobalPosition.Y < CanalFloor - 0.3f) outside++;
            }
        }
        ReleaseMovement();
        Input.ActionRelease(InputActions.Run);
        map.Free();
        c.Check("whoever pushes against the walls stays in", outside == 0, $"{outside} of {pushes} got out");
    }

    // ------------------------------------------------ canal_man_is_seen

    /// <summary>
    /// A2. At every node and end, and every metre and a half of every stretch, in the four turns of the
    /// view, no mesh that is drawn stands between the camera and the man's
    /// head, chest or feet (a pane of glass counts as nothing: the walls lifted
    /// away). Run it with a window and <c>--write-movie</c> to look at the pictures: a second for each turn.
    /// With <c>--negative</c> the walls stay whole: the checks must fail.
    /// </summary>
    private static async Task CanalManIsSeen(ScenarioContext c)
    {
        CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
        c.Check("the channel is loaded", level != null);
        if (level == null) return;
        if (ScenarioContext.Negative)
        {
            level.GetNode<Node>("Visual/Reveal").ProcessMode = Node.ProcessModeEnum.Disabled;
            foreach (Node wall in level.GetNode("Visual/High").GetChildren()) ((GeometryInstance3D)wall).Transparency = 0f;
        }
        var places = new List<(string Name, Vector3 At)>(CanalNodes);
        for (int i = 1; i < CanalNodes.Length; i++)
            places.Add(($"{CanalNodes[i - 1].Name}-{CanalNodes[i].Name}", CanalNodes[i - 1].At.Lerp(CanalNodes[i].At, 0.5f)));
        places.AddRange(CanalEnds);
        // Walked all along, not only at the joints: every metre and a half of every stretch.
        if (!OS.GetCmdlineUserArgs().Contains("--slow"))
            for (int i = 0; i < CanalStretches.Length; i++)
            {
                (string name, Vector3 a, Vector3 b) = CanalStretches[i];
                int steps = Mathf.CeilToInt(ScenarioContext.Flat(a, b) / 1.5f);
                for (int k = 1; k < steps; k++) places.Add((FormattableString.Invariant($"{name}, {k * 1.5f:0.0} m"), a.Lerp(b, (float)k / steps)));
            }
        // Beside the walls too, where a plinth could hide the feet.
        Vector3[] around = { Vector3.Zero, new(0.9f, 0f, 0f), new(-0.9f, 0f, 0f), new(0f, 0f, 0.9f), new(0f, 0f, -0.9f) };
        bool quick = !OS.GetCmdlineUserArgs().Contains("--slow");
        c.Player.InputLocked = true;
        await c.Wait(0.5);
        level.GetNode<MudPit>("Pit").Drowned = true;
        foreach (Node thread in level.GetNode("Threads").GetChildren()) ((TripWire)thread).Slack = true;
        int looks = 0;
        var covered = new List<string>();
        foreach ((string name, Vector3 at) in places)
        {
            var hidden = new List<string>();
            foreach (Vector3 aside in quick ? around : new[] { Vector3.Zero })
            {
                Vector3 feet = at + aside;
                if (!StandsFree(c, feet)) continue;
                PutInCanal(c, feet);
                await c.Wait(0.45);   // the stretches around him have come up
                for (int turn = 0; turn < 4; turn++)
                {
                    CameraRig.Current.TurnTo(45f + 90f * turn, atOnce: true);
                    CameraRig.Current.GlobalPosition = feet;
                    await c.Wait(quick ? 0.16 : 1.0);
                    Vector3 back = level.GetViewport().GetCamera3D().GlobalBasis.Z;
                    looks++;
                    foreach (float height in new[] { 0.15f, 1f, 1.6f })
                        if (DrawnBetween(level.GetNode("Visual"), feet + Vector3.Up * height, back) is { } mesh)
                            hidden.Add(FormattableString.Invariant($"({feet.X:0.0}; {feet.Z:0.0}) {45 + 90 * turn}°, {height:0.0} m: {mesh}"));
                }
            }
            if (CanalNodes.Concat(CanalEnds).Any(n => n.Name == name)) c.Check($"{name}: seen in the four turns", hidden.Count == 0, string.Join("; ", hidden.Distinct().Take(4)));
            else covered.AddRange(hidden);
        }
        c.Check("all along the stretches: seen in the four turns", covered.Count == 0, $"{looks} looks, {covered.Count} covered: {string.Join("; ", covered.Take(6))}");
    }

    /// <summary>Every stretch, from joint to joint.</summary>
    private static readonly (string Name, Vector3 A, Vector3 B)[] CanalStretches =
    {
        ("H0-H1", new(-55f, CanalFloor, -13f), new(-66f, CanalFloor, -4f)), ("H1-H2", new(-66f, CanalFloor, -4f), new(-74f, CanalFloor, 8f)),
        ("H2-H3", new(-74f, CanalFloor, 8f), new(-84f, CanalFloor, 14f)), ("H3-H4", new(-84f, CanalFloor, 14f), new(-94f, CanalFloor, 22f)),
        ("church", new(-55f, CanalFloor, -13f), new(-46f, CanalFloor, -19f)), ("kitchen", new(-66f, CanalFloor, -4f), new(-62f, CanalFloor, -20f)),
        ("infirmary", new(-74f, CanalFloor, 8f), new(-58f, CanalFloor, 2f)), ("infirmary, far", new(-58f, CanalFloor, 2f), new(-46f, CanalFloor, 2f)),
        ("pipes 1", new(-66f, CanalFloor, -4f), new(-80f, CanalFloor, -6f)), ("pipes 2", new(-80f, CanalFloor, -6f), new(-86f, CanalFloor, 4f)),
        ("pipes 3", new(-86f, CanalFloor, 4f), new(-84f, CanalFloor, 14f)), ("pipes 4", new(-80f, CanalFloor, -6f), new(-90f, CanalFloor, -10f)),
        ("pipes 5", new(-74f, CanalFloor, 8f), new(-62f, CanalFloor, 12f)), ("pipes 6", new(-62f, CanalFloor, 12f), new(-60f, CanalFloor, 22f)),
    };

    /// <summary>Whether a man can stand there: no wall within his girth.</summary>
    private static bool StandsFree(ScenarioContext c, Vector3 feet)
    {
        using var shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f };
        var query = new PhysicsShapeQueryParameters3D { Shape = shape, Transform = new Transform3D(Basis.Identity, feet + Vector3.Up * 0.9f), CollisionMask = PhysicsLayers.World };
        return c.Player.GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count == 0;
    }

    /// <summary>The first drawn, opaque mesh met from a point towards the camera, or null. Boxes round each mesh, in its own axes.</summary>
    private static string DrawnBetween(Node root, Vector3 from, Vector3 towards)
    {
        foreach (Node node in root.FindChildren("*", "GeometryInstance3D", owned: false))
        {
            var drawn = (GeometryInstance3D)node;
            if (!drawn.IsVisibleInTree() || drawn.Transparency > 0.5f || drawn.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly) continue;
            Transform3D inverse = drawn.GlobalTransform.AffineInverse();
            Vector3 a = inverse * from, b = inverse * (from + towards * 30f);
            if (drawn is CsgPolygon3D slab)
            {
                // Its plan is not a box: clip the segment by the sides of the (convex) polygon.
                if (MeetsSlab(slab, a, b)) return $"{drawn.GetParent().Name}/{drawn.Name}";
                continue;
            }
            if (drawn.Name == "Linen") continue;   // two centimetres of thread hide nobody
            // A face of one side is not there for a camera behind it.
            if (drawn is MeshInstance3D { Mesh: QuadMesh } && drawn.GlobalBasis.Z.Dot(towards) <= 0f) continue;
            if (drawn.GetAabb().IntersectsSegment(a, b)) return $"{drawn.GetParent().Name}/{drawn.Name}";
        }
        return null;
    }

    private static bool MeetsSlab(CsgPolygon3D slab, Vector3 a, Vector3 b)
    {
        Aabb box = slab.GetAabb();
        Vector3 way = b - a;
        float near = 0f, far = 1f;
        bool Clip(float start, float slope)   // keeps start + slope · t ≤ 0
        {
            if (Mathf.Abs(slope) < 1e-9f) return start <= 0f;
            float t = -start / slope;
            if (slope > 0f) far = Mathf.Min(far, t); else near = Mathf.Max(near, t);
            return near < far;
        }
        if (!Clip(box.Position.Z - a.Z, -way.Z) || !Clip(a.Z - box.End.Z, way.Z)) return false;
        Vector2[] plan = slab.Polygon;
        float turn = 0f;
        for (int i = 0; i < plan.Length; i++) turn += plan[i].Cross(plan[(i + 1) % plan.Length]);
        for (int i = 0; i < plan.Length; i++)
        {
            Vector2 side = plan[(i + 1) % plan.Length] - plan[i];
            var outward = new Vector2(side.Y, -side.X) * Mathf.Sign(turn);
            if (!Clip(outward.Dot(new Vector2(a.X, a.Y) - plan[i]), outward.Dot(new Vector2(way.X, way.Y)))) return false;
        }
        return true;
    }

    // ------------------------------------------------ canal_shows_only_here

    /// <summary>
    /// Revision 2. In a stretch he sees it and its two joints; at a fork every
    /// stretch that starts there and nothing beyond; the rest comes and goes in
    /// 0.4 s; in first person all is there. The game's lights never go out. With <c>--negative</c>
    /// everything always shows: the checks must fail.
    /// </summary>
    private static async Task CanalShowsOnlyHere(ScenarioContext c)
    {
        CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
        if (level == null) { c.Check("the channel is loaded", false); return; }
        var reveal = level.GetNode<StretchReveal>("Visual/Stretches");
        if (ScenarioContext.Negative) reveal.Joints.Clear();
        string[] all = reveal.GetChildren().Select(n => n.Name.ToString()).ToArray();
        int lights = level.GetNode("Moonlight").GetChildren().OfType<Light3D>().Count(l => l.IsVisibleInTree());
        foreach (Node grate in level.GetNode("Patrols").GetChildren()) ((GratePatrol)grate).Watch(null);
        foreach ((string here, Vector3 at, string[] shown) in new[]
        {
            ("H2", CanalNodes[2].At, new[] { "H2", "Main1", "Main2", "InfirmaryA", "PipeE", "Niche" }),
            ("Main1", CanalNodes[1].At.Lerp(CanalNodes[2].At, 0.5f), new[] { "Main1", "H1", "H2" }),
            ("H1", CanalNodes[1].At, new[] { "H1", "Main0", "Main1", "Kitchen", "PipeA" }),
            ("PipeE", CanalNodes[2].At.Lerp(new Vector3(-62f, CanalFloor, 12f), 0.5f), new[] { "PipeE", "H2", "PipeBend3" }),
            ("H4", CanalNodes[4].At, new[] { "H4", "Main3" }),
        })
        {
            PutInCanal(c, at);
            await c.Wait(0.2);
            bool fading = shown.Concat(all).Any(n => reveal.ShownOf(n) is > 0.05f and < 0.95f);
            await c.Wait(0.4);
            string[] now = all.Where(n => reveal.ShownOf(n) > 0f).ToArray();
            c.Check($"from {here} he sees {string.Join(", ", shown)} and no more", reveal.Here == here && now.ToHashSet().SetEquals(shown) && now.All(n => reveal.ShownOf(n) == 1f), $"{reveal.Here}: {string.Join(", ", now)}");
            c.Check($"to {here} it fades, it does not jump", fading);
        }
        CameraRig.Current.EnterFirstPerson(null, false);
        await c.Frames(6);
        c.Check("in first person everything is there", all.All(n => reveal.ShownOf(n) == 1f) && level.GetNode<GeometryInstance3D>("Visual/High/Vault").Transparency == 0f);
        CameraRig.Current.ExitFirstPerson();
        await c.Wait(0.6);
        c.Check("no light of the game has gone out", level.GetNode("Moonlight").GetChildren().OfType<Light3D>().Count(l => l.IsVisibleInTree()) == lights && lights == 17, $"{lights}");
    }

    // ------------------------------------------------ canal_water

    /// <summary>
    /// Order §2. Water underfoot is ×1.5 and the HUD names it; the walkway is
    /// stone, on the right side of every stretch; the light sensor sees the moon under a grating and the dark
    /// between two. With <c>--negative</c> the water is taken away: the checks must fail.
    /// </summary>
    private static async Task CanalWater(ScenarioContext c)
    {
        CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
        if (level == null) { c.Check("the channel is loaded", false); return; }
        if (ScenarioContext.Negative) level.GetNode<Area3D>("Water").Monitoring = false;
        var way = new WrittenRoute(level.GetNode<PatrolRoute>("Way").Points);
        float walked = 0f;
        for (int i = 1; i < CanalNodes.Length; i++)
        {
            float leg = ScenarioContext.Flat(CanalNodes[i - 1].At, CanalNodes[i].At);
            float side = i % 2 == 1 ? -1f : 1f, middle = walked + leg * (i >= 3 ? 0.62f : 0.5f);
            walked += leg;
            PutInCanal(c, way.Beside(middle, 0.8f * side));
            await c.Frames(6);
            SurfaceType stone = c.Player.CurrentSurface;
            float quiet = c.Player.FootstepRadius();
            PutInCanal(c, way.Beside(middle, -0.7f * side));
            await c.Frames(6);
            c.Check($"{CanalNodes[i - 1].Name}-{CanalNodes[i].Name}: stone on one side, water ×1.5 on the other",
                stone == SurfaceType.Cobble && c.Player.CurrentSurface == SurfaceType.Water && Mathf.IsEqualApprox(c.Player.FootstepRadius() / quiet, 1.5f),
                FormattableString.Invariant($"{stone}, {c.Player.CurrentSurface}, ×{c.Player.FootstepRadius() / quiet:0.00}"));
        }
        PutInCanal(c, CanalNodes[1].At);
        await c.Wait(1.0);
        float lit = c.Player.Sensor.Exposure;
        PutInCanal(c, way.Beside(10.7f, 0f));
        await c.Wait(1.0);
        c.Check("lit under a grating, dark between two", lit > 0.35f && c.Player.Sensor.Exposure < 0.1f, FormattableString.Invariant($"{lit:0.00}, {c.Player.Sensor.Exposure:0.00}"));
    }

    // ------------------------------------------------ canal_dam

    /// <summary>
    /// Order §4. The drain of the market leads to the channel, at the foot of the shaft,
    /// and the save stays; the dam opens with held work, let go it keeps what
    /// is done; open, the banner, the save deleted, the menu. With
    /// <c>--negative</c> nobody touches the dam: the checks must fail.
    /// </summary>
    private static async Task CanalDam(ScenarioContext c)
    {
        if (!BeginSaveScenario(c, out SavedGameState state)) return;
        try
        {
            SaveStore.WritingEnabled = true;
            RooftopsLevel market = await LoadMarket(c, RooftopsLevel.SectionDrain, 2);
            if (market == null) { c.Check("the market is loaded", false); return; }
            market.CalmTheStreet();
            await OpenDrain(c);
            bool loaded = await AwaitScene(c, CanalLevel.ScenePath);
            c.Check("the drain leads down to the channel", loaded, c.Scene?.SceneFilePath);
            if (!loaded) return;
            await SettleRouter(c);
            var level = (CanalLevel)c.Scene;
            var attempt = level.GetNode<LevelAttempt>("Attempt");
            c.Check("it starts at the foot of the shaft, whole, without the jump", attempt.Section == CanalLevel.SectionCanal && ScenarioContext.Flat(c.Player.GlobalPosition, CanalNodes[0].At) < 1.5f
                && c.Player.HealthValue == c.Player.HealthMax && !c.Player.JumpEnabled && !c.Player.InputLocked);
            c.Check("the save names the channel", SaveStore.TryLoad(out SaveGame save) && save.ScenePath == CanalLevel.ScenePath && save.SectionId == CanalLevel.SectionCanal);

            var dam = level.GetNode<LockInteraction>("DamLock");
            PutInCanal(c, CanalNodes[4].At);
            await c.Frames(4);
            c.Check("the section of the dam starts there", attempt.Section == CanalLevel.SectionSluice && c.Hud.GetNode<Label>("%Objective").Text == "PROLOGUE_OBJ_DAM", attempt.Section);
            int finished = 0;
            level.Finished += () => finished++;
            double held = 0;
            async Task Hold(double seconds)
            {
                RoofBot.Interact(true);
                for (double t = 0; t < seconds && !level.Escaped; t += ScenarioContext.Step) { await c.Frames(1); if (dam.Picking) held += ScenarioContext.Step; }
                RoofBot.Interact(false);
                await c.Frames(1);
            }
            if (!ScenarioContext.Negative) await Hold(1.5);
            float half = dam.Fraction;
            await c.Tap(InputActions.MoveBack);
            c.Check("let go, the work stays", half > 0.3f && !dam.Picking && !c.Player.InputLocked && dam.Fraction == half, FormattableString.Invariant($"{half:0.00}"));
            if (!ScenarioContext.Negative) await Hold(4.0);
            c.Check("four seconds in all open it", level.Escaped && Math.Abs(held - 4.0) < 0.1, FormattableString.Invariant($"{held:0.00} s"));
            await c.Frames(6);
            c.Check("Finished once, the banner, the save gone", finished == 1 && attempt.Over && c.Player.InputLocked && c.Hud.GetNode<Control>("%Banner").Visible
                && c.Hud.GetNode<Label>("%BannerTitle").Text == "PROLOGUE_DAM_END_TITLE" && !SaveStore.TryLoad(out _), $"{finished}");
            await c.Wait(SaveEndToMenu);
            c.Check("back to the menu", c.Scene?.SceneFilePath == Routes.MainMenu, c.Scene?.SceneFilePath);
        }
        finally
        {
            RoofBot.Interact(false);
            await SettleRouter(c);
            EndSaveScenario(state);
        }
    }

    // ------------------------------------------------ canal_resume

    /// <summary>
    /// A7. Each section writes the slot, "Resume" names it in both languages and
    /// starts there; whoever is lost there is back at the controls in less than
    /// 2 s. With <c>--negative</c> the writing stays off: the checks must fail.
    /// </summary>
    private static async Task CanalResume(ScenarioContext c)
    {
        if (!BeginSaveScenario(c, out SavedGameState state)) return;
        try
        {
            foreach ((string section, string marker, Vector3 at, string en, string it) in new[]
            {
                (CanalLevel.SectionCanal, "Canal", CanalNodes[0].At, "The abbey channel", "Il Canale dell'Abbazia"),
                (CanalLevel.SectionBasin, "Basin", CanalNodes[2].At, "The channel · under the infirmary", "Il Canale · sotto l'infermeria"),
                (CanalLevel.SectionSluice, "Sluice", CanalNodes[4].At, "The channel · the dam", "Il Canale · la diga"),
            })
            {
                SaveStore.WritingEnabled = !ScenarioContext.Negative;
                await SettleRouter(c);
                await c.Load(CanalLevel.ScenePath);
                await c.Frames(6);
                PutInCanal(c, at);
                await c.Frames(6);
                bool read = SaveStore.TryLoad(out SaveGame save);
                c.Check($"{section}: the slot names it", read && save.SectionId == section && save.ScenePath == CanalLevel.ScenePath, read ? save.SectionId : "none");
                Checkpoints.Clear();
                Control menu = await LoadMenu(c);
                var resume = menu.GetNode<Button>("%Continue");
                string key = menu.GetNode<Label>("%ContinuePlace").Text;
                c.Check($"{section}: \"Resume\" names «{it}»", !resume.Disabled && TranslateIn("en", key) == en && TranslateIn("it", key) == it, key);
                if (!resume.Disabled) resume.EmitSignal(BaseButton.SignalName.Pressed);
                bool loaded = await AwaitScene(c, CanalLevel.ScenePath);
                c.Check($"{section}: \"Resume\" loads it", loaded);
                if (!loaded) return;
                await SettleRouter(c);
                await c.Frames(6);
                bool OnMarker() => c.Scene.GetNode<LevelAttempt>("Attempt").Section == section
                    && ScenarioContext.Flat(c.Player.GlobalPosition, c.Scene.GetNode<Node3D>($"Sections/{marker}").GlobalPosition) < 0.2f;
                c.Check($"{section}: starts on its marker", OnMarker());

                ulong first = c.Scene.GetInstanceId();
                c.Scene.GetNode<LevelAttempt>("Attempt").Fail();
                double t = 0;
                while (t < 6.0 && !(c.Scene is CanalLevel fresh && fresh.GetInstanceId() != first && fresh.IsNodeReady()
                    && c.Player is { InputLocked: false } && fresh.GetNode<LevelAttempt>("Attempt") is { Over: false } again && again.Section == section))
                {
                    await c.Frames(1);
                    t += ScenarioContext.Step;
                }
                c.Check($"{section}: lost there, back to the controls under 2 s", t < 2.0, FormattableString.Invariant($"{t:0.000} s"));
                await SettleRouter(c);
                c.Check($"{section}: on its marker again", OnMarker());
            }
        }
        finally
        {
            await SettleRouter(c);
            EndSaveScenario(state);
        }
    }
}

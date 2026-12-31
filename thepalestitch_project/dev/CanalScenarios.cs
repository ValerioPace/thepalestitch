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
/// Scenarios of the abbey channel (M2.16, CR-065, Design n. 9; the plan of revision 4).
/// Coordinates are those of <c>levels/prologue/canal.tscn</c>.
/// </summary>
public static partial class Scenarios
{
    private const float CanalFloor = -4f;

    /// <summary>The corners of the right road, from the shaft to the dam (revision 4).</summary>
    private static readonly (string Name, Vector3 At)[] CanalNodes =
    {
        ("the shaft", new(-55f, CanalFloor, -13f)), ("the first corner", new(-61f, CanalFloor, -13f)), ("the drowned man's corner", new(-61f, CanalFloor, -7f)),
        ("the loop, east", new(-67f, CanalFloor, -7f)), ("the loop, west", new(-73f, CanalFloor, -7f)), ("the old grating", new(-73f, CanalFloor, -1f)),
        ("the first fork", new(-67f, CanalFloor, -1f)), ("the second fork", new(-67f, CanalFloor, 5f)), ("the third fork", new(-61f, CanalFloor, 5f)),
        ("the fourth fork", new(-61f, CanalFloor, 11f)), ("the niche's corner", new(-73f, CanalFloor, 11f)), ("the fifth fork", new(-73f, CanalFloor, 17f)),
        ("the mouth of the den", new(-79f, CanalFloor, 17f)), ("the den", new(-85f, CanalFloor, 18f)), ("beyond the den", new(-91f, CanalFloor, 17f)), ("the dam", new(-93.75f, CanalFloor, 23.6f)),
    };

    /// <summary>The far ends of the branches, the loop, the dry tunnel, the niche.</summary>
    private static readonly (string Name, Vector3 At)[] CanalEnds =
    {
        ("the loop, north-east", new(-67f, CanalFloor, -13f)), ("the loop, north-west", new(-73f, CanalFloor, -13f)),
        ("the first blind end", new(-61f, CanalFloor, -3.5f)), ("the second blind end", new(-72f, CanalFloor, 2.5f)), ("the third blind end", new(-55f, CanalFloor, 7.5f)),
        ("the fourth blind end", new(-63.5f, CanalFloor, 17f)), ("the fifth blind end", new(-75.5f, CanalFloor, 22.5f)),
        ("the dry tunnel, east", new(-79f, CanalFloor, 11f)), ("the dry tunnel, west", new(-91f, CanalFloor, 11f)), ("the niche", new(-73f, CanalFloor, 9.9f)),
    };

    private static Vector3 CanalNode(string name) => CanalNodes.First(n => n.Name == name).At;

    private static readonly Rect2 CanalBounds = new(-100f, -18f, 50f, 46f);

    private static readonly string[] CanalSections = { CanalLevel.SectionCanal, CanalLevel.SectionChase, CanalLevel.SectionBasin, CanalLevel.SectionSluice };

    /// <summary>Loads the channel at one of its sections; quiet, nobody comes down the shaft and no rat wakes: one danger at a time.</summary>
    private static async Task<CanalLevel> LoadCanal(ScenarioContext c, string section, int seed = ScenarioContext.DefaultSeed, bool quiet = true)
    {
        await SettleRouter(c);
        int order = Array.IndexOf(CanalSections, section);
        await c.LoadAtSection(CanalLevel.ScenePath, section, order, seed);
        await c.Frames(6);
        if (quiet && c.Scene is CanalLevel level)
        {
            level.GetNode<RoofPursuit>("Pursuit").Halt();
            level.GetNode<MeleeRing>("Fight").Halt();
        }
        return c.Scene as CanalLevel;
    }

    /// <summary>Nothing happens down here any more: threads slack, the grating holds, the pack stands (scenarios about the place itself).</summary>
    private static void DisarmCanal(CanalLevel level)
    {
        foreach (Node thread in level.GetNode("Threads").GetChildren()) ((TripWire)thread).Slack = true;
        level.GetNode<Area3D>("Crash").Monitoring = false;
        level.GetNode<RatNest>("Rats/NestPack").SetPhysicsProcess(false);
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
        PutInCanal(c, CanalNode("the dam"));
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
        DisarmCanal(level);
        var world = level.GetNode<Node3D>("World");
        if (ScenarioContext.Negative)
            foreach (string name in new[] { "WallS031", "WallDen1" }) world.GetNode(name).Free();
        Vector3 start = CanalNodes[0].At;
        var map = new ReachabilityMap();
        await map.Build(level, world, start, CanalBounds, CanalFloor);
        foreach ((string name, Vector3 at) in CanalNodes.Concat(CanalEnds))
            c.Check($"{name}: there and back", map.CanReach(start, at) && map.CanReach(at, start));
        const float area = 414f;
        c.Check("walkable ground as designed", Mathf.Abs(map.AreaSquareMetres - area) <= 8f, FormattableString.Invariant($"{map.AreaSquareMetres:0.#} m² (expected {area} ± 8)"));
        foreach (string png in map.SavePictures(c.ReportDir, "canal_reachability")) c.Note($"Map: {png}");

        // The corner of the fifth fork filled in: the dam must be cut off.
        var plug = new StaticBody3D { CollisionLayer = PhysicsLayers.World, Position = CanalNode("the fifth fork") + Vector3.Up };
        plug.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3f, 2f, 3f) } });
        world.AddChild(plug);
        var shut = new ReachabilityMap();
        await shut.Build(level, world, start, CanalBounds, CanalFloor);
        c.Check("one road only to the dam", shut.CanReach(start, CanalNode("the niche's corner")) && !shut.CanReach(start, CanalNode("the dam")));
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
        DisarmCanal(level);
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
                    // Behind the step his feet may be hidden, nothing more.
                    foreach (float height in new[] { 0.15f, 1f, 1.6f })
                        if (DrawnBetween(level.GetNode("Visual"), feet + Vector3.Up * height, back) is { } mesh && !(height < 0.5f && mesh.StartsWith("S03/Step")))
                            hidden.Add(FormattableString.Invariant($"({feet.X:0.0}; {feet.Z:0.0}) {45 + 90 * turn}°, {height:0.0} m: {mesh}"));
                }
            }
            if (CanalNodes.Concat(CanalEnds).Any(n => n.Name == name)) c.Check($"{name}: seen in the four turns", hidden.Count == 0, string.Join("; ", hidden.Distinct().Take(4)));
            else covered.AddRange(hidden);
        }
        c.Check("all along the stretches: seen in the four turns", covered.Count == 0, $"{looks} looks, {covered.Count} covered: {string.Join("; ", covered.Take(6))}");
    }

    /// <summary>Every stretch, from joint to joint.</summary>
    private static readonly (string Name, Vector3 A, Vector3 B)[] CanalStretches = StretchesOfCanal();

    private static (string, Vector3, Vector3)[] StretchesOfCanal()
    {
        Vector3 End(string name) => CanalEnds.First(n => n.Name == name).At;
        var all = new List<(string, Vector3, Vector3)>();
        for (int i = 1; i < CanalNodes.Length; i++)
            if (CanalNodes[i].Name != "the dam") all.Add(($"to {CanalNodes[i].Name}", CanalNodes[i - 1].At, CanalNodes[i].At));
        all.Add(("the way out", CanalNode("beyond the den"), new(-91f, CanalFloor, 21f)));
        all.Add(("the loop, east side", CanalNode("the loop, east"), End("the loop, north-east")));
        all.Add(("the loop, north side", End("the loop, north-east"), End("the loop, north-west")));
        all.Add(("the loop, west side", End("the loop, north-west"), CanalNode("the loop, west")));
        foreach ((string fork, string end) in new[] { ("the first fork", "the first blind end"), ("the second fork", "the second blind end"), ("the third fork", "the third blind end"), ("the fourth fork", "the fourth blind end"), ("the fifth fork", "the fifth blind end") })
        {
            // Straight on, then the corner that hides the bottom.
            Vector3 from = CanalNode(fork), to = End(end);
            bool alongX = fork is "the first fork" or "the second fork" or "the third fork";
            Vector3 corner = alongX ? new Vector3(to.X, CanalFloor, from.Z) : new Vector3(from.X, CanalFloor, to.Z);
            all.Add(($"{end}, before the corner", from, corner));
            all.Add(($"{end}, past the corner", corner, to));
        }
        all.Add(("the dry tunnel 1", CanalNode("the mouth of the den"), End("the dry tunnel, east")));
        all.Add(("the dry tunnel 2", End("the dry tunnel, east"), End("the dry tunnel, west")));
        all.Add(("the dry tunnel 3", End("the dry tunnel, west"), CanalNode("beyond the den")));
        return all.ToArray();
    }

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
            if (drawn.GetPath().ToString().Contains("/Thread")) continue;   // a thread, its cord and its bell hide nobody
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
        DisarmCanal(level);
        var reveal = level.GetNode<StretchReveal>("Visual/Stretches");
        if (ScenarioContext.Negative) reveal.SetProcess(false);
        string[] all = reveal.GetChildren().Where(n => n.HasNode("Floor")).Select(n => n.Name.ToString()).ToArray();
        int lights = level.GetNode("Moonlight").GetChildren().OfType<Light3D>().Count(l => l.IsVisibleInTree());
        foreach ((string here, Vector3 at, string[] shown) in new[]
        {
            ("JG", CanalNode("the first fork"), new[] { "JG", "S06", "S07", "Blind1" }),
            ("S07", new Vector3(-67f, CanalFloor, 2f), new[] { "S07", "JG", "JH" }),
            ("JD", CanalNode("the loop, east"), new[] { "JD", "S03", "S04", "LoopE", "LoopE0" }),
            ("S03", new Vector3(-63.6f, CanalFloor, -7f), new[] { "S03", "JC", "JD", "LoopE0" }),
            ("Blind1", new Vector3(-65f, CanalFloor, -1f), new[] { "Blind1", "JG", "Blind1End" }),
            ("Dry2", new Vector3(-85f, CanalFloor, 11f), new[] { "Dry2", "JT1", "JT2" }),
            ("DamHall", CanalNode("the dam"), new[] { "DamHall", "S15" }),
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
        // From a fork a blind mouth shows as much as the right one, and never its bottom.
        foreach (string fork in new[] { "the first fork", "the second fork", "the third fork", "the fourth fork", "the fifth fork" })
        {
            PutInCanal(c, CanalNode(fork));
            await c.Wait(0.6);
            c.Check($"from {fork} every mouth goes dark within 4 m", reveal.Dark == 1f && reveal.MouthReach + reveal.MouthFade <= 4.01f, FormattableString.Invariant($"{reveal.MouthReach:0.0} m, then {reveal.MouthFade:0.0}"));
        }
        PutInCanal(c, new Vector3(-67f, CanalFloor, 2f));
        await c.Wait(0.6);
        c.Check("in a stretch it is all there", reveal.Dark == 0f);
        CameraRig.Current.EnterFirstPerson(null, false);
        await c.Frames(6);
        c.Check("in first person everything is there", all.All(n => reveal.ShownOf(n) == 1f) && level.GetNode<GeometryInstance3D>("Visual/High/Vault").Transparency == 0f);
        CameraRig.Current.ExitFirstPerson();
        await c.Wait(0.6);
        c.Check("no light of the game has gone out", level.GetNode("Moonlight").GetChildren().OfType<Light3D>().Count(l => l.IsVisibleInTree()) == lights && lights == 24, $"{lights}");
    }

    // ------------------------------------------------ canal_water

    /// <summary>
    /// Revision 4, R6: on the right road the water runs and the way it runs is that of the road; in
    /// every blind branch, corner included, it stands still, and nothing else tells them apart; underfoot
    /// it is ×1.5 everywhere but in the dry tunnel. With <c>--negative</c> the water of a branch runs: the checks must fail.
    /// </summary>
    private static async Task CanalWater(ScenarioContext c)
    {
        CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
        if (level == null) { c.Check("the channel is loaded", false); return; }
        Node parts = level.GetNode("Visual/Stretches");
        if (ScenarioContext.Negative) parts.GetNode<GeometryInstance3D>("Blind1/Water").SetInstanceShaderParameter("flow", new Vector2(1f, 0f));
        static Vector2? Flow(Node part) => part.GetNodeOrNull<GeometryInstance3D>("Water") is { } water ? (Vector2)water.GetInstanceShaderParameter("flow") : null;
        string[] still = parts.GetChildren().Select(p => p.Name.ToString()).Where(n => n.StartsWith("Blind")).ToArray();
        c.Check("still water in the five blind branches", still.Length == 15 && still.All(n => Flow(parts.GetNode(n)) == Vector2.Zero), string.Join(", ", still.Where(n => Flow(parts.GetNode(n)) != Vector2.Zero)));
        var against = new List<string>();
        var way = CanalWay(level);
        foreach (Node part in parts.GetChildren())
        {
            if (!part.Name.ToString().StartsWith('S') || part.GetNodeOrNull<Node3D>("Floor") is not { } floor) continue;
            way.At(way.Nearest(floor.GlobalPosition, out _), out Vector3 along);
            if (Flow(part) is not { } flow || flow.Normalized().Dot(new Vector2(along.X, along.Z)) < 0.9f) against.Add($"{part.Name} {Flow(part)}");
        }
        c.Check("on the right road it runs the way of the road", against.Count == 0, string.Join(", ", against));

        PutInCanal(c, new Vector3(-79f, CanalFloor, 13f));
        await c.Frames(6);
        SurfaceType dry = c.Player.CurrentSurface;
        float quiet = c.Player.FootstepRadius();
        foreach ((string name, Vector3 at) in new[] { ("the right road", new Vector3(-67f, CanalFloor, 2f)), ("a blind branch", new Vector3(-64f, CanalFloor, -1f)), ("the loop", new Vector3(-70f, CanalFloor, -12.5f)) })
        {
            PutInCanal(c, at);
            await c.Frames(6);
            c.Check($"{name}: water ×1.5", dry == SurfaceType.Cobble && c.Player.CurrentSurface == SurfaceType.Water && Mathf.IsEqualApprox(c.Player.FootstepRadius() / quiet, 1.5f),
                FormattableString.Invariant($"{dry}, {c.Player.CurrentSurface}, ×{c.Player.FootstepRadius() / quiet:0.00}"));
        }
    }

    // ------------------------------------------------ canal_moments

    /// <summary>
    /// Revision 4, delivery 1: the sequence, once through, by a man who knows the road: he waits at the
    /// corner until the pack has turned, sees what the thread does, goes across, runs from the
    /// grating, takes the staff, goes round the den by the dry tunnel. Rough: the numbers are of the next
    /// deliveries. Run it with a window and <c>--write-movie</c> to look at every moment. With <c>--negative</c> the pack does not walk: the checks must fail.
    /// </summary>
    private static async Task CanalMoments(ScenarioContext c)
    {
        CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal, quiet: false);
        c.Check("the channel is loaded", level != null);
        if (level == null) return;
        var pack = level.GetNode<RatNest>("Rats/NestPack");
        var den = level.GetNode<RatNest>("Rats/NestDen");
        var thread = level.GetNode<TripWire>("Threads/Pack");
        var flood = level.GetNode<FloodWave>("Floods/Pack");
        var crash = level.GetNode<CrashTrigger>("Crash");
        var reveal = level.GetNodeOrNull<StretchReveal>("Visual/Stretches");
        if (ScenarioContext.Negative) pack.SetPhysicsProcess(false);
        int bites = 0;
        foreach (Rat rat in pack.Rats.Concat(den.Rats)) rat.Bit += _ => bites++;
        double clock = 0;
        void Mark(string what) => c.Note(FormattableString.Invariant($"t {clock:0.0} s: {what}"));
        async Task Step(int frames = 1) { await c.Frames(frames); clock += frames * ScenarioContext.Step; }
        async Task<bool> Go(Vector3 to, bool run, bool low = false, double limit = 14.0)
        {
            if (c.Player.SneakToggled != low) { await c.Tap(InputActions.Sneak); clock += ScenarioContext.Step; }
            for (double t = 0; t < limit && c.Player.HealthValue > 0f; t += ScenarioContext.Step)
            {
                if (ScenarioContext.Flat(c.Player.GlobalPosition, to) < 0.3f) { StopInCanal(); return true; }
                if (run) Input.ActionPress(InputActions.Run); else Input.ActionRelease(InputActions.Run);
                SteerInCanal(to - c.Player.GlobalPosition);
                await Step();
            }
            StopInCanal();
            return false;
        }
        async Task Stay(double seconds) { StopInCanal(); for (double t = 0; t < seconds; t += ScenarioContext.Step) await Step(); }

        Mark("the shaft");
        await Stay(2.5);
        await Go(CanalNode("the first corner"), false);
        await Go(new Vector3(-61f, CanalFloor, -8.6f), false);
        Mark("the drowned man");
        await Stay(3);
        await Go(new Vector3(-61.6f, CanalFloor, -6.42f), false, low: true);
        await Go(new Vector3(-63.6f, CanalFloor, -6.42f), false, low: true);
        Mark("on the dry step, still");
        bool passed = false, sniffed = false, heard = false;
        for (double t = 0; t < 100 && !flood.Running; t += ScenarioContext.Step) { sniffed |= pack.Sniffing; passed |= pack.Walked > 0.5f; await Step(); }
        heard = thread.Down;
        Mark("the bell of the loop");
        c.Check("the pack walks its round and sniffs at the corners", passed && sniffed, FormattableString.Invariant($"{pack.Walked:0.0} m"));
        c.Check("one of them pulls the thread, and the water comes", heard && flood.Running);
        c.Check("the step is dry, and in the dark", c.Player.CurrentSurface != SurfaceType.Water && !flood.Runs(c.Player.GlobalPosition) && c.Player.Sensor.Exposure < 0.1f, FormattableString.Invariant($"{c.Player.CurrentSurface}, {c.Player.Sensor.Exposure:0.00}"));
        await Stay(0.6);
        c.Check("he sees it from there", reveal == null || reveal.ShownOf("LoopN") > 0f || clock < 0.1);
        for (double t = 0; t < 10 && flood.Running; t += ScenarioContext.Step) await Step();
        c.Check("one rat drowned, he is whole", pack.Left == 2 && c.Player.HealthValue == c.Player.HealthMax, $"{pack.Left}");
        // Now they come down the west side and along the south one, to him: he waits for them to turn up the east side.
        bool Round() => pack.Rats.All(r => !r.Standing || (r.Now == Rat.Mood.Roaming && ScenarioContext.Flat(r.GlobalPosition, pack.PlaceInRound(r.Number)) < 1f));
        for (double t = 0; t < 90 && !(pack.Walked is > 2.8f and < 9f && Round()); t += ScenarioContext.Step) await Step();
        Mark("the pack has turned the corner: he goes");
        await Go(CanalNode("the loop, west"), false, low: true);
        await Go(new Vector3(-73f, CanalFloor, -1.4f), false);
        c.Check("across the loop unseen", pack.Rats.All(r => r.Now == Rat.Mood.Roaming || !r.Standing), string.Join(", ", pack.Rats.Select(r => r.Now)));
        Mark("the last quiet corner");
        await Stay(1.5);
        await Go(new Vector3(-71f, CanalFloor, -1f), true);
        Mark("the grating");
        c.Check("the grating falls, the pack comes from behind", crash.Down && pack.Rats.All(r => r.Now != Rat.Mood.Roaming));
        foreach (string corner in new[] { "the first fork", "the second fork", "the third fork", "the fourth fork" }) { await Go(CanalNode(corner), true); Mark(corner); }
        await Go(CanalNode("the niche's corner"), true);
        c.Check("alive at the niche", c.Player.HealthValue > 0f, FormattableString.Invariant($"{bites} bites, {c.Player.HealthValue:0} health"));
        await Go(CanalEnds.First(n => n.Name == "the niche").At, false, limit: 3);
        RoofBot.Interact(true); await Step(20); RoofBot.Interact(false); await Step(20);
        Mark("the staff");
        c.Check("the staff is his", c.Player.HasStaff);
        c.Note(FormattableString.Invariant($"Bites in the run: {bites}. Rough: the rats are of the next delivery."));
        if (c.Player.HealthValue <= 0f) return;

        // The second half from its own section: the den asleep, by the dry tunnel; no rat of the pack here.
        level = await LoadCanal(c, CanalLevel.SectionBasin);
        level.GetNode("Rats/NestPack").ProcessMode = Node.ProcessModeEnum.Disabled;
        await Go(CanalNode("the fifth fork"), false);
        Mark("the fifth fork");
        await Go(CanalNode("the mouth of the den"), false, low: true);
        Mark("the mouth of the den");
        await Stay(3);
        foreach (Vector3 at in new[] { CanalEnds.First(n => n.Name == "the dry tunnel, east").At, CanalEnds.First(n => n.Name == "the dry tunnel, west").At, CanalNode("beyond the den") }) await Go(at, false, low: true);
        c.Check("round the den by the dry tunnel: nobody wakes", level.GetNode<RatNest>("Rats/NestDen").Rats.All(r => r.Now == Rat.Mood.Asleep));
        await Go(new Vector3(-91f, CanalFloor, 21f), false);
        bool there = await Go(new Vector3(-93.6f, CanalFloor, 23.4f), false);
        Mark("the dam");
        await Stay(2);
        c.Check("at the dam", there && level.GetNode<LevelAttempt>("Attempt").Section == CanalLevel.SectionSluice);

        // The den from inside, only to look at it: the fight is halted, nobody wakes (delivery 3).
        level = await LoadCanal(c, CanalLevel.SectionBasin);
        PutInCanal(c, CanalNode("the mouth of the den"));
        await Go(new Vector3(-81f, CanalFloor, 17f), false, low: true);
        Mark("the den from its mouth");
        await Stay(1.5);
        await Go(new Vector3(-83.6f, CanalFloor, 17.6f), false, low: true);
        Mark("in the den");
        await Stay(2);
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
            PutInCanal(c, CanalNode("the dam"));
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
            c.Check("Finished once, the attempt over, no banner", finished == 1 && attempt.Over && c.Player.InputLocked && !c.Hud.GetNode<Control>("%Banner").Visible, $"{finished}");
            c.Check("out on the river bank (M2.21)", await AwaitScene(c, RiversideLevel.ScenePath), c.Scene?.SceneFilePath);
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
                (CanalLevel.SectionChase, "Chase", CanalNode("the old grating"), "The channel · the old grating", "Il Canale · la vecchia grata"),
                (CanalLevel.SectionBasin, "Basin", CanalNode("the niche's corner"), "The channel · the mudlark's niche", "Il Canale · la nicchia del cavafango"),
                (CanalLevel.SectionSluice, "Sluice", CanalNode("the dam"), "The channel · the dam", "Il Canale · la diga"),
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

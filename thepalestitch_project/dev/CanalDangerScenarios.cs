using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Audio;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the dangers of the abbey channel (M2.16, CR-065, order §3):
/// threads, flood and rings, the pit, the watch at the gratings.
/// </summary>
public static partial class Scenarios
{
    /// <summary>The main channel of the loaded scene, node by node.</summary>
    private static WrittenRoute CanalWay(Node level) => new(level.GetNode<PatrolRoute>("Way").Points);

    /// <summary>Walks (or runs) straight to a point of the channel; false if the legs stop for good or <paramref name="limit"/> seconds go by.</summary>
    private static async Task<bool> WalkInCanal(ScenarioContext c, Vector3 to, bool run, double limit = 8.0)
    {
        for (double t = 0; t < limit; t += ScenarioContext.Step)
        {
            if (ScenarioContext.Flat(c.Player.GlobalPosition, to) < 0.3f) { StopInCanal(); return true; }
            if (run) Input.ActionPress(InputActions.Run); else Input.ActionRelease(InputActions.Run);
            SteerInCanal(to - c.Player.GlobalPosition);
            await c.Frames(1);
        }
        StopInCanal();
        return false;
    }

    /// <summary>Holds the movement keys along a direction, exactly (a stick): the stretches lie on no key.</summary>
    private static void SteerInCanal(Vector3 along)
    {
        ReleaseMovement();
        along.Y = 0f;
        if (along.Length() < 0.02f) return;
        Vector3 local = along.Normalized().Rotated(Vector3.Up, -(CameraRig.Current?.Yaw ?? Mathf.DegToRad(45f)));
        Input.ActionPress(local.X > 0f ? InputActions.MoveRight : InputActions.MoveLeft, Mathf.Abs(local.X));
        Input.ActionPress(local.Z > 0f ? InputActions.MoveBack : InputActions.MoveForward, Mathf.Abs(local.Z));
    }

    private static void StopInCanal()
    {
        ReleaseMovement();
        Input.ActionRelease(InputActions.Run);
    }

    // ------------------------------------------------ canal_threads

    /// <summary>
    /// Order §3. Creeping, both threads are stepped over; walking and running
    /// they ring, once; whoever stops creeping half way over rings too. The
    /// thread is seen in the moonlight and gone when pulled. With <c>--negative</c> the
    /// creeping man walks: the checks must fail.
    /// </summary>
    private static async Task CanalThreads(ScenarioContext c)
    {
        foreach (string name in new[] { "Thread1", "Thread2" })
            foreach (string how in new[] { "creeping", "walking", "running", "straightening up over it" })
            {
                CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
                WrittenRoute way = CanalWay(level);
                var thread = level.GetNode<TripWire>($"Threads/{name}");
                var flood = level.GetNode<FloodWave>("Flood");
                var linen = (Node3D)level.GetNode("Visual").FindChild(name, owned: false).GetNode("Linen");
                float at = way.Nearest(thread.GlobalPosition, out _);
                int rang = 0;
                thread.Rang += _ => rang++;
                PutInCanal(c, way.At(at - 1.6f, out _));
                await c.Frames(4);
                bool creeps = how == "creeping" || how == "straightening up over it";
                if (creeps && !ScenarioContext.Negative) await c.Tap(InputActions.Sneak);
                await c.Wait(0.1);
                bool seen = linen.IsVisibleInTree();
                if (how == "straightening up over it")
                {
                    await WalkInCanal(c, way.At(at, out _), false);
                    if (!ScenarioContext.Negative) await c.Tap(InputActions.Sneak);
                }
                bool across = await WalkInCanal(c, way.At(at + 1.6f, out _), how == "running");
                bool rings = how != "creeping";
                c.Check($"{name}, {how}: {(rings ? "rings once, the water comes" : "nothing")}", seen && across && rang == (rings ? 1 : 0) && flood.Running == rings && linen.Visible == !rings,
                    $"across {across}, rang {rang}, water {flood.Running}");
            }
        if (c.Player.SneakToggled) await c.Tap(InputActions.Sneak);
    }

    // ------------------------------------------------ canal_flood

    /// <summary>
    /// Order §3, A6, PM 27 December. The water is heard and climbs 3 s before the surge; then, for each stretch,
    /// whoever stands free is wounded by 25 and carried to the node before; whoever holds a ring is neither
    /// moved nor hurt, and keeps his hint once; in a branch or a pipe tunnel the water does not come; the work
    /// at the dam is interrupted and kept. With <c>--negative</c> the man at the ring lets go: the checks must fail.
    /// </summary>
    private static async Task CanalFlood(ScenarioContext c)
    {
        float[] marks = { 0f, 14.21f, 28.63f, 40.3f, 53.1f };
        foreach (float from in new[] { 8f, 19f, 26f, 35.8f, 41.5f, 47f, 52.5f })
        {
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
            WrittenRoute way = CanalWay(level);
            var flood = level.GetNode<FloodWave>("Flood");
            double t = 0, surged = -1, down = -1;
            flood.Surged += () => surged = t;
            flood.PutDown += () => down = t;
            PutInCanal(c, way.Beside(from, 0.3f));
            await c.Frames(4);
            flood.Release();
            while (t < 12 && flood.Running) { await c.Frames(1); t += ScenarioContext.Step; }
            float to = marks.Last(m => m <= from - 4f);
            c.Check(FormattableString.Invariant($"free at {from:0} m: heard 3 s before, wounded once, back to the node at {to:0} m"),
                Math.Abs(surged - 3.0) < 0.05 && c.Player.WoundCount == 1 && c.Player.HealthMax - c.Player.HealthValue == flood.Damage && !c.Player.InputLocked
                    && ScenarioContext.Flat(c.Player.GlobalPosition, way.At(to, out _)) < 0.7f,
                FormattableString.Invariant($"surge at {surged:0.00} s, down at {down:0.00} s, {c.Player.WoundCount} wounds, {ScenarioContext.Flat(c.Player.GlobalPosition, way.At(to, out _)):0.0} m off"));
        }

        CanalLevel rings = await LoadCanal(c, CanalLevel.SectionCanal);
        int count = rings.GetNode("Rings").GetChildCount();
        for (int i = 0; i < count; i++)
        {
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
            WrittenRoute way = CanalWay(level);
            var flood = level.GetNode<FloodWave>("Flood");
            var ring = level.GetNode("Rings").GetChild<HoldRing>(i);
            PutInCanal(c, ring.GlobalPosition.Lerp(way.At(way.Nearest(ring.GlobalPosition, out _), out _), 0.6f));
            await c.Frames(6);
            bool focus = c.Player.Focus == ring;
            flood.Release();
            await c.Frames(30);
            bool told = c.Hud.VisibleHintKey == "HINT_RING";
            RoofBot.Interact(true);
            await c.Frames(10);
            Vector3 at = c.Player.GlobalPosition;
            if (ScenarioContext.Negative) RoofBot.Interact(false);
            for (double t = 0; t < 12 && flood.Running; t += ScenarioContext.Step) await c.Frames(1);
            bool held = ring.Held;
            RoofBot.Interact(false);
            await c.Frames(4);
            c.Check($"{ring.Name}: held, neither moved nor hurt; let go, free", focus && told && held && c.Player.WoundCount == 0 && c.Player.GlobalPosition.DistanceTo(at) < 0.05f && !c.Player.InputLocked && !ring.Held,
                FormattableString.Invariant($"focus {focus}, hint {told}, held {held}, {c.Player.WoundCount} wounds, {c.Player.GlobalPosition.DistanceTo(at):0.00} m"));
            if (i > 0) continue;
            await c.Wait(3.0);
            flood.Release();
            await c.Frames(30);
            c.Check("the second time nobody names the rings", c.Hud.VisibleHintKey != "HINT_RING", c.Hud.VisibleHintKey);
        }

        foreach ((string name, Vector3 at) in CanalEnds.Concat(new[] { ("the pipes past H1", new Vector3(-70f, CanalFloor, -4.6f)) }))
        {
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
            var flood = level.GetNode<FloodWave>("Flood");
            PutInCanal(c, at);
            await c.Frames(4);
            flood.Release();
            for (double t = 0; t < 12 && flood.Running; t += ScenarioContext.Step) await c.Frames(1);
            bool dry = name != "the niche";   // the niche opens on the channel: no shelter
            c.Check($"{name}: {(dry ? "the water does not come" : "no shelter")}", c.Player.WoundCount == (dry ? 0 : 1), $"{c.Player.WoundCount} wounds");
        }

        // At the dam: torn away, the work stays.
        {
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionSluice);
            var flood = level.GetNode<FloodWave>("Flood");
            var dam = level.GetNode<LockInteraction>("DamLock");
            PutInCanal(c, new Vector3(-94.5f, CanalFloor, 22.4f));
            await c.Frames(6);
            RoofBot.Interact(true);
            await c.Frames(4);
            flood.Release();
            float before = 0f;
            for (double t = 0; t < 12 && flood.Running && !level.Escaped; t += ScenarioContext.Step) { await c.Frames(1); if (dam.Picking) before = dam.Fraction; }
            RoofBot.Interact(false);
            await c.Frames(4);
            c.Check("at the dam: torn away, the work stays, the legs are free after", !dam.Picking && !level.Escaped && dam.Fraction == before && before > 0.6f && !c.Player.InputLocked && c.Player.WoundCount == 1,
                FormattableString.Invariant($"{dam.Fraction:0.00}, wounds {c.Player.WoundCount}, locked {c.Player.InputLocked}"));
        }
        await SettleRouter(c);
    }

    // ------------------------------------------------ canal_ring_in_time

    /// <summary>
    /// A6. From every point of the main channel where a man can stand, walking (not running) after half a second to
    /// understand, a ring is reached before the surge. With <c>--negative</c> only the first ring is left: the checks must fail.
    /// </summary>
    private static async Task CanalRingInTime(ScenarioContext c)
    {
        CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
        if (ScenarioContext.Negative)
            foreach (Node ring in level.GetNode("Rings").GetChildren().Skip(1)) ring.Free();
        WrittenRoute way = CanalWay(level);
        var rings = level.GetNode("Rings").GetChildren().OfType<HoldRing>().ToList();
        var flood = level.GetNode<FloodWave>("Flood");
        float reach = 1.6f + 0.3f, walk = c.Player.WalkSpeed;   // the player's probe and the ring's sphere
        double worst = 0;
        string where = "";
        int points = 0;
        for (float s = 0f; s <= way.Length; s += 0.5f)
            for (float side = -2.8f; side <= 2.8f; side += 0.4f)
            {
                Vector3 at = way.Beside(s, side);
                if (!StandsFree(c, at) || !InSight(c, way.At(s, out _), at)) continue;
                points++;
                double best = rings.Min(r => 0.5 + Mathf.Max(0f, ScenarioContext.Flat(at, r.GlobalPosition) - reach) * 1.15 / walk);   // 15 % for the bends
                if (best <= worst) continue;
                worst = best;
                where = FormattableString.Invariant($"({at.X:0.0}; {at.Z:0.0})");
            }
        c.Check("from everywhere in the channel a ring is reached before the surge", points > 200 && worst < flood.RumbleSeconds, FormattableString.Invariant($"{points} points, worst {worst:0.00} s of {flood.RumbleSeconds:0.0} at {where}"));

        // Played, from the points farthest from any ring.
        foreach (float s in new[] { 0f, 7.1f, 14.2f, 20.9f, 27.5f, 33.6f, 40.3f, 46.6f, 53f })
        {
            level = await LoadCanal(c, CanalLevel.SectionCanal);
            way = CanalWay(level);
            flood = level.GetNode<FloodWave>("Flood");
            if (ScenarioContext.Negative)
                foreach (Node ring in level.GetNode("Rings").GetChildren().Skip(1)) ring.Free();
            level.GetNode<MudPit>("Pit").Monitoring = false;
            foreach (Node thread in level.GetNode("Threads").GetChildren()) ((TripWire)thread).Slack = true;
            PutInCanal(c, way.At(s, out _));
            await c.Frames(4);
            HoldRing near = level.GetNode("Rings").GetChildren().OfType<HoldRing>().MinBy(r => ScenarioContext.Flat(r.GlobalPosition, c.Player.GlobalPosition));
            flood.Release();
            await c.Wait(0.5);
            double t = 0.5, held = -1;
            while (t < 8 && flood.Running)
            {
                if (held < 0 && c.Player.Focus is HoldRing) { StopInCanal(); RoofBot.Interact(true); held = t; }
                else if (held < 0)
                {
                    float to = way.Nearest(near.GlobalPosition, out float side), here = way.Nearest(c.Player.GlobalPosition, out _);
                    SteerInCanal(way.Beside(Mathf.MoveToward(here, to, 1.2f), Mathf.Abs(here - to) < 2.5f ? side * 0.6f : 0f) - c.Player.GlobalPosition);
                }
                await c.Frames(1);
                t += ScenarioContext.Step;
            }
            StopInCanal();
            RoofBot.Interact(false);
            await c.Frames(2);
            c.Check(FormattableString.Invariant($"walking from {s:0.0} m: at a ring in time, unhurt"), held >= 0 && held < 3.0 && c.Player.WoundCount == 0, FormattableString.Invariant($"{held:0.00} s, {c.Player.WoundCount} wounds"));
        }
    }

    /// <summary>Whether nothing solid stands between two points of the channel, at the height of the chest.</summary>
    private static bool InSight(ScenarioContext c, Vector3 from, Vector3 to)
    {
        var query = PhysicsRayQueryParameters3D.Create(from + Vector3.Up, to + Vector3.Up, PhysicsLayers.OccluderMask);
        return from.IsEqualApprox(to) || c.Player.GetWorld3D().DirectSpaceState.IntersectRay(query).Count == 0;
    }

    // ------------------------------------------------ canal_pit

    /// <summary>
    /// Order §3. On the walkway nobody falls, at any pace; on the boards he goes
    /// through, is wounded by 30, is out on the walkway in 3 s, and the open pit
    /// is closed to the feet. No danger alone kills a whole man: both floods or the pit leave him alive. With
    /// <c>--negative</c> the walkway is walked on the wrong side: the checks must fail.
    /// </summary>
    private static async Task CanalPit(ScenarioContext c)
    {
        float walkway = ScenarioContext.Negative ? 1f : -1f;   // on the left of the water here
        foreach (bool run in new[] { false, true })
            foreach (float side in new[] { 0.62f, 0.8f, 0.94f })
            {
                CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
                WrittenRoute way = CanalWay(level);
                var pit = level.GetNode<MudPit>("Pit");
                PutInCanal(c, way.Beside(31.2f, side * walkway));
                await c.Frames(4);
                bool across = await WalkInCanal(c, way.Beside(36f, side * walkway), run);
                c.Check(FormattableString.Invariant($"on the walkway, {side:0.00} m aside, {(run ? "running" : "walking")}: nothing"), across && !pit.Open && c.Player.WoundCount == 0);
            }
        CanalLevel deep = await LoadCanal(c, CanalLevel.SectionCanal);
        WrittenRoute channel = CanalWay(deep);
        var hole = deep.GetNode<MudPit>("Pit");
        double t = 0, fell = -1, up = -1;
        hole.Fell += () => fell = t;
        hole.Out += () => up = t;
        PutInCanal(c, channel.Beside(31.2f, 0.6f));
        await c.Frames(4);
        while (t < 9 && up < 0)
        {
            SteerInCanal(channel.Beside(36f, 0.6f) - c.Player.GlobalPosition);
            await c.Frames(1);
            t += ScenarioContext.Step;
        }
        StopInCanal();
        c.Check("on the boards: through, 30 of health, out in 3 s on the walkway", fell >= 0 && Math.Abs(up - fell - 3.0) < 0.06 && c.Player.HealthMax - c.Player.HealthValue == hole.Damage
            && ScenarioContext.Flat(c.Player.GlobalPosition, channel.Beside(33.6f, -0.8f)) < 0.3f && !c.Player.InputLocked && !((Node3D)deep.GetNode("Visual").FindChild("Boards", owned: false)).Visible,
            FormattableString.Invariant($"{up - fell:0.00} s, {c.Player.HealthMax - c.Player.HealthValue} points"));
        PutInCanal(c, channel.Beside(31.2f, 0.6f));
        await c.Frames(4);
        bool through = await WalkInCanal(c, channel.Beside(36f, 0.6f), true, 2.0);
        c.Check("the open pit is walked round, not into", !through && c.Player.WoundCount == 1);
        var flood = deep.GetNode<FloodWave>("Flood");
        c.Check("no danger alone kills a whole man", hole.Damage < c.Player.HealthMax && 2f * flood.Damage < c.Player.HealthMax, $"{hole.Damage}, {flood.Damage} twice");
    }

    // ------------------------------------------------ canal_patrols

    /// <summary>
    /// Order §3. Over the two gratings of the watch the lantern comes every 14 s
    /// for 3 s, its glow a second before; under it he is seen, once for each grating; in the glow that
    /// comes, beside the light, or when it is gone he is not. The rounds start where the seed says.
    /// With <c>--negative</c> he always stands beside the light: the checks must fail.
    /// </summary>
    private static async Task CanalPatrols(ScenarioContext c)
    {
        var starts = new HashSet<float>();
        foreach (string name in new[] { "GrateNorth", "GrateThread" })
        {
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
            var patrol = level.GetNode<GratePatrol>($"Patrols/{name}");
            var light = patrol.GetNode<Light3D>("Lantern");
            starts.Add(patrol.Until);
            int seen = 0;
            patrol.Spotted += _ => seen++;
            var on = new List<double>();
            var off = new List<double>();
            bool shone = CanalRules.Shines(patrol.Glow), early = false, warned = true;
            double t = 0, glowFrom = -1;
            PutInCanal(c, patrol.GlobalPosition + (ScenarioContext.Negative ? new Vector3(0f, 0f, 9f) : Vector3.Zero));
            foreach (Node thread in level.GetNode("Threads").GetChildren()) ((TripWire)thread).Slack = true;
            while (t < 33)
            {
                await c.Frames(1);
                t += ScenarioContext.Step;
                bool shines = CanalRules.Shines(patrol.Glow);
                if (patrol.Glow > 0f && !shines && glowFrom < 0) glowFrom = t;
                if (shines && !shone) { on.Add(t); if (glowFrom < 0 || t - glowFrom < 0.9) warned = on.Count == 1 && t < 1.0; glowFrom = -1; }
                if (!shines && shone) off.Add(t);
                if (light.Visible != patrol.Glow > 0f) early = true;
                shone = shines;
                if (seen > 0 && on.Count == 0) early = true;
            }
            c.Check($"{name}: every 14 s, for 3 s, a glow before", on.Count >= 2 && Math.Abs(on[1] - on[0] - 14.0) < 0.05 && off.Any(o => Math.Abs(o - on[0] - 3.0) < 0.05) && warned,
                FormattableString.Invariant($"on at {string.Join(", ", on.Select(o => o.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)))}, off at {string.Join(", ", off.Select(o => o.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)))}"));
            c.Check($"{name}: seen in the light, once", seen == 1 && !early, $"{seen}");

            level = await LoadCanal(c, CanalLevel.SectionCanal);
            patrol = level.GetNode<GratePatrol>($"Patrols/{name}");
            seen = 0;
            patrol.Spotted += _ => seen++;
            foreach (Node thread in level.GetNode("Threads").GetChildren()) ((TripWire)thread).Slack = true;
            WrittenRoute way = CanalWay(level);
            PutInCanal(c, way.At(way.Nearest(patrol.GlobalPosition, out _) - 1.8f, out _));
            await c.Wait(15.0);
            c.Check($"{name}: beside the light nobody sees him", seen == 0, $"{seen}");
        }
        c.Check("the two rounds do not start together", starts.Count == 2 && Mathf.Abs(starts.First() - starts.Last()) > 0.5f, string.Join(", ", starts));
    }

    // ------------------------------------------------ canal_watch

    /// <summary>
    /// Order §3. Two men come down the shaft after 60 s, 90 at novice, 45 at hard;
    /// a thread pulled and a shout from a grating bring them 20 s nearer each;
    /// starting again from <c>basin</c> and <c>sluice</c> they are on him in 25 s; they go round the
    /// pit; he who hides in a tunnel out of their sight loses when they hold the dam: no attempt stays open for ever. With
    /// <c>--negative</c> they never set out: the checks must fail.
    /// </summary>
    private static async Task CanalWatch(ScenarioContext c)
    {
        async Task<(CanalLevel Level, RoofPursuit Watch)> Load(string section)
        {
            CanalLevel level = await LoadCanal(c, section, quiet: false);
            level.GetNode<MeleeRing>("Fight").Halt();
            var watch = level.GetNode<RoofPursuit>("Pursuit");
            if (ScenarioContext.Negative) watch.Hasten(-1000f);
            return (level, watch);
        }
        try
        {
            foreach ((string name, float expected) in new[] { ("novice", 90f), ("normal", 60f), ("hard", 45f) })
            {
                DevDifficulty.Set(name, 0f);
                (CanalLevel _, RoofPursuit pursuit) = await Load(CanalLevel.SectionCanal);
                c.Check($"{name}: they come down after {expected:0} s", Mathf.Abs(pursuit.Coming - expected) < 0.4f, FormattableString.Invariant($"{pursuit.Coming:0.0} s left"));
            }
        }
        finally
        {
            DevDifficulty.Reset();
        }

        (CanalLevel canal, RoofPursuit men) = await Load(CanalLevel.SectionCanal);
        WrittenRoute way = CanalWay(canal);
        PutInCanal(c, way.At(19.2f, out _));
        await c.Frames(4);
        float before = men.Coming;
        await WalkInCanal(c, way.At(21.6f, out _), true);
        c.Check("a thread pulled: 20 s nearer", before - men.Coming is > 20f and < 21.5f, FormattableString.Invariant($"{before:0.0} s, then {men.Coming:0.0}"));

        (canal, men) = await Load(CanalLevel.SectionCanal);
        var grate = canal.GetNode<GratePatrol>("Patrols/GrateNorth");
        PutInCanal(c, grate.GlobalPosition);
        for (int i = 0; i < 1000 && !grate.Seen; i++) { before = men.Coming; await c.Frames(1); }
        c.Check("a shout from a grating: 20 s nearer", before - men.Coming is > 19.9f and < 20.1f && c.Hud.VisibleHintKey == "PROLOGUE_SHOUT_GRATE", FormattableString.Invariant($"{before:0.0} s, then {men.Coming:0.0}"));

        foreach (string section in new[] { CanalLevel.SectionBasin, CanalLevel.SectionSluice })
        {
            (canal, men) = await Load(section);
            var attempt = canal.GetNode<LevelAttempt>("Attempt");
            bool lost = false;
            string said = "";
            men.SetOut += () => said = "out";
            attempt.Caught += _ => lost = true;
            float pit = float.PositiveInfinity;
            double t = 0;
            while (t < 40 && !lost)
            {
                await c.Frames(1);
                t += ScenarioContext.Step;
                if (said == "out") said = c.Hud.VisibleHintKey;
                foreach (Node child in men.GetChildren())
                    if (child is LanternBearer { Visible: true } man) pit = Mathf.Min(pit, ScenarioContext.Flat(man.GlobalPosition, CanalWay(canal).Beside(33.6f, 0.6f)));
            }
            c.Check($"from {section}: on him in 25 s, announced", lost && Math.Abs(t - 25.0) < 1.0 && said == "PROLOGUE_CANAL_WATCH", FormattableString.Invariant($"{t:0.0} s, {said}"));
            if (section == CanalLevel.SectionSluice) c.Check("they go round the pit, on the walkway", pit is > 0.9f and < 3f, FormattableString.Invariant($"{pit:0.00} m from the middle of the boards"));
        }

        (canal, men) = await Load(CanalLevel.SectionBasin);
        PutInCanal(c, new Vector3(-60.3f, CanalFloor, 20.5f));
        bool over = false, shut = false;
        canal.GetNode<LevelAttempt>("Attempt").Caught += _ => over = true;
        for (double t = 0; t < 60 && !over; t += ScenarioContext.Step) { await c.Frames(1); shut |= c.Hud.VisibleHintKey == "PROLOGUE_SHOUT_DAM"; }
        c.Check("hidden in a tunnel: they hold the dam, he has lost, and it is said before", over && shut);
        await SettleRouter(c);
    }

    // ------------------------------------------------ canal_rats

    /// <summary>
    /// Step 5. Three rats at H1 on both sides of the way, 2.6 m apart at least, five in the basin, eight in all; whoever runs
    /// between the first is chased; the staff is taken in the niche without stopping, and he has it starting again from
    /// <c>sluice</c>, not before; the thread before the dam wakes the basin; the surge drives them off whoever
    /// holds a ring; bitten to death, the attempt is lost. With <c>--negative</c> the fight is halted: the checks must fail.
    /// </summary>
    private static async Task CanalRats(ScenarioContext c)
    {
        async Task<CanalLevel> Load(string section)
        {
            CanalLevel level = await LoadCanal(c, section, quiet: false);
            level.GetNode<RoofPursuit>("Pursuit").Halt();
            if (ScenarioContext.Negative) level.GetNode<MeleeRing>("Fight").Halt();
            return level;
        }
        CanalLevel canal = await Load(CanalLevel.SectionCanal);
        WrittenRoute way = CanalWay(canal);
        Rat[] first = canal.GetNode<RatNest>("Rats/NestH1").Rats, second = canal.GetNode<RatNest>("Rats/NestH3").Rats;
        var sides = first.Select(r => { way.Nearest(r.GlobalPosition, out float side); return side; }).ToArray();
        c.Check("three at the kitchen's fork on both sides, five in the basin", first.Length == 3 && second.Length == 5 && sides.Min() < -0.9f && sides.Max() > 0.9f && sides.Max() - sides.Min() >= 2.4f,
            string.Join(", ", sides.Select(s => s.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))));
        c.Check("nobody has the staff at the start", !c.Player.HasStaff);
        PutInCanal(c, way.At(7f, out _));
        await c.Frames(4);
        c.Check("asleep while he is far", first.All(r => r.Now == Rat.Mood.Asleep));
        await c.Wait(0.5);
        static bool Drawn(Rat rat, string part) => rat.GetNode<Node3D>(rat.LookPath).GetNode<Node3D>(part).IsVisibleInTree();
        c.Check("in the dark of the basin only their eyes show", first.Count(r => Drawn(r, "Body")) >= 2 && first.All(r => Drawn(r, "EyeLeft")) && second.All(r => !Drawn(r, "Body") && Drawn(r, "EyeLeft")));
        await WalkInCanal(c, way.At(18.5f, out _), true, 4.0);
        c.Check("they wake as he comes, and chase him", first.Count(r => r.Now is not Rat.Mood.Asleep) == 3, string.Join(", ", first.Select(r => r.Now)));

        canal = await Load(CanalLevel.SectionBasin);
        PutInCanal(c, new Vector3(-73.8f, CanalFloor, 9.3f));
        await c.Frames(6);
        bool offered = c.Player.Focus is StaffPickup;
        await c.Tap(InputActions.Interact);
        c.Check("the staff is taken in the niche", offered && c.Player.HasStaff && !c.Player.InputLocked);

        canal = await Load(CanalLevel.SectionSluice);
        way = CanalWay(canal);
        c.Check("from the dam he has it already", c.Player.HasStaff);
        second = canal.GetNode<RatNest>("Rats/NestH3").Rats;
        PutInCanal(c, way.At(47.6f, out _));
        await c.Frames(4);
        await WalkInCanal(c, way.At(45.2f, out _), false, 1.2);
        await c.Wait(0.6);
        c.Check("the thread before the dam wakes the basin", !ScenarioContext.Negative && second.All(r => r.Now is not Rat.Mood.Asleep), string.Join(", ", second.Select(r => r.Now)));
        var flood = canal.GetNode<FloodWave>("Flood");
        HoldRing ring = canal.GetNode("Rings").GetChildren().OfType<HoldRing>().MinBy(r => ScenarioContext.Flat(r.GlobalPosition, c.Player.GlobalPosition));
        PutInCanal(c, ring.GlobalPosition.Lerp(way.At(way.Nearest(ring.GlobalPosition, out _), out _), 0.5f));
        await c.Frames(3);
        RoofBot.Interact(true);
        bool surged = false;
        int bites = 0;
        flood.Surged += () => surged = true;
        foreach (Rat rat in second) rat.Bit += _ => bites++;
        for (double t = 0; t < 8 && !surged && c.Player.Alive; t += ScenarioContext.Step) await c.Frames(1);
        int soFar = bites;
        await c.Wait(1.5);
        c.Check("the surge drives them off the man at the ring", surged && second.All(r => r.Now is Rat.Mood.GoingHome or Rat.Mood.Asleep) && bites - soFar <= 1,
            $"{soFar} bites before, {bites - soFar} in it, {string.Join(", ", second.Select(r => r.Now))}");
        RoofBot.Interact(false);

        canal = await Load(CanalLevel.SectionCanal);
        bool lost = false;
        canal.GetNode<LevelAttempt>("Attempt").Caught += _ => lost = true;
        PutInCanal(c, CanalNodes[1].At);
        for (double t = 0; t < 40 && !lost; t += ScenarioContext.Step) await c.Frames(1);
        c.Check("standing among them he dies, and starts again", lost && !c.Player.Alive);
        await SettleRouter(c);
    }

    // ------------------------------------------------ canal_sounds

    /// <summary>
    /// The channel is heard, coming down from the drain of the market as well as starting again
    /// from a section: steps on stone and in water, the thread's bell, the flood, the shout, the
    /// dam; no bus is muted. With <c>--write-movie</c> the sound track is written too: the real
    /// proof. With <c>--negative</c> the board is taken away: the checks must fail.
    /// </summary>
    private static async Task CanalSounds(ScenarioContext c)
    {
        foreach (bool fromTheDrain in new[] { true, false })
        {
            string how = fromTheDrain ? "from the drain" : "from a section";
            CanalLevel level;
            if (fromTheDrain)
            {
                RooftopsLevel market = await LoadMarket(c, RooftopsLevel.SectionDrain, 2);
                market.CalmTheStreet();
                await OpenDrain(c);
                if (!await AwaitScene(c, CanalLevel.ScenePath)) { c.Check($"{how}: the channel is loaded", false); return; }
                await SettleRouter(c);
                level = (CanalLevel)c.Scene;
                level.GetNode<RoofPursuit>("Pursuit").Halt();
                level.GetNode<MeleeRing>("Fight").Halt();
            }
            else level = await LoadCanal(c, CanalLevel.SectionCanal);
            var board = level.GetNodeOrNull<SoundBoard>("Audio");
            if (ScenarioContext.Negative) { board.Free(); board = null; }
            WrittenRoute way = CanalWay(level);
            int Heard(string key) => board != null && board.Played.TryGetValue(key, out int n) && board.LastVolumeDb[key] > -40f ? n : 0;

            await c.Wait(0.5);
            PutInCanal(c, way.Beside(3.5f, -0.8f));
            await c.Frames(4);
            await WalkInCanal(c, way.Beside(9f, -0.8f), false);
            int stone = Heard("step_cobble");
            PutInCanal(c, way.Beside(3.5f, 0.6f));
            await c.Frames(4);
            await WalkInCanal(c, way.Beside(9f, 0.6f), false);
            int water = Heard("step_water");
            c.Check($"{how}: steps on stone and in water", stone >= 3 && water >= 3, $"{stone}, {water}");
            PutInCanal(c, way.At(19.4f, out _));
            await c.Frames(4);
            await WalkInCanal(c, way.At(21.8f, out _), false);
            c.Check($"{how}: the bell of the thread, and the flood at once", Heard("thread_bell") == 1 && Heard("flood") == 1, $"{Heard("thread_bell")}, {Heard("flood")}");
            for (double t = 0; t < 8 && level.GetNode<FloodWave>("Flood").Running; t += ScenarioContext.Step) await c.Frames(1);
            var grate = level.GetNode<GratePatrol>("Patrols/GrateNorth");
            PutInCanal(c, grate.GlobalPosition);
            for (double t = 0; t < 16 && !grate.Seen; t += ScenarioContext.Step) await c.Frames(1);
            c.Check($"{how}: the shout from the grating", Heard("guard_shout") >= 1, $"{Heard("guard_shout")}");
            bool muted = false;
            for (int i = 0; i < AudioServer.BusCount; i++) muted |= AudioServer.IsBusMute(i) || AudioServer.GetBusVolumeDb(i) < -40f;
            c.Check($"{how}: no bus is muted", !muted);
            await OpenDam(c);
            c.Check($"{how}: the dam gives with a sound", Heard("lock_open") == 1, $"{Heard("lock_open")}");
        }
        await SettleRouter(c);
    }
}

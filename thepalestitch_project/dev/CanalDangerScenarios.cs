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
/// threads, flood and rings, the watch, the rats, the sounds. The plan is that of revision 4.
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
    /// Creeping, both threads are stepped over; walking and running they ring, once, and let go their own water; whoever
    /// straightens up half way over rings too. The rings answer only from the bell to the end of the water. With <c>--negative</c> the
    /// creeping man walks: the checks must fail.
    /// </summary>
    private static async Task CanalThreads(ScenarioContext c)
    {
        foreach (string name in new[] { "Pack", "Den" })
            foreach (string how in new[] { "creeping", "walking", "running", "straightening up over it" })
            {
                CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
                level.GetNode<RatNest>("Rats/NestPack").SetPhysicsProcess(false);
                var thread = level.GetNode<TripWire>($"Threads/{name}");
                var flood = level.GetNode<FloodWave>($"Floods/{name}");
                var ring = level.GetNode<HoldRing>("Rings/Trap");
                var linen = (Node3D)level.GetNode("Visual").FindChild($"Thread{name}", owned: false).GetNode("Linen");
                int rang = 0;
                thread.Rang += _ => rang++;
                Vector3 at = thread.GlobalPosition with { Y = CanalFloor };
                bool low = !ScenarioContext.Negative && how is "creeping" or "straightening up over it", iron = !ring.Enabled;
                PutInCanal(c, at + Vector3.Right * 1.6f);
                await c.Frames(4);
                bool seen = linen.IsVisibleInTree();
                if (how == "straightening up over it") await GoInCanal(c, at, low: low);
                bool across = await GoInCanal(c, at + Vector3.Left * 1.6f, run: how == "running", low: how == "creeping" && low);
                bool rings = how != "creeping";
                c.Check($"{name}, {how}: {(rings ? "rings once, its water comes, the rings answer" : "nothing")}",
                    seen && across && iron && rang == (rings ? 1 : 0) && flood.Running == rings && linen.Visible == !rings && ring.Enabled == rings, $"across {across}, rang {rang}, water {flood.Running}, rings {ring.Enabled}");
            }
    }

    // ------------------------------------------------ canal_flood

    /// <summary>
    /// Revision 4 §4. Four seconds from the bell, then the front comes down the way: whoever is in it and holds nothing
    /// drowns, wherever he stands; the step, the dry tunnel, the niche and what lies above the water are safe; whoever holds a ring spends 20
    /// of breath a second and lives, and out of breath his hand opens. The rats in it die. With <c>--negative</c> the water runs nowhere: the checks must fail.
    /// </summary>
    private static async Task CanalFlood(ScenarioContext c)
    {
        async Task<(CanalLevel Level, FloodWave Flood)> Let(string name, Vector3 at)
        {
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
            DisarmCanal(level);
            var flood = level.GetNode<FloodWave>($"Floods/{name}");
            if (ScenarioContext.Negative) flood.Watch(null);
            PutInCanal(c, at);
            c.Player.GlobalPosition = at with { Y = at.Y + 0.05f };
            await c.Frames(6);
            return (level, flood);
        }

        foreach ((string name, string where, Vector3 at) in new[]
        {
            ("Pack", "by the shaft", new Vector3(-57f, CanalFloor, -13f)), ("Pack", "at the drowned man", new Vector3(-61f, CanalFloor, -9f)), ("Pack", "in the loop", new Vector3(-70f, CanalFloor, -12.6f)),
            ("Pack", "on the south side of the loop", new Vector3(-70f, CanalFloor, -7f)), ("Pack", "past the loop", new Vector3(-73f, CanalFloor, -3f)),
            ("Den", "after the staff", new Vector3(-73f, CanalFloor, 14f)), ("Den", "in the fifth blind branch", new Vector3(-75.5f, CanalFloor, 22.5f)), ("Den", "in the corner of the den", new Vector3(-87.6f, CanalFloor, 19.6f)), ("Den", "in the hall of the dam", new Vector3(-96f, CanalFloor, 21f)),
        })
        {
            (CanalLevel level, FloodWave flood) = await Let(name, at);
            bool lost = false;
            level.GetNode<LevelAttempt>("Attempt").Caught += _ => lost = true;
            double t = 0, taken = -1;
            flood.Took += _ => taken = t;
            flood.Release();
            for (; t < 12 && !lost; t += ScenarioContext.Step) await c.Frames(1);
            float least = flood.SilentSeconds + flood.RumbleSeconds;
            c.Check($"{name}, free {where}: he drowns, and not before {least:0.0} s", lost && taken >= least - 0.05f && taken < least + 3.2f && t - taken is > 1.5 and < 1.8, FormattableString.Invariant($"taken at {taken:0.00} s, lost at {t:0.00}"));
        }

        foreach ((string name, string where, Vector3 at) in new[]
        {
            ("Pack", "on the step", new Vector3(-63.6f, CanalFloor + 0.7f, -6.42f)), ("Pack", "past the ring beyond the loop", new Vector3(-72f, CanalFloor, -1f)), ("Pack", "at the first fork", CanalNode("the first fork")),
            ("Den", "in the dry tunnel", new Vector3(-79f, CanalFloor, 12f)), ("Den", "in the niche", new Vector3(-73f, CanalFloor, 9.3f)),
        })
        {
            (CanalLevel level, FloodWave flood) = await Let(name, at);
            flood.Release();
            for (double t = 0; t < 14 && flood.Running; t += ScenarioContext.Step) await c.Frames(1);
            c.Check($"{name}, {where}: dry", !level.Drowning && !flood.Running && c.Player.HealthValue == c.Player.HealthMax);
        }

        foreach ((string name, string[] rings) in new[] { ("Pack", new[] { "Drowned", "PackEast", "PackWest", "Crossed" }), ("Den", new[] { "Trap", "Beyond", "Dam" }) })
            foreach (string which in rings)
                foreach (bool winded in new[] { false, true })
                {
                    if (winded && which is not ("PackWest" or "Trap")) continue;
                    CanalLevel first = await LoadCanal(c, CanalLevel.SectionCanal);
                    var ring = first.GetNode<HoldRing>($"Rings/{which}");
                    Vector3 iron = ring.GlobalPosition, wall = ring.GlobalPosition;
                    Node stretch = first.GetNode("Water");
                    // He stands a step off it, towards the middle of the way.
                    Vector3 middle = stretch.GetChildren().OfType<Node3D>().Where(n => n.Name != "Den" || which is "Trap").MinBy(n => ScenarioContext.Flat(n.GlobalPosition, iron)).GlobalPosition;
                    Vector3 off = middle - wall;
                    off.Y = 0f;
                    off = Mathf.Abs(off.X) < 0.2f || which is "Trap" or "Beyond" ? new Vector3(0f, 0f, Mathf.Sign(off.Z)) : new Vector3(Mathf.Sign(off.X), 0f, 0f);
                    (CanalLevel level, FloodWave flood) = await Let(name, new Vector3(wall.X, CanalFloor, wall.Z) + off * 0.7f);
                    ring = level.GetNode<HoldRing>($"Rings/{which}");
                    ring.Enabled = true;
                    // As if he had come out of a run: what he has does not last the surge.
                    if (winded) level.BreathPerSecond = c.Player.StaminaValue / 2f;
                    await c.Frames(6);
                    bool focus = c.Player.Focus == ring;
                    flood.Release();
                    RoofBot.Interact(true);
                    float before = 0f, least = float.PositiveInfinity;
                    bool lost = false;
                    level.GetNode<LevelAttempt>("Attempt").Caught += _ => lost = true;
                    for (double t = 0; t < 16 && (flood.Running || level.Drowning) && !lost; t += ScenarioContext.Step)
                    {
                        await c.Frames(1);
                        if (!flood.Takes(c.Player.GlobalPosition) && float.IsPositiveInfinity(least)) before = c.Player.StaminaValue;
                        else least = Mathf.Min(least, c.Player.StaminaValue);
                    }
                    RoofBot.Interact(false);
                    if (winded) c.Check($"{which}, with breath for two seconds: his hand opens and he drowns", focus && lost, FormattableString.Invariant($"focus {focus}, {before:0} of breath"));
                    else c.Check($"{which}: held to the end he lives, 60 of breath poorer", focus && !lost && !level.Drowning && Mathf.Abs(before - least - 60f) < 3f, FormattableString.Invariant($"focus {focus}, breath {before:0} to {least:0}"));
                }

        // The rats in it.
        (CanalLevel loop, FloodWave wave) = await Let("Pack", new Vector3(-67f, CanalFloor, 5f));
        wave.Release();
        for (double t = 0; t < 14 && wave.Running; t += ScenarioContext.Step) await c.Frames(1);
        c.Check("the rats in it die", loop.GetNode<RatNest>("Rats/NestPack").Left == 0);
    }

    // ------------------------------------------------ canal_ring_in_time

    /// <summary>
    /// From each thread, whichever side he came from, walking after half a second to understand, there is a ring in his hand before the
    /// water; and he lives. With <c>--negative</c> there are no rings: the checks must fail.
    /// </summary>
    private static async Task CanalRingInTime(ScenarioContext c)
    {
        foreach ((string name, float side, string which, Vector3 beside, Vector3 corner) in new[]
        {
            ("Pack", 1f, "PackWest", new Vector3(-73.1f, CanalFloor, -10.2f), new Vector3(-73f, CanalFloor, -13f)), ("Pack", -1f, "PackEast", new Vector3(-66.9f, CanalFloor, -10.2f), new Vector3(-67f, CanalFloor, -13f)),
            ("Den", 1f, "Beyond", new Vector3(-89.6f, CanalFloor, 16.9f), new Vector3(-88f, CanalFloor, 17f)), ("Den", -1f, "Trap", new Vector3(-79.6f, CanalFloor, 17.4f), new Vector3(-79.8f, CanalFloor, 17.2f)),
        })
        {
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal);
            level.GetNode<RatNest>("Rats/NestPack").SetPhysicsProcess(false);
            if (ScenarioContext.Negative) foreach (Node ring in level.GetNode("Rings").GetChildren()) ring.Free();
            var thread = level.GetNode<TripWire>($"Threads/{name}");
            var flood = level.GetNode<FloodWave>($"Floods/{name}");
            // From the east (1) he goes on west; from the west he goes on east.
            PutInCanal(c, thread.GlobalPosition with { Y = CanalFloor } + Vector3.Right * side);
            await c.Frames(4);
            await GoInCanal(c, thread.GlobalPosition with { Y = CanalFloor } + Vector3.Left * side * 0.6f, until: () => thread.Down);
            await c.Wait(0.5);
            double clock = 0.5;
            bool There() { clock += ScenarioContext.Step; return false; }
            await GoInCanal(c, corner, until: There);
            await GoInCanal(c, beside, until: There);
            RoofBot.Interact(true);
            await c.Frames(3);
            bool held = !ScenarioContext.Negative && level.GetNode<HoldRing>($"Rings/{which}").Held;
            for (double t = 0; t < 14 && flood.Running && !level.Drowning; t += ScenarioContext.Step) await c.Frames(1);
            RoofBot.Interact(false);
            c.Check($"{name}, going {(side > 0f ? "west" : "east")}: {which} in his hand in time, and he lives", held && clock < 3.3 && !level.Drowning, FormattableString.Invariant($"{clock:0.0} s, held {held}, drowned {level.Drowning}"));
        }
    }

    // ------------------------------------------------ canal_watch

    /// <summary>
    /// Nobody comes until the grating falls; then 75 s, 112 at novice, 56 at hard, and 25 less for a thread; with the pack drowned
    /// they are on him 6 s after the crash if he stands there; starting from <c>basin</c> and <c>sluice</c>, 25 s. Whoever hides while they hold the
    /// dam has lost. With <c>--negative</c> they never set out: the checks must fail.
    /// </summary>
    private static async Task CanalWatch(ScenarioContext c)
    {
        async Task<(CanalLevel Level, RoofPursuit Men)> Load(string section)
        {
            CanalLevel level = await LoadCanal(c, section, quiet: false);
            level.GetNode<MeleeRing>("Fight").Halt();
            return (level, level.GetNode<RoofPursuit>("Pursuit"));
        }
        async Task Crash(CanalLevel level)
        {
            PutInCanal(c, new Vector3(-73f, CanalFloor, -1f));
            await c.Frames(4);
            await GoInCanal(c, new Vector3(-70.6f, CanalFloor, -1f), until: () => level.GetNode<CrashTrigger>("Crash").Down);
            await c.Frames(2);
        }
        try
        {
            foreach ((string name, float expected) in new[] { ("novice", 112.5f), ("normal", 75f), ("hard", 56.25f) })
            {
                DevDifficulty.Set(name, 0f);
                (CanalLevel level, RoofPursuit pursuit) = await Load(CanalLevel.SectionCanal);
                bool idle = pursuit.Coming <= 0f && !pursuit.Running;
                await Crash(level);
                if (ScenarioContext.Negative) pursuit.Hasten(-1000f);
                c.Check($"{name}: nobody before the crash, {expected:0} s after it", idle && Mathf.Abs(pursuit.Coming - expected) < 0.5f, FormattableString.Invariant($"{pursuit.Coming:0.0} s left"));
            }
        }
        finally
        {
            DevDifficulty.Reset();
        }

        (CanalLevel canal, RoofPursuit men) = await Load(CanalLevel.SectionCanal);
        await Crash(canal);
        float before = men.Coming;
        PutInCanal(c, new Vector3(-80f, CanalFloor, 17f));
        await c.Frames(4);
        await GoInCanal(c, new Vector3(-82f, CanalFloor, 17f), until: () => canal.GetNode<TripWire>("Threads/Den").Down);
        c.Check("a thread pulled: 25 s nearer", before - men.Coming is > 24.9f and < 27f, FormattableString.Invariant($"{before:0.0} s, then {men.Coming:0.0}"));

        foreach ((string section, double expected) in new[] { ("the crash, the pack drowned", 6.0), (CanalLevel.SectionBasin, 25.0), (CanalLevel.SectionSluice, 25.0) })
        {
            bool crash = section.StartsWith("the crash");
            (canal, men) = await Load(crash ? CanalLevel.SectionChase : section);
            bool lost = false;
            string said = "";
            men.SetOut += () => said = "out";
            canal.GetNode<LevelAttempt>("Attempt").Caught += _ => lost = true;
            if (crash)
            {
                foreach (Rat rat in canal.GetNode<RatNest>("Rats/NestPack").Rats) rat.Drown();
                await Crash(canal);
            }
            if (ScenarioContext.Negative) men.Halt();
            double t = 0;
            for (; t < 40 && !lost; t += ScenarioContext.Step)
            {
                await c.Frames(1);
                if (said == "out") said = c.Hud.VisibleHintKey;
            }
            c.Check(FormattableString.Invariant($"from {section}: on him in {expected:0} s, announced"), lost && Math.Abs(t - expected) < 1.5 && said == "PROLOGUE_CANAL_WATCH", FormattableString.Invariant($"{t:0.0} s, {said}"));
        }

        (canal, men) = await Load(CanalLevel.SectionBasin);
        PutInCanal(c, CanalEnds.First(n => n.Name == "the fifth blind end").At);
        bool over = false, shut = false;
        canal.GetNode<LevelAttempt>("Attempt").Caught += _ => over = true;
        if (ScenarioContext.Negative) men.Halt();
        for (double t = 0; t < 70 && !over; t += ScenarioContext.Step) { await c.Frames(1); shut |= c.Hud.VisibleHintKey == "PROLOGUE_SHOUT_DAM"; }
        c.Check("hidden while they hold the dam he has lost, and it is said before", over && shut, $"over {over}, said {shut}");
        await SettleRouter(c);
    }

    // ------------------------------------------------ canal_den

    /// <summary>
    /// R4 and R8, the first look (<c>--runs=30</c>; the bench proper is of delivery 4). The den crept past along the wall; the den woken, led to
    /// the thread and drowned with a ring in his hand; the pack drowned from ring B. Only the first two are
    /// checked, and loosely. With <c>--negative</c> the one who creeps walks: the first check must fail.
    /// </summary>
    private static async Task CanalDen(ScenarioContext c)
    {
        int runs = Runs();
        int crept = 0, drowned = 0, drownedAlive = 0, fought = 0, pack = 0;
        float left = 0f;
        for (int run = 0; run < runs; run++)
        {
            int seed = 6400 + run;
            var dice = new Random(seed);
            float Jitter(float most) => (float)(dice.NextDouble() * 2 - 1) * most;

            // Along the north wall, low.
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal, seed, quiet: false);
            level.GetNode("Rats/NestPack").ProcessMode = Node.ProcessModeEnum.Disabled;
            var den = level.GetNode<RatNest>("Rats/NestDen");
            bool woke = false;
            den.WentStill += () => woke = true;
            PutInCanal(c, new Vector3(-79.6f, CanalFloor, 17f));
            await c.Frames(6);
            foreach (Vector3 to in new[] { new Vector3(-82f, CanalFloor, 16.6f), new Vector3(-83f + Jitter(0.4f), CanalFloor, 14.9f + Jitter(0.4f)), new Vector3(-87f + Jitter(0.4f), CanalFloor, 14.9f + Jitter(0.4f)), new Vector3(-88.6f, CanalFloor, 16.7f), new Vector3(-90.6f, CanalFloor, 17f) })
                await GoInCanal(c, to, low: !ScenarioContext.Negative, until: () => woke);
            if (!woke) crept++;

            // Through the thread on purpose, and back to the ring; the hand on it when the first is near, or when the water is.
            level = await LoadCanal(c, CanalLevel.SectionCanal, seed, quiet: false);
            level.GetNode("Rats/NestPack").ProcessMode = Node.ProcessModeEnum.Disabled;
            den = level.GetNode<RatNest>("Rats/NestDen");
            var thread = level.GetNode<TripWire>("Threads/Den");
            var flood = level.GetNode<FloodWave>("Floods/Den");
            bool lost = false;
            level.GetNode<LevelAttempt>("Attempt").Caught += _ => lost = true;
            PutInCanal(c, new Vector3(-80.3f, CanalFloor, 17f));
            await c.Frames(6);
            await GoInCanal(c, new Vector3(-82f, CanalFloor, 17f), until: () => thread.Down);
            double clock = 0;
            bool Tick() { clock += ScenarioContext.Step; return lost; }
            await GoInCanal(c, new Vector3(-79.6f, CanalFloor, 17.4f), until: Tick);
            // He keeps moving up and down until the water is almost there: a man who stands still is bitten.
            double grab = flood.SilentSeconds + flood.RumbleSeconds + 0.3 + dice.NextDouble() * 0.35;
            while (clock < grab && !lost)
                foreach (float x in new[] { -78.2f, -79.6f })
                    await GoInCanal(c, new Vector3(x, CanalFloor, 17.3f), until: () => Tick() || clock >= grab);
            await GoInCanal(c, new Vector3(-79.6f, CanalFloor, 17.4f), limit: 0.5, until: () => c.Player.Focus is HoldRing);
            RoofBot.Interact(true);
            for (double t = 0; t < 14 && flood.Running && !lost; t += ScenarioContext.Step) await c.Frames(1);
            RoofBot.Interact(false);
            if (den.Left <= 1 && !lost && !level.Drowning) { drowned++; left += c.Player.HealthValue; }
            if (!lost && !level.Drowning) drownedAlive++;

            // The pack, from the loop: he pulls their thread and holds on at B.
            level = await LoadCanal(c, CanalLevel.SectionCanal, seed, quiet: false);
            var nest = level.GetNode<RatNest>("Rats/NestPack");
            thread = level.GetNode<TripWire>("Threads/Pack");
            flood = level.GetNode<FloodWave>("Floods/Pack");
            lost = false;
            level.GetNode<LevelAttempt>("Attempt").Caught += _ => lost = true;
            PutInCanal(c, new Vector3(-63.6f, CanalFloor, -7.4f));
            // Behind them up the east side, low; at the thread upright.
            // When he sets out is his own guess: the first of them has passed the thread, or they are already up the other side.
            float set = 9f + 4f * (float)dice.NextDouble();
            for (double t = 0; t < 40 && !(nest.Walked > set && nest.Walked < set + 1f); t += ScenarioContext.Step) await c.Frames(1);
            await GoInCanal(c, new Vector3(-67f, CanalFloor, -7f), low: true, until: () => lost);
            await GoInCanal(c, new Vector3(-67f, CanalFloor, -12.7f), low: true, until: () => lost);
            await GoInCanal(c, new Vector3(-71f, CanalFloor, -13f), until: () => lost || thread.Down);
            clock = 0;
            for (double wait = 0.2 + dice.NextDouble() * 0.6; clock < wait; Tick()) await c.Frames(1);
            await GoInCanal(c, new Vector3(-66.9f, CanalFloor, -13f), until: Tick);
            await GoInCanal(c, new Vector3(-66.9f, CanalFloor, -10.4f), until: () => Tick() || c.Player.Focus is HoldRing);
            RoofBot.Interact(true);
            for (double t = 0; t < 14 && flood.Running && !lost; t += ScenarioContext.Step) await c.Frames(1);
            RoofBot.Interact(false);
            if (nest.Left == 0 && !lost && !level.Drowning) pack++;
            if (OS.GetCmdlineUserArgs().Contains("--stories")) c.Note(FormattableString.Invariant($"R8 {seed}: at the ring after {clock:0.0} s, {c.Player.WoundCount} bites, health {c.Player.HealthValue:0}, pack left {nest.Left}, over {lost}"));
        }
        // Five in the open, with the staff in hand.
        for (int run = 0; run < runs; run++)
        {
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal, 6400 + run, quiet: false);
            level.GetNode("Rats/NestPack").ProcessMode = Node.ProcessModeEnum.Disabled;
            c.Player.TakeStaff(level.GetNode<MeleeRing>("Fight"));
            var man = new CanalMan(c, level, 6400 + run);
            PutInCanal(c, new Vector3(-85f, CanalFloor, 16.2f));
            await c.Frames(6);
            man.Den.Notice();
            await man.Wait(0.6);
            for (int i = 0; i < 4 && !man.Over && man.Den.Left > 0; i++) await man.Fight();
            if (!man.Over && man.Den.Left == 0) fought++;
        }
        c.Check("R4: five in the open, with the staff: 40 % at most", fought <= 0.4 * runs, $"{fought} of {runs}");
        c.Check("R4: crept past along the wall, nobody wakes", crept >= 0.75 * runs, $"{crept} of {runs}");
        c.Note(FormattableString.Invariant($"R4, the water: den drowned and he alive {drowned} of {runs} (asked 65 %), alive {drownedAlive}, health left {(drowned > 0 ? left / drowned : 0f):0}; R8: the pack drowned, he alive {pack} of {runs} (asked 45-70 %)"));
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
            PutInCanal(c, new Vector3(-80.5f, CanalFloor, 11f));
            await c.Frames(4);
            await WalkInCanal(c, new Vector3(-86f, CanalFloor, 11f), false);
            int stone = Heard("step_cobble");
            PutInCanal(c, new Vector3(-67f, CanalFloor, -1f));
            await c.Frames(4);
            await WalkInCanal(c, new Vector3(-67f, CanalFloor, 4.5f), false);
            int water = Heard("step_water");
            c.Check($"{how}: steps on stone and in water", stone >= 3 && water >= 3, $"{stone}, {water}");
            PutInCanal(c, new Vector3(-79.9f, CanalFloor, 17f));
            await c.Frames(4);
            await WalkInCanal(c, new Vector3(-82f, CanalFloor, 17f), false);
            c.Check($"{how}: the bell of the thread, and silence", Heard("thread_bell") == 1 && Heard("flood") == 0, $"{Heard("thread_bell")}, {Heard("flood")}");
            await c.Wait(1.3);
            c.Check($"{how}: then the water", Heard("flood") == 1, $"{Heard("flood")}");
            level.GetNode<FloodWave>("Floods/Den").Stop();
            PutInCanal(c, new Vector3(-73f, CanalFloor, -1f));
            await c.Frames(4);
            await WalkInCanal(c, new Vector3(-70.5f, CanalFloor, -1f), true);
            c.Check($"{how}: the grating comes down", Heard("crash") == 1, $"{Heard("crash")}");
            bool muted = false;
            for (int i = 0; i < AudioServer.BusCount; i++) muted |= AudioServer.IsBusMute(i) || AudioServer.GetBusVolumeDb(i) < -40f;
            c.Check($"{how}: no bus is muted", !muted);
            await OpenDam(c);
            c.Check($"{how}: the dam gives with a sound", Heard("lock_open") == 1, $"{Heard("lock_open")}");
        }
        await SettleRouter(c);
    }
}

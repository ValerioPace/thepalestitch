using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// M2.5: the trap of the prologue (moment F, Design n. 4 §3 F). Every scenario
/// but <c>trap_street_is_untouched</c> starts from
/// <c>LoadAtSection(Routes.Prologue, "trap", 1, seed)</c>, as a restart from the
/// checkpoint would; each one has a <c>--negative</c> that removes what it checks.
/// </summary>
public static partial class Scenarios
{
    private const string TrapSection = "trap";
    private const int TrapOrder = 1;

    /// <summary>Where the player waits in the trap scenarios: crouched in the chamber, by the dormer wall, no hiding place of the hunt.</summary>
    private static readonly Vector3 TrapPlayerAside = new(18.3f, 3.05f, -14.9f);

    private static async Task<PrologueLevel> LoadTrap(ScenarioContext c, int seed = ScenarioContext.DefaultSeed)
    {
        await c.LoadAtSection(Routes.Prologue, TrapSection, TrapOrder, seed);
        return c.Scene as PrologueLevel;
    }

    private static List<Watchman> TrapGuards(ScenarioContext c) =>
        c.Tree.GetNodesInGroup(Watchman.Group).OfType<Watchman>()
            .Where(g => g.Name.ToString().StartsWith("TrapGuard")).OrderBy(g => g.Name.ToString()).ToList();

    private static TimedArrival TrapArrival(ScenarioContext c) => c.Scene.GetNode<TimedArrival>("Trap/Arrival");

    private static AmbientNoiseSource TrapBell(ScenarioContext c) => c.Scene.GetNode<AmbientNoiseSource>("Bell");

    /// <summary>Puts the player aside, crouched, so that the guards hunt without finding him at once.</summary>
    private static async Task PlayerAside(ScenarioContext c)
    {
        c.Player.GlobalPosition = TrapPlayerAside;
        c.Player.Velocity = Vector3.Zero;
        c.Player.ResetPhysicsInterpolation();
        await c.Tap(InputActions.Sneak);
    }

    // ------------------------------------------------ trap_bell_hammers

    /// <summary>
    /// A4: from the "trap" section the bell rings without pause: the mask
    /// reaches 1 once the swell is over and holds at 1 for 60 s, the HUD bell
    /// on. Negative: the hammering is stopped after the load (periodic bell).
    /// </summary>
    private static async Task TrapBellHammers(ScenarioContext c)
    {
        await LoadTrap(c);
        var bell = TrapBell(c);
        // The bell alone: no guard comes in, so no capture clears the mask.
        TrapArrival(c).SetPhysicsProcess(false);
        if (ScenarioContext.Negative) bell.StopHammer();
        c.Check("the bell is hammering", bell.Hammering && bell.Ringing, $"hammering {bell.Hammering}, ringing {bell.Ringing}");
        await c.Wait(2.5);
        float lowest = 1f;
        bool hudOn = true;
        for (int i = 0; i < 120; i++)
        {
            lowest = Mathf.Min(lowest, NoiseBus.AmbientMask);
            hudOn &= bell.Ringing && bell.SecondsToNext == 0f;
            await c.Wait(0.5);
        }
        c.Check("mask at 1 after the swell and for 60 s", lowest >= 0.999f, $"lowest {lowest:0.000}");
        c.Check("ringing all the time, no next toll", hudOn);
    }

    // ------------------------------------------------ trap_guards_arrive_on_time

    /// <summary>
    /// A5: warning (subtitle TRAP_SHOUT_DOOR) at 15 s and the guards at 20 s at
    /// normal; at novice 25 and 30 s (ScriptedGraceScale 1.5). Before the
    /// arrival no guard of the trap exists. Negative: the novice run stays at
    /// normal, so its times are wrong.
    /// </summary>
    private static async Task TrapGuardsArriveOnTime(ScenarioContext c)
    {
        foreach (var (difficulty, warn, arrive) in new[] { ("normal", 15.0, 20.0), ("novice", 25.0, 30.0) })
        {
            DevDifficulty.Set(ScenarioContext.Negative ? DevDifficulty.Normal : difficulty, 0f);
            try
            {
                await LoadTrap(c);
                var arrival = TrapArrival(c);
                double warnedAt = -1, arrivedAt = -1;
                bool noneBefore = true, subtitle = false;
                int steps = (int)((arrive + 2.0) * Engine.PhysicsTicksPerSecond);
                for (int i = 0; i < steps; i++)
                {
                    double t = arrival.Elapsed;
                    if (warnedAt < 0 && arrival.HasWarned)
                    {
                        warnedAt = t;
                        await c.Frames(1);
                        subtitle = c.Hud.VisibleHintKey == "TRAP_SHOUT_DOOR";
                    }
                    if (arrivedAt < 0 && arrival.HasArrived) arrivedAt = t;
                    if (arrivedAt < 0 && TrapGuards(c).Count > 0) noneBefore = false;
                    if (arrivedAt >= 0) break;
                    await c.Frames(1);
                }
                double step = ScenarioContext.Step + 1e-4;
                c.Check($"{difficulty}: warning at {warn} s", Mathf.Abs(warnedAt - warn) <= step, $"at {warnedAt:0.000} s");
                c.Check($"{difficulty}: the subtitle of the shouts at the door", subtitle, c.Hud.VisibleHintKey);
                c.Check($"{difficulty}: the guards come in at {arrive} s", Mathf.Abs(arrivedAt - arrive) <= step, $"at {arrivedAt:0.000} s");
                c.Check($"{difficulty}: no guard of the trap before", noneBefore);
                // Each guard comes in 0–3 s after the arrival (revision 3, StaggerMax).
                for (int i = 0; i < (arrival.StaggerMax + 0.1f) * Engine.PhysicsTicksPerSecond && TrapGuards(c).Count < 2; i++) await c.Frames(1);
                c.Check($"{difficulty}: two guards, TrapGuardA and TrapGuardB", TrapGuards(c).Select(g => g.Name.ToString()).SequenceEqual(new[] { "TrapGuardA", "TrapGuardB" }),
                    string.Join(", ", TrapGuards(c).Select(g => g.Name.ToString())));
            }
            finally
            {
                DevDifficulty.Reset();
            }
        }
    }

    /// <summary>Lets the trap run until the guards are in the scene (at most 40 s).</summary>
    private static async Task<List<Watchman>> UntilTrapGuards(ScenarioContext c)
    {
        for (int i = 0; i < 40 * Engine.PhysicsTicksPerSecond && TrapGuards(c).Count < 2; i++) await c.Frames(1);
        return TrapGuards(c);
    }

    // ------------------------------------------------ trap_guards_hunt_without_knowing

    /// <summary>
    /// A6: the guards come in hunting without knowing where the player is: no
    /// suspicion at the start, and every target of their first 30 s is a hiding
    /// place of Trap/HuntPoints or the place of a companion's shout, never the
    /// player's position. Negative: each guard is called to the player's position.
    /// </summary>
    private static async Task TrapGuardsHuntWithoutKnowing(ScenarioContext c)
    {
        await LoadTrap(c);
        await PlayerAside(c);
        var guards = await UntilTrapGuards(c);
        c.Check("two guards", guards.Count == 2, $"{guards.Count}");
        if (guards.Count != 2) return;
        await c.Frames(1);
        var places = c.Scene.GetNode("Trap/HuntPoints").GetChildren().OfType<Node3D>().Select(m => m.GlobalPosition).ToList();
        if (ScenarioContext.Negative)
            foreach (var g in guards) g.Watch.Hunting.Call(c.Player.GlobalPosition);
        c.Check("they come in hunting", guards.All(g => g.AlertLevel == AlertLevel.Hunting && g.Current == StateKind.Hunt),
            string.Join(" | ", guards.Select(g => $"{g.Name} {g.AlertLevel} {g.Current}")));
        c.Check("no suspicion: they perceived nothing", guards.All(g => g.Suspicion == 0f), string.Join(" | ", guards.Select(g => $"{g.Suspicion:0.00}")));

        var shoutPlaces = new List<Vector3>();
        var firstPlace = new Dictionary<string, Vector3?>();
        bool towardsPlayer = false;
        string detail = "";
        for (int i = 0; i < 60; i++)
        {
            foreach (var g in guards)
            {
                foreach (var other in guards.Where(o => o != g && o.Allies.ShoutsGiven > 0)) shoutPlaces.Add(other.Allies.LastShout);
                if (g.Watch.NextHidingPlace is not { } target) continue;
                bool hiding = places.Any(p => p.DistanceTo(target) < 0.05f);
                bool shout = shoutPlaces.Any(p => p.DistanceTo(target) < 0.05f);
                if (!firstPlace.ContainsKey(g.Name) && hiding) firstPlace[g.Name] = target;
                if (!hiding && !shout || target.DistanceTo(c.Player.GlobalPosition) < 1f)
                {
                    towardsPlayer = true;
                    detail = $"{g.Name} → {target} (player {c.Player.GlobalPosition})";
                }
            }
            if (c.Scene.GetNode<LevelAttempt>("Attempt").Over) break;
            await c.Wait(0.5);
        }
        c.Check("each guard heads for a hiding place of the house", guards.All(g => firstPlace.ContainsKey(g.Name)),
            string.Join(" | ", firstPlace.Select(kv => $"{kv.Key} {kv.Value}")));
        c.Check("never a target at the player's position or outside the hunt", !towardsPlayer, detail);
    }

    // ------------------------------------------------ trap_guards_shout_to_each_other

    /// <summary>
    /// A6, CR-034: at least one shout of a trap guard is heard by the other.
    /// Negative: both shout with the archetype's least radius (1 m), so nothing
    /// reaches the companion standing 1.5 m away.
    /// </summary>
    private static async Task TrapGuardsShoutToEachOther(ScenarioContext c)
    {
        await LoadTrap(c);
        await PlayerAside(c);
        var arrival = TrapArrival(c);
        void Muffle(Node entered)
        {
            if (entered is not Watchman g) return;
            var def = (ArchetypeDef)g.Archetype.Duplicate();
            def.ShoutRadius = 1f;
            g.Archetype = def;
        }
        if (ScenarioContext.Negative) arrival.Entered += Muffle;
        var guards = await UntilTrapGuards(c);
        await c.Wait(5.0);
        if (ScenarioContext.Negative) arrival.Entered -= Muffle;
        int given = guards.Sum(g => g.Allies.ShoutsGiven);
        bool heard = guards.Any(g => g.Allies.ShoutsHeard > 0 && g.Allies.LastShoutFrom is Watchman from && guards.Contains(from) && from != g);
        c.Check("the guards shout", given > 0, $"{given} shouts");
        c.Check("a shout is heard by the companion", heard,
            string.Join(" | ", guards.Select(g => $"{g.Name} heard {g.Allies.ShoutsHeard} from {g.Allies.LastShoutFrom?.Name}")));
    }

    // ------------------------------------------------ trap_lanterns_climb_the_stairs

    /// <summary>
    /// A6: within 60 s of the start of the section a lantern is higher than
    /// 2.5 m: the guards climb the stairs. Negative: the hiding places of the
    /// first floor are removed before the arrival, so nothing calls them up.
    /// </summary>
    private static async Task TrapLanternsClimbTheStairs(ScenarioContext c)
    {
        await LoadTrap(c);
        await PlayerAside(c);
        if (ScenarioContext.Negative)
            foreach (Node3D place in c.Scene.GetNode("Trap/HuntPoints").GetChildren().OfType<Node3D>().Where(p => p.GlobalPosition.Y > 1f).ToList())
                place.Free();
        float highest = 0f;
        double at = -1;
        for (double t = 0; t < 60.0; t += 0.25)
        {
            foreach (var g in TrapGuards(c))
            {
                float y = g.GetNode<Node3D>("Lantern").GlobalPosition.Y;
                highest = Mathf.Max(highest, y);
                if (at < 0 && y > 2.5f) at = t;
            }
            if (at >= 0 || c.Scene.GetNode<LevelAttempt>("Attempt").Over) break;
            await c.Wait(0.25);
        }
        c.Check("a lantern above 2.5 m within 60 s", at >= 0, at >= 0 ? $"at {at:0.0} s" : $"highest {highest:0.00} m");
    }

    // ------------------------------------------------ trap_section_start_is_complete

    /// <summary>
    /// A7, G-3: the start of the "trap" section is the same live (end of moment
    /// E, from the "house" section) and from the checkpoint: candle out, study
    /// door open, dormer on, objective, bell hammering, arrival called; and at
    /// equal times from the section the same warning, arrival and guards.
    /// Negative: the checkpoint run stops the hammering.
    /// </summary>
    private static async Task TrapSectionStartIsComplete(ScenarioContext c)
    {
        // Live: from the house section, through moment E.
        LevelAttempt.RequestedSection = "house";
        await c.Load(Routes.Prologue);
        await c.Frames(6);
        var level = c.Scene as PrologueLevel;
        level.GetNode<DoorLeaf>("World/MerchantHouse/First/Study/StudyDoor").Open();
        c.Player.GlobalPosition = new Vector3(23.7f, 3.05f, -9.8f);
        c.Player.Velocity = Vector3.Zero;
        await c.Frames(6);
        level.GetNode<Interactable>("House/Ledger").Interact(c.Player);
        await c.Frames(2);
        while (level.MomentPlaying) await c.Frames(1);
        List<string> live = await TrapStory(c, level);

        // From the checkpoint.
        level = await LoadTrap(c);
        if (ScenarioContext.Negative) TrapBell(c).StopHammer();
        List<string> restart = await TrapStory(c, level);

        for (int i = 0; i < live.Count; i++)
            c.Check($"same {live[i].Split(':')[0]}", i < restart.Count && live[i] == restart[i], $"live {live[i]} | checkpoint {(i < restart.Count ? restart[i] : "-")}");
    }

    /// <summary>The state of the start of the trap, read at once, at 15.5 s and 1 s after the arrival.</summary>
    private static async Task<List<string>> TrapStory(ScenarioContext c, PrologueLevel level)
    {
        var attempt = level.GetNode<LevelAttempt>("Attempt");
        var arrival = TrapArrival(c);
        var bell = TrapBell(c);
        var story = new List<string>
        {
            $"section: {attempt.Section}",
            $"candle out: {level.CandleOut}",
            $"study door open: {level.GetNode<DoorLeaf>("World/MerchantHouse/First/Study/StudyDoor").IsOpen}",
            $"shutter to force: {level.GetNode<LockInteraction>("House/DormerForce").Enabled}, dormer shut: {!level.GetNode<LevelExit>("House/Dormer").Enabled}",
            $"objective: {level.GetNode<ObjectiveTracker>("ObjectiveTracker").Current}",
            $"bell hammering: {bell.Hammering}",
            $"arrival called: {arrival.Called} warn {arrival.WarnAt:0.000} arrive {arrival.ArriveAt:0.000}",
        };
        await UntilElapsed(c, level, arrival, 15.5f);
        story.Add($"at 15.5 s: warned {arrival.HasWarned}, arrived {arrival.HasArrived}, mask {NoiseBus.AmbientMask:0.000}, over {attempt.Over}");
        // The clock of the arrival stops when the guards are in: one more second by steps.
        await UntilElapsed(c, level, arrival, 20f);
        for (int i = 0; i < Engine.PhysicsTicksPerSecond && !attempt.Over && c.Scene == level; i++) await c.Frames(1);
        story.Add("1 s after the arrival, guards: " + string.Join(" · ", TrapGuards(c).Select(g => $"{g.Name} {g.AlertLevel} at {g.GlobalPosition.X:0.00},{g.GlobalPosition.Z:0.00}")) + $", over {attempt.Over}");
        return story;
    }

    /// <summary>Lets time pass until the arrival's clock reads <paramref name="seconds"/>, at most 40 s, and never past the end of the attempt.</summary>
    private static async Task UntilElapsed(ScenarioContext c, PrologueLevel level, TimedArrival arrival, float seconds)
    {
        var attempt = level.GetNode<LevelAttempt>("Attempt");
        for (int i = 0; i < 40 * Engine.PhysicsTicksPerSecond && arrival.Elapsed < seconds && !attempt.Over && c.Scene == level; i++)
            await c.Frames(1);
    }

    // ------------------------------------------------ trap_shutter_is_forced

    /// <summary>
    /// Revision 2: after moment E the dormer is shut by its shutter, which is
    /// forced by held work: 5 s at normal and 6 s at novice (scene × HeldWorkScale);
    /// letting go keeps the progress; a Tool noise every second while it is
    /// worked; then the dormer opens. Negative: the shutter is worked at novice
    /// but judged against the normal time.
    /// </summary>
    private static async Task TrapShutterIsForced(ScenarioContext c)
    {
        foreach (var (difficulty, seconds) in new[] { ("normal", 5.0), ("novice", 6.0) })
        {
            DevDifficulty.Set(ScenarioContext.Negative ? "novice" : difficulty, 0f);
            try
            {
                var level = await LoadTrap(c);
                TrapArrival(c).SetPhysicsProcess(false);   // the shutter alone
                var force = level.GetNode<LockInteraction>("House/DormerForce");
                var dormer = level.GetNode<LevelExit>("House/Dormer");
                c.Player.GlobalPosition = new Vector3(18.2f, 3.05f, -15f);
                c.Player.Velocity = Vector3.Zero;
                await c.Frames(4);
                c.Check($"{difficulty}: the dormer is shut, the shutter can be forced", force.Enabled && !dormer.Enabled);
                int tools = 0;
                void Count(NoiseEvent n) { if (n.Kind == NoiseKind.Tool) tools++; }
                NoiseBus.Emitted += Count;
                try
                {
                    force.Interact(c.Player);
                    Input.ActionPress(InputActions.Interact);
                    int half = (int)(seconds * 0.6 * Engine.PhysicsTicksPerSecond);
                    for (int i = 0; i < half; i++) await c.Frames(1);
                    Input.ActionRelease(InputActions.Interact);
                    await c.Tap(InputActions.MoveBack);
                    float kept = force.Fraction;
                    c.Check($"{difficulty}: letting go keeps the work done", !force.Picking && kept > 0.5f && !force.IsOpen, $"{kept:0.00}");
                    await c.Wait(1.0);
                    force.Interact(c.Player);
                    Input.ActionPress(InputActions.Interact);
                    int steps = 0;
                    while (!force.IsOpen && steps < 10 * Engine.PhysicsTicksPerSecond) { await c.Frames(1); steps++; }
                    Input.ActionRelease(InputActions.Interact);
                    double total = (half + steps) * ScenarioContext.Step;
                    c.Check($"{difficulty}: it gives after {seconds} s of held work", force.IsOpen && Mathf.Abs(total - seconds) <= 0.1, $"{total:0.00} s");
                    c.Check($"{difficulty}: a Tool noise about every second", Mathf.Abs(tools - (int)System.Math.Ceiling(seconds) - 1) <= 1, $"{tools} noises");
                }
                finally
                {
                    NoiseBus.Emitted -= Count;
                    Input.ActionRelease(InputActions.Interact);
                }
                await c.Frames(2);
                c.Check($"{difficulty}: the shutter is open and the dormer is the way out", level.GetNode<DoorLeaf>("World/MerchantHouse/First/Chamber/DormerShutter").IsOpen && dormer.Enabled);
            }
            finally
            {
                DevDifficulty.Reset();
            }
        }
    }

    // ------------------------------------------------ trap_varies_with_the_seed

    /// <summary>
    /// Revision 3: the trap changes with the seed. For each seed of the bench
    /// (1000 + i × 7919, <c>--runs</c>, 10 by default) the story of the first 30 s
    /// after the arrival: when each guard comes in, when the first lantern is
    /// upstairs, and the first three hiding places of each guard. At least one
    /// distinct story every five seeds (10 on 50), and never fewer than 3. Negative: the stagger and the
    /// ties are switched off, and every seed tells the same story.
    /// </summary>
    private static async Task TrapVariesWithTheSeed(ScenarioContext c)
    {
        int runs = Runs();
        var stories = new List<string>();
        for (int r = 0; r < runs; r++)
        {
            await LoadTrap(c, 1000 + r * 7919);
            await PlayerAside(c);
            var arrival = TrapArrival(c);
            if (ScenarioContext.Negative) arrival.StaggerMax = 0f;
            var entered = new Dictionary<string, double>();
            var visits = new Dictionary<string, List<string>>();
            void OnEntered(Node n)
            {
                entered[n.Name] = Mathf.Snapped(arrival.Elapsed - arrival.ArriveAt, 0.1);
                if (ScenarioContext.Negative && n is Watchman g)
                {
                    var def = (ArchetypeDef)g.Archetype.Duplicate();
                    def.HuntTieMetres = 0f;
                    g.Archetype = def;
                }
            }
            arrival.Entered += OnEntered;
            double upstairs = -1;
            var attempt = c.Scene.GetNode<LevelAttempt>("Attempt");
            var places = c.Scene.GetNode("Trap/HuntPoints").GetChildren().OfType<Node3D>().ToList();
            double t = 0;
            for (int i = 0; i < 60 * Engine.PhysicsTicksPerSecond && !attempt.Over; i++)
            {
                await c.Frames(1);
                if (!arrival.HasArrived) continue;
                t += ScenarioContext.Step;
                if (t > 30) break;
                foreach (var g in TrapGuards(c))
                {
                    if (upstairs < 0 && g.GetNode<Node3D>("Lantern").GlobalPosition.Y > 2.5f) upstairs = Mathf.Snapped(t, 0.5);
                    if (!visits.TryGetValue(g.Name, out var list)) visits[g.Name] = list = new List<string>();
                    if (g.Watch.NextHidingPlace is { } target && places.FirstOrDefault(p => p.GlobalPosition.DistanceTo(target) < 0.05f) is { } place
                        && (list.Count == 0 || list[^1] != place.Name) && list.Count < 3)
                        list.Add(place.Name);
                }
            }
            arrival.Entered -= OnEntered;
            string story = string.Join(" · ", entered.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key} +{kv.Value:0.0}s")) + $" · su a {upstairs:0.0}s · " +
                           string.Join(" · ", visits.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}: {string.Join(">", kv.Value)}"));
            stories.Add(story);
            c.Note($"seme {1000 + r * 7919}: {story}");
        }
        int distinct = stories.Distinct().Count();
        int needed = System.Math.Max(3, runs / 5);
        c.Check($"at least {needed} distinct stories on {runs} seeds", distinct >= needed, $"{distinct} distinct");
    }

    // ------------------------------------------------ trap_street_is_untouched

    /// <summary>
    /// A2: from the normal load the trap does not exist: for 60 s no TrapGuard,
    /// no arrival called, the bell periodic (rings and stops); from the "house"
    /// section too, for 10 s. Negative: the arrival is called at the load.
    /// </summary>
    private static async Task TrapStreetIsUntouched(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        if (ScenarioContext.Negative) TrapArrival(c).Arrive(0.1f);
        var bell = TrapBell(c);
        bool guards = false, hammer = false, rang = false, silent = false;
        for (double t = 0; t < 60.0; t += 0.5)
        {
            guards |= TrapGuards(c).Count > 0;
            hammer |= bell.Hammering;
            rang |= bell.Ringing;
            silent |= !bell.Ringing;
            await c.Wait(0.5);
        }
        c.Check("street: no guard of the trap for 60 s", !guards);
        c.Check("street: the arrival is not called", !TrapArrival(c).Called);
        c.Check("street: the bell is periodic (rings and stops, never hammers)", rang && silent && !hammer, $"rang {rang}, silent {silent}, hammer {hammer}");

        LevelAttempt.RequestedSection = "house";
        await c.Load(Routes.Prologue);
        await c.Frames(6);
        if (ScenarioContext.Negative) TrapArrival(c).Arrive(0.1f);
        bell = TrapBell(c);
        guards = false;
        hammer = false;
        for (double t = 0; t < 10.0; t += 0.5)
        {
            guards |= TrapGuards(c).Count > 0;
            hammer |= bell.Hammering;
            await c.Wait(0.5);
        }
        c.Check("house, before moment E: no guard of the trap, no hammering", !guards && !hammer && !TrapArrival(c).Called, $"guards {guards}, hammer {hammer}");
    }

    // ------------------------------------------------ trap_bell_falls_silent

    /// <summary>
    /// M2.24, D-64. The bell hammers until the first guard sets foot in the house, then stops dead and never
    /// tolls again in the attempt: no cover, no note on the HUD. The door and the boots are heard by the player, and no
    /// noise of the game comes of them. Negative: the hammering is started again.
    /// </summary>
    private static async Task TrapBellFallsSilent(ScenarioContext c)
    {
        await LoadTrap(c);
        await PlayerAside(c);
        var bell = TrapBell(c);
        var arrival = TrapArrival(c);
        var board = c.Scene.GetNode<Audio.SoundBoard>("Audio");
        int boots = 0;
        void Count(NoiseEvent n) { if (n.Kind == NoiseKind.Footstep && n.Source is Watchman) boots++; }
        NoiseBus.Emitted += Count;
        try
        {
            bool before = true;
            for (int i = 0; i < 40 * Engine.PhysicsTicksPerSecond && TrapGuards(c).Count == 0; i++)
            {
                before &= bell.Hammering;
                await c.Frames(1);
            }
            if (ScenarioContext.Negative) { bell.SetPhysicsProcess(true); bell.Hammer(); }
            await c.Frames(1);
            c.Check("it hammers until they come in", before);
            c.Check("the door was heard", Played(board, "trap_door") == 1, $"{Played(board, "trap_door")}");
            c.Check("silence when the first sets foot in", !bell.Ringing && NoiseBus.AmbientMask == 0f, $"mask {NoiseBus.AmbientMask:0.00}");
            bool rang = false;
            for (int i = 0; i < 40 * Engine.PhysicsTicksPerSecond && !c.Scene.GetNode<LevelAttempt>("Attempt").Over; i++)
            {
                rang |= bell.Ringing || NoiseBus.AmbientMask > 0f;
                await c.Frames(1);
            }
            c.Check("and it does not toll again", !rang);
            c.Check("their boots are heard, by him alone", Played(board, "trap_boot") > 10 && boots == 0, $"{Played(board, "trap_boot")} boots, {boots} noises");
        }
        finally { NoiseBus.Emitted -= Count; }
    }

    // ------------------------------------------------ trap_shutter_calls_them

    /// <summary>
    /// M2.24, A6. Both upstairs, the shutter shrieks once: the nearer goes straight to it, the other to the head of
    /// the stairs; neither moves before the <c>?</c> has shown for 0.6 s. Negative: the bell still hammers, and nobody hears.
    /// </summary>
    private static async Task TrapShutterCallsThem(ScenarioContext c)
    {
        var level = await LoadTrap(c);
        await PlayerAside(c);
        var guards = await UntilTrapGuards(c);
        // Both in the study, the nearer by its door.
        (Vector3 near, Vector3 far) = (new Vector3(22.2f, 3.05f, -12.3f), new Vector3(24.2f, 3.05f, -10.2f));
        foreach (var (g, at) in new[] { (guards[0], near), (guards[1], far) }) { g.GlobalPosition = at; g.Velocity = Vector3.Zero; g.ResetPhysicsInterpolation(); }
        if (ScenarioContext.Negative) { TrapBell(c).SetPhysicsProcess(true); TrapBell(c).Hammer(); await c.Wait(2.5); }
        await c.Frames(3);
        Vector3 shutter = level.GetNode<LockInteraction>("House/DormerForce").GlobalPosition;
        Vector3 cover = level.GetNode<Node3D>("Trap/StairCover").GlobalPosition;
        NoiseBus.Emit(shutter, 20f, NoiseKind.Tool, c.Player);
        double t = 0;
        var signAt = new double[] { -1, -1 };
        var movedAt = new double[] { -1, -1 };
        var nearest = new float[] { 99f, 99f };
        for (; t < 8 && !level.GetNode<LevelAttempt>("Attempt").Over; t += ScenarioContext.Step)
        {
            await c.Frames(1);
            for (int i = 0; i < 2; i++)
            {
                Watchman g = guards[i];
                if (signAt[i] < 0 && g.Current == StateKind.Investigate) signAt[i] = t;
                if (signAt[i] >= 0 && movedAt[i] < 0 && Planar.Flat(g.Velocity).Length() > 0.3f) movedAt[i] = t;
                nearest[i] = Mathf.Min(nearest[i], ScenarioContext.Flat(g.GlobalPosition, i == 0 ? shutter : cover));
            }
        }
        c.Check("the shutter is heard next door", signAt.All(s => s >= 0), string.Join(" ", signAt.Select(s => $"{s:0.00}")));
        c.Check("the nearer goes straight to it", nearest[0] < 2f, $"{nearest[0]:0.0} m");
        c.Check("the other keeps the stairs", nearest[1] < 1.5f, $"{nearest[1]:0.0} m");
        c.Check("a sign first, 0.6 s (A6)", signAt.Zip(movedAt).All(p => p.First >= 0 && p.Second - p.First >= 0.6 - ScenarioContext.Step), string.Join(" ", signAt.Zip(movedAt).Select(p => $"{p.Second - p.First:0.00}")));
    }

    // ------------------------------------------------ trap_search_has_an_order

    /// <summary>
    /// M2.24, D-64. Nobody seen, nothing heard: each of them looks in the study first, then the chamber, then the rest
    /// of the floor, and goes downstairs only after all of it. Called away by a noise he goes on where he was. Negative: the old hunt, from the nearest.
    /// </summary>
    private static async Task TrapSearchHasAnOrder(ScenarioContext c)
    {
        var level = await LoadTrap(c);
        // Out of their way: on the roof over their heads.
        c.Player.ProcessMode = Node.ProcessModeEnum.Disabled;
        c.Player.GlobalPosition = new Vector3(22f, 30f, -12f);
        var places = level.GetNode("Trap/HuntPoints").GetChildren().OfType<Node3D>().ToList();
        void Old(Node entered)
        {
            if (entered is not Watchman g) return;
            var def = (ArchetypeDef)g.Archetype.Duplicate();
            def.HuntsInOrder = false;
            g.Archetype = def;
        }
        if (ScenarioContext.Negative) TrapArrival(c).Entered += Old;
        var guards = await UntilTrapGuards(c);
        var seen = guards.ToDictionary(g => g, _ => new List<string>());
        bool called = false;
        for (double t = 0; t < 75; t += ScenarioContext.Step)
        {
            await c.Frames(1);
            foreach (Watchman g in guards)
                if (g.Watch.HidingPlacesSwept > seen[g].Count && places.FirstOrDefault(p => p.GlobalPosition.DistanceTo(g.Watch.LastHidingPlace) < 0.05f) is { } place) seen[g].Add(place.Name);
            if (called || seen[guards[0]].Count < 2) continue;
            called = true;
            NoiseBus.Emit(guards[0].GlobalPosition + Vector3.Right, 2f, NoiseKind.Tool, null);
        }
        foreach (Watchman g in guards)
        {
            string way = string.Join(">", seen[g]);
            int up = seen[g].TakeWhile(n => places.First(p => p.Name == n).GlobalPosition.Y > 1.5f).Distinct().Count();
            c.Check($"{g.Name}: the study, then the chamber", seen[g].Count >= 3 && seen[g][0] == "StudyDesk" && seen[g].Skip(1).Take(2).All(n => n.StartsWith("Chamber")), way);
            c.Check($"{g.Name}: the whole floor before going down", up == 5 || up == seen[g].Count && up >= 4, way);
        }
    }
}

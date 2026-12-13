using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// The load scenario (M1.7, CR-035, S4, criterion A10): twelve actors (nine
/// guards on rounds, three sentries) and the player on a written route for
/// 60 seconds, measured step by step with <see cref="StepMeter"/>. The raycast
/// budget is deterministic and is checked by the verify run everywhere; the
/// milliseconds are a measure of the machine, reported and never blocking.
/// </summary>
public static partial class Scenarios
{
    public const string LoadYardScene = "res://dev/scenes/LoadYard.tscn";

    /// <summary>Seconds of game time measured.</summary>
    private const int LoadSeconds = 60;

    // Budget in raycasts (Guide, "Performance budgets"): the measure with twelve actors times 1.5 (0.85 and 48 measured on 12 December 2026);
    // it is below the proposal of the order (12 and 200), so it is the measure that counts.
    /// <summary>Mean raycasts per actor per physics step (perception, hearing and the player's light sensor share, over the twelve).</summary>
    private const double BudgetMeanRaysPerActor = 1.3;

    /// <summary>Most raycasts in one physics step, all actors and the light sensor together.</summary>
    private const int BudgetPeakRays = 72;

    /// <summary>Milliseconds of actors and senses per physics step with twelve actors: reported, never checked.</summary>
    private const double BudgetMs = 2.0;

    /// <summary>The player's route, creeping in the dark: out of the north-west corner, east along the gap between the first two rows of rounds (z = -6), then south along the east wall. In view of many guards, never in their way.</summary>
    private static readonly Vector3[] LoadRoute = { new(-29f, 0f, -6f), new(10f, 0f, -6f), new(-29f, 0f, -6f) };

    private sealed record LoadRun(List<StepMeter.Sample> Samples, List<string> Names, int Alarms, string FirstAlarm, int Seconds, float Walked, string Start, int[] Collections);

    /// <summary>
    /// The global state a measure must not inherit from the scenarios that ran before it
    /// (M1.7, step 3c: the determinism check was once seen failing in the full sequence on
    /// Windows, never reproduced on Linux). Everything known to outlive a scene is put back
    /// to the game's default here, explicitly, instead of trusting the earlier scenarios.
    /// </summary>
    private static void ResetGlobalState(ScenarioContext c)
    {
        DevDifficulty.Reset();
        NoiseBus.Reset();
        Engine.TimeScale = 1.0;
        c.Tree.Paused = false;
    }

    /// <summary>The global state a measure starts from, for the note that explains a divergence.</summary>
    private static string GlobalStateSummary(ScenarioContext c) =>
        $"difficulty {DevDifficulty.Active}/{DevDifficulty.Progression:0.##}, ambient mask {NoiseBus.AmbientMask:0.##}, " +
        $"allies in the network {AlertNetwork.Count(Faction.Watch)}, time scale {Engine.TimeScale}, physics frame {Engine.GetPhysicsFrames()}";

    private static async Task<LoadRun> RunLoad(ScenarioContext c, int seed)
    {
        ResetGlobalState(c);
        await c.Load(LoadYardScene, seed);
        await c.Frames(12);
        var yard = (LoadYard)c.Scene;
        string startState = $"process frame {Engine.GetProcessFrames()} (mod 12 = {Engine.GetProcessFrames() % 12}), physics frame {Engine.GetPhysicsFrames()}, player at {c.Player.GlobalPosition}";
        PlayerController player = c.Player;
        await c.Tap(InputActions.Sneak);   // creeping: quiet, low

        StepMeter meter = StepMeter.Attach(c.Tree);
        // M2.9, C-2: garbage collections by generation during the measure (reported, never checked).
        int[] collections = { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
        Vector3 start = player.GlobalPosition;
        int wanted = LoadSeconds * Engine.PhysicsTicksPerSecond;
        int leg = 0;
        float walked = 0f;
        Vector3 last = start;
        while (meter.Samples.Count < wanted)
        {
            if (leg < LoadRoute.Length)
            {
                if (ScenarioContext.Flat(player.GlobalPosition, LoadRoute[leg]) < 0.45f) leg++;
                else PressTowards(LoadRoute[leg] - player.GlobalPosition);
            }
            if (leg >= LoadRoute.Length) ReleaseMovement();
            await c.Frames(3);
            walked += ScenarioContext.Flat(player.GlobalPosition, last);
            last = player.GlobalPosition;
        }
        ReleaseMovement();
        for (int g = 0; g < collections.Length; g++) collections[g] = GC.CollectionCount(g) - collections[g];

        var run = new LoadRun(meter.Samples.Take(wanted).ToList(), meter.Roster.Select(a => a.Name.ToString()).ToList(), yard.Alarms, yard.FirstAlarm, LoadSeconds, walked, startState, collections);
        meter.QueueFree();
        await c.Frames(2);
        return run;
    }

    private static (double Mean, double P95, double Max) Stats(IEnumerable<double> values)
    {
        double[] v = values.OrderBy(x => x).ToArray();
        return v.Length == 0 ? (0, 0, 0) : (v.Average(), v[Math.Max(0, (int)Math.Ceiling(0.95 * v.Length) - 1)], v[^1]);
    }

    private static string Row(string name, (double Mean, double P95, double Max) s, string format = "0.00") =>
        $"{name}: mean {s.Mean.ToString(format)}, p95 {s.P95.ToString(format)}, max {s.Max.ToString(format)}";

    private static long Fingerprint(LoadRun run)
    {
        long h = 17;
        foreach (StepMeter.Sample s in run.Samples)
        {
            h = h * 31 + s.PerceptionRays;
            h = h * 31 + s.HearingRays;
            h = h * 31 + s.SensorRays;
            foreach (int r in s.ActorPerceptionRays) h = h * 31 + r;
        }
        return h;
    }

    /// <summary>
    /// CR-035, S4, A10. Twelve actors for 60 s of game time: the raycasts per
    /// physics step (perception, hearing, light sensor) must stay within the
    /// budget, twice the same seed must count the same rays, and the cost in
    /// milliseconds is reported. Negative: the budget is halved, and the second
    /// run uses another seed.
    /// </summary>
    private static async Task LoadTwelveActors(ScenarioContext c)
    {
        // Warm-up (M1.7, step 3c). Right after another scenario that played the yards, the FIRST load of the
        // load yard gave a game that differed from every later one (27 of 3600 steps, Guard01 sees once more
        // at step 1026; the player's path identical), while alone it is always the same. No global state
        // that the game owns explains it (see the note of the briefing: difficulty, ambient mask, allies,
        // seed, time scale and the phase of the frame cycle were all identical), so the cause is in the
        // engine's history (navigation or physics caches). A short throw-away load of the same yard makes
        // the measured runs start from the same engine state whatever ran before.
        await c.Load(LoadYardScene);
        await c.Frames(12);
        LoadRun run = await RunLoad(c, ScenarioContext.DefaultSeed);
        List<StepMeter.Sample> steps = run.Samples;
        int actors = run.Names.Count;
        c.Check("twelve actors: nine guards on rounds and three sentries", actors == 12 && c.Tree.GetNodesInGroup(Watchman.Group).OfType<Watchman>().Count(g => g.KeepsPost) == 3,
            $"{actors} actors");
        c.Check($"{LoadSeconds} s of game time measured and the player walked the route", steps.Count == LoadSeconds * Engine.PhysicsTicksPerSecond && run.Walked >= 40f,
            $"{steps.Count} steps, the player walked {run.Walked:0} m");
        c.Check("nobody raised the alarm during the measure", run.Alarms == 0, $"{run.Alarms} alarms{(run.Alarms > 0 ? ", the first by " + run.FirstAlarm : "")}");

        double[] rays = steps.Select(s => (double)(s.PerceptionRays + s.HearingRays + s.SensorRays)).ToArray();
        double[] perActor = rays.Select(r => r / actors).ToArray();
        (double Mean, double P95, double Max) total = Stats(rays), each = Stats(perActor);
        c.Note(Row("rays per step, all (perception + hearing + sensor)", total, "0.0"));
        c.Note(Row("rays per actor per step", each, "0.000"));
        c.Note(Row("· perception rays per step", Stats(steps.Select(s => (double)s.PerceptionRays)), "0.00"));
        c.Note(Row("· hearing rays per step", Stats(steps.Select(s => (double)s.HearingRays)), "0.00"));
        c.Note(Row("· light-sensor rays per step", Stats(steps.Select(s => (double)s.SensorRays)), "0.00"));
        for (int i = 0; i < actors; i++)
        {
            int index = i;
            c.Note($"{run.Names[i],-14} perception rays/step {steps.Average(s => (double)s.ActorPerceptionRays[index]):0.00} (max {steps.Max(s => s.ActorPerceptionRays[index])}), " +
                   $"hearing rays {steps.Sum(s => s.ActorHearingRays[index])} in all, step {steps.Average(s => s.ActorStepMs[index]):0.000} ms (p95 {Stats(steps.Select(s => s.ActorStepMs[index])).P95:0.000}, max {steps.Max(s => s.ActorStepMs[index]):0.00})");
        }

        double scale = ScenarioContext.Negative ? 0.5 : 1.0;
        double meanBudget = BudgetMeanRaysPerActor * scale, peakBudget = BudgetPeakRays * scale;
        c.Check($"mean rays per actor per step within {meanBudget:0.##}", each.Mean <= meanBudget, $"{each.Mean:0.00}");
        c.Check($"peak rays per step within {peakBudget:0.##}", total.Max <= peakBudget, $"{total.Max:0} (p95 {total.P95:0})");

        // Milliseconds: the actors' whole step (perception included) and the light sensor; the navigation server is read apart. Never a check.
        (double Mean, double P95, double Max) ms = Stats(steps.Select(s => s.ActorMs + s.SensorMs));
        c.Note(Row("actors + senses, ms per step", ms, "0.000"));
        c.Note(Row("· perception (one extra Sense per actor, timed apart; it is inside the actors' step), ms", Stats(steps.Select(s => s.PerceptionMs)), "0.000"));
        c.Note(Row("· brain + locomotion + presenters (the step less the perception), ms", Stats(steps.Select(s => s.ActorMs - s.PerceptionMs)), "0.000"));
        c.Note(Row("· light sensor, ms", Stats(steps.Select(s => s.SensorMs)), "0.000"));
        c.Note(Row("· navigation server (engine monitor), ms", Stats(steps.Select(s => s.NavigationMs)), "0.000"));
        // M2.9, C-2 (CR-059 points 1–2): bytes allocated per step and garbage collections; reported, never checked (M-01).
        c.Note(Row("bytes allocated per step, actors (perception, brain, locomotion, presenters)", Stats(steps.Select(s => (double)s.ActorBytes)), "0"));
        c.Note(Row("· bytes per step, light sensor", Stats(steps.Select(s => (double)s.SensorBytes)), "0"));
        c.Note(Row("· bytes per step, hearing check (the meter's replica: same calls as the guards')", Stats(steps.Select(s => (double)s.HearingBytes)), "0"));
        c.Note(Row("· bytes per step, rest of the main thread (player, guards' hearing, engine callbacks, scenario)", Stats(steps.Skip(1).Select(s => (double)s.OtherBytes)), "0"));
        c.Note($"garbage collections in the {run.Seconds} s measured: gen0 {run.Collections[0]}, gen1 {run.Collections[1]}, gen2 {run.Collections[2]}");
        // The "before" of M2.9 (task tip b9870ae, Linux cloud, same seed): rays as the meter then counted them (no band, no early exit of hearing).
        c.Note("before M2.9 (b9870ae, Linux): rays per actor per step mean 0.850, max 4; per step mean 10.2, max 48 (hearing mean 0.33, max 15); " +
               "bytes per step: actors 1868, sensor 461, hearing replica 258, rest 753 (means); collections 0/0/0");
        c.Note($"time budget {BudgetMs:0.0} ms: {(ms.Mean <= BudgetMs ? "within" : "EXCEEDED")} by the mean ({ms.Mean:0.000} ms), p95 {(ms.P95 <= BudgetMs ? "within" : "exceeded")} ({ms.P95:0.000}); reported, not checked");

        // Determinism (G8): the same seed counts the same rays, step by step.
        LoadRun again = await RunLoad(c, ScenarioContext.DefaultSeed + (ScenarioContext.Negative ? 1 : 0));
        long a = Fingerprint(run), b = Fingerprint(again);
        c.Note("global state at the start of the second run: " + GlobalStateSummary(c));
        c.Note("first run began at " + run.Start);
        c.Note("second run began at " + again.Start);
        int firstDiff = steps.Zip(again.Samples, (x, y) => x.PerceptionRays != y.PerceptionRays || x.HearingRays != y.HearingRays || x.SensorRays != y.SensorRays).ToList().IndexOf(true);
        c.Note("roster first run: " + string.Join(",", run.Names) + " | second run: " + string.Join(",", again.Names));
        if (firstDiff >= 0)
            c.Note("actors differing at that step: " + string.Join(",", Enumerable.Range(0, run.Names.Count).Where(i => steps[firstDiff].ActorPerceptionRays[i] != again.Samples[firstDiff].ActorPerceptionRays[i]).Select(i => run.Names[i])));
        if (firstDiff >= 0)
            c.Note($"first differing step {firstDiff}: first run {steps[firstDiff].PerceptionRays}/{steps[firstDiff].HearingRays}/{steps[firstDiff].SensorRays}, second run {again.Samples[firstDiff].PerceptionRays}/{again.Samples[firstDiff].HearingRays}/{again.Samples[firstDiff].SensorRays} (perception/hearing/sensor)");
        int differing = steps.Zip(again.Samples, (x, y) => x.PerceptionRays != y.PerceptionRays || x.HearingRays != y.HearingRays || x.SensorRays != y.SensorRays).Count(d => d);
        c.Check("the same seed counts the same rays, step by step", a == b && differing == 0, $"{differing} of {steps.Count} steps differ (fingerprints {a:x} / {b:x})");
    }
}

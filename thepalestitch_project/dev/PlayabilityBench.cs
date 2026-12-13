using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Frontend;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;

namespace ThePaleStitch.Dev;

/// <summary>
/// Playability bench (CR-027, decision D-09): an automatic player runs the
/// prologue many times with different seeds. The reference route, played
/// carefully, must succeed in at least 80 % of the attempts; the careless ones
/// must fail in at least 90 %. Every attempt is reproducible from its seed.
///
/// Number of attempts: 10 per route in the verify run; pass <c>--runs=50</c>
/// (the D-09 sample) for the full measure. The routes run at normal difficulty
/// in the prologue unless <c>--difficulty=novice|normal|hard</c> and
/// <c>--progression=&lt;0..1&gt;</c> say otherwise (D-22); the D-09 threshold of
/// the reference route and the reference games hold at normal, 0 only.
/// </summary>
public static partial class Scenarios
{
    private sealed record Attempt(int Seed, bool Succeeded, double Seconds, string Story);

    private const float ReferenceTarget = 0.8f;   // D-09
    private const float CarelessCeiling = 0.1f;   // D-09

    private static int Runs()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--runs=") && int.TryParse(arg[7..], out int n)) return Math.Max(1, n);
        return 10;
    }

    private static async Task PlayabilityReference(ScenarioContext c) =>
        await Measure(c, "reference", "reference route", ReferenceRoute, expectSuccess: true);

    private static async Task PlayabilityStandingNearGuard(ScenarioContext c) =>
        await Measure(c, "careless_standing", "careless: standing in the street near the round", StandInTheStreet, expectSuccess: false);

    private static async Task PlayabilityWalkingStraight(ScenarioContext c) =>
        await Measure(c, "careless_walking", "careless: walking straight to the door", WalkStraight, expectSuccess: false);

    private static async Task PlayabilityDawdlingInLight(ScenarioContext c) =>
        await Measure(c, "careless_torch", "careless: crouched under the street torch", CrouchUnderTorch, expectSuccess: false);

    // ------------------------------------------------- difficulty of the bench (D-22)

    /// <summary>A grade and a progression the bench runs at (D-22).</summary>
    private readonly record struct BenchConfig(string Difficulty, float Progression)
    {
        /// <summary>Normal, prologue: the game as it ships, the only configuration with reference games and the D-09 thresholds.</summary>
        public bool IsDefault => Difficulty == DevDifficulty.Normal && Progression == 0f;

        public override string ToString() => DevDifficulty.Describe(Difficulty, Progression);

        /// <summary>Appended to the names of notes and checks, except at the default (their names stay those of before D-22).</summary>
        public string Suffix => IsDefault ? "" : $" [{this}]";
    }

    /// <summary>
    /// The configuration asked on the command line: <c>--difficulty=novice|normal|hard</c>
    /// and <c>--progression=&lt;0..1&gt;</c>; normal and 0 when absent. Null, with a failed
    /// check, when a value is not valid.
    /// </summary>
    private static BenchConfig? AskedConfig(ScenarioContext c)
    {
        string difficulty = DevDifficulty.Normal;
        float progression = 0f;
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--difficulty=")) difficulty = arg["--difficulty=".Length..];
            if (arg.StartsWith("--progression=") &&
                !float.TryParse(arg["--progression=".Length..], NumberStyles.Float, CultureInfo.InvariantCulture, out progression))
                progression = float.NaN;
        }
        if (DevDifficulty.IsKnown(difficulty) && progression is >= 0f and <= 1f) return new BenchConfig(difficulty, progression);
        c.Check("bench configuration is valid", false,
            $"--difficulty={difficulty} (one of {string.Join(", ", DevDifficulty.Names)}), --progression={progression} (0..1)");
        return null;
    }

    /// <summary>Runs <paramref name="body"/> at <paramref name="config"/>, and always leaves the game at normal and 0.</summary>
    private static async Task At(BenchConfig config, Func<Task> body)
    {
        try
        {
            DevDifficulty.Set(config.Difficulty, config.Progression);
            await body();
        }
        finally
        {
            DevDifficulty.Reset();
        }
    }

    /// <summary>The attempts of one route at the active configuration, seeds 1000 + i × 7919.</summary>
    private static async Task<List<Attempt>> Play(ScenarioContext c, Func<ScenarioContext, int, Task<Attempt>> route, int runs)
    {
        var attempts = new List<Attempt>();
        for (int i = 0; i < runs; i++)
        {
            attempts.Add(await route(c, 1000 + i * 7919));
            ReleaseMovement();
            Input.ActionRelease(InputActions.Interact);
        }
        return attempts;
    }

    private static float Rate(List<Attempt> attempts) =>
        attempts.Count == 0 ? 0f : attempts.FindAll(a => a.Succeeded).Count / (float)attempts.Count;

    /// <summary>Notes the success rate, the mean time, the causes and every attempt.</summary>
    private static void Report(ScenarioContext c, string label, List<Attempt> attempts, string timeNote = "")
    {
        int ok = attempts.FindAll(a => a.Succeeded).Count;
        double mean = 0;
        foreach (Attempt a in attempts) if (a.Succeeded) mean += a.Seconds;
        mean = ok > 0 ? mean / ok : 0;
        c.Note($"{label}: {ok}/{attempts.Count} riusciti ({Rate(attempts):P0}), tempo medio di riuscita {mean:0.0} s{timeNote}");
        foreach (var cause in Causes(attempts)) c.Note($"  {cause.Value} × {cause.Key}");
        foreach (Attempt a in attempts)
            c.Note($"  seme {a.Seed}: {(a.Succeeded ? "riuscito" : "fallito")} in {a.Seconds:0.0} s — {a.Story}");
    }

    /// <summary>Why the failed attempts failed: verdict and phase, without the positions.</summary>
    private static SortedDictionary<string, int> Causes(List<Attempt> attempts)
    {
        var causes = new SortedDictionary<string, int>();
        foreach (Attempt a in attempts)
        {
            if (a.Succeeded) continue;
            int at = a.Story.IndexOf('✗');
            string cause = at >= 0 ? a.Story[(at + 1)..].Trim() : a.Story;
            int cut = cause.IndexOf(" a (", StringComparison.Ordinal);
            if (cut > 0) cause = cause[..cut];
            causes[cause] = causes.GetValueOrDefault(cause) + 1;
        }
        return causes;
    }

    private static async Task Measure(ScenarioContext c, string key, string label, Func<ScenarioContext, int, Task<Attempt>> route, bool expectSuccess)
    {
        if (AskedConfig(c) is not { } config) return;
        int runs = Runs();
        List<Attempt> attempts = null;
        await At(config, async () => attempts = await Play(c, route, runs));

        int ok = attempts.FindAll(a => a.Succeeded).Count;
        float rate = Rate(attempts);
        Report(c, label + config.Suffix, attempts);

        if (expectSuccess)
        {
            // D-09 is a threshold of the game as it ships (normal, prologue). Elsewhere the
            // reference route is measured and compared (playability_by_difficulty), not judged.
            if (config.IsDefault)
                c.Check($"{label}: succeeds in ≥ {ReferenceTarget:P0} of attempts (D-09)", rate >= ReferenceTarget, $"{ok}/{runs}");
        }
        else
        {
            // No stupidity at any grade (D-22): the careless routes fail everywhere.
            c.Check($"{label}: succeeds in ≤ {CarelessCeiling:P0} of attempts (D-09){config.Suffix}", rate <= CarelessCeiling, $"{ok}/{runs}");
        }

        if (config.IsDefault)
            GoldenRuns.Verify(c, key, attempts.ConvertAll(a => new GoldenRuns.Game(a.Seed, a.Succeeded, a.Seconds, a.Story)));
        else
            c.Note($"partite di riferimento non confrontate: esistono solo a {DevDifficulty.Describe(DevDifficulty.Normal, 0f)}");
    }

    // ------------------------------------------------- gradualness (D-22)

    /// <summary>Tolerance between two neighbouring grades in the prologue (ORDINE M1.6 §6, A4): 5 points.</summary>
    private const float GradeTolerance = 0.05f;

    /// <summary>How much less dawdling must succeed on hard at the end of the game than on normal in the prologue (A4): 20 points.</summary>
    private const float EndOfGameDrop = 0.20f;

    /// <summary>Rates are multiples of 1/runs: comparisons allow for float rounding only.</summary>
    private const float RateEpsilon = 1e-4f;

    /// <summary>
    /// The bench across the difficulty (D-22): the reference route at every grade in
    /// the prologue and on hard at the end of the game, and the careless ones on
    /// novice, each with the bench seeds and <c>--runs</c>, one configuration after
    /// the other. Checks that even on novice the careless routes fail (D-09, A3). The
    /// reference route is noted, not judged: it is an expert's route that ends before
    /// any step of alert, so the gradualness of D-22 is measured on dawdling
    /// (<c>playability_dawdling</c>, A4, revision 3 of ORDINE M1.6). No reference
    /// games: those exist at normal, 0 only.
    /// </summary>
    private static async Task PlayabilityByDifficulty(ScenarioContext c)
    {
        int runs = Runs();
        var configs = new[]
        {
            new BenchConfig("novice", 0f), new BenchConfig(DevDifficulty.Normal, 0f),
            new BenchConfig("hard", 0f), new BenchConfig("hard", 1f),
        };
        var rates = new float[configs.Length];
        for (int i = 0; i < configs.Length; i++)
        {
            List<Attempt> attempts = null;
            await At(configs[i], async () => attempts = await Play(c, ReferenceRoute, runs));
            rates[i] = Rate(attempts);
            Report(c, $"reference route [{configs[i]}]", attempts);
        }
        c.Note($"reference route, a note only (A4 is measured on dawdling): novice, 0 {rates[0]:P0}; normal, 0 {rates[1]:P0}; " +
               $"hard, 0 {rates[2]:P0}; hard, 1 {rates[3]:P0}");

        var novice0 = new BenchConfig("novice", 0f);
        foreach (var (label, route) in new (string, Func<ScenarioContext, int, Task<Attempt>>)[]
                 {
                     ("careless: standing in the street near the round", StandInTheStreet),
                     ("careless: walking straight to the door", WalkStraight),
                     ("careless: crouched under the street torch", CrouchUnderTorch),
                 })
        {
            List<Attempt> attempts = null;
            await At(novice0, async () => attempts = await Play(c, route, runs));
            int ok = attempts.FindAll(a => a.Succeeded).Count;
            Report(c, label + novice0.Suffix, attempts);
            c.Check($"{label}: succeeds in ≤ {CarelessCeiling:P0} of attempts (D-09){novice0.Suffix}", Rate(attempts) <= CarelessCeiling + RateEpsilon, $"{ok}/{runs}");
        }
    }

    /// <summary>Delays, in seconds, spent still in the den before the reference route (CR-025, D-22).</summary>
    private static readonly int[] DawdlingDelays = { 0, 90, 180, 270 };

    /// <summary>Dawdling: lowest success with no delay (D-09 on the reference route).</summary>
    private const float DawdlingFirst = 0.8f;
    /// <summary>Dawdling: the longest delay costs at least this much against no delay, 20 points (CR-025).</summary>
    private const float DawdlingCost = 0.20f;
    /// <summary>Dawdling: no delay may succeed more than this above the delay before it, 10 points (CR-025).</summary>
    private const float DawdlingSlack = 0.10f;

    /// <summary>The delay at which the gradualness of D-22 is judged (ORDINE M1.6 §6, A4, revision 3): 180 s.</summary>
    private const int GradualnessDelay = 180;

    /// <summary>
    /// How much does dawdling cost (CR-025, D-22)? The reference route, preceded by a
    /// delay spent still and crouched in the den, with the bench seeds.
    /// <para>Without <c>--difficulty</c> and <c>--progression</c> (normal, prologue) it
    /// checks that the cost grows with the delay: at 0 s at least 80 %, at 270 s at least
    /// 20 points less, and no delay more than 10 points above the one before (§4.6.4).
    /// Then it plays the 180 s delay at novice, hard (prologue) and hard at the end of the
    /// game, and checks the gradualness (A4, revision 3): at 180 s novice ≥ normal ≥ hard
    /// in the prologue, 5 points of tolerance per grade, and hard at the end at least 20
    /// points below normal in the prologue.</para>
    /// <para>At another configuration it plays the four delays there and notes only.
    /// It always leaves the game at normal, 0. No reference games.</para>
    /// </summary>
    private static async Task PlayabilityDawdling(ScenarioContext c)
    {
        if (AskedConfig(c) is not { } config) return;
        int runs = Runs();
        var rates = new float[DawdlingDelays.Length];
        await At(config, async () =>
        {
            for (int d = 0; d < DawdlingDelays.Length; d++)
                rates[d] = Rate(await Dawdle(c, config, DawdlingDelays[d], runs));
        });

        if (!config.IsDefault)
        {
            c.Note($"indugio a {config}: solo note; i controlli valgono a {DevDifficulty.Describe(DevDifficulty.Normal, 0f)}");
            return;
        }
        int last = DawdlingDelays.Length - 1;
        c.Check($"dawdling 0 s: succeeds in ≥ {DawdlingFirst:P0} of attempts (CR-025)", rates[0] + RateEpsilon >= DawdlingFirst, $"{rates[0]:P0}");
        c.Check($"dawdling {DawdlingDelays[last]} s: at least 20 points below 0 s (CR-025)", rates[last] <= rates[0] - DawdlingCost + RateEpsilon,
            $"{rates[last]:P0} at {DawdlingDelays[last]} s, {rates[0]:P0} at 0 s");
        var rises = new List<string>();
        for (int d = 1; d < DawdlingDelays.Length; d++)
            if (rates[d] > rates[d - 1] + DawdlingSlack + RateEpsilon)
                rises.Add($"{DawdlingDelays[d]} s {rates[d]:P0} > {DawdlingDelays[d - 1]} s {rates[d - 1]:P0}");
        string all = string.Join(", ", Array.ConvertAll(DawdlingDelays, d => $"{d} s")) + ": " +
                     string.Join(", ", Array.ConvertAll(rates, r => $"{r:P0}"));
        c.Check("dawdling: no delay more than 10 points above the one before (CR-025)", rises.Count == 0,
            rises.Count == 0 ? all : string.Join("; ", rises));

        // A4 (revision 3): the gradualness of D-22, measured on dawdling at 180 s.
        float normal = rates[Array.IndexOf(DawdlingDelays, GradualnessDelay)];
        float novice = 0f, hard = 0f, hardEnd = 0f;
        var novice0 = new BenchConfig("novice", 0f);
        var hard0 = new BenchConfig("hard", 0f);
        var hard1 = new BenchConfig("hard", 1f);
        await At(novice0, async () => novice = Rate(await Dawdle(c, novice0, GradualnessDelay, runs)));
        await At(hard0, async () => hard = Rate(await Dawdle(c, hard0, GradualnessDelay, runs)));
        await At(hard1, async () => hardEnd = Rate(await Dawdle(c, hard1, GradualnessDelay, runs)));

        c.Check($"dawdling {GradualnessDelay} s, prologue: novice ≥ normal, 5 points of tolerance (D-22)", novice + GradeTolerance + RateEpsilon >= normal,
            $"novice {novice:P0}, normal {normal:P0}");
        c.Check($"dawdling {GradualnessDelay} s, prologue: normal ≥ hard, 5 points of tolerance (D-22)", normal + GradeTolerance + RateEpsilon >= hard,
            $"normal {normal:P0}, hard {hard:P0}");
        c.Check($"dawdling {GradualnessDelay} s, end of the game: hard at least 20 points below normal in the prologue (D-22)",
            hardEnd <= normal - EndOfGameDrop + RateEpsilon, $"hard, 1: {hardEnd:P0}; normal, 0: {normal:P0}");
    }

    /// <summary>The reference route after <paramref name="delay"/> seconds in the den, at the active configuration; notes the attempts.</summary>
    private static async Task<List<Attempt>> Dawdle(ScenarioContext c, BenchConfig config, int delay, int runs)
    {
        var attempts = new List<Attempt>();
        for (int i = 0; i < runs; i++)
        {
            attempts.Add(await ReferenceRoute(c, 1000 + i * 7919, delay));
            ReleaseMovement();
            Input.ActionRelease(InputActions.Interact);
        }
        int timedOut = attempts.FindAll(a => !a.Succeeded && a.Story.Contains("tempo scaduto")).Count;
        Report(c, $"dawdling {delay} s{config.Suffix}", attempts, $" (ritardo compreso), tempo scaduto {timedOut}");
        return attempts;
    }

    // ------------------------------------------------------------------ bot

    /// <summary>A minimal player: walks waypoints with the real input, watches the guard and the bell.</summary>
    private sealed class Bot
    {
        public readonly ScenarioContext C;
        public readonly PlayerController Player;
        public readonly Watchman Guard;
        public readonly PrologueLevel Level;
        public double Time;
        public string Phase = "start";
        private readonly List<string> _story = new();

        public Bot(ScenarioContext c)
        {
            C = c;
            Player = c.Player;
            Guard = c.Guard;
            Level = c.Scene as PrologueLevel;
        }

        public bool Caught => Guard.Current == StateKind.Alert;
        public bool Done => Level.DoorOpened;
        public string Story => string.Join(" → ", _story);

        public void Log(string what)
        {
            _story.Add($"{Time:0}s {what}");
        }

        /// <summary>Three physics steps (0.05 s): the bot thinks in simulated time, not in drawn frames.</summary>
        public async Task Tick()
        {
            await C.Frames(3);
            Time += 0.05;
        }

        public bool Near(Vector3 point, float within = 0.45f) => ScenarioContext.Flat(Player.GlobalPosition, point) <= within;

        public void Steer(Vector3 point)
        {
            Vector3 to = point - Player.GlobalPosition;
            to.Y = 0;
            if (to.Length() < 0.2f) ReleaseMovement();
            else PressTowards(to.Normalized());
        }

        /// <summary>Walks the points in order; returns false if caught or out of time.</summary>
        public async Task<bool> Walk(IEnumerable<Vector3> points, double limit, Func<bool> hold = null, Func<bool> creep = null)
        {
            foreach (Vector3 point in points)
            {
                while (!Near(point))
                {
                    if (Caught || Time > limit) return false;
                    if (creep != null) await SetCreeping(creep());
                    if (hold != null && hold()) ReleaseMovement();
                    else Steer(point);
                    await Tick();
                }
            }
            ReleaseMovement();
            return !Caught;
        }

        public async Task<bool> WaitUntil(Func<bool> condition, double limit)
        {
            ReleaseMovement();
            while (!condition())
            {
                if (Caught || Time > limit) return false;
                await Tick();
            }
            return !Caught;
        }

        public async Task SetCreeping(bool creeping)
        {
            if (Player.SneakToggled != creeping) await C.Tap(InputActions.Sneak);
        }

        public Attempt Result(int seed) => new(seed, Done && !Caught, Time,
            Done ? Story : $"{Story} ✗ {(Caught ? $"preso: {Guard.LastVerdict}, sospetto {Guard.Suspicion:0.00}" : "tempo scaduto")} in {Phase} " +
                          $"a ({Player.GlobalPosition.X:0.0}, {Player.GlobalPosition.Z:0.0}), guardia a ({Guard.GlobalPosition.X:0.0}, {Guard.GlobalPosition.Z:0.0}) {Guard.Current}");
    }

    private static async Task<Bot> Begin(ScenarioContext c, int seed)
    {
        await c.Load(Routes.Prologue, seed);
        await c.Frames(12);
        return new Bot(c);
    }

    // ------------------------------------------------------- the reference

    // Prologue landmarks.
    private static readonly Vector3 Den = new(-18.2f, 0, -2.45f);        // dark west end, under the house fronts
    private static readonly Vector3 DoorReach = new(22f, 0, -5.9f);


    private static readonly Vector3 CrateWest = new(0.15f, 0, -2.35f);   // west face of the crate stack, against the house
    private static readonly Vector3 CrateEast = new(2.62f, 0, -2.35f);   // east face, between the crates and the lean-to

    /// <summary>
    /// The committente's route (playtest of 28 November 2026). Out of the dark
    /// west end while the guard walks away east; creep along the dark house
    /// fronts to the crate stack and crouch on its west face, still, against
    /// the wall. The round has to come back west right past the crates: let it
    /// go by, then slip round to the east face while his back is turned, so the
    /// crates stand between you and his glances. Skip the barrels (he checks
    /// them). When he is far enough, walk, not creep, along the house fronts to
    /// the gate, accepting a little noise and light, and pick the lock fast.
    /// </summary>
    private static Task<Attempt> ReferenceRoute(ScenarioContext c, int seed) => ReferenceRoute(c, seed, 0);

    /// <summary>
    /// The reference route, unchanged, preceded by <paramref name="delay"/> seconds spent
    /// still and crouched in the den (CR-025, D-22). The time limit grows with the delay.
    /// </summary>
    private static async Task<Attempt> ReferenceRoute(ScenarioContext c, int seed, double delay)
    {
        Bot b = await Begin(c, seed);
        double limit = 180 + delay;
        await b.SetCreeping(true);
        Vector3 g() => b.Guard.GlobalPosition;
        bool glancing() => b.Guard.Look != LookPhase.None;

        b.Phase = "to the den";
        if (!await b.Walk(new[] { Den }, limit)) return b.Result(seed);

        if (delay > 0)
        {
            b.Phase = "dawdling in the den";
            double until = b.Time + delay;
            if (!await b.WaitUntil(() => b.Time >= until, limit)) return b.Result(seed);
            b.Log($"dopo {delay:0} s di attesa");
        }

        b.Phase = "waiting in the den";
        if (!await b.WaitUntil(() => b.Guard.Current == StateKind.Patrol && b.Guard.Velocity.X > 0.5f && g().X > 2f, limit))
            return b.Result(seed);
        b.Log("la ronda si allontana");

        b.Phase = "to the crates";
        bool hold()
        {
            bool underTorch = b.Player.GlobalPosition.X is > -10.5f and < -3f;
            return glancing() || (underTorch && ScenarioContext.Flat(g(), b.Player.GlobalPosition) < 11f);
        }
        if (!await b.Walk(new[] { new Vector3(-12f, 0, -2.45f), new Vector3(-3f, 0, -2.45f), CrateWest }, limit, hold))
            return b.Result(seed);
        b.Log("acquattato contro la cassa");

        b.Phase = "letting him pass the crates";
        if (!await b.WaitUntil(() => b.Guard.Velocity.X < -0.3f && g().X < CrateWest.X - 1.8f, limit)) return b.Result(seed);

        b.Phase = "round the crates";
        b.Log("passa dall'altra parte della cassa");
        if (!await b.Walk(new[] { new Vector3(0.4f, 0, -1.0f), new Vector3(2.6f, 0, -1.0f), CrateEast }, limit, glancing))
            return b.Result(seed);

        b.Phase = "behind the crates";
        if (!await b.WaitUntil(() => ScenarioContext.Flat(g(), b.Player.GlobalPosition) > 5f && b.Guard.Velocity.X <= 0.3f && !glancing(), limit))
            return b.Result(seed);

        // The dash: no more creeping. Walk while he is near, run once he is far
        // enough that the steps do not reach him; never stop in the light.
        b.Phase = "to the lock";
        b.Log("di corsa verso il cancello");
        await b.SetCreeping(false);
        bool run()
        {
            bool far = ScenarioContext.Flat(g(), b.Player.GlobalPosition) > 10f;
            if (far) Input.ActionPress(InputActions.Run); else Input.ActionRelease(InputActions.Run);
            return false;
        }
        bool ok = await b.Walk(new[] { new Vector3(3.3f, 0, -2.45f), new Vector3(19.4f, 0, -2.45f), new Vector3(22f, 0, -2.4f), DoorReach },
            limit, creep: run);
        Input.ActionRelease(InputActions.Run);
        if (!ok) return b.Result(seed);
        await b.SetCreeping(true);

        b.Phase = "lock";
        b.Log("alla serratura");
        await c.Tap(InputActions.Interact);
        Input.ActionPress(InputActions.Interact);
        await b.WaitUntil(() => b.Done, limit);
        Input.ActionRelease(InputActions.Interact);
        ReleaseMovement();
        return b.Result(seed);
    }

    // ------------------------------------------- the house, D–E (M2.4, S2)

    /// <summary>
    /// S2, A14: the reference route of the house, measured and compared with its
    /// reference games, not judged against D-09 (no careless route can fail
    /// without the maid or guards in the house: M2.8 and M2.5).
    /// </summary>
    private static async Task InteriorPlayabilityReference(ScenarioContext c)
    {
        int runs = Runs();
        var attempts = new List<Attempt>();
        for (int i = 0; i < runs; i++) attempts.Add(await InteriorReferenceRoute(c, 1000 + i * 7919));
        Report(c, "house reference route (D–E)", attempts);
        c.Check("house reference route: every game reaches the dormer (S2, not D-09)", attempts.TrueForAll(a => a.Succeeded),
            $"{attempts.FindAll(a => a.Succeeded).Count}/{runs}");
        GoldenRuns.Verify(c, "interior_reference", attempts.ConvertAll(a => new GoldenRuns.Game(a.Seed, a.Succeeded, a.Seconds, a.Story)));
    }

    /// <summary>
    /// From the "house" section (inside the door, after the lock) to the dormer:
    /// creep to the foot of the stairs and up along the wall (×0.7), look through
    /// the keyhole, take the ledger, then out through the bedchamber's dormer.
    /// The guard in the street goes on with his round the whole time.
    /// </summary>
    private static async Task<Attempt> InteriorReferenceRoute(ScenarioContext c, int seed)
    {
        LevelAttempt.RequestedSection = "house";
        Bot b = await Begin(c, seed);
        double limit = 120;
        var level = b.Level;
        var dormer = level.GetNode<LevelExit>("House/Dormer");
        bool out_ = false;
        dormer.Used += _ => out_ = true;
        Attempt Result() => new(seed, out_ && !b.Caught, b.Time,
            out_ ? b.Story : $"{b.Story} ✗ {(b.Caught ? "preso" : "tempo scaduto")} in {b.Phase} a ({b.Player.GlobalPosition.X:0.0}, {b.Player.GlobalPosition.Y:0.0}, {b.Player.GlobalPosition.Z:0.0})");

        await b.SetCreeping(true);
        b.Phase = "to the stairs";
        if (!await b.Walk(new[] { new Vector3(22.8f, 0, -10.3f), new Vector3(25.3f, 0, -10.1f), new Vector3(26.15f, 0, -10.0f) }, limit)) return Result();
        b.Log("al piede della scala");
        b.Phase = "up along the wall";
        if (!await b.Walk(new[] { new Vector3(26.15f, 0, -14.9f), new Vector3(23.0f, 0, -14.6f), new Vector3(22.0f, 0, -14.5f) }, limit)) return Result();
        b.Log("al buco della serratura");
        b.Phase = "keyhole";
        await c.Tap(InputActions.Interact);
        await b.WaitUntil(() => b.Time > 0 && false, b.Time + 1.5);
        await c.Tap(InputActions.ToggleView);
        b.Phase = "into the study";
        if (!await b.Walk(new[] { new Vector3(22.0f, 0, -12.4f), new Vector3(23.7f, 0, -11.2f), new Vector3(23.7f, 0, -9.8f) }, limit)) return Result();
        b.Log("al registro");
        b.Phase = "ledger";
        await c.Tap(InputActions.Interact);
        await b.WaitUntil(() => !level.MomentPlaying && level.CandleOut, limit);
        b.Log("la testa si gira, la candela si spegne");
        b.Phase = "to the dormer";
        if (!await b.Walk(new[] { new Vector3(23.7f, 0, -11.6f), new Vector3(22.0f, 0, -12.4f), new Vector3(22.0f, 0, -14.6f),
                                  new Vector3(20.0f, 0, -15.0f), new Vector3(18.2f, 0, -15.0f) }, limit)) return Result();
        b.Phase = "dormer";
        await c.Tap(InputActions.Interact);
        await c.Frames(2);
        if (out_) b.Log("fuori dall'abbaino");
        ReleaseMovement();
        return Result();
    }

    // -------------------------------------------------------- the careless

    private static async Task<Attempt> StandInTheStreet(ScenarioContext c, int seed)
    {
        Bot b = await Begin(c, seed);
        b.Phase = "walking to the middle of the street";
        if (await b.Walk(new[] { new Vector3(-6f, 0, 0.2f) }, 60))
        {
            b.Phase = "standing";
            await b.WaitUntil(() => false, 60);
        }
        return b.Result(seed) with { Succeeded = !b.Caught };   // success = never caught in 60 s
    }

    private static async Task<Attempt> WalkStraight(ScenarioContext c, int seed)
    {
        Bot b = await Begin(c, seed);
        b.Phase = "walking down the street";
        if (await b.Walk(new[] { new Vector3(18.5f, 0, 0.4f), new Vector3(22f, 0, -2.2f), DoorReach }, 90))
        {
            await c.Tap(InputActions.Interact);
            Input.ActionPress(InputActions.Interact);
            await b.WaitUntil(() => b.Done, 90);
            Input.ActionRelease(InputActions.Interact);
        }
        return b.Result(seed);
    }

    private static async Task<Attempt> CrouchUnderTorch(ScenarioContext c, int seed)
    {
        Bot b = await Begin(c, seed);
        await b.SetCreeping(true);
        b.Phase = "creeping to the torch";
        if (await b.Walk(new[] { new Vector3(-3f, 0, -2.45f), new Vector3(0.2f, 0, -1.0f), new Vector3(8f, 0, -1.9f) }, 60))
        {
            b.Phase = "crouched under the torch";
            await b.WaitUntil(() => false, 60);
        }
        return b.Result(seed) with { Succeeded = !b.Caught };
    }
}

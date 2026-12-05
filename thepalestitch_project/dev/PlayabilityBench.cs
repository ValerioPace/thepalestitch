using System;
using System.Collections.Generic;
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
/// (the D-09 sample) with <c>--scenario=playability</c> for the full measure.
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

    private static async Task Measure(ScenarioContext c, string key, string label, Func<ScenarioContext, int, Task<Attempt>> route, bool expectSuccess)
    {
        int runs = Runs();
        var attempts = new List<Attempt>();
        for (int i = 0; i < runs; i++)
        {
            int seed = 1000 + i * 7919;
            attempts.Add(await route(c, seed));
            ReleaseMovement();
            Input.ActionRelease(InputActions.Interact);
        }

        int ok = attempts.FindAll(a => a.Succeeded).Count;
        float rate = ok / (float)runs;
        double mean = 0;
        foreach (Attempt a in attempts) if (a.Succeeded) mean += a.Seconds;
        mean = ok > 0 ? mean / ok : 0;
        c.Note($"{label}: {ok}/{runs} riusciti ({rate:P0}), tempo medio di riuscita {mean:0.0} s");
        foreach (Attempt a in attempts)
            c.Note($"  seme {a.Seed}: {(a.Succeeded ? "riuscito" : "fallito")} in {a.Seconds:0.0} s — {a.Story}");

        if (expectSuccess)
            c.Check($"{label}: succeeds in ≥ {ReferenceTarget:P0} of attempts (D-09)", rate >= ReferenceTarget, $"{ok}/{runs}");
        else
            c.Check($"{label}: succeeds in ≤ {CarelessCeiling:P0} of attempts (D-09)", rate <= CarelessCeiling, $"{ok}/{runs}");

        GoldenRuns.Verify(c, key, attempts.ConvertAll(a => new GoldenRuns.Game(a.Seed, a.Succeeded, a.Seconds, a.Story)));
    }

    /// <summary>Delays, in seconds, spent still in the den before the reference route (CR-025, D-22).</summary>
    private static readonly int[] DawdlingDelays = { 0, 90, 180, 270 };

    /// <summary>
    /// How much does dawdling cost? The reference route, preceded by a delay spent still and
    /// crouched in the den, with the bench seeds. Notes only for now: no check, no reference
    /// games (the checks come with the alert levels).
    /// </summary>
    private static async Task PlayabilityDawdling(ScenarioContext c)
    {
        int runs = Runs();
        foreach (int delay in DawdlingDelays)
        {
            var attempts = new List<Attempt>();
            for (int i = 0; i < runs; i++)
            {
                attempts.Add(await ReferenceRoute(c, 1000 + i * 7919, delay));
                ReleaseMovement();
                Input.ActionRelease(InputActions.Interact);
            }

            int ok = attempts.FindAll(a => a.Succeeded).Count;
            double mean = 0;
            foreach (Attempt a in attempts) if (a.Succeeded) mean += a.Seconds;
            mean = ok > 0 ? mean / ok : 0;
            c.Note($"dawdling {delay} s: {ok}/{runs} riusciti ({ok / (float)runs:P0}), tempo medio di riuscita {mean:0.0} s (ritardo compreso)");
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
            foreach (var cause in causes) c.Note($"  {cause.Value} × {cause.Key}");
            foreach (Attempt a in attempts)
                c.Note($"  seme {a.Seed}: {(a.Succeeded ? "riuscito" : "fallito")} in {a.Seconds:0.0} s — {a.Story}");
        }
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

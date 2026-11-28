using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.AI;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.World;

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

    private const float ReferenceTarget = 0.8f;   // D-09, to be reached by the tuning task T-2.5
    private const float ReferenceFloor = 0.3f;    // until then: "not impossible" is enforced, the target is reported
    private const float CarelessCeiling = 0.1f;   // D-09

    private static int Runs()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--runs=") && int.TryParse(arg[7..], out int n)) return Math.Max(1, n);
        return 10;
    }

    private static async Task PlayabilityReference(ScenarioContext c) =>
        await Measure(c, "reference route", ReferenceRoute, expectSuccess: true);

    private static async Task PlayabilityStandingNearGuard(ScenarioContext c) =>
        await Measure(c, "careless: standing in the street near the round", StandInTheStreet, expectSuccess: false);

    private static async Task PlayabilityWalkingStraight(ScenarioContext c) =>
        await Measure(c, "careless: walking straight to the door", WalkStraight, expectSuccess: false);

    private static async Task PlayabilityDawdlingInLight(ScenarioContext c) =>
        await Measure(c, "careless: crouched under the street torch", CrouchUnderTorch, expectSuccess: false);

    private static async Task Measure(ScenarioContext c, string label, Func<ScenarioContext, int, Task<Attempt>> route, bool expectSuccess)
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
        {
            c.Check($"{label}: not impossible, succeeds in ≥ {ReferenceFloor:P0} of attempts", rate >= ReferenceFloor, $"{ok}/{runs}");
            c.Note($"{label}: obiettivo D-09 ≥ {ReferenceTarget:P0} {(rate >= ReferenceTarget ? "raggiunto" : "NON ancora raggiunto (taratura T-2.5)")}");
        }
        else
            c.Check($"{label}: succeeds in ≤ {CarelessCeiling:P0} of attempts (D-09)", rate <= CarelessCeiling, $"{ok}/{runs}");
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

        public bool Caught => Guard.Current == Watchman.State.Alert;
        public bool Done => Level.DoorOpened;
        public string Story => string.Join(" → ", _story);

        public void Log(string what)
        {
            _story.Add($"{Time:0}s {what}");
        }

        public async Task Tick()
        {
            await C.Wait(0.05);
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
        await c.Load(SceneRouter.Prologue, seed);
        await c.Wait(0.2);
        return new Bot(c);
    }

    // ------------------------------------------------------- the reference

    // Prologue landmarks.
    private static readonly Vector3 Den = new(-18.2f, 0, -2.45f);        // dark west end, under the house fronts
    private static readonly Vector3 DoorReach = new(22f, 0, -5.9f);


    private static readonly Vector3 BehindBarrels = new(11.75f, 0, 2.55f);   // west side of the barrels, off the round

    /// <summary>
    /// The careful route: wait in the dark at the west end while the round
    /// comes west; when the guard turns east along the south side, follow his
    /// back (walking while far, creeping within 9 m), never closer than 6 m
    /// while he walks east; when he turns north at the east corner, crouch
    /// behind the barrels, still, and let him walk the north side back west;
    /// then go east behind his back, through the gate, and pick the lock.
    /// </summary>
    private static async Task<Attempt> ReferenceRoute(ScenarioContext c, int seed)
    {
        Bot b = await Begin(c, seed);
        const double limit = 180;
        await b.SetCreeping(true);

        b.Phase = "to the den";
        if (!await b.Walk(new[] { Den }, limit)) return b.Result(seed);

        b.Phase = "waiting in the den";
        if (!await b.WaitUntil(() => b.Guard.Current == Watchman.State.Patrol && b.Guard.Velocity.X > 0.5f
                                     && b.Guard.GlobalPosition.X is > -3.5f and < 0f, limit)) return b.Result(seed);
        b.Log("la ronda gira a est");

        b.Phase = "following";
        // Keep 6 m behind him (5 m once he stands at the corner); freeze while he glances;
        // under the alley torch keep out of face-recognition range.
        bool keepBack()
        {
            float gap = b.Guard.GlobalPosition.X - b.Player.GlobalPosition.X;
            bool atCorner = b.Guard.GlobalPosition.X > 13.5f && b.Guard.Look == Watchman.LookPhase.None;
            bool underTorch = b.Player.GlobalPosition.X is > -10.5f and < -3f;
            return b.Guard.Look != Watchman.LookPhase.None || gap < (underTorch ? 11f : atCorner ? 4.8f : 6f);
        }
        bool creep() => ScenarioContext.Flat(b.Guard.GlobalPosition, b.Player.GlobalPosition) < 9f;
        if (!await b.Walk(new[] { new Vector3(-12f, 0, -2.45f), new Vector3(-3f, 0, -2.45f), new Vector3(0.2f, 0, -1.0f),
                                  new Vector3(4f, 0, 2.8f), new Vector3(9.6f, 0, 2.8f) },
                limit, keepBack, creep)) return b.Result(seed);
        await b.SetCreeping(true);

        b.Phase = "waiting for the turn";
        if (!await b.WaitUntil(() => b.Guard.GlobalPosition.X > 14f && b.Guard.GlobalPosition.Z < 0.9f, limit)) return b.Result(seed);

        b.Phase = "behind the barrels";
        b.Log("dietro i barili");
        if (!await b.Walk(new[] { BehindBarrels }, limit)) return b.Result(seed);
        if (!await b.WaitUntil(() => b.Guard.Velocity.X < -0.3f && b.Guard.GlobalPosition.X < BehindBarrels.X - 1f, limit)) return b.Result(seed);

        b.Phase = "east behind his back";
        b.Log("la ronda torna a ovest");
        if (!await b.Walk(new[] { new Vector3(12.2f, 0, 1.6f), new Vector3(15.6f, 0, 1.5f), new Vector3(18.6f, 0, 0.4f),
                                  new Vector3(22f, 0, -2.2f), DoorReach }, limit,
                hold: () => b.Guard.Look != Watchman.LookPhase.None)) return b.Result(seed);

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

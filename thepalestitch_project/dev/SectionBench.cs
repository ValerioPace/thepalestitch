using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;

namespace ThePaleStitch.Dev;

/// <summary>
/// The bench by sections (M2.5, exit criterion of M2, Roadmap §4): a route is a
/// pair (section, bot). The street starts from the normal load and keeps the
/// routes of <c>PlayabilityBench.cs</c> as they are; the house D–E starts
/// from <c>LoadAtSection("house", 0)</c> and ends at the start of the "trap"
/// section (end of moment E, S3); the trap F starts from
/// <c>LoadAtSection("trap", 1)</c> and ends at the dormer. The sections do not
/// overlap. <c>playability_sections</c> prints one table per section, with D-09
/// judged for F; each judged route of D–E and F has its own scenario and reference games.
/// Revision 4 of M2.5: F is a scene of tension, the right move is to get out
/// quickly; its reference forces the shutter as soon as the guards are in, the
/// careless ones stay in the study or force with a guard in the chamber, and the
/// cautious route of revisions 2–3 is only an informative row, not judged.
/// Seeds 1000 + i × 7919, <c>--runs</c> and <c>--difficulty</c> as the bench of the street.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Seconds a route of the trap may last (S3: the careless one that stays is caught within it).</summary>
    private const double TrapLimit = 150;

    /// <summary>Seconds the reference waits after the guards are in before it moves (S3).</summary>
    private const double TrapAfterArrival = 3;

    // Landmarks of the house (plan of M2.4, Guide §23).
    private static readonly Vector3 TrapStudyCorner = new(24.4f, 3f, -12.4f);   // dark corner of the study, away from the door and the desk
    private static readonly Vector3 TrapStudyDoorIn = new(22.0f, 3f, -12.4f);
    private static readonly Vector3 TrapCorridorWall = new(22.0f, 3f, -15.0f);  // along the north wall of the corridor
    private static readonly Vector3 TrapChamberDoor = new(20.0f, 3f, -15.0f);
    private static readonly Vector3 TrapDormer = new(18.2f, 3f, -15.0f);

    // ------------------------------------------------------------ routes, by section

    private sealed record SectionRoute(string Section, string Key, string Label, Func<ScenarioContext, int, Task<Attempt>> Play, bool Reference, bool Judged = true);

    /// <summary>Every route of the bench, section by section, in the order of play.</summary>
    private static readonly SectionRoute[] SectionRoutes =
    {
        new("street", "reference", "reference route", ReferenceRoute, true),
        new("street", "careless_standing", "careless: standing in the street near the round", StandInTheStreet, false),
        new("street", "careless_walking", "careless: walking straight to the door", WalkStraight, false),
        new("street", "careless_torch", "careless: crouched under the street torch", CrouchUnderTorch, false),
        new("house", "interior_reference", "house reference route (D–E)", InteriorReferenceRoute, true),
        new("trap", "trap_reference", "trap reference route (F): runs to the dormer and forces it at once", TrapReferenceRoute, true),
        new("trap", "trap_careless_stays", "trap careless: stays crouched in the study", TrapCarelessStays, false),
        new("trap", "trap_careless_in_sight", "trap careless: forces the shutter with a guard in the chamber", TrapCarelessInSight, false),
        new("trap", "trap_cautious", "trap cautious route (informative, not judged)", TrapCautiousRoute, true, Judged: false),
    };

    // ------------------------------------------------------------ scenarios

    private static Task TrapReference(ScenarioContext c) =>
        Measure(c, "trap_reference", "trap reference route (F): runs to the dormer and forces it at once", TrapReferenceRoute, expectSuccess: true);

    private static Task TrapCarelessStaysScenario(ScenarioContext c) =>
        Measure(c, "trap_careless_stays", "trap careless: stays crouched in the study", TrapCarelessStays, expectSuccess: false);

    private static Task TrapCarelessInSightScenario(ScenarioContext c) =>
        Measure(c, "trap_careless_in_sight", "trap careless: forces the shutter with a guard in the chamber", TrapCarelessInSight, expectSuccess: false);

    /// <summary>
    /// S2 of M2.4, A14; S3 of M2.5: the reference route of the house, from the
    /// "house" section to the start of the "trap" section (end of moment E).
    /// Measured and compared with its reference games, not judged against D-09
    /// (no careless route can fail before the maid, M2.8).
    /// </summary>
    private static async Task InteriorPlayabilityReference(ScenarioContext c)
    {
        int runs = Runs();
        var attempts = await Play(c, InteriorReferenceRoute, runs);
        Report(c, "house reference route (D–E)", attempts);
        c.Check("house reference route: every game reaches the end of moment E (S2, not D-09)", attempts.TrueForAll(a => a.Succeeded),
            $"{attempts.FindAll(a => a.Succeeded).Count}/{runs}");
        GoldenRuns.Verify(c, "interior_reference", attempts.ConvertAll(a => new GoldenRuns.Game(a.Seed, a.Succeeded, a.Seconds, a.Story)));
    }

    /// <summary>
    /// The bench by sections: every route of every section at the asked
    /// configuration, a table per section (successes, mean time, causes), and
    /// D-09 judged on the trap (reference ≥ 80 % at normal in the prologue, every
    /// careless ≤ 10 % at every grade). The reference games are compared by the
    /// scenarios of the single routes, not here.
    /// </summary>
    private static async Task PlayabilitySections(ScenarioContext c)
    {
        if (AskedConfig(c) is not { } config) return;
        int runs = Runs();
        var results = new List<(SectionRoute Route, List<Attempt> Attempts)>();
        await At(config, async () =>
        {
            foreach (SectionRoute route in SectionRoutes)
                results.Add((route, await Play(c, route.Play, runs)));
        });

        foreach (string section in new[] { "street", "house", "trap" })
        {
            c.Note($"| sezione {section} ({config}, {runs} semi) | riusciti | tempo medio | cause |");
            c.Note("|---|---|---|---|");
            foreach (var (route, attempts) in results.Where(r => r.Route.Section == section))
            {
                int ok = attempts.FindAll(a => a.Succeeded).Count;
                double mean = ok > 0 ? attempts.Where(a => a.Succeeded).Average(a => a.Seconds) : 0;
                string causes = string.Join("; ", Causes(attempts).Select(kv => $"{kv.Value} × {kv.Key}"));
                string key = route.Judged ? route.Key : $"{route.Key} (informativo)";
                c.Note($"| {key} | {ok}/{attempts.Count} ({Rate(attempts):P0}) | {mean:0.0} s | {causes} |");
            }
        }
        foreach (var (route, attempts) in results.Where(r => r.Route.Section == "trap" && r.Route.Judged))
        {
            int ok = attempts.FindAll(a => a.Succeeded).Count;
            if (route.Reference && config.IsDefault)
                c.Check($"F {route.Key}: succeeds in ≥ {ReferenceTarget:P0} of attempts (D-09)", Rate(attempts) >= ReferenceTarget, $"{ok}/{runs}");
            if (!route.Reference)
                c.Check($"F {route.Key}: succeeds in ≤ {CarelessCeiling:P0} of attempts (D-09){config.Suffix}", Rate(attempts) <= CarelessCeiling, $"{ok}/{runs}");
        }
    }

    // ------------------------------------------------------------ the house, D–E

    /// <summary>
    /// From the "house" section (inside the door, after the lock) to the end of
    /// moment E: creep to the foot of the stairs and up along the wall (×0.7),
    /// look through the keyhole, take the ledger and watch the head turn. It
    /// ends when the "trap" section starts (S3): the trap is the next section.
    /// The guard in the street goes on with his round the whole time.
    /// </summary>
    private static async Task<Attempt> InteriorReferenceRoute(ScenarioContext c, int seed)
    {
        LevelAttempt.RequestedSection = "house";
        return await UpToTheTrap(c, await Begin(c, seed), seed, 120);
    }

    /// <summary>The way of <see cref="InteriorReferenceRoute"/> from wherever <paramref name="b"/> stands in the storeroom.</summary>
    private static async Task<Attempt> UpToTheTrap(ScenarioContext c, Bot b, int seed, double limit)
    {
        var level = b.Level;
        var attempt = level.GetNode<LevelAttempt>("Attempt");
        bool trap = false;
        attempt.SectionStarted += id => trap |= id == "trap";
        Attempt Result() => new(seed, trap && !b.Caught, b.Time,
            trap ? b.Story : $"{b.Story} ✗ {(b.Caught ? "preso" : "tempo scaduto")} in {b.Phase} a ({b.Player.GlobalPosition.X:0.0}, {b.Player.GlobalPosition.Y:0.0}, {b.Player.GlobalPosition.Z:0.0})");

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
        if (trap) b.Log("la testa si gira, la candela si spegne: comincia la trappola");
        ReleaseMovement();
        return Result();
    }

    // ------------------------------------------------------------ the trap, F

    /// <summary>A bot of the trap: caught by any guard (the attempt is over), out through the dormer.</summary>
    private sealed class TrapBot
    {
        public readonly Bot B;
        public readonly LevelAttempt Attempt;
        public readonly TimedArrival Arrival;
        public readonly SceneTree Tree;
        public bool Out;
        public double ArrivedAt = -1;

        public TrapBot(Bot b)
        {
            B = b;
            Attempt = b.Level.GetNode<LevelAttempt>("Attempt");
            Arrival = b.Level.GetNode<TimedArrival>("Trap/Arrival");
            Tree = b.C.Tree;
            b.Level.GetNode<LevelExit>("House/Dormer").Used += _ => Out = true;
        }

        public bool Caught => Attempt.Over && !Out;

        public IEnumerable<Watchman> Guards =>
            Tree.GetNodesInGroup(Watchman.Group).OfType<Watchman>().Where(g => g.Name.ToString().StartsWith("TrapGuard"));

        /// <summary>A lantern of the trap in the stairwell (x 24.5…27, z −14.5…−10, any height) or on the landing by it.</summary>
        public bool LanternInTheStairwell => Guards.Any(g =>
        {
            Vector3 p = g.GlobalPosition;
            return p.X > 24.5f && p.X < 27f && p.Z > -14.5f && p.Z < -10f;
        });

        public async Task Tick()
        {
            await B.Tick();
            if (ArrivedAt < 0 && Arrival.HasArrived) ArrivedAt = B.Time;
        }

        public async Task<bool> Walk(IEnumerable<Vector3> points, double limit)
        {
            foreach (Vector3 point in points)
            {
                while (!B.Near(point))
                {
                    if (Caught || B.Time > limit) return false;
                    B.Steer(point);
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
                if (Caught || B.Time > limit) return false;
                await Tick();
            }
            return !Caught;
        }

        public LockInteraction Shutter => B.Level.GetNode<LockInteraction>("House/DormerForce");

        /// <summary>No guard of the trap on the first floor or in the stairwell: forcing now is not heard from close by.</summary>
        public bool Quiet => !LanternInTheStairwell && !Guards.Any(g => g.GlobalPosition.Y > 1.5f);

        /// <summary>
        /// Forces the dormer shutter (revision 2), holding the interact action;
        /// lets go (move back) as soon as <paramref name="letGo"/> says so.
        /// True once it gives; false if caught, out of time or let go.
        /// </summary>
        public async Task<bool> Force(double limit, Func<bool> letGo = null)
        {
            B.Phase = "forcing the shutter";
            ReleaseMovement();
            await B.C.Tap(InputActions.Interact);
            Input.ActionPress(InputActions.Interact);
            while (!Shutter.IsOpen)
            {
                if (Caught || B.Time > limit || (letGo != null && letGo()))
                {
                    Input.ActionRelease(InputActions.Interact);
                    if (!Caught) await B.C.Tap(InputActions.MoveBack);
                    return false;
                }
                await Tick();
            }
            Input.ActionRelease(InputActions.Interact);
            B.Log("l'imposta cede");
            return !Caught;
        }

        public async Task<bool> Leave(double limit)
        {
            B.Phase = "dormer";
            await B.C.Tap(InputActions.Interact);
            await B.C.Frames(2);
            if (Out) B.Log("fuori dall'abbaino");
            ReleaseMovement();
            return Out;
        }

        public Attempt Result(int seed)
        {
            string guards = string.Join(", ", Guards.Select(g => $"{g.Name} ({g.GlobalPosition.X:0.0}, {g.GlobalPosition.Y:0.0}, {g.GlobalPosition.Z:0.0}) {g.Current}"));
            Watchman by = Guards.FirstOrDefault(g => g.Current == StateKind.Alert) ?? (B.Guard.Current == StateKind.Alert ? B.Guard : null);
            return new(seed, Out, B.Time,
                Out ? B.Story : $"{B.Story} ✗ {(Caught ? $"preso: {by?.Name} {by?.LastVerdict}" : "tempo scaduto")} in {B.Phase} " +
                                $"a ({B.Player.GlobalPosition.X:0.0}, {B.Player.GlobalPosition.Y:0.0}, {B.Player.GlobalPosition.Z:0.0}); {guards}");
        }
    }

    /// <summary>Loads the prologue at the "trap" section with <paramref name="seed"/>, as a restart from its checkpoint.</summary>
    private static async Task<TrapBot> BeginTrap(ScenarioContext c, int seed)
    {
        await c.LoadAtSection(Routes.Prologue, "trap", 1, seed);
        await c.Frames(12);
        return new TrapBot(new Bot(c));
    }

    /// <summary>Where the reference hides in the chamber while a guard is up: between the bed and the east wall, in the dark.</summary>
    private static readonly Vector3 TrapChamberHide = new(20.0f, 3f, -9.3f);

    /// <summary>
    /// Revisions 2–3, the cautious route of F (out of the judged bench since
    /// revision 4, an informative row of <c>playability_sections</c>): crouched in the dark corner of the study
    /// until both guards are in (arrival + 3 s); along the north wall of the
    /// corridor to the chamber as soon as no guard is upstairs or in the
    /// stairwell; it forces the shutter only while that holds, and when a guard
    /// comes up it lets go and hides between the bed and the wall until the
    /// floor is quiet again; out of the dormer once the shutter gives.
    /// </summary>
    private static async Task<Attempt> TrapCautiousRoute(ScenarioContext c, int seed)
    {
        TrapBot t = await BeginTrap(c, seed);
        Bot b = t.B;
        await b.SetCreeping(true);
        b.Phase = "into the dark corner";
        if (!await t.Walk(new[] { TrapStudyCorner }, TrapLimit)) return t.Result(seed);
        b.Phase = "waiting for the guards";
        if (!await t.WaitUntil(() => t.ArrivedAt >= 0 && b.Time >= t.ArrivedAt + TrapAfterArrival, TrapLimit)) return t.Result(seed);
        b.Log("le guardie sono entrate");
        b.Phase = "waiting for a quiet floor";
        if (!await t.WaitUntil(() => t.Quiet, TrapLimit)) return t.Result(seed);
        b.Phase = "along the corridor";
        if (!await t.Walk(new[] { TrapStudyDoorIn, new Vector3(22.0f, 3f, -14.0f), TrapCorridorWall, TrapChamberDoor, TrapDormer }, TrapLimit)) return t.Result(seed);
        b.Log("all'imposta");
        while (!t.Shutter.IsOpen)
        {
            if (await t.Force(TrapLimit, () => !t.Quiet)) break;
            if (t.Caught || b.Time > TrapLimit) return t.Result(seed);
            b.Log("una guardia sale: si nasconde");
            b.Phase = "hiding in the chamber";
            if (!await t.Walk(new[] { TrapChamberHide }, TrapLimit)) return t.Result(seed);
            if (!await t.WaitUntil(() => t.Quiet, TrapLimit)) return t.Result(seed);
            b.Phase = "back to the shutter";
            if (!await t.Walk(new[] { TrapDormer }, TrapLimit)) return t.Result(seed);
        }
        await t.Leave(TrapLimit);
        return t.Result(seed);
    }

    /// <summary>S3, careless: stays crouched in the study, where the hunt comes; succeeds only if still free at 150 s.</summary>
    private static async Task<Attempt> TrapCarelessStays(ScenarioContext c, int seed)
    {
        TrapBot t = await BeginTrap(c, seed);
        Bot b = t.B;
        await b.SetCreeping(true);
        b.Phase = "crouched in the study";
        await t.WaitUntil(() => false, TrapLimit);
        if (!t.Caught)
        {
            // Free at the limit: the careless route got away with it.
            t.Out = true;
            b.Log("ancora libero a 150 s");
        }
        return t.Result(seed);
    }

    /// <summary>
    /// Revision 4, the reference of F (the careless route of revisions 2–3): as
    /// the guards come in, runs upright straight down the corridor to the dormer
    /// and forces the shutter at once, whoever hears. F is a scene of tension:
    /// getting out quickly is the right move.
    /// </summary>
    private static async Task<Attempt> TrapReferenceRoute(ScenarioContext c, int seed)
    {
        TrapBot t = await BeginTrap(c, seed);
        Bot b = t.B;
        b.Phase = "waiting in the study";
        if (!await t.WaitUntil(() => t.ArrivedAt >= 0, TrapLimit)) return t.Result(seed);
        b.Log("le guardie entrano: corre");
        b.Phase = "running down the corridor";
        Input.ActionPress(InputActions.Run);
        bool ok = await t.Walk(new[] { TrapStudyDoorIn, new Vector3(22.0f, 3f, -14.0f), TrapCorridorWall, TrapChamberDoor, TrapDormer }, TrapLimit);
        Input.ActionRelease(InputActions.Run);
        if (ok && await t.Force(TrapLimit)) await t.Leave(TrapLimit);
        return t.Result(seed);
    }

    /// <summary>A guard of the trap upstairs inside the chamber (room box x 17.5…20.5, z −15.5…−8.5).</summary>
    private static bool GuardInTheChamber(TrapBot t) => t.Guards.Any(g =>
    {
        Vector3 p = g.GlobalPosition;
        return p.Y > 1.5f && p.X > 17.5f && p.X < 20.5f && p.Z > -15.5f && p.Z < -8.5f;
    });

    /// <summary>
    /// Revision 4, careless: as the guards come in, creeps to the dormer and
    /// waits crouched by the shutter; it starts forcing only when a guard of the
    /// trap is in the chamber with it, and keeps forcing whoever sees. Free at
    /// 150 s without a guard ever in the chamber: a time-out (the situation of
    /// the route did not happen), reported as a cause.
    /// </summary>
    private static async Task<Attempt> TrapCarelessInSight(ScenarioContext c, int seed)
    {
        TrapBot t = await BeginTrap(c, seed);
        Bot b = t.B;
        await b.SetCreeping(true);
        b.Phase = "waiting in the study";
        if (!await t.WaitUntil(() => t.ArrivedAt >= 0, TrapLimit)) return t.Result(seed);
        b.Log("le guardie entrano: va all'imposta");
        b.Phase = "to the shutter";
        if (!await t.Walk(new[] { TrapStudyDoorIn, new Vector3(22.0f, 3f, -14.0f), TrapCorridorWall, TrapChamberDoor, TrapDormer }, TrapLimit)) return t.Result(seed);
        b.Phase = "waiting for a guard in the chamber";
        if (!await t.WaitUntil(() => GuardInTheChamber(t), TrapLimit)) return t.Result(seed);
        b.Log("una guardia nella camera: forza");
        if (await t.Force(TrapLimit)) await t.Leave(TrapLimit);
        return t.Result(seed);
    }
}

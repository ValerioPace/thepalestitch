using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// The bench of M2.24 (D-64): the trap that really closes. Who forces the
/// shutter at once gets away; who forces it with a guard in the next room is
/// taken; who has lost time may hide and finish the work once they have gone by;
/// who stands there is taken. And, in the house before it, who runs (left unmeasured by M2.23).
/// Seeds 1000 + i × 7919; <c>--runs</c>, <c>--trade=</c>.
/// </summary>
public static partial class Scenarios
{
    /// <summary>From the study to the shutter.</summary>
    private static readonly Vector3[] TrapToTheShutter = { TrapStudyDoorIn, new(22.0f, 3f, -14.0f), TrapCorridorWall, TrapChamberDoor, TrapDormer };

    /// <summary>Hiding in the chamber: between the bed and the east wall; behind the chest, on the side of the bed.</summary>
    private static readonly Vector3 BehindTheBed = new(20.0f, 3f, -9.0f), BehindTheChest = new(20.05f, 3f, -11.1f);

    /// <summary>Seconds within which who stands there is taken (A5).</summary>
    private const double TrapStandsLimit = 45;

    private static bool Upstairs(Watchman g) => g.GlobalPosition.Y > 1.5f;
    private static bool InTheChamber(Watchman g) => Upstairs(g) && g.GlobalPosition.X < 20.75f;

    /// <summary>A2: straight to the shutter, running, from the first second.</summary>
    private static async Task<Attempt> TrapAtOnce(ScenarioContext c, int seed)
    {
        TrapBot t = await BeginTrap(c, seed);
        // As late as a man who has just seen a dead face turn: a second, or two.
        if (!await t.WaitUntil(() => t.B.Time >= 1.0 + new Random(seed).NextDouble(), TrapLimit)) return t.Result(seed);
        t.B.Phase = "running to the shutter";
        Input.ActionPress(InputActions.Run);
        bool ok = await t.Walk(TrapToTheShutter, TrapLimit);
        Input.ActionRelease(InputActions.Run);
        if (ok && await t.Force(TrapLimit)) await t.Leave(TrapLimit);
        return t.Result(seed);
    }

    /// <summary>A3: crouched by the shutter, he begins to force it when a guard is upstairs and not yet in the chamber, and does not let go.</summary>
    private static async Task<Attempt> TrapNextDoor(ScenarioContext c, int seed)
    {
        TrapBot t = await BeginTrap(c, seed);
        await t.B.SetCreeping(true);
        t.B.Phase = "to the shutter";
        if (!await t.Walk(TrapToTheShutter, TrapLimit)) return t.Result(seed);
        t.B.Phase = "waiting for a guard next door";
        if (!await t.WaitUntil(() => t.Guards.Any(g => Upstairs(g) && !InTheChamber(g) && g.GlobalPosition.X < 24.5f), TrapLimit)) return t.Result(seed);
        t.B.Log("una guardia nella stanza accanto: forza");
        if (await t.Force(TrapLimit)) await t.Leave(TrapLimit);
        return t.Result(seed);
    }

    /// <summary>
    /// A4: he wanders for 25 s between the study and the corridor, creeping; then hides in the
    /// chamber, behind the bed or the chest by the seed; when both have looked
    /// into the chamber and gone, he waits a moment and finishes the shutter, letting go if one comes back.
    /// </summary>
    private static async Task<Attempt> TrapWanders(ScenarioContext c, int seed)
    {
        TrapBot t = await BeginTrap(c, seed);
        Bot b = t.B;
        var hand = new Random(unchecked(seed * 31 + 5));
        await b.SetCreeping(true);
        b.Phase = "wandering";
        Vector3[] about = { TrapStudyCorner, TrapStudyDoorIn, new(22.0f, 3f, -14.0f), new(23.6f, 3f, -14.6f), TrapCorridorWall };
        double wanders = 23 + hand.NextDouble() * 4;
        while (b.Time < wanders)
            if (!await t.Walk(new[] { about[hand.Next(about.Length)] }, TrapLimit)) return t.Result(seed);
        bool bed = hand.Next(2) == 0;
        b.Log(bed ? "si nasconde dietro il letto" : "si nasconde dietro la cassa");
        b.Phase = "to the hiding place";
        await b.SetCreeping(false);   // he has heard the door: on his feet, not running
        if (!await t.Walk(new[] { TrapStudyDoorIn, new Vector3(22.0f, 3f, -14.0f), TrapCorridorWall, TrapChamberDoor, new Vector3(19.3f, 3f, -13.2f), new(19.4f, 3f, -11.0f), bed ? BehindTheBed : BehindTheChest }, TrapLimit)) return t.Result(seed);
        await b.SetCreeping(true);
        double patience = 1.0 + hand.NextDouble() * 2;
        while (!t.Shutter.IsOpen)
        {
            b.Phase = "hidden";
            bool looked = false;
            double clear = -1;
            if (!await t.WaitUntil(() =>
            {
                bool inside = t.Guards.Any(InTheChamber);
                looked |= inside;
                if (inside || !looked) clear = -1;
                else if (clear < 0) clear = b.Time;
                return clear >= 0 && b.Time >= clear + patience;
            }, TrapLimit)) return t.Result(seed);
            b.Phase = "to the shutter";
            b.Log("sono passati: all'imposta");
            if (!await t.Walk(new[] { new Vector3(19.4f, 3f, -11.0f), new(19.3f, 3f, -13.2f), TrapDormer }, TrapLimit)) return t.Result(seed);
            if (await t.Force(TrapLimit, () => t.Guards.Any(InTheChamber))) break;
            if (t.Caught || b.Time > TrapLimit) return t.Result(seed);
            b.Log("ne torna una: si nasconde di nuovo");
            if (!await t.Walk(new[] { new Vector3(19.3f, 3f, -13.2f), new(19.4f, 3f, -11.0f), bed ? BehindTheBed : BehindTheChest }, TrapLimit)) return t.Result(seed);
        }
        await t.Leave(TrapLimit);
        return t.Result(seed);
    }

    /// <summary>A5: he stands where the trap found him. A success is being free after 45 s.</summary>
    private static async Task<Attempt> TrapStands(ScenarioContext c, int seed)
    {
        TrapBot t = await BeginTrap(c, seed);
        t.B.Phase = "standing";
        await t.WaitUntil(() => false, TrapStandsLimit);
        if (!t.Caught) { t.Out = true; t.B.Log("ancora libero a 45 s"); }
        return t.Result(seed);
    }

    /// <summary>The house, running: straight to the stairs, up the middle and to the ledger, without a look through the keyhole.</summary>
    private static async Task<Attempt> HouseRunner(ScenarioContext c, int seed)
    {
        await c.SettleRouter();
        LevelAttempt.RequestedSection = "house";
        Bot b = await Begin(c, seed);
        var level = b.Level;
        bool trap = false;
        level.GetNode<LevelAttempt>("Attempt").SectionStarted += id => trap |= id == "trap";
        var hand = new Random(unchecked(seed * 31 + 9));
        await b.WaitUntil(() => b.Time >= hand.NextDouble() * 3, 5);
        float lane = 25.6f + (float)(hand.NextDouble() * 0.3 - 0.15);
        Input.ActionPress(InputActions.Run);
        b.Phase = "running";
        try
        {
            bool ok = await b.Walk(new[] { new Vector3(22.8f, 0, -10.3f), new(lane, 0, -10.0f), new(lane, 0, -14.9f), new(23.0f, 0, -14.6f), new(22.0f, 0, -14.5f) }, 60);
            if (ok)
            {
                // The door opens after a look through the keyhole: he gives it the least he can.
                await c.Tap(InputActions.Interact);
                await b.WaitUntil(() => false, b.Time + 0.3);
                await c.Tap(InputActions.ToggleView);
                ok = !b.Caught && await b.Walk(new[] { new Vector3(22.0f, 0, -12.4f), new(23.7f, 0, -11.2f), new(23.7f, 0, -9.8f) }, 60);
            }
            if (ok)
            {
                await c.Tap(InputActions.Interact);
                await b.WaitUntil(() => trap, 60);
            }
        }
        finally
        {
            Input.ActionRelease(InputActions.Run);
            ReleaseMovement();
        }
        return new Attempt(seed, trap && !b.Caught, b.Time, trap && !b.Caught ? $"al registro di corsa, serva {b.Maid?.Sleep.NoisesHeard} rumori, svegliata {b.Maid?.Sleep.Wakings}" : $"✗ {(b.Caught ? "preso" : "tempo scaduto")} in {b.Phase}, serva {b.Maid?.Current}, a ({b.Player.GlobalPosition.X:0.0}, {b.Player.GlobalPosition.Y:0.0}, {b.Player.GlobalPosition.Z:0.0})");
    }

    private static int Won(List<Attempt> attempts) => attempts.Count(a => a.Succeeded);

    private static async Task<List<Attempt>> Told(ScenarioContext c, string what, Func<ScenarioContext, int, Task<Attempt>> play, int runs)
    {
        var attempts = await Play(c, play, runs);
        c.Note(FormattableString.Invariant($"{what}: {Won(attempts)}/{runs}, {attempts.Min(a => a.Seconds):0.0}–{attempts.Max(a => a.Seconds):0.0} s"));
        foreach (var story in attempts.GroupBy(a => a.Story.Split(';')[0]).OrderByDescending(g => g.Count()).Take(4))
            c.Note($"    {story.Count()} × {story.Key} (seme {story.First().Seed})");
        return attempts;
    }

    /// <summary>A2–A5 of M2.24, for every trade the first, for the default character the others. Judged from 50 seeds; with fewer only the order of the rates is.</summary>
    private static Task TrapPlayability(ScenarioContext c) => WithOwnProfile(async () =>
    {
        int runs = MeleeRuns(5);
        bool judged = runs >= JudgedRuns;
        foreach (string trade in BenchTrades())
        {
            GameState.Instance.Profile.TradeId = trade;
            var now = await Told(c, $"va subito, {trade}", TrapAtOnce, runs);
            c.Check($"{trade}: who goes at once gets away, 85 % (A2)", 100f * Won(now) / runs >= 85f, $"{Won(now)}/{runs}");
        }
        GameState.Instance.Profile.TradeId = BenchTrades().First();
        var next = await Told(c, "forza con una guardia accanto", TrapNextDoor, runs);
        c.Check("with a guard next door he is taken, 9 of 10 (A3)", 100f * Won(next) / runs <= 10f, $"{Won(next)}/{runs} away");
        var late = await Told(c, "vaga 25 s, si nasconde, forza", TrapWanders, runs);
        float lateRate = 100f * Won(late) / runs;
        if (judged) c.Check("who has lost time must earn it: 45–70 % (A4)", lateRate is >= 45f and <= 70f, $"{Won(late)}/{runs}");
        var stands = await Told(c, "resta in piedi", TrapStands, runs);
        c.Check("who stands there is taken within 45 s (A5)", Won(stands) == 0, $"{Won(stands)}/{runs} free");
    });

    /// <summary>M2.23, A2, measured by M2.24: who runs through the house wakes the maid; 10 % at most get to the ledger.</summary>
    private static async Task HouseRunnerIsHeard(ScenarioContext c)
    {
        int runs = MeleeRuns(5);
        var ran = await Told(c, "corre in casa", HouseRunner, runs);
        c.Check("who runs in the house: 10 % at most", 100f * Won(ran) / runs <= 10f, $"{Won(ran)}/{runs}");
    }
}

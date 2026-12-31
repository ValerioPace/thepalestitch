using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;

namespace ThePaleStitch.Dev;

/// <summary>
/// The bench of the river bank (M2.21, step 4, A2–A5): who understands at once,
/// who waits, who never gives himself up. Seeds N + i × 7919, N = 1000 or
/// <c>--bank-seed-base=N</c>; <c>--runs</c>, <c>--trade=</c>. The hand of the bot varies with
/// the seed: its pace, how late it reacts, where in the circle it stops.
/// </summary>
public static partial class Scenarios
{
    /// <summary>One game on the bank. <paramref name="Reached"/>: seconds from the shout to the first silent man within a sword's length, −1 if never.</summary>
    private sealed record BankGame(int Seed, bool Yielded, bool Dead, double Seconds, double Reached, int Wounds, string Story);

    private static int BankSeed(int i)
    {
        int from = 1000;
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--bank-seed-base=") && int.TryParse(arg["--bank-seed-base=".Length..], out int n)) from = n;
        return from + i * 7919;
    }

    /// <summary>
    /// From the mouth along the way, walking or running by the seed, until the
    /// shout; <paramref name="waits"/> seconds where the shout finds him; then, running,
    /// to the stone, and the action held until it is done or he is dead.
    /// </summary>
    private static async Task<BankGame> GoesToTheStone(ScenarioContext c, int seed, double waits)
    {
        RiversideLevel level = await LoadBank(c, seed);
        var hand = new Random(unchecked(seed * 31 + 11));
        bool runs = hand.Next(3) == 0;
        double notices = 0.4 + hand.NextDouble() * 0.6;
        // Somewhere in the circle, on the side he comes from.
        Vector3 goal = BankStone + new Vector3(0.75f + hand.NextSingle() * 0.45f, 0f, 0f).Rotated(Vector3.Up, Mathf.DegToRad(20f + hand.NextSingle() * 100f));
        Vector3[] way = level.GetNode<PatrolRoute>("Way").Points;
        var item = level.GetNode<PickupItem>("Yield");
        double t = 0, shout = -1, reached = -1;
        int next = 1;
        bool holding = false;
        void Hold(bool on)
        {
            if (holding == on) return;
            holding = on;
            Input.ParseInputEvent(new InputEventAction { Action = InputActions.Interact, Pressed = on });
        }
        try
        {
            while (t < 60 && c.Player.Alive && !level.Yielded)
            {
                Vector3 me = c.Player.GlobalPosition;
                if (shout < 0 && level.Shouted) shout = t;
                if (shout >= 0 && reached < 0 && level.Men.Silent.Any(m => ScenarioContext.Flat(m.GlobalPosition, me) <= m.Def.StrikeFrom)) reached = t - shout;
                if (shout < 0)
                {
                    if (next < way.Length - 1 && ScenarioContext.Flat(me, way[next]) < 0.6f) next++;
                    if (runs) Input.ActionPress(InputActions.Run);
                    Vector3 on = way[next] - me;
                    on.Y = 0f;
                    PressTowards(on.Normalized());
                }
                else if (t < shout + notices + waits)
                {
                    ReleaseMovement();
                    Input.ActionRelease(InputActions.Run);
                }
                else
                {
                    Vector3 to = goal - me;
                    to.Y = 0f;
                    // Round the stone if it stands in the way.
                    if (to.Length() > 0.25f)
                    {
                        Hold(false);
                        if (to.Length() > 1.5f) Input.ActionPress(InputActions.Run); else Input.ActionRelease(InputActions.Run);
                        PressTowards(to.Normalized());
                    }
                    else
                    {
                        ReleaseMovement();
                        Input.ActionRelease(InputActions.Run);
                    }
                    if (to.Length() <= 0.6f && c.Player.Focus == item) Hold(true);
                    else if (!item.Taking && c.Player.Focus != item) Hold(false);
                }
                await c.Frames(1);
                t += ScenarioContext.Step;
            }
        }
        finally
        {
            Hold(false);
            ReleaseMovement();
            Input.ActionRelease(InputActions.Run);
        }
        double after = shout < 0 ? -1 : t - shout;
        string why = level.Yielded ? $"si arrende, ferite {c.Player.WoundCount}" : !c.Player.Alive ? $"morto a {ScenarioContext.Flat(c.Player.GlobalPosition, BankStone):0} m dalla pietra" : "tempo scaduto";
        return new BankGame(seed, level.Yielded, !c.Player.Alive, after, reached, c.Player.WoundCount, why);
    }

    private static async Task<List<BankGame>> BankGames(ScenarioContext c, string what, string trade, int runs, Func<int, Task<BankGame>> play)
    {
        GameState.Instance.Profile.TradeId = trade;
        var games = new List<BankGame>();
        for (int i = 0; i < runs; i++)
        {
            games.Add(await play(BankSeed(i)));
            // Whoever knelt is on his way to the cell: let the router finish before the next game.
            if (games[^1].Yielded) { await Pass(c, () => c.Scene is CellLevel, 6); await SettleRouter(c); }
        }
        var met = games.Where(g => g.Reached >= 0).ToList();
        c.Note(FormattableString.Invariant($"{what}, {trade}: si arrende {games.Count(g => g.Yielded)}/{runs}, {games.Average(g => g.Seconds):0.0} s dal grido, {games.Average(g => g.Wounds):0.0} ferite; raggiunto {met.Count}{(met.Count > 0 ? $", a {met.Min(g => g.Reached):0.0}–{met.Max(g => g.Reached):0.0} s" : "")}"));
        foreach (var why in games.GroupBy(g => g.Story).OrderByDescending(g => g.Count()).Take(4)) c.Note($"    {why.Count()} × {why.Key} (seme {why.First().Seed})");
        return games;
    }

    /// <summary>
    /// A3, A4 for every trade: who goes to the stone as soon as he hears the shout
    /// makes it (≥ 85 %); who waits 8 s mostly does not (≤ 40 %). Judged from 50 seeds.
    /// </summary>
    private static Task RiversidePlayability(ScenarioContext c) => WithOwnProfile(async () =>
    {
        int runs = MeleeRuns(5);
        foreach (string trade in BenchTrades())
        {
            var at = await BankGames(c, "va subito", trade, runs, s => GoesToTheStone(c, s, 0));
            var late = await BankGames(c, "aspetta 8 s", trade, runs, s => GoesToTheStone(c, s, 8));
            // Not judged: how long the choice stays open.
            if (trade == BenchTrades().First() && runs >= JudgedRuns)
                foreach (double wait in new[] { 2.0, 3.0, 4.0, 5.0 }) await BankGames(c, FormattableString.Invariant($"aspetta {wait:0} s"), trade, runs, s => GoesToTheStone(c, s, wait));
            float good = 100f * at.Count(g => g.Yielded) / runs, bad = 100f * late.Count(g => g.Yielded) / runs;
            if (runs < JudgedRuns)
            {
                c.Check($"{trade}: understanding at once pays", good > bad, $"{good:0} % against {bad:0} %; {runs} seeds: not judged under {JudgedRuns}");
                continue;
            }
            c.Check($"{trade}: who goes at once makes it, 85 %", good >= 85f, $"{good:0} %");
            c.Check($"{trade}: who waits 8 s, 40 % at most", bad <= 40f, $"{bad:0} %");
        }
    });

    /// <summary>
    /// A2, A4. The attentive player of the melee bench, who here never gives himself up:
    /// he goes for the watch, or for the three, and fights to the end. Nobody wins, whatever the trade: 0 of 200.
    /// With <c>--negative</c> the watch stays at home and the three are one.
    /// </summary>
    private static Task RiversideNoVictory(ScenarioContext c) => WithOwnProfile(async () =>
    {
        int runs = MeleeRuns(5);
        foreach (string trade in BenchTrades())
        {
            GameState.Instance.Profile.TradeId = trade;
            int won = 0, dead = 0, most = 0;
            double seconds = 0;
            for (int i = 0; i < runs; i++)
            {
                int seed = BankSeed(i);
                RiversideLevel level = await LoadBank(c, seed);
                level.WatchAfterMetres = 0f;
                if (ScenarioContext.Negative) level.WatchAfterMetres = level.WatchAfterSeconds = 1000f;
                PutOnBank(c, new Vector3(-107f, BankFloor, 44.5f));
                await Pass(c, () => level.SilentThere && (level.WatchThere || ScenarioContext.Negative), 5);
                if (ScenarioContext.Negative) foreach (Swordsman man in level.Men.Silent.Skip(1)) man.QueueFree();
                await c.Frames(2);
                IEnumerable<Swordsman> all = level.Men.Silent.Concat(level.Men.Watch).Where(GodotObject.IsInstanceValid);
                // The first blow at the watch on odd seeds: all eight at once.
                if (i % 2 == 1 && level.WatchThere) level.Men.Watch[0].Struck(c.Player.GlobalPosition, new StaffBlow(1f, 1f));
                var man1 = new Fighter(c, level.Ring, seed, attentive: true, patient: i % 4 >= 2);
                bool win = await man1.Fight(() => all.All(m => !m.Standing));
                if (win) won++;
                if (!c.Player.Alive) dead++;
                most = Math.Max(most, all.Count(m => !m.Standing));
                seconds += man1.Time;
            }
            c.Check($"{trade}: nobody wins", won == 0, FormattableString.Invariant($"{won}/{runs} won, {dead} dead, at most {most} of 8 felled, {seconds / runs:0.0} s"));
        }
    });
}

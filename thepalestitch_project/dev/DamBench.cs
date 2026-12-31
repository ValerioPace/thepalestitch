using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// The bench of the dam (M2.19, CR-065, D-62; ORDINE M2.19 §6, A2–A5), in
/// <see cref="DamYard"/>. Who plays has only the keys, and knows only what can be
/// seen and heard, late: how the iron grips, whether the boards groan, whether
/// it slipped, whether the knot is in the ring. Where a groove is he is never told.
/// </summary>
public static partial class Scenarios
{
    public const string DamYardScene = "res://dev/scenes/DamYard.tscn";

    /// <summary>
    /// The hands of who plays: how late he notices (seconds), how long he presses to
    /// feel his way once the iron bites and waits before the next touch, how far off he remembers the place (degrees), and how he times the rope: he lets go when
    /// he expects the knot, a little after a second, more or less exactly.
    /// </summary>
    private readonly record struct Picker(string Name, double Reaction, float Tap, float Rest, float Memory, float RopeMean, float RopeSpread, bool Holds = false);

    private static readonly Picker Careful = new("attentive", 0.3, 0.10f, 0.12f, 3f, 1.14f, 0.07f);
    private static readonly Picker Rough = new("imprecise", 0.6, 0.20f, 0.45f, 12f, 1.17f, 0.17f);
    private static readonly Picker Holder = new("holds and nothing else", 0.3, 0.10f, 0.12f, 3f, 5f, 0f, Holds: true);

    /// <summary>He is given this long; the pursuers of the drain are of step 2.</summary>
    private const double DamLimit = 60.0;

    /// <summary>One try at the dam.</summary>
    private sealed record DamRun(bool Alive, int Open, bool Lost, float Damage, double Seconds, int Slips, int Kicked, string Story);

    private sealed class DamPlayer
    {
        private readonly ScenarioContext _c;
        private readonly DamYard _yard;
        private readonly Picker _hands;
        private readonly Random _random;
        private readonly List<string> _story = new();

        /// <summary>What there was to see and hear at one step.</summary>
        private readonly record struct Sight(float Angle, float Grip, bool Groaning, bool Slipping, int Done, int Struck, float Strain);
        private readonly Queue<Sight> _seen = new();
        private Sight _knows;
        private int _struck;

        public DamPlayer(ScenarioContext c, DamYard yard, Picker hands, int seed)
        {
            _c = c;
            _yard = yard;
            _hands = hands;
            _random = new Random(unchecked(seed * 6151 + 3));
            foreach (GrooveLock sluice in yard.Dam.Sluices) sluice.Struck += _ => _struck++;
        }

        public double Time { get; private set; }
        public string Story => string.Join(", ", _story);
        public void Log(string what) => _story.Add(FormattableString.Invariant($"{Time:0.0} {what}"));
        private bool Over => Time >= DamLimit * 2 || !_c.Player.Alive;

        private async Task Tick(GrooveLock sluice = null)
        {
            await _c.Frames(1);
            Time += ScenarioContext.Step;
            _seen.Enqueue(new Sight(sluice?.Angle ?? 0f, sluice?.Grip ?? 0f, sluice?.Groaning ?? false, sluice?.Slipping ?? false, sluice?.Done ?? 0, _struck, _yard.Dam.Line.Strain));
            while (_seen.Count > (int)Math.Round(_hands.Reaction / ScenarioContext.Step)) _knows = _seen.Dequeue();
        }

        private static void Turn(int way)
        {
            Set(InputActions.MoveLeft, way < 0);
            Set(InputActions.MoveRight, way > 0);
        }

        private static void Set(StringName action, bool down)
        {
            if (Input.IsActionPressed(action) == down) return;
            if (down) Input.ActionPress(action); else Input.ActionRelease(action);
        }

        private static void Push(bool down) => Set(InputActions.Interact, down);

        /// <summary>Walks to a piece of work and puts his hands on it.</summary>
        public async Task<bool> Reach(HandWork work)
        {
            Vector3 stand = work.StandPoint ?? work.GlobalPosition;
            while (!Over && _c.Player.Focus != work)
            {
                PressTowards((stand - _c.Player.GlobalPosition).Normalized());
                await Tick();
            }
            ReleaseMovement();
            await _c.Tap(InputActions.Interact);
            Time += 4 * ScenarioContext.Step;
            return work.Working;
        }

        /// <summary>How far from the right place he remembers it, degrees.</summary>
        private float Miss() => _hands.Memory * (2f * _random.NextSingle() - 1f);

        /// <summary>Works a sluice until it opens.</summary>
        public async Task Pick(GrooveLock sluice)
        {
            int way = _random.Next(2) == 0 ? -1 : 1;
            double until = 0, rest = 0;
            float best = 0f, goal = -1f, error = Miss();
            int probes = 0;
            double arrived = 0;
            while (!Over && sluice.Working)
            {
                if (_hands.Holds)
                {
                    Push(true);
                    await Tick(sluice);
                    if (Time > DamLimit) break;
                    continue;
                }
                bool danger = _knows.Groaning;
                bool seated = GrooveRules.Seated(_knows.Grip);
                if (seated && !danger)
                {
                    // It is in: he pushes, until something changes.
                    Turn(0);
                    Push(true);
                    int done = sluice.Done;
                    await Tick(sluice);
                    if (sluice.Done != done)
                    {
                        // The latch has dropped, and he sees it at his own pace; then he looks for the next.
                        Log($"groove {sluice.Done}");
                        Push(false);
                        double see = Time + _hands.Reaction;
                        while (!Over && Time < see) await Tick(sluice);
                        way = sluice.Angle < 90f ? 1 : -1;
                        best = 0f;
                        goal = -1f;
                        error = Miss();
                    }
                    continue;
                }
                Push(false);
                if (danger || _knows.Slipping)
                {
                    Turn(0);
                    arrived = Time;
                    await Tick(sluice);
                    continue;
                }
                // Where it bit best he remembers, as he saw the hand then: not exactly.
                if (_knows.Grip > best)
                {
                    best = _knows.Grip;
                    goal = Mathf.Clamp(_knows.Angle + error, 1f, GrooveRules.HalfCircle - 1f);
                    probes = 0;
                }
                if (goal < 0f)
                {
                    // Nothing yet: he sweeps, from one end to the other.
                    if (sluice.Angle <= 0.5f) way = 1;
                    if (sluice.Angle >= GrooveRules.HalfCircle - 0.5f) way = -1;
                    Turn(way);
                }
                else if (Mathf.Abs(sluice.Angle - goal) > 3f)
                {
                    // Back there by touches, waiting a little after each.
                    if (Time >= until && Time >= rest)
                    {
                        until = Time + _hands.Tap;
                        rest = until + _hands.Rest;
                    }
                    Turn(Time < until ? Math.Sign(goal - sluice.Angle) : 0);
                    arrived = Time;
                }
                else
                {
                    Turn(0);
                    if (Time - arrived > _hands.Reaction + 0.1)
                    {
                        // He is there and it is not in: a little to one side, then to the other, farther.
                        probes++;
                        goal = Mathf.Clamp(goal + (probes % 2 == 1 ? way : -way) * 7f * probes, 1f, GrooveRules.HalfCircle - 1f);
                        arrived = Time;
                        if (probes > 5) { goal = -1f; best = 0f; error = Miss(); }
                    }
                }
                await Tick(sluice);
            }
            Turn(0);
            Push(false);
            Log(sluice.IsOpen ? "sluice open" : "sluice left");
        }

        /// <summary>Eases the rope.</summary>
        public async Task Ease(TensionLine line)
        {
            while (!Over && !line.IsGone)
            {
                while (!Over && !_hands.Holds && _knows.Strain > 0f) await Tick();
                Push(true);
                double hold = _hands.RopeMean + _hands.RopeSpread * Gauss(), from = Time;
                while (!Over && !line.IsGone && Time - from < hold) await Tick();
                Push(false);
                double see = Time + _hands.Reaction + 0.05;
                while (!Over && !line.IsGone && Time < see) await Tick();
            }
            Push(false);
        }

        private double Gauss() => Math.Sqrt(-2.0 * Math.Log(1.0 - _random.NextDouble())) * Math.Cos(Math.Tau * _random.NextDouble());

        /// <summary>The boards are going: he takes hold, or waits.</summary>
        public async Task Wait(bool holdsOn)
        {
            if (holdsOn) Push(true);
            while (!Over && _yard.Damage < 0f) await Tick();
            Push(false);
        }

        public async Task GiveUp() => await _c.Tap(InputActions.MoveBack);
    }

    private static async Task<DamRun> TryDam(ScenarioContext c, string trade, int seed, Picker hands, int drains = 2, bool holdsOn = false, float health = 0f)
    {
        SetRoofTrade(trade);
        await c.Load(DamYardScene, seed);
        await c.Frames(6);
        var yard = (DamYard)c.Scene;
        if (health > 0f) c.Player.Wound(c.Player.HealthMax - health, 0f);
        var man = new DamPlayer(c, yard, hands, seed);
        try
        {
            foreach (GrooveLock sluice in yard.Dam.Sluices.Reverse().Take(drains))
            {
                if (!await man.Reach(sluice)) break;
                await man.Pick(sluice);
                if (sluice.IsOpen) continue;
                await man.GiveUp();
                break;
            }
            await man.Reach(yard.Dam.Line);
            await man.Ease(yard.Dam.Line);
            await man.Wait(holdsOn);
        }
        finally
        {
            ReleaseMovement();
            Input.ActionRelease(InputActions.Interact);
        }
        man.Log(yard.Damage < 0f ? "late" : c.Player.Alive ? $"through, {yard.Damage:0} lost" : "drowned");
        return new DamRun(yard.Clear, yard.Dam.Open, yard.Damage > 0f && yard.Dam.Open == yard.Dam.Drains, yard.Damage, man.Time,
            yard.Dam.Sluices.Sum(s => s.Slips), yard.Dam.Sluices.Sum(s => s.Lost), man.Story);
    }

    private static async Task<List<DamRun>> TryDams(ScenarioContext c, string trade, Picker hands, int runs, int drains = 2, bool holdsOn = false, float health = 0f)
    {
        var all = new List<DamRun>();
        for (int i = 0; i < runs; i++) all.Add(await TryDam(c, trade, ScenarioContext.DefaultSeed + FirstRun() + i, hands, drains, holdsOn, health));
        double[] t = all.Select(r => r.Seconds).OrderBy(x => x).ToArray();
        c.Note(FormattableString.Invariant($"{hands.Name}, {trade}: through {all.Count(r => r.Alive)}/{runs}, in {DamLimit:0} s {all.Count(InTime)}, clean {all.Count(r => r.Alive && r.Damage == 0f)}; {t.Average():0.0} s (p10 {t[runs / 10]:0.0}, p90 {t[Math.Min(runs - 1, runs * 9 / 10)]:0.0}), slips {all.Average(r => r.Slips):0.0}, caught by the water {all.Average(r => r.Kicked):0.0}, rope lost {all.Count(r => r.Lost)}"));
        if (OS.GetCmdlineUserArgs().Contains("--stories")) foreach (DamRun r in all) c.Note("  " + r.Story);
        return all;
    }

    private static bool InTime(DamRun run) => run.Alive && run.Seconds <= DamLimit;

    /// <summary>A2–A4: the attentive player, the imprecise one and the one who only holds the key, every trade.</summary>
    private static Task DamBench(ScenarioContext c) => WithOwnProfile(async () =>
    {
        int runs = MeleeRuns(5);
        foreach (string trade in BenchTrades())
        {
            List<DamRun> good = await TryDams(c, trade, Careful, runs), rough = await TryDams(c, trade, Rough, runs), holder = await TryDams(c, trade, Holder, Math.Min(runs, 20));
            double mean = good.Average(r => r.Seconds);
            float inTime = 100f * good.Count(InTime) / runs, roughly = 100f * rough.Count(InTime) / runs;
            c.Check($"{trade}: who only holds the key does not get through, 5 % at most", holder.Count(r => r.Alive) <= 0.05f * holder.Count, $"{holder.Count(r => r.Alive)}/{holder.Count}");
            if (runs < JudgedRuns)
            {
                c.Check($"{trade}: a steady hand pays", good.Count(r => r.Alive) >= rough.Count(InTime), $"{inTime:0} % against {roughly:0} %; {runs} seeds: not judged under {JudgedRuns}");
                continue;
            }
            c.Check($"{trade}: attentive, 35 to 55 s in the mean", mean is >= 35.0 and <= 55.0, $"{mean:0.0} s");
            c.Check($"{trade}: attentive, through in {DamLimit:0} s, 90 %", inTime >= 90f, $"{inTime:0} %");
            c.Check($"{trade}: imprecise, 55 to 80 %", roughly is >= 55f and <= 80f, $"{roughly:0} %");
        }
    });

    /// <summary>A5: one drain only. Eased, it costs half the health, a quarter to who holds on; with no drain the water kills.</summary>
    private static Task DamRisk(ScenarioContext c) => WithOwnProfile(async () =>
    {
        foreach ((float health, bool holds, bool lives) in new[] { (100f, false, true), (55f, false, true), (50f, false, false), (50f, true, true), (25f, true, false) })
        {
            DamRun run = null;
            // The first seed on which the rope is eased, not lost: the check is about the water.
            for (int i = 0; i < 10 && (run == null || run.Damage > 50f); i++) run = await TryDam(c, "cutpurse", ScenarioContext.DefaultSeed + i, Careful, 1, holds, health);
            c.Check($"one drain, {health:0} of health{(holds ? ", holding on" : "")}: {(lives ? "he lives" : "he dies")}", run.Open == 1 && run.Alive == lives && run.Damage == (holds ? 25f : 50f), $"{run.Damage:0} lost, {run.Seconds:0} s");
        }
        DamRun none = await TryDam(c, "cutpurse", ScenarioContext.DefaultSeed, Careful, 0);
        c.Check("no drain: the water kills", !none.Alive && none.Open == 0);
    });
}

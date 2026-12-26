using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// The bench of moment G (M2.14, D-09, D-54): the flight over the roofs with
/// the archers and the pursuers, played by a man, not by a machine. He reacts
/// <see cref="RoofReaction"/> late and misses the take-off points by up to
/// <see cref="TakeOffError"/> (order M2.14 §6). The careless ones each forget
/// one thing: the covers, moving at all, the breath.
/// </summary>
public static partial class Scenarios
{
    /// <summary>How far a person's take-off may be from the point he wants, metres (order §6).</summary>
    private const float TakeOffError = 0.3f;

    /// <summary>He sets off from a cover only this soon after an arrow has left: then he has almost a whole reload.</summary>
    private const double FreshArrow = 0.9;

    /// <summary>Breath a man in the open waits for before a long run-up, as a share of the most.</summary>
    private const float OpenBreath = 0.4f;

    /// <summary>From this far he walks to a place he means to stop at, metres.</summary>
    private const float SlowDown = 1.3f;

    /// <summary>An arrow whose mark is this near to where he is going is meant for him, metres.</summary>
    private const float MarkNear = 1.6f;

    private enum FlightWay
    {
        /// <summary>From cover to cover, waits for the arrow, catches his breath, answers the marks.</summary>
        Covers,
        /// <summary>Runs the way straight, no cover, no answer to the marks; he gets his breath back where he lands, in the open.</summary>
        Straight,
        /// <summary>Stands in the open on the first roof.</summary>
        Stands,
        /// <summary>Passes behind the covers and answers the marks, always at a run: he never stops for his breath.</summary>
        Breathless,
    }

    /// <summary>One flight: how it ended and what it cost.</summary>
    private sealed record Flight(string Trade, int Seed, FlightWay Way, bool Reached, string End, double Seconds, int Wounds, float Breath,
        List<ArrowWatch.Shot> Shots, float Slack, string Story);

    /// <summary>The man of the bench: the bot of M2.7 with a person's eyes and hands.</summary>
    private sealed class Fugitive
    {
        public readonly RoofBot Bot;
        private readonly ScenarioContext _c;
        private readonly ArrowWatch _watch;
        private readonly RoofPursuit _pursuit;
        private readonly Random _hand;
        private readonly bool _answers;
        private int _known;
        private double _answerAt = double.PositiveInfinity;
        private ArrowWatch.Shot _threat;

        /// <summary>Least distance between the pursuers and him, metres.</summary>
        public float Slack { get; private set; } = float.PositiveInfinity;

        public Fugitive(ScenarioContext c, RoofBot bot, ArrowWatch watch, int seed, bool answers)
        {
            _c = c;
            Bot = bot;
            _watch = watch;
            _answers = answers;
            _hand = new Random(unchecked(seed * 7919 + 17));
            _pursuit = bot.Level.GetNode<RoofPursuit>("Pursuit");
        }

        private float Error() => (_hand.NextSingle() * 2f - 1f) * TakeOffError;

        /// <summary>A step of the game, with everything he keeps an eye on.</summary>
        private async Task Tick()
        {
            await Bot.Tick();
            _watch.Tick();
            if (_watch.Shots.Count > _known)
            {
                _known = _watch.Shots.Count;
                _threat = _watch.Shots[^1];
                _answerAt = Bot.Time + RoofReaction;
            }
            if (_pursuit.Running && !Bot.Over)
                foreach (Node child in _pursuit.GetChildren())
                    if (child is LanternBearer { Visible: true } man) Slack = Mathf.Min(Slack, man.GlobalPosition.DistanceTo(Bot.Player.GlobalPosition));
        }

        /// <summary>An arrow is in the air, he has seen its mark, and going on (or staying) would bring him under it.</summary>
        private bool Threatened(Vector3 towards, float speed)
        {
            if (!_answers || _threat == null || _threat.EndedAt >= 0 || Bot.Time < _answerAt) return false;
            Vector3 way = towards - Bot.Player.GlobalPosition;
            way.Y = 0;
            // Where he would be from now to the end of the flight, on this way.
            Vector3 from = Bot.Player.GlobalPosition, to = from + (way.Length() > 0.05f ? way.Normalized() * Mathf.Min(speed, way.Length()) : Vector3.Zero);
            var mark = new Vector2(_threat.Aim.X, _threat.Aim.Z);
            if (mark.DistanceTo(new Vector2(from.X, from.Z)) < 1f) return false;
            return mark.DistanceTo(Geometry2D.GetClosestPointToSegment(mark, new Vector2(from.X, from.Z), new Vector2(to.X, to.Z))) < MarkNear;
        }

        /// <summary>
        /// Goes to a point; if the mark of an arrow lies ahead he stops until it has
        /// landed, if it lies on him he keeps going. With <paramref name="jumpWhen"/> he
        /// jumps when it holds, and from the run-up on he does not stop.
        /// </summary>
        public async Task<bool> Go(Vector3 point, bool run, Func<float, Func<PlayerController, bool>> jumpWhen = null, float within = 0.3f, bool stops = false)
        {
            Func<PlayerController, bool> takeOff = jumpWhen?.Invoke(Error());
            bool jumped = takeOff == null;
            while (true)
            {
                if (Bot.Over || Bot.Time > RoofRunLimit) { Bot.Stop(); return false; }
                PlayerController p = Bot.Player;
                bool landed = jumped && !p.Airborne && p.IsOnFloor();
                if (landed && Bot.Near(point, within)) break;
                if (jumpWhen == null && landed && Threatened(point, run ? p.RunSpeed : p.WalkSpeed))
                {
                    Bot.Stop();
                    await Tick();
                    continue;
                }
                // A person slows down before the place he wants to stop at: from a run he would slide past it.
                Bot.Run(run && (jumpWhen != null || !stops || !Bot.Near(point, SlowDown)));
                Bot.Steer(point);
                if (!jumped && takeOff(p))
                {
                    jumped = true;
                    Bot.PressJump();
                    Bot.Log("jump");
                }
                await Tick();
            }
            Bot.Stop();
            return true;
        }

        /// <summary>
        /// Behind a cover: gets his breath back up to <paramref name="breath"/> (a
        /// share of the most), then waits for an arrow to leave and goes a quarter of a second later.
        /// He does not wait for ever: with the lanterns within <paramref name="flee"/> metres he goes.
        /// </summary>
        public async Task Rest(float breath, float flee = 6f)
        {
            Bot.Stop();
            double limit = Bot.Time + 9.0;
            while (!Bot.Over && Bot.Time < limit)
            {
                bool rested = Bot.Player.StaminaValue >= Bot.Player.StaminaMax * breath;
                double since = _watch.Shots.Count > 0 ? Bot.Time - _watch.Shots[^1].LoosedAt : double.PositiveInfinity;
                if (rested && since >= RoofReaction && since <= FreshArrow) break;
                if (Near(flee)) break;
                await Tick();
            }
        }

        private bool Near(float metres)
        {
            if (!_pursuit.Running) return false;
            foreach (Node child in _pursuit.GetChildren())
                if (child is LanternBearer { Visible: true } man && man.GlobalPosition.DistanceTo(Bot.Player.GlobalPosition) < metres) return true;
            return false;
        }

        /// <summary>Stands where he is until he has this share of his breath.</summary>
        public async Task Breathe(float share)
        {
            Bot.Stop();
            while (!Bot.Over && Bot.Player.StaminaValue < Bot.Player.StaminaMax * share) await Tick();
        }

        public async Task Stand(double seconds)
        {
            Bot.Stop();
            double until = Bot.Time + seconds;
            while (!Bot.Over && Bot.Time < until) await Tick();
        }
    }

    // Behind the covers, X and Z (roofs_cover measures them); heights come from the colliders.
    private static readonly Vector2 BehindHoist = new(7.9f, -8.1f), BehindChimney = new(-5.55f, -7.1f), BehindRidge = new(-14.9f, -8.4f), BehindDovecote = new(-16.2f, -19.2f);

    /// <summary>One flight G0–G5 with the street awake.</summary>
    private static async Task<Flight> Flee(ScenarioContext c, string trade, int seed, FlightWay way)
    {
        RooftopsLevel level = await LoadRoofs(c, trade, seed, threats: true);
        var bot = new RoofBot(c, level);
        using var watch = new ArrowWatch(level, () => bot.Time);
        bool covers = way is FlightWay.Covers or FlightWay.Breathless;
        bool always = way != FlightWay.Covers;
        bool rests = way == FlightWay.Covers;
        if (OS.GetCmdlineUserArgs().Contains("--no-archers")) QuietArchers(level);   // the control: what the arrows change
        var man = new Fugitive(c, bot, watch, seed, covers);
        Vector3 At(float x, float z) => OnRoof(c, x, z);
        Vector3 Behind(Vector2 p) => At(p.X, p.Y);
        try
        {
            bool ok = await man.Go(At(14f, -14.5f), always);
            ok = ok && await man.Go(At(13.9f, -8.8f), true, e => p => p.GlobalPosition.Z >= -12.6f + Mathf.Min(e, 0.1f), within: 0.6f);
            bot.Log("G1");
            if (way == FlightWay.Stands)
            {
                await man.Go(At(12f, -6f), false);
                await man.Stand(30.0);
            }
            if (covers)
            {
                ok = ok && await man.Go(Behind(BehindHoist), true, stops: true);
                bot.Log("behind the hoist");
                if (ok && rests) await man.Rest(0.9f);
            }
            ok = ok && await man.Go(At(6.4f, -9.6f), always || bot.Player.StaminaValue > 60f);
            ok = ok && await man.Go(At(2.4f, -9.6f), always);
            bot.Log("G2");
            if (covers)
            {
                ok = ok && await man.Go(At(-3.6f, -9.4f), true);
                ok = ok && await man.Go(At(-3.7f, -6.8f), true);
                ok = ok && await man.Go(Behind(BehindChimney), true, stops: true);
                bot.Log("behind the chimney");
                if (ok && rests) await man.Rest(0.8f);
                ok = ok && await man.Go(At(-3.8f, -5.6f), always);
            }
            else
            {
                ok = ok && await man.Go(At(-3.6f, -9.4f), true);
                ok = ok && await man.Go(At(-3.8f, -5.6f), true);
            }
            ok = ok && await man.Go(At(-12.5f, -5.4f), true, e => p => p.GlobalPosition.X <= -6.6f + e, within: 1.0f);
            bot.Log("G3");
            if (covers)
            {
                ok = ok && await man.Go(At(-14.9f, -5.6f), true);
                ok = ok && await man.Go(Behind(BehindRidge), true, stops: true);
                bot.Log("behind the ridge");
                if (ok && rests) await man.Rest(0.8f);
            }
            if (ok && way == FlightWay.Straight) await man.Breathe(OpenBreath);
            ok = ok && await man.Go(At(-17.4f, -7.4f), always, stops: true);
            ok = ok && await man.Go(At(-17.3f, -16.8f), true, e => p => p.GlobalPosition.Z <= -10.7f + e, within: 1.0f);
            bot.Log("G4");
            if (covers)
            {
                ok = ok && await man.Go(Behind(BehindDovecote), true, stops: true);
                bot.Log("behind the dovecote");
                if (ok && rests) await man.Rest(0.35f);
            }
            if (ok && way == FlightWay.Straight) await man.Breathe(OpenBreath);
            ok = ok && await man.Go(At(-15.4f, -18.5f), always, stops: true);
            ok = ok && await man.Go(At(-31f, -18.5f), true, e => p => false, within: 0.3f);
            if (!bot.Over) await man.Stand(1.0);
        }
        finally
        {
            bot.Stop();
        }
        string end = level.Reached && !bot.Fell ? "reached"
            : !bot.Fell ? "stopped"
            : bot.Player.HealthValue <= 0f ? "arrows"
            : man.Slack <= 1.25f ? "taken"
            : "fell";
        bot.Log(end);
        return new Flight(trade, seed, way, end == "reached", end, bot.Time, bot.Player.WoundCount, bot.Player.StaminaValue, watch.Shots, man.Slack, bot.Story);
    }

    /// <summary>Share of flights reached.</summary>
    private static float Rate(List<Flight> flights) => flights.Count == 0 ? 0f : (float)flights.Count(f => f.Reached) / flights.Count;

    private static async Task<List<Flight>> FleeAll(ScenarioContext c, string trade, FlightWay way, int runs)
    {
        var flights = new List<Flight>();
        for (int i = 0; i < runs; i++) flights.Add(await Flee(c, trade, ScenarioContext.DefaultSeed + i, way));
        c.Note(FormattableString.Invariant($"{way}, {trade}: {flights.Count(f => f.Reached)}/{runs}, {string.Join(", ", flights.GroupBy(f => f.End).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))}; {flights.Average(f => f.Seconds):0.0} s, {flights.Average(f => f.Wounds):0.00} wounds, nearest lantern {flights.Min(f => f.Slack):0.0} m"));
        bool stories = OS.GetCmdlineUserArgs().Contains("--stories");
        foreach (Flight f in flights.Where(f => stories || f.Reached != (way == FlightWay.Covers)).Take(2)) c.Note($"  seed {f.Seed}: {f.Story}");
        return flights;
    }

    /// <summary>
    /// A2, D-54, A5. The reference flight for every trade: at least 80 % reach
    /// the chandler's shop, the best trade no more than 10 points over the worst,
    /// and every arrow that struck had been announced. <c>--runs</c>: 10, 30 or
    /// 50 seeds; <c>--trade=</c> plays one trade only (to split a long bench).
    /// With <c>--negative</c> the man never answers and never hides: the checks must fail.
    /// </summary>
    private static async Task RoofsFlightReference(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            var rates = new List<float>();
            foreach (string trade in FlightTrades())
            {
                List<Flight> flights = await FleeAll(c, trade, ScenarioContext.Negative ? FlightWay.Straight : FlightWay.Covers, Runs());
                float rate = Rate(flights);
                rates.Add(rate);
                c.Check($"{trade}: the reference reaches G5 at least 80 % of the times (D-09)", rate >= 0.8f, FormattableString.Invariant($"{rate * 100:0} %"));
                CheckWarned(c, $"flight, {trade}", flights.SelectMany(f => f.Shots.Where(s => s.EndedAt >= 0)).ToList());
            }
            if (rates.Count > 1)
                c.Check("best and worst trade within 10 points (D-54)", rates.Max() - rates.Min() <= 0.1001f, FormattableString.Invariant($"{(rates.Max() - rates.Min()) * 100:0} points"));
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    /// <summary>
    /// A3, A8. The careless flights: straight with no cover, standing in the
    /// open, never waiting for the breath. Each reaches the shop at most 10 % of the times.
    /// </summary>
    private static async Task RoofsFlightCareless(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach (FlightWay way in new[] { FlightWay.Straight, FlightWay.Stands, FlightWay.Breathless })
                foreach (string trade in FlightTrades())
                {
                    List<Flight> flights = await FleeAll(c, trade, ScenarioContext.Negative ? FlightWay.Covers : way, Runs());
                    c.Check($"{way}, {trade}: reaches G5 at most 10 % of the times (D-09)", Rate(flights) <= 0.1001f, FormattableString.Invariant($"{Rate(flights) * 100:0} %"));
                }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    /// <summary>The trades of the bench, or the one of <c>--trade=</c>.</summary>
    private static string[] FlightTrades()
    {
        string arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--trade=", StringComparison.Ordinal));
        return arg == null ? RoofTrades : new[] { arg["--trade=".Length..] };
    }
}

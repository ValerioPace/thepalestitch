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
/// one thing: the covers, moving at all, the breath. The imprecise one (M2.18,
/// D-59) plays the reference with slower, less exact hands (<see cref="Imprecise"/>):
/// there the trades tell apart. Every rest is in points of breath, the same for
/// every trade: whoever has more breath does not wait longer for it.
/// </summary>
public static partial class Scenarios
{
    /// <summary>How far a person's take-off may be from the point he wants, metres (order §6).</summary>
    private const float TakeOffError = 0.3f;

    /// <summary>He sets off from a cover only within this time of having noticed that an arrow has left: then he has almost a whole reload.</summary>
    private const double FreshArrow = 0.65;

    // Breath waited for, points (M2.18 §3): the shares of M2.14 taken on 95, the cutpurse's most.
    private const float HoistBreath = 0.9f * 95f, ChimneyBreath = 0.8f * 95f, RidgeBreath = 0.8f * 95f, DovecoteBreath = 0.35f * 95f;

    /// <summary>Breath a man in the open waits for before a long run-up, points.</summary>
    private const float OpenBreath = 0.4f * 95f;

    /// <summary>From this far he walks to a place he means to stop at, metres.</summary>
    private const float SlowDown = 1.3f;

    /// <summary>He keeps this far from a mark when the arrow lands, metres.</summary>
    private const float MarkNear = 1.3f;

    /// <summary>
    /// The hands of who plays: how late he reacts (seconds), how far from the
    /// wanted point he takes off (metres, at most), and whether he goes and
    /// looks at the gap before a jump (<see cref="Fugitive.Look"/>).
    /// </summary>
    private readonly record struct Hands(double Reaction, float Error, bool Looks);

    /// <summary>The man of the reference (order M2.14 §6).</summary>
    private static readonly Hands Precise = new(RoofReaction, TakeOffError, false);

    /// <summary>
    /// The imprecise player (order M2.18 §3). Reaction and error were chosen once, on
    /// 27 December 2026, before measuring the trades one by one: with the traits of M2.14, on other
    /// seeds than the bench (<c>--from=1000</c>), looking only at the mean of the four trades
    /// (69 %, wanted 60–85 %). They are not to be touched to favour a trade.
    /// </summary>
    private static readonly Hands Imprecise = new(0.5, 0.5f, true);

    /// <summary>From a walk he stops in this space, metres (3.2 m/s, 14 m/s²).</summary>
    private const float Braking = 0.4f;

    /// <summary>Run-up the imprecise player takes from where the tiles begin, metres: enough to reach the run.</summary>
    private const float RunUp = 1.6f;

    /// <summary>Seeds a trade from which the lead of the Roof-rat is judged (order M2.18, A3).</summary>
    private const int ImpreciseRuns = 100;

    /// <summary>Seeds a trade from which the Roof-rat may not be under the others in the reference (order M2.18, A2).</summary>
    private const int ReferenceRuns = 50;

    /// <summary>With the lanterns this near he stops for nothing, metres.</summary>
    private const float TooNear = 6f;

    private enum FlightWay
    {
        /// <summary>From cover to cover, waits for the arrow, catches his breath, answers the marks.</summary>
        Covers,
        /// <summary>Runs the way straight, no cover, no answer to the marks; he gets his breath back in the open (<see cref="OpenOnG3"/>, <see cref="OpenOnG4"/>).</summary>
        Straight,
        /// <summary>Stands in the open on the first roof.</summary>
        Stands,
        /// <summary>Passes behind the covers and answers the marks, always at a run: he never stops for his breath.</summary>
        Breathless,
    }

    /// <summary>One flight: how it ended and what it cost.</summary>
    private sealed record Flight(string Trade, int Seed, FlightWay Way, bool Reached, string End, double Seconds, int Wounds, float Breath,
        List<ArrowWatch.Shot> Shots, float Slack, int Turns, int Unfair, string Story);

    /// <summary>The man of the bench: the bot of M2.7 with a person's eyes and hands.</summary>
    private sealed class Fugitive
    {
        public readonly RoofBot Bot;
        private readonly ScenarioContext _c;
        private readonly ArrowWatch _watch;
        private readonly RoofPursuit _pursuit;
        private readonly Random _hand;
        private readonly bool _answers;
        private readonly Hands _hands;
        private int _known;
        private double _answerAt = double.PositiveInfinity;
        private ArrowWatch.Shot _threat;
        private ArrowWatch.Shot _answered;
        private bool _wasInAir;
        private double _landedAt = double.NegativeInfinity, _leftAt = double.NegativeInfinity;

        /// <summary>Times he stopped or turned because of a mark.</summary>
        public int Turns { get; private set; }

        /// <summary>Wounds nobody could avoid: in the air or within 0.3 s of landing, by an arrow whose mark he had not had the time to see before he jumped. There must be none.</summary>
        public int Unfair { get; private set; }

        /// <summary>Least distance between the pursuers and him, metres.</summary>
        public float Slack { get; private set; } = float.PositiveInfinity;

        public Fugitive(ScenarioContext c, RoofBot bot, ArrowWatch watch, int seed, bool answers, Hands hands)
        {
            _c = c;
            Bot = bot;
            _watch = watch;
            _answers = answers;
            _hands = hands;
            _hand = new Random(unchecked(seed * 7919 + 17));
            _pursuit = bot.Level.GetNode<RoofPursuit>("Pursuit");
        }

        private float Error() => (_hand.NextSingle() * 2f - 1f) * _hands.Error;

        /// <summary>A step of the game, with everything he keeps an eye on.</summary>
        private async Task Tick()
        {
            int wounds = Bot.Player.WoundCount;
            await Bot.Tick();
            _watch.Tick();
            if (_wasInAir && !Bot.Player.Airborne) _landedAt = Bot.Time;
            if (!_wasInAir && Bot.Player.Airborne) _leftAt = Bot.Time;
            _wasInAir = Bot.Player.Airborne;
            if (Bot.Player.WoundCount > wounds && (_wasInAir || Bot.Time - _landedAt < 0.3)
                && _watch.Shots.LastOrDefault(s => s.Struck) is { } hit && _leftAt - hit.LoosedAt < _hands.Reaction) Unfair++;
            if (_watch.Shots.Count > _known)
            {
                _known = _watch.Shots.Count;
                _threat = _watch.Shots[^1];
                _answerAt = Bot.Time + _hands.Reaction;
            }
            if (_pursuit.Running && !Bot.Over)
                foreach (Node child in _pursuit.GetChildren())
                    if (child is LanternBearer { Visible: true } man) Slack = Mathf.Min(Slack, man.GlobalPosition.DistanceTo(Bot.Player.GlobalPosition));
        }

        /// <summary>
        /// How fast he goes towards a point with an arrow in the air whose mark
        /// he has seen: the fastest of run, walk and stop that does not bring
        /// him under it when it lands. −1 = no arrow to answer.
        /// </summary>
        private float Answer(Vector3 towards, bool run)
        {
            if (!_answers || _threat == null || _threat.EndedAt >= 0 || Bot.Time < _answerAt) return -1f;
            Vector3 at = Bot.Player.GlobalPosition, way = towards - at;
            way.Y = 0;
            float left = Mathf.Max(0f, (float)(_threat.LoosedAt + _threat.Flight - Bot.Time));
            var mark = new Vector2(_threat.Aim.X, _threat.Aim.Z);
            float wanted = run ? Bot.Player.RunSpeed : Bot.Player.WalkSpeed;
            foreach (float speed in new[] { wanted, Bot.Player.WalkSpeed, 0f })
            {
                Vector3 then = at + way.Normalized() * Mathf.Min(speed * left, way.Length());
                if (mark.DistanceTo(new Vector2(then.X, then.Z)) >= MarkNear) return speed == wanted ? -1f : speed;
            }
            return -1f;   // no way out along this line: he keeps going
        }

        /// <summary>
        /// Goes to a point; if the mark of an arrow lies where he would be when it
        /// lands he walks, or stops until it has landed. With <paramref name="jumpWhen"/> he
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
                run |= _hands.Looks && Near(TooNear);   // the reference keeps its written pace, to be compared with M2.14
                float answer = jumpWhen == null && landed ? Answer(point, run) : -1f;
                if (answer >= 0f && _answered != _threat) { _answered = _threat; Turns++; }
                if (answer == 0f)
                {
                    Bot.Stop();
                    await Tick();
                    continue;
                }
                // A person slows down before the place he wants to stop at: from a run he would slide past it.
                Bot.Run(run && answer < 0f && (jumpWhen != null || !stops || !Bot.Near(point, SlowDown)));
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
        /// Behind a cover: gets his breath back up to <paramref name="breath"/>
        /// points, then waits for an arrow to leave and goes as soon as he has noticed it.
        /// He does not wait for ever: with the lanterns within <paramref name="flee"/> metres he goes.
        /// </summary>
        public async Task Rest(float breath, float flee = TooNear)
        {
            Bot.Stop();
            double limit = Bot.Time + 9.0;
            while (!Bot.Over && Bot.Time < limit)
            {
                bool rested = Bot.Player.StaminaValue >= breath;
                double since = _watch.Shots.Count > 0 ? Bot.Time - _watch.Shots[^1].LoosedAt : double.PositiveInfinity;
                if (rested && since >= _hands.Reaction && since <= _hands.Reaction + FreshArrow) break;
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

        /// <summary>
        /// Gets ready for one of the two long jumps (the alley, the 4 m gap). The reference goes to <paramref name="runUp"/>. The imprecise player
        /// walks up to the gap to look at it: he means to stop where the tiles begin
        /// (<paramref name="tiles"/>, on the way <paramref name="outward"/>), misses by his
        /// error, and only after his reaction sees where his feet are and runs back for
        /// his run-up. When the error goes outward he is on the tiles. With the lanterns
        /// upon him he does not stop to look.
        /// </summary>
        public async Task<bool> GetReady(Vector3 runUp, Vector3 tiles, Vector3 outward, bool run, bool stops = false)
        {
            if (!_hands.Looks || Near(TooNear)) return await Go(runUp, run, stops: stops);
            bool ok = await Go(tiles + outward * Error(), false, within: Braking);
            await Stand(_hands.Reaction);
            return ok && await Go(tiles - outward * RunUp, true, within: Braking);
        }

        /// <summary>Stands where he is until he has this much breath, points.</summary>
        public async Task<bool> Breathe(float breath)
        {
            Bot.Stop();
            while (!Bot.Over && Bot.Player.StaminaValue < breath) await Tick();
            return !Bot.Over;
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

    /// <summary>Where a man with no thought for covers stops to breathe: on the flat, near where he lands, in reach of the archer (checked by <c>roofs_flight_careless</c>).</summary>
    private static readonly Vector2 OpenOnG3 = new(-13f, -5.2f), OpenOnG4 = new(-17f, -16.8f);

    /// <summary>One flight G0–G5 with the street awake.</summary>
    private static async Task<Flight> Flee(ScenarioContext c, string trade, int seed, FlightWay way, Hands hands, bool down = false)
    {
        RooftopsLevel level = await LoadRoofs(c, trade, seed, threats: true);
        var bot = new RoofBot(c, level);
        using var watch = new ArrowWatch(level, () => bot.Time);
        bool covers = way is FlightWay.Covers or FlightWay.Breathless;
        bool always = way != FlightWay.Covers;
        bool rests = way == FlightWay.Covers;
        if (OS.GetCmdlineUserArgs().Contains("--no-archers")) QuietArchers(level);   // the control: what the arrows change
        var man = new Fugitive(c, bot, watch, seed, covers, hands);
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
                if (ok && rests) await man.Rest(HoistBreath);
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
                if (ok && rests) await man.Rest(ChimneyBreath);
                ok = ok && await man.GetReady(At(-3.8f, -5.6f), At(-6.2f, -5.6f), Vector3.Left, always);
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
                if (ok && rests) await man.Rest(RidgeBreath);
            }
            if (way == FlightWay.Straight) ok = ok && await man.Go(At(OpenOnG3.X, OpenOnG3.Y), true, stops: true) && await man.Breathe(OpenBreath);
            ok = ok && await man.GetReady(At(-17.4f, -7.4f), At(-17.4f, -10.2f), Vector3.Forward, always, stops: true);
            ok = ok && await man.Go(At(-17.3f, -16.8f), true, e => p => p.GlobalPosition.Z <= -10.7f + e, within: 1.0f);
            bot.Log("G4");
            if (covers)
            {
                ok = ok && await man.Go(Behind(BehindDovecote), true, stops: true);
                bot.Log("behind the dovecote");
                if (ok && rests) await man.Rest(DovecoteBreath);
            }
            if (way == FlightWay.Straight) ok = ok && await man.Go(At(OpenOnG4.X, OpenOnG4.Y), true, stops: true) && await man.Breathe(OpenBreath);
            ok = ok && await man.Go(At(-15.4f, -18.5f), always, stops: true);
            ok = ok && await man.Go(At(-31f, -18.5f), true, e => p => false, within: 0.3f);
            if (!bot.Over) await man.Stand(1.0);
            if (down && level.Reached && !bot.Fell)
            {
                // On the chandler's roof with the lanterns behind him (M2.15): the grease, the gutter.
                bot.ToTheDrain = true;
                bot.Log("G5");
                ok = await man.Go(At(AtGrease.X, AtGrease.Z), true, stops: true);
                RoofBot.Interact(true);
                for (int i = 0; i < 90 && ok && !bot.Over && !level.GetNode<PickupItem>("Market/Grease").IsTaken; i++) await man.Stand(ScenarioContext.Step);
                RoofBot.Interact(false);
                bot.Log("the grease");
                ok = ok && await man.Go(At(AtGutter.X, AtGutter.Z), true, stops: true);
                RoofBot.Interact(true);
                await man.Stand(0.1);
                RoofBot.Interact(false);
                bot.Log("the gutter");
                for (int i = 0; i < 420 && !bot.Over && bot.Attempt.Section != RooftopsLevel.SectionGutter; i++) await man.Stand(ScenarioContext.Step);
            }
        }
        finally
        {
            bot.Stop();
        }
        string end = level.Reached && !bot.Fell && (!down || bot.Attempt.Section == RooftopsLevel.SectionGutter) ? "reached"
            : !bot.Fell ? "stopped"
            : bot.Player.HealthValue <= 0f ? "arrows"
            : man.Slack <= 1.35f ? "taken"
            : "fell";
        bot.Log(end);
        return new Flight(trade, seed, way, end == "reached", end, bot.Time, bot.Player.WoundCount, bot.Player.StaminaValue, watch.Shots, man.Slack, man.Turns, man.Unfair, bot.Story);
    }

    /// <summary>Share of flights reached.</summary>
    private static float Rate(List<Flight> flights) => flights.Count == 0 ? 0f : (float)flights.Count(f => f.Reached) / flights.Count;

    private static async Task<List<Flight>> FleeAll(ScenarioContext c, string trade, FlightWay way, int runs, Hands? hands = null)
    {
        var flights = new List<Flight>();
        for (int i = 0; i < runs; i++) flights.Add(await Flee(c, trade, ScenarioContext.DefaultSeed + FirstRun() + i, way, hands ?? Precise));
        c.Note(FormattableString.Invariant($"{way}{(hands is { Looks: true } ? ", imprecise" : "")}, {trade}: {flights.Count(f => f.Reached)}/{runs}, {string.Join(", ", flights.GroupBy(f => f.End).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))}; {flights.Average(f => f.Seconds):0.0} s, {flights.Average(f => f.Wounds):0.00} wounds, {flights.Average(f => f.Turns):0.0} turns for a mark, {flights.Sum(f => f.Unfair)} unfair, nearest lantern {flights.Min(f => f.Slack):0.0} m"));
        bool stories = OS.GetCmdlineUserArgs().Contains("--stories");
        foreach (Flight f in flights.Where(f => stories || f.Reached != (way == FlightWay.Covers)).Take(stories ? flights.Count : 2)) c.Note($"  seed {f.Seed}: {f.Story} | {string.Join(", ", f.Shots.Select(s => FormattableString.Invariant($"{s.Archer[6..]} {s.LoosedAt:0.0} at ({s.Aim.X:0.0}; {s.Aim.Z:0.0}){(s.Struck ? " STRUCK" : "")}")))}");
        return flights;
    }

    /// <summary>
    /// A2, D-54, A5. The reference flight for every trade: at least 80 % reach
    /// the chandler's shop, the best trade no more than 10 points over the worst,
    /// and every arrow that struck had been announced. <c>--runs</c>: 10, 30 or
    /// 50 seeds (from <see cref="ReferenceRuns"/> also: the Roof-rat not under the others, D-59); <c>--trade=</c> plays one trade only (to split a long bench).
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
                c.Check($"{trade}: no arrow that could not be avoided, in the air or within 0.3 s of landing", flights.Sum(f => f.Unfair) == 0, $"{flights.Sum(f => f.Unfair)} wounds");
                CheckWarned(c, $"flight, {trade}", flights.SelectMany(f => f.Shots.Where(s => s.EndedAt >= 0)).ToList());
            }
            if (rates.Count == RoofTrades.Length && Runs() >= ReferenceRuns)
                c.Check("the Roof-rat is not under the others (D-59)", rates[0] >= rates.Max(), string.Join(", ", rates.Select(r => FormattableString.Invariant($"{r * 100:0} %"))));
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
            RooftopsLevel level = await LoadRoofs(c, "cutpurse");
            float chest = ThePaleStitch.Rules.PerceptionRules.Body[ThePaleStitch.Rules.PerceptionRules.ChestIndex].Height;
            c.Check("the man with no covers breathes in the open", StopsArrow(c, level.GetNode<ArcherPost>("Archers/ArcherMiddle"), OnRoof(c, OpenOnG3.X, OpenOnG3.Y) + Vector3.Up * chest) == null
                && StopsArrow(c, level.GetNode<ArcherPost>("Archers/ArcherLane"), OnRoof(c, OpenOnG4.X, OpenOnG4.Y) + Vector3.Up * chest) == null);
            foreach (FlightWay way in new[] { FlightWay.Straight, FlightWay.Stands, FlightWay.Breathless })
                foreach (string trade in FlightTrades())
                {
                    List<Flight> flights = await FleeAll(c, trade, ScenarioContext.Negative ? FlightWay.Covers : way, Runs());
                    c.Check($"{way}, {trade}: reaches G5 at most 10 % of the times (D-09)", Rate(flights) <= 0.1001f, FormattableString.Invariant($"{Rate(flights) * 100:0} %"));
                    c.Check($"{way}, {trade}: no arrow that could not be avoided", flights.Sum(f => f.Unfair) == 0, $"{flights.Sum(f => f.Unfair)} wounds");
                }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    /// <summary>
    /// M2.18 A3, D-54, D-59. The imprecise player, every trade on the same seeds: a
    /// mean of 60–85 %, the Roof-rat first and 3 to 20 points over the mean of the
    /// other three (20 and not the 10 of the reference: decision of the PM, 27 December 2026, after the measures). Judged from <see cref="ImpreciseRuns"/> seeds a trade
    /// (<c>--runs=100</c>, about five minutes): with fewer, as in the verify, chance is larger than
    /// the lead and the rates are only written down. With <c>--negative</c>
    /// every trade is played as the Roof-rat: the lead must fail.
    /// </summary>
    private static async Task RoofsFlightImprecise(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            var rates = new Dictionary<string, float>();
            foreach (string trade in FlightTrades())
            {
                List<Flight> flights = await FleeAll(c, ScenarioContext.Negative ? "roofrat" : trade, FlightWay.Covers, Runs(), Imprecise);
                rates[trade] = Rate(flights) * 100f;
                CheckWarned(c, $"imprecise flight, {trade}", flights.SelectMany(f => f.Shots.Where(s => s.EndedAt >= 0)).ToList());
            }
            if (rates.Count < RoofTrades.Length) return;
            float mean = rates.Values.Average();
            float others = rates.Where(r => r.Key != "roofrat").Average(r => r.Value);
            float lead = rates["roofrat"] - others;
            string all = FormattableString.Invariant($"mean {mean:0.0} %, Roof-rat {rates["roofrat"]:0.0} %, the others {others:0.0} %: {lead:+0.0;-0.0} points");
            if (Runs() < ImpreciseRuns)
            {
                c.Note($"imprecise: {all}; not judged under {ImpreciseRuns} seeds a trade");
                return;
            }
            c.Check("imprecise: the mean of the trades is 60 to 85 %", mean is >= 60f and <= 85f, all);
            c.Check("imprecise: the Roof-rat is first (D-59)", rates.All(r => r.Key == "roofrat" || r.Value < rates["roofrat"]), string.Join(", ", rates.Select(r => FormattableString.Invariant($"{r.Key} {r.Value:0.0} %"))));
            c.Check("imprecise: the Roof-rat is 3 to 20 points over the mean of the others (D-54, D-59)", lead is >= 2.999f and <= 20.001f, all);
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    /// <summary>Seeds skipped before the first one of the bench: <c>--from=</c>, to try something on seeds that are not those of the measure.</summary>
    private static int FirstRun()
    {
        string arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--from=", StringComparison.Ordinal));
        return arg == null ? 0 : arg["--from=".Length..].ToInt();
    }

    /// <summary>The trades of the bench, or the one of <c>--trade=</c>.</summary>
    private static string[] FlightTrades()
    {
        string arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--trade=", StringComparison.Ordinal));
        return arg == null ? RoofTrades : new[] { arg["--trade=".Length..] };
    }
}

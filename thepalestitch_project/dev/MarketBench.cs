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
/// The bench of the market (M2.15, D-09, D-54): from the foot of the gutter to
/// the drain, played by a man who reacts <see cref="RoofReaction"/> late and
/// does not keep to the middle of the lane. The careless ones each forget one
/// thing: the corner, the marks on the ground, moving at all.
/// </summary>
public static partial class Scenarios
{
    private enum MarketWay
    {
        /// <summary>Stops at the corner, lets the arrow go by, answers the marks.</summary>
        Careful,
        /// <summary>Runs all the way and never stops, not even at the corner.</summary>
        NoStop,
        /// <summary>Stops at the corner, then runs the lanes straight and looks at no mark.</summary>
        Straight,
        /// <summary>As the careful one, but stops among the stalls in the open.</summary>
        Stands,
    }

    /// <summary>One crossing: how it ended and what it cost.</summary>
    private sealed record Crossing(string Trade, int Seed, bool Reached, string End, double Seconds, int Wounds, int CornerHits, double FirstAfterCorner,
        float Nearest, int Answers, double AtDrain, List<ArrowWatch.Shot> Shots, string Story);

    /// <summary>How far beside the middle of the lane he may walk, metres.</summary>
    private const float LaneError = 0.45f;

    private static async Task<Crossing> CrossMarket(ScenarioContext c, string trade, int seed, MarketWay way)
    {
        SetRoofTrade(trade);
        RooftopsLevel level = await LoadMarket(c, RooftopsLevel.SectionGutter, 1, seed);
        var bot = new RoofBot(c, level) { ToTheDrain = true };
        using var watch = new ArrowWatch(level, () => bot.Time);
        var corner = level.GetNode<BarrageArcher>("MarketArchers/Corner");
        var guards = level.GetNode<RoofPursuit>("MarketWatch");
        var attempt = level.GetNode<LevelAttempt>("Attempt");
        var hand = new Random(unchecked(seed * 6007 + 11));
        PlayerController p = bot.Player;
        float nearest = float.PositiveInfinity;
        int answers = 0, known = 0;
        double answerAt = double.PositiveInfinity, atDrain = -1;
        ArrowWatch.Shot threat = null, answered = null;
        double reaction = OS.GetCmdlineUserArgs().Contains("--late") ? 0.5 : RoofReaction;
        bool answersMarks = way is MarketWay.Careful or MarketWay.Stands;

        async Task Tick()
        {
            await bot.Tick();
            watch.Tick();
            if (atDrain < 0 && attempt.Section == RooftopsLevel.SectionDrain) { atDrain = bot.Time; bot.Log("the drain"); }
            if (watch.Shots.Count > known)
            {
                known = watch.Shots.Count;
                threat = watch.Shots[^1];
                answerAt = bot.Time + reaction;
            }
            if (guards.Running && !bot.Over)
                foreach (Node child in guards.GetChildren())
                    if (child is LanternBearer { Visible: true } man) nearest = Mathf.Min(nearest, man.GlobalPosition.DistanceTo(p.GlobalPosition));
        }

        // The way he means to go, each bend missed by his own error.
        Vector3[] middle = level.GetNode<PatrolRoute>("Market/Way").Points;
        var points = new Vector3[middle.Length - 1];
        for (int i = 0; i < points.Length; i++)
            points[i] = middle[i + 1] + new Vector3((hand.NextSingle() * 2f - 1f) * LaneError, 0f, (hand.NextSingle() * 2f - 1f) * LaneError);
        points[^1] = new Vector3(-54.4f, 0f, -13f + (hand.NextSingle() * 2f - 1f) * LaneError);

        // Where he is along his own way after some metres: the marks lie round the bends too.
        Vector3 After(int next, float metres)
        {
            Vector3 at = p.GlobalPosition;
            for (int i = next; i < points.Length; i++)
            {
                float leg = ScenarioContext.Flat(at, points[i]);
                if (metres <= leg) return at.MoveToward(points[i] with { Y = at.Y }, metres);
                metres -= leg;
                at = points[i] with { Y = at.Y };
            }
            return at;
        }

        // The fastest pace that does not bring him under the arrow he has seen; below 0 = no arrow to answer.
        float Answer(int next)
        {
            if (!answersMarks || threat == null || threat.EndedAt >= 0 || bot.Time < answerAt) return -1f;
            float left = Mathf.Max(0f, (float)(threat.LoosedAt + threat.Flight - bot.Time));
            foreach (float speed in new[] { p.RunSpeed, p.WalkSpeed, 0f })
                if (ScenarioContext.Flat(After(next, speed * left), threat.Aim) >= MarkNear) return speed;
            return 0f;
        }

        const double limit = 40.0;
        async Task<bool> Go(int next)
        {
            while (true)
            {
                if (bot.Over || bot.Time > limit) { bot.Stop(); return false; }
                if (bot.Near(points[next], 0.45f)) return true;
                float pace = Answer(next);
                if (pace >= 0f && pace < p.RunSpeed && answered != threat) { answered = threat; answers++; }
                if (pace == 0f) bot.Stop();
                else
                {
                    bot.Run(pace < 0f || pace == p.RunSpeed);
                    bot.Steer(points[next]);
                }
                await Tick();
            }
        }

        try
        {
            bool ok = true;
            if (way != MarketWay.NoStop)
            {
                // To the corner; there he waits for the arrow and goes when it has landed.
                var wait = new Vector3(-40.2f + hand.NextSingle() * 0.8f, 0f, -17f);
                while (!bot.Over && !bot.Near(wait, 0.3f) && bot.Time < limit)
                {
                    bot.Run(!bot.Near(wait, SlowDown));
                    bot.Steer(wait);
                    await Tick();
                }
                bot.Stop();
                bot.Log("at the corner");
                while (!bot.Over && bot.Time < limit && !watch.Shots.Any(s => s.Archer == corner.Name && s.EndedAt >= 0 && bot.Time - s.EndedAt >= RoofReaction)) await Tick();
                bot.Log("off");
            }
            for (int i = 0; ok && i < points.Length; i++)
            {
                ok = await Go(i);
                if (way != MarketWay.Stands || i != 1) continue;
                // In the open between the stalls, half way along the next lane.
                Vector3 open = points[1].Lerp(points[2], 0.5f);
                while (!bot.Over && !bot.Near(open, 0.4f)) { bot.Steer(open); await Tick(); }
                bot.Stop();
                while (!bot.Over && bot.Time < limit) await Tick();
            }
            bot.Stop();
            RoofBot.Interact(true);
            while (!bot.Over && bot.Time < limit) await Tick();
        }
        finally
        {
            bot.Stop();
            RoofBot.Interact(false);
        }
        string end = level.Escaped ? "away" : !bot.Fell ? "stopped" : p.HealthValue <= 0f ? "arrows" : nearest <= 1.4f ? "taken" : "fell";
        bot.Log(end);
        ArrowWatch.Shot first = watch.Shots.FirstOrDefault(s => s.Archer == corner.Name);
        ArrowWatch.Shot after = watch.Shots.FirstOrDefault(s => s.Archer != corner.Name);
        return new Crossing(trade, seed, level.Escaped, end, bot.Time, p.WoundCount, watch.Shots.Count(s => s.Archer == corner.Name && s.Struck),
            first == null || after == null ? -1 : after.LoosedAt - first.LoosedAt, nearest, answers, atDrain, watch.Shots, bot.Story);
    }

    private static async Task<List<Crossing>> CrossAll(ScenarioContext c, string trade, MarketWay way, int runs)
    {
        var all = new List<Crossing>();
        for (int i = 0; i < runs; i++) all.Add(await CrossMarket(c, trade, ScenarioContext.DefaultSeed + FirstRun() + i, way));
        c.Note(FormattableString.Invariant($"{way}, {trade}: {all.Count(f => f.Reached)}/{runs}, {string.Join(", ", all.GroupBy(f => f.End).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))}; {all.Average(f => f.Seconds):0.0} s, {all.Average(f => f.Wounds):0.00} wounds, {all.Average(f => f.Shots.Count):0.0} arrows, {all.Average(f => f.Answers):0.0} marks answered, nearest lantern {all.Min(f => f.Nearest):0.0} m"));
        bool stories = OS.GetCmdlineUserArgs().Contains("--stories");
        foreach (Crossing f in all.Where(f => stories || f.Reached != (way == MarketWay.Careful)).Take(stories ? 99 : 2)) c.Note($"  seed {f.Seed}: {f.Story} | {string.Join(", ", f.Shots.Select(s => FormattableString.Invariant($"{s.Archer} {s.LoosedAt:0.0} at ({s.Aim.X:0.0}; {s.Aim.Z:0.0}), he from ({s.ManAtStart.X:0.0}; {s.ManAtStart.Z:0.0}) to ({s.ManAtEnd.X:0.0}; {s.ManAtEnd.Z:0.0}) in {s.EndedAt - s.LoosedAt:0.00} s{(s.Struck ? " STRUCK" : "")}")))}");
        return all;
    }

    // ------------------------------------------------ market_reference

    /// <summary>
    /// A2, A4, D-54. From the foot of the gutter to the open drain: every trade
    /// gets away at least 80 % of the times, the best no more than 10 points over
    /// the worst; whoever stops at the corner is never struck by its arrow and has
    /// 3.5 s before the next; every arrow is announced. <c>--runs</c>, <c>--from=</c>, <c>--trade=</c> as for the roofs; <c>--late</c> doubles his reaction to 0.5 s (a measure, not a criterion).
    /// With <c>--negative</c> he never stops: the checks must fail.
    /// </summary>
    private static async Task MarketReference(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            var rates = new List<float>();
            foreach (string trade in FlightTrades())
            {
                List<Crossing> all = await CrossAll(c, trade, ScenarioContext.Negative ? MarketWay.NoStop : MarketWay.Careful, Runs());
                float rate = (float)all.Count(f => f.Reached) / all.Count;
                rates.Add(rate);
                c.Check($"{trade}: gets away through the drain at least 80 % of the times (D-09)", rate >= 0.8f, FormattableString.Invariant($"{rate * 100:0} %"));
                c.Check($"{trade}: stopped at the corner, never struck by its arrow (A4)", all.Sum(f => f.CornerHits) == 0 && all.All(f => f.Shots.Count > 0), $"{all.Sum(f => f.CornerHits)} of {all.Count}");
                var free = all.Where(f => f.FirstAfterCorner >= 0 && f.CornerHits == 0).Select(f => f.FirstAfterCorner).ToList();
                c.Check($"{trade}: 3.5 s free after that arrow", free.Count == 0 || free.Min() >= 3.48, free.Count == 0 ? "no other arrow" : FormattableString.Invariant($"{free.Min():0.00} s at least"));
                CheckWarned(c, $"market, {trade}", all.SelectMany(f => f.Shots.Where(s => s.EndedAt >= 0)).ToList());
            }
            if (rates.Count > 1)
                c.Check("market: best and worst trade within 10 points (D-54)", rates.Max() - rates.Min() <= 0.1001f, FormattableString.Invariant($"{(rates.Max() - rates.Min()) * 100:0} points"));
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ market_careless

    /// <summary>
    /// A3. The careless crossings: each gets away at most 10 % of the times. A share near 10 % is not judged on
    /// 10 seeds (S-13): 50 unless <c>--runs</c> says more. Without <c>--trade=</c> only two trades: here the
    /// others play step by step as the cutpurse, the garrotter alone staggers less. With <c>--negative</c> they are careful: the checks must fail.
    /// </summary>
    private static async Task MarketCareless(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            string[] trades = FlightTrades().Length == 1 ? FlightTrades() : new[] { "cutpurse", "garrotter" };
            int runs = Mathf.Max(50, Runs());
            foreach (MarketWay way in new[] { MarketWay.NoStop, MarketWay.Straight, MarketWay.Stands })
                foreach (string trade in trades)
                {
                    List<Crossing> all = await CrossAll(c, trade, ScenarioContext.Negative ? MarketWay.Careful : way, runs);
                    float rate = (float)all.Count(f => f.Reached) / all.Count;
                    c.Check($"{way}, {trade}: gets away at most 10 % of the times (D-09)", rate <= 0.1001f, FormattableString.Invariant($"{rate * 100:0} %"));
                }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ market_whole_flight

    /// <summary>
    /// The seam between the two benches: the reference flight over the roofs goes
    /// on, with the lanterns behind him, to the pot, the gutter and the ground. At least 80 %
    /// of the times for every trade. With <c>--negative</c> he runs straight: the checks must fail.
    /// </summary>
    private static async Task MarketWholeFlight(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach (string trade in FlightTrades())
            {
                var flights = new List<Flight>();
                for (int i = 0; i < Runs(); i++) flights.Add(await Flee(c, trade, ScenarioContext.DefaultSeed + i, ScenarioContext.Negative ? FlightWay.Straight : FlightWay.Covers, Precise, down: true));
                c.Note(FormattableString.Invariant($"whole flight, {trade}: {flights.Count(f => f.Reached)}/{flights.Count}, {string.Join(", ", flights.GroupBy(f => f.End).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))}; {flights.Average(f => f.Seconds):0.0} s, {flights.Average(f => f.Wounds):0.00} wounds, nearest lantern {flights.Min(f => f.Slack):0.0} m"));
                foreach (Flight f in flights.Where(f => !f.Reached).Take(2)) c.Note($"  seed {f.Seed}: {f.Story}");
                c.Check($"{trade}: from the dormer to the foot of the gutter at least 80 % of the times", Rate(flights) >= 0.8f, FormattableString.Invariant($"{Rate(flights) * 100:0} %"));
            }
        }
        finally
        {
            RoofBot.Interact(false);
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ market_trades

    /// <summary>
    /// Order §4, D-54. The same three works for every trade: the grease (the
    /// cutpurse takes it at a run, the legs never stopped), the slide (4.2 s for the poisoner), the drain
    /// (2 s for the garrotter); the roof rat has nothing of his own here. With <c>--negative</c> all are the roof rat: the checks must fail.
    /// </summary>
    private static async Task MarketTrades(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach (string trade in RoofTrades)
            {
                RooftopsLevel level = await LoadRoofs(c, ScenarioContext.Negative ? "roofrat" : trade);
                var bot = new RoofBot(c, level) { ToTheDrain = true };
                var pot = level.GetNode<PickupItem>("Market/Grease");
                var gutter = level.GetNode<SlideDescent>("Market/Gutter");
                PlayerController p = c.Player;

                // Running past the pot with the key held.
                PutOnRoof(c, new Vector3(-30.5f, 5.05f, -20.9f));
                await bot.Tick();
                var past = new Vector3(-27.2f, 5.05f, -20.9f);
                bool locked = false;
                double pressed = -1, taken = -1;
                while (bot.Time < 3.0 && taken < 0)
                {
                    bot.Run(true);
                    if (pressed < 0) bot.Steer(past);
                    if (pressed < 0 && p.Focus == pot) { RoofBot.Interact(true); pressed = bot.Time; }
                    await bot.Tick();
                    locked |= p.InputLocked;
                    if (pot.IsTaken) taken = bot.Time;
                }
                RoofBot.Interact(false);
                bot.Stop();
                double took = taken - pressed;
                bool cutpurse = trade == "cutpurse", poisoner = trade == "poisoner", garrotter = trade == "garrotter";
                c.Check($"grease, {trade}: {(cutpurse ? "in passing, never stopped" : "half a second, standing")}", taken >= 0 && (cutpurse ? took < 0.05 && !locked : Math.Abs(took - 0.5) < 0.06 && locked),
                    FormattableString.Invariant($"{took:0.000} s, stopped {locked}"));

                PutOnRoof(c, AtGutter);
                await bot.Tick();
                await Press(bot, 0.05);
                double top = -1, down = -1;
                while (bot.Time < 14.0 && down < 0 && !bot.Over)
                {
                    await bot.Tick();
                    if (top < 0 && gutter.Rider != null && p.GlobalPosition.Y < 4.99f) top = bot.Time;
                    if (top >= 0 && gutter.Rider == null) down = bot.Time;
                }
                double slide = poisoner ? 4.2 : 4.65;
                c.Check(FormattableString.Invariant($"gutter, {trade}: {slide:0.0} s"), down > 0 && Math.Abs(down - top - slide) < 0.06, FormattableString.Invariant($"{down - top:0.00} s"));

                level = await LoadMarket(c, RooftopsLevel.SectionDrain, 2);
                bot = new RoofBot(c, level) { ToTheDrain = true };
                await bot.Tick();
                RoofBot.Interact(true);
                while (bot.Time < 6.0 && !level.Escaped) await bot.Tick();
                RoofBot.Interact(false);
                double work = garrotter ? 2.0 : 3.0;
                c.Check(FormattableString.Invariant($"drain, {trade}: {work:0} s"), level.Escaped && Math.Abs(bot.Time - work) < 0.12, FormattableString.Invariant($"{bot.Time:0.00} s"));
            }
        }
        finally
        {
            RoofBot.Interact(false);
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ market_archers

    /// <summary>
    /// A4, order §2. From its post every archer of the market reaches at least
    /// 80 % of the lane he covers (the rows, the tents and the cross count); no
    /// two cover the same ground, nor does any archer of the roofs. Whoever
    /// hangs on the gutter is shot at twice, in sight, and struck by none,
    /// whatever his trade. Whoever stops anywhere at the corner is not struck by
    /// its arrow, which falls in front of him, from 1.2 to 4.5 m off. <c>--sweep</c> tries other posts. With <c>--negative</c>
    /// the arrows of the lanes fly 2 s and the man at the corner walks on: the checks must fail.
    /// </summary>
    private static async Task MarketArchers(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            RooftopsLevel level = await LoadRoofs(c, "cutpurse");
            c.Player.InputLocked = true;
            var way = new WrittenRoute(level.GetNode<PatrolRoute>("Market/Way").Points);
            var archers = level.GetNode("MarketArchers").GetChildren().OfType<ArcherPost>().ToList();
            if (OS.GetCmdlineUserArgs().Contains("--sweep"))
            {
                SweepMarket(c, way, archers);
                return;
            }
            foreach (ArcherPost archer in archers)
            {
                (float reach, string blind) = LaneReach(c, archer.Bow, archer.Score, way, ScenarioContext.Negative ? 2f : archer.Score.FlightSeconds);
                c.Check($"{archer.Name} reaches at least 80 % of his lane", reach >= 0.8f, FormattableString.Invariant($"{reach * 100:0} %, blind: {blind}"));
                int shared = archers.Concat(level.GetNode("Archers").GetChildren().OfType<ArcherPost>()).Where(o => o != archer)
                    .Sum(o => archer.Score.Zones.Sum(a => o.Score.Zones.Count(b => a.Intersects(b))));
                c.Check($"{archer.Name}: nobody else covers his ground", shared == 0, $"{shared} zones overlap");
            }

            // Down the gutter: two arrows, none strikes.
            foreach (string trade in RoofTrades)
            {
                level = await LoadRoofs(c, trade);
                var bot = new RoofBot(c, level) { ToTheDrain = true };
                using var watch = new ArrowWatch(level, () => bot.Time);
                level.GetNode<SlideDescent>("Market/Gutter").Greased = true;
                level.GetNode<ArrowPool>("Arrows").Target = c.Player;
                PutOnRoof(c, AtGutter);
                await bot.Tick();
                await Press(bot, 0.05);
                while (bot.Time < 7.0 && !bot.Over && level.GetNode<LevelAttempt>("Attempt").Section != RooftopsLevel.SectionGutter) { await bot.Tick(); watch.Tick(); }
                await bot.Tick();
                c.Check($"{trade}, on the gutter: two arrows in the wall, none strikes", watch.Shots.Count == 2 && watch.Shots.All(s => s.EndedAt >= 0) && bot.Player.WoundCount == 0,
                    $"{watch.Shots.Count} arrows, {bot.Player.WoundCount} wounds");
                CheckWarned(c, $"{trade}, on the gutter", watch.Shots);
            }

            // Stopped at the corner, at eight places.
            int struck = 0, loosed = 0, still = 0;
            float near = float.PositiveInfinity, far = 0f;
            foreach (Vector3 at in new Vector3[]
            {
                new(-38.9f, 0f, -17f), new(-39.6f, 0f, -17.8f), new(-39.6f, 0f, -16.2f), new(-40.4f, 0f, -17f), new(-41f, 0f, -17f),
                new(-41.8f, 0f, -17.8f), new(-41.6f, 0f, -16.4f), new(-41f, 0f, -15f),
            })
                for (int k = 0; k < 4; k++)
                {
                    level = await LoadMarket(c, RooftopsLevel.SectionGutter, 1, ScenarioContext.DefaultSeed + k);
                    var bot = new RoofBot(c, level) { ToTheDrain = true };
                    using var watch = new ArrowWatch(level, () => bot.Time);
                    while (bot.Time < 6.0 && !bot.Over && !watch.Shots.Any(s => s.EndedAt >= 0))
                    {
                        Vector3 to = ScenarioContext.Negative ? new Vector3(-41f, 0f, -8f) : at;
                        if (ScenarioContext.Negative && c.Player.GlobalPosition.X > -40.6f) to = new Vector3(-41f, 0f, -17f);
                        bot.Run(!bot.Near(at, SlowDown));
                        if (!ScenarioContext.Negative && bot.Near(at, 0.12f)) bot.Stop(); else bot.Steer(to);
                        await bot.Tick();
                        watch.Tick();
                    }
                    bot.Stop();
                    if (c.Hud.VisibleHintKey == "HINT_CORNER") still++;
                    loosed += watch.Shots.Count;
                    struck += c.Player.WoundCount;
                    if (watch.Shots.Count == 0) continue;
                    float off = ScenarioContext.Flat(watch.Shots[0].Aim, c.Player.GlobalPosition);
                    near = Mathf.Min(near, off);
                    far = Mathf.Max(far, off);
                }
            c.Check("stopped at the corner, anywhere: the arrow comes and never strikes (A4)", loosed == 32 && struck == 0, $"{loosed} arrows, {struck} struck");
            c.Check("once the arrow has left, its warning is off the screen", still == 0, $"{still} times still there");
            c.Check("it falls in front of him, 1.2 to 4.5 m off", near >= 1.2f && far <= 4.5f, FormattableString.Invariant($"{near:0.00} to {far:0.00} m"));
        }
        finally
        {
            RoofBot.Interact(false);
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    /// <summary>Share of the lane in an archer's zones, in the middle and 0.7 m on either side, where his arrow gets to the ground, and where it does not.</summary>
    private static (float Reach, string Blind) LaneReach(ScenarioContext c, Vector3 bow, ArcherScoreDef score, WrittenRoute way, float flight)
    {
        int all = 0, met = 0;
        var blind = new List<string>();
        for (float d = 0f; d <= way.Length; d += 0.25f)
        {
            foreach (float side in new[] { -0.7f, 0f, 0.7f })
            {
                Vector3 at = way.Beside(d, side);
                if (!score.Covers(at)) continue;
                all++;
                Node stop = StopsArrow(c, bow, at + Vector3.Up * 0.05f, flight, 24);
                if (stop == null) met++;
                else if (blind.Count < 6) blind.Add(FormattableString.Invariant($"({at.X:0.0}; {at.Z:0.0}) {stop.Name}"));
            }
        }
        return (all > 0 ? (float)met / all : 0f, string.Join(", ", blind));
    }

    /// <summary>The tool that chose the posts (<c>--sweep</c>, never in the verify): the free ground round the market, three times of flight.</summary>
    private static void SweepMarket(ScenarioContext c, WrittenRoute way, List<ArcherPost> archers)
    {
        foreach (ArcherPost archer in archers)
        {
            var rows = new List<(float Reach, string Text)>();
            foreach (float flight in new[] { 0.8f, 1.0f, 1.2f })
                for (float x = -59f; x <= -37f; x += 1f)
                    foreach (float z in new[] { -4.5f, -3.5f, -8f, -13f, -16.5f, -17.5f, -20.5f })
                    {
                        if (FirstMet(c, new Vector3(x, 20f, z), new Vector3(x, -1f, z)) is not { } met || met.At.Y > 0.1f) continue;
                        (float reach, _) = LaneReach(c, new Vector3(x, 1.4f, z), archer.Score, way, flight);
                        rows.Add((reach, FormattableString.Invariant($"({x:0}; {z:0.0}) {flight:0.0} s {reach * 100:0} %")));
                    }
            c.Note($"{archer.Name}: {rows.Count(r => r.Reach >= 0.8f)} of {rows.Count} reach 80 %");
            foreach (var group in rows.Where(r => r.Reach >= 0.8f).Chunk(8).Take(8)) c.Note("  " + string.Join("; ", group.Select(r => r.Text)));
        }
    }

    // ------------------------------------------------ market_watch

    /// <summary>
    /// Order §3, A6. The pursuers of the roofs stop a second where the plank
    /// fell, lay their own and end at the gutter; they take nobody who hangs on
    /// it. On the ground two men climb the cart 8 s after he is down and run the
    /// lane to the drain at 4 m/s: whoever stays at the foot, in a bend or at
    /// the drain is taken. Starting again from the drain every trade has the time to
    /// force it. With <c>--negative</c> the watch stays at home and he waits 6 s at the drain: the checks must fail.
    /// </summary>
    private static async Task MarketWatch(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            // The roofs: the plank, the board, the end of the path, a man on the gutter.
            RooftopsLevel level = await LoadRoofs(c, "cutpurse", threats: true);
            QuietArchers(level);
            var bot = new RoofBot(c, level) { ToTheDrain = true };
            var roofs = level.GetNode<RoofPursuit>("Pursuit");
            var gutter = level.GetNode<SlideDescent>("Market/Gutter");
            var board = level.GetNode<Node3D>("Visual/Market/WatchPlank");
            level.GetNode<FallZone>("FallZone").ProcessMode = Node.ProcessModeEnum.Disabled;
            double bridged = -1, ended = -1, stoppedAt = -1;
            roofs.Bridged += () => bridged = bot.Time;
            roofs.AtTheEnd += () => ended = bot.Time;
            RoofPlank(level, "YieldingPlank").Break();
            PutOnRoof(c, new Vector3(-44.4f, 0.05f, -11f));   // out of the way, unseen
            c.Player.InputLocked = true;
            roofs.Begin(c.Player, ScenarioContext.Negative ? 100f : 0f);
            float last = -1f;
            while (bot.Time < 60.0 && ended < 0)
            {
                await bot.Tick();
                if (stoppedAt < 0 && roofs.Travelled > 1f && roofs.Travelled == last) stoppedAt = bot.Time;
                last = roofs.Travelled;
                if (bridged >= 0 && gutter.Rider == null && !gutter.Greased && roofs.Travelled > roofs.RouteLength - 7f)
                {
                    // Now he takes hold of the gutter, with the lanterns at his heels.
                    gutter.Greased = true;
                    PutOnRoof(c, new Vector3(-35.2f, 5.05f, -17f));
                    gutter.Interact(c.Player);
                }
            }
            c.Check("where the plank fell they stop a second and lay their own", bridged >= 0 && Math.Abs(bridged - stoppedAt - 1.0) < 0.1 && board.Visible, FormattableString.Invariant($"{bridged - stoppedAt:0.00} s"));
            bool shout = c.Hud.VisibleHintKey == "PROLOGUE_SHOUT_ROOFS";
            await bot.Stand(0.5);
            c.Check("they end at the gutter and take nobody who hangs on it, and shout", ended >= 0 && !bot.Fell && shout && gutter.Rider != null, $"{c.Hud.VisibleHintKey}");

            // The ground: when they are in, how fast, whom they take.
            foreach ((string name, Vector3 at) in new[]
            {
                ("at the foot of the gutter", new Vector3(-35.4f, 0.05f, -16.2f)), ("in the bend of the corner", new Vector3(-41.8f, 0.05f, -17.8f)),
                ("in the next bend", new Vector3(-40.2f, 0.05f, -7.2f)), ("in the third", new Vector3(-48.8f, 0.05f, -7.2f)), ("past the drain", new Vector3(-56.8f, 0.05f, -13.8f)),
            })
            {
                level = await LoadMarket(c, RooftopsLevel.SectionGutter, 1);
                bot = new RoofBot(c, level) { ToTheDrain = true };
                var guards = level.GetNode<RoofPursuit>("MarketWatch");
                foreach (Node a in level.GetNode("MarketArchers").GetChildren()) ((ArcherPost)a).ProcessMode = Node.ProcessModeEnum.Disabled;
                if (ScenarioContext.Negative) guards.ProcessMode = Node.ProcessModeEnum.Disabled;
                var first = guards.GetNode<Node3D>("First");
                PutOnRoof(c, at);
                double inAt = -1;
                while (bot.Time < 25.0 && !bot.Over)
                {
                    await bot.Tick();
                    if (inAt < 0 && guards.Running && first.GlobalPosition.Z > -19.2f && first.GlobalPosition.X < -34f) inAt = bot.Time;
                }
                c.Check($"whoever stays {name} is taken", bot.Fell, FormattableString.Invariant($"at {bot.FellAt:0.0} s"));
                if (name.StartsWith("at the foot")) c.Check("they are in the market 8 s after he is down", Math.Abs(inAt - 8.0) < 0.25, FormattableString.Invariant($"{inAt:0.00} s"));
            }

            // From the drain: always in time.
            foreach (string trade in RoofTrades)
            {
                SetRoofTrade(trade);
                level = await LoadMarket(c, RooftopsLevel.SectionDrain, 2);
                bot = new RoofBot(c, level) { ToTheDrain = true };
                float margin = float.PositiveInfinity;
                await bot.Stand(ScenarioContext.Negative ? 6.0 : 2.0);   // a second to look round, one to find the key
                RoofBot.Interact(true);
                while (bot.Time < 20.0 && !bot.Over)
                {
                    await bot.Tick();
                    margin = Mathf.Min(margin, level.GetNode<Node3D>("MarketWatch/First").GlobalPosition.DistanceTo(c.Player.GlobalPosition));
                }
                RoofBot.Interact(false);
                c.Check($"{trade}, from the drain: 2 s lost and still away in time (A6)", level.Escaped, FormattableString.Invariant($"at {bot.Time:0.0} s, the watch {margin:0.0} m off"));
            }
            // And the lead itself: whoever does nothing there is taken after 8 s.
            level = await LoadMarket(c, RooftopsLevel.SectionDrain, 2);
            bot = new RoofBot(c, level) { ToTheDrain = true };
            if (ScenarioContext.Negative) level.GetNode<RoofPursuit>("MarketWatch").ProcessMode = Node.ProcessModeEnum.Disabled;
            while (bot.Time < 20.0 && !bot.Over) await bot.Tick();
            c.Check("at the drain the watch is 8 s away", bot.Fell && Math.Abs(bot.FellAt - 8.0) < 0.6, FormattableString.Invariant($"{bot.FellAt:0.00} s"));
        }
        finally
        {
            RoofBot.Interact(false);
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }
}

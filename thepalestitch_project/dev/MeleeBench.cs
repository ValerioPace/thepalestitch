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
/// The bench of the fight (M2.20, CR-070; ORDINE M2.20 §5, A2–A7), in
/// <see cref="MeleeYard"/>. Two people play it, with the keys and nothing else:
///
/// the <b>attentive</b> one watches the bodies. He notices what a foe does only
/// <see cref="NoticeSeconds"/> to <see cref="NoticeSeconds"/> + <see cref="NoticeSpread"/>
/// after it begins, steps out of the way of a blow, strikes when the way is free,
/// and draws back to get his breath;
///
/// the <b>random</b> one walks at the nearest foe and clicks when it comes to
/// him, without looking at what is being prepared for him. He turns to
/// it as late as the other notices a warning.
/// </summary>
public static partial class Scenarios
{
    /// <summary>The attentive player notices a warning this late, seconds, and at most this much later still.</summary>
    private const float NoticeSeconds = 0.3f, NoticeSpread = 0.1f;

    /// <summary>The random one clicks this often, seconds: at least, at most.</summary>
    private const float ClickMin = 0.15f, ClickMax = 0.9f;

    /// <summary>Seeds a trade from which the bench is judged (ORDINE M2.20 §5); with fewer, as in the verify, chance counts too much.</summary>
    private const int JudgedRuns = 50;

    /// <summary>A fight that lasts longer than this is not won, seconds.</summary>
    private const double MeleeLimit = 60.0;

    /// <summary>A blow about to come: from where, which way, how far and how wide.</summary>
    private readonly record struct Danger(Vector3 From, Vector3 Way, float Reach, float HalfWidth)
    {
        /// <summary>Whether a man standing at <paramref name="feet"/> would take it, with some margin.</summary>
        public bool Threatens(Vector3 feet, float margin) => Rules.MeleeRules.Cuts(new(From.X - Way.X * margin, From.Z - Way.Z * margin), new(Way.X, Way.Z), new(feet.X, feet.Z), Reach + 2f * margin, HalfWidth + margin);
    }

    /// <summary>One fight.</summary>
    private sealed record Bout(string Trade, int Seed, bool Won, float Health, double Seconds, int Wounds, int Fallen, string Story);

    /// <summary>Who plays: he sees the foes, late, and presses keys.</summary>
    private sealed class Fighter
    {
        private readonly ScenarioContext _c;
        private readonly MeleeRing _ring;
        private readonly Random _random;
        private readonly bool _attentive, _patient;
        private readonly Dictionary<IMeleeFoe, double> _noticeAt = new();
        private readonly List<string> _story = new();
        private readonly List<Danger> _dangers = new();
        private double _nextClick, _nextLook, _strafeUntil;
        private Vector3 _heading;
        private float _strafe = 1f;
        private bool _resting;
        /// <summary>He holds this place and lets them come: he springs away, but not down the next stretch. Null = the yard, where he goes after them.</summary>
        public Vector3? Ground { get; init; }
        private bool Stays => Ground != null;
        private float Strayed(Vector3 at) => Ground is { } ground ? Mathf.Max(0f, ScenarioContext.Flat(at, ground) - 1.6f) : 0f;
        private int _wounds, _held, _felt;

        public Fighter(ScenarioContext c, MeleeRing ring, int seed, bool attentive, bool patient = false)
        {
            _patient = patient;
            _c = c;
            _ring = ring;
            _attentive = attentive;
            _random = new Random(unchecked(seed * 7919 + 13));
        }

        public double Time { get; private set; }
        private PlayerController Me => _c.Player;
        public string Story => string.Join(", ", _story);
        private void Log(string what) => _story.Add(FormattableString.Invariant($"{Time:0.0} {what}"));

        /// <summary>What a foe is about to do, if it shows.</summary>
        private static Danger? Read(IMeleeFoe foe) => foe switch
        {
            Rat { Now: Rat.Mood.Gathering or Rat.Mood.Leaping } rat => new Danger(rat.Place, rat.LeapWay, rat.Def.LeapMetres + rat.Def.BiteMetres, rat.Def.BiteMetres),
            Swordsman { Now: Swordsman.Mood.Raising } man => new Danger(man.Place, man.BlowWay, man.Def.Reach, man.Def.HalfWidth),
            _ => null,
        };

        public async Task<bool> Fight(Func<bool> won)
        {
            while (Time < MeleeLimit && Me.Alive && !won())
            {
                if (Me.WoundCount > _wounds)
                {
                    _wounds = Me.WoundCount;
                    Log($"hurt {Me.HealthValue:0} ({Me.Arm?.Now}{(_dangers.Count > 0 ? ", seen" : "")})");
                }
                if (_ring.Foes.OfType<Swordsman>().Sum(m => (int)Math.Round(m.Taken * 2f)) is var felt && felt != _felt)
                {
                    Log($"blows felt {felt / 2f:0.0}");
                    _felt = felt;
                }
                if (_attentive) Watch(); else Flail();
                await _c.Frames(1);
                if (_held > 0 && --_held == 0)
                {
                    Input.ActionRelease(InputActions.Attack);
                    Input.ActionRelease(InputActions.Jump);
                }
                Time += ScenarioContext.Step;
            }
            ReleaseMovement();
            Input.ActionRelease(InputActions.Attack);
            Input.ActionRelease(InputActions.Jump);
            Log(Me.Alive ? won() ? "won" : "late" : "dead");
            if (Me.Alive && !won()) Log($"he at {Me.GlobalPosition}, breath {Me.StaminaValue:0}; left: " + string.Join(" ", _ring.Foes.Where(f => f.Standing).Select(f => $"{(f as Rat)?.Now} {f.Place}")));
            return Me.Alive && won();
        }

        /// <summary>
        /// A key stroke. The engine reads it in the step after, so it stays down for three;
        /// while a key is down there is no other: pressed anew at every step it would never be read.
        /// </summary>
        private void Press(StringName action)
        {
            if (_held > 0) return;
            Input.ActionPress(action);
            _held = 3;
        }

        private IMeleeFoe Nearest() => _ring.Foes.Where(f => f.Standing && !(f is Rat { Now: Rat.Mood.Asleep or Rat.Mood.GoingHome }) && !(Stays && ScenarioContext.Flat(f.Place, Me.GlobalPosition) > 7f))
            .OrderBy(f => ScenarioContext.Flat(f.Place, Me.GlobalPosition)).FirstOrDefault();

        private void Flail()
        {
            if (Nearest() is not { } foe) { GoBack(Me.GlobalPosition); return; }
            if (Time >= _nextLook)
            {
                // Where the foe is now he knows as late as the other knows a warning.
                _nextLook = Time + NoticeSeconds + _random.NextDouble() * NoticeSpread;
                Vector3 to = foe.Place - Me.GlobalPosition;
                to.Y = 0f;
                _heading = to.Length() > 0.8f ? to : Vector3.Zero;
            }
            Walk(_heading);
            if (Time < _nextClick) return;
            _nextClick = Time + ClickMin + _random.NextDouble() * (ClickMax - ClickMin);
            Press(InputActions.Attack);
        }

        /// <summary>They have gone home: he goes after them, by the bend if he is in the court.</summary>
        private void GoBack(Vector3 me)
        {
            if (Ground is { } ground)
            {
                if (Strayed(me) > 0f && _ring.Clear(me, ground)) Walk(ground - me); else ReleaseMovement();
                return;
            }
            if (_ring.Foes.FirstOrDefault(f => f.Standing) is not { } foe) { ReleaseMovement(); return; }
            Vector3 goal = _ring.Clear(me, foe.Place) ? foe.Place : me.Z > 8.5f && Mathf.Abs(me.X + 4f) > 0.6f ? new Vector3(-4f, 0f, 9f) : new Vector3(-4f, 0f, 0f);
            Walk(goal - me);
        }

        private static void Walk(Vector3 way)
        {
            if (way.Length() < 0.05f) ReleaseMovement();
            else PressTowards(way.Normalized());
        }

        private void Watch()
        {
            Vector3 me = Me.GlobalPosition;
            _dangers.Clear();
            foreach (IMeleeFoe foe in _ring.Foes)
            {
                if (!foe.Standing || Read(foe) is not { } danger)
                {
                    _noticeAt.Remove(foe);
                    continue;
                }
                if (!_noticeAt.TryGetValue(foe, out double at)) _noticeAt[foe] = at = Time + NoticeSeconds + _random.NextDouble() * NoticeSpread;
                if (Time >= at) _dangers.Add(danger);
            }
            StaffArm arm = Me.Arm;
            bool free = arm is { Now: StaffArm.Phase.Ready };
            if (_dangers.Any(d => d.Threatens(me, 0.05f)))
            {
                Vector3 way = Escape(me, Me.Staff.StepMetres);
                Walk(way);
                if (free && !Me.Exhausted) Press(InputActions.Jump);
                return;
            }
            if (Nearest() is not { } foe1) { GoBack(me); return; }
            Vector3 to = foe1.Place - me;
            to.Y = 0f;
            float far = to.Length();
            if (Me.StaminaValue < 2f * Me.Staff.StrikeCost) _resting = true;
            else if (Me.StaminaValue > 0.45f * Me.StaminaMax) _resting = false;

            // Of those he could strike he takes the one he need turn least for.
            IMeleeFoe prey = null;
            float least = float.PositiveInfinity;
            float jitter = (float)_random.NextDouble() * 0.15f;
            foreach (IMeleeFoe foe in _ring.Foes)
            {
                if (!Open(foe)) continue;
                float then = ScenarioContext.Flat(foe.Place, me) - Speed(foe) * Me.Staff.StrikeSeconds;   // where he will be when the blow lands
                float turn = Turn(foe.Place - me);
                if (then > Me.Staff.Reach - 0.1f - jitter || turn >= least) continue;
                least = turn;
                prey = foe;
            }
            // With another one about to gather itself beside him he does not open himself to it.
            bool safe = !_ring.Foes.Any(f => f != prey && f is Rat { Now: Rat.Mood.Running } && ScenarioContext.Flat(f.Place, me) < 2.2f && Speed(f) > 1f);
            if (free && prey != null && !_resting && (_dangers.Count == 0 || prey is Swordsman) && safe)
            {
                if (least <= Me.Staff.AimHelpDegrees)
                {
                    Press(InputActions.Attack);
                    ReleaseMovement();
                }
                else Walk(prey.Place - me);   // turns to him
                return;
            }
            float angle = Turn(to);
            if (Time >= _strafeUntil)
            {
                _strafeUntil = Time + 0.6 + _random.NextDouble();
                _strafe = _random.Next(2) == 0 ? 1f : -1f;
            }
            if (_dangers.Count > 0 && !(foe1 is Swordsman && Open(foe1))) { ReleaseMovement(); return; }   // out of the way of a blow: he does not walk into it
            if (!_resting && foe1 is Swordsman && Open(foe1) && _dangers.All(d => !d.Threatens(me + to.Normalized() * 0.5f, 0.1f)))
            {
                Walk(to);   // he has missed: now is the time to go in
                return;
            }
            if (_resting && far < 2f) Walk(Escape(me, 1f));   // standing still the breath comes back sooner
            else if (far < 1f) Walk(-to);
            else if (far > 2.6f && Strayed(me) > 0.8f) GoBack(me);
            else if (far > 2.6f || angle > 40f) Walk(to);
            else ReleaseMovement();
        }

        /// <summary>Whether a foe is open to a blow: he comes on, or has just missed.</summary>
        private bool Open(IMeleeFoe foe) => foe.Standing && foe switch
        {
            Rat rat => rat.Now is Rat.Mood.Running or Rat.Mood.Pausing,
            // While his sword is down, or going up for a charged blow that falls elsewhere.
            // The patient one goes for the well placed blows only (D-63).
            Swordsman man when _patient => man.HasMissed && man.Now != Swordsman.Mood.Raising,
            Swordsman man => man.Now is Swordsman.Mood.Open || man is { Now: Swordsman.Mood.Raising, Charging: true },
            _ => true,
        };

        /// <summary>Degrees from where the body looks.</summary>
        private float Turn(Vector3 way) => Rules.MeleeRules.Degrees(new(-Mathf.Sin(Me.Visual.Rotation.Y), -Mathf.Cos(Me.Visual.Rotation.Y)), new(way.X, way.Z));

        /// <summary>How fast a foe comes at him, m/s.</summary>
        private float Speed(IMeleeFoe foe)
        {
            Vector3 to = Me.GlobalPosition - foe.Place;
            to.Y = 0f;
            return foe is CharacterBody3D body && to.Length() > 0.01f ? Mathf.Max(0f, body.Velocity.Dot(to.Normalized())) : 0f;
        }

        /// <summary>The way out: of eight, the one that ends out of every blow, off the walls and far from the others.</summary>
        private Vector3 Escape(Vector3 me, float metres)
        {
            Vector3 best = Vector3.Zero;
            float score = float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                Vector3 way = Vector3.Forward.Rotated(Vector3.Up, Mathf.Tau * i / 8f);
                float room = Room(me, way, metres);
                Vector3 end = me + way * room;
                float s = room * 0.5f - 0.7f * Strayed(end);
                foreach (Danger d in _dangers) if (d.Threatens(end, 0.1f)) s -= 5f;
                foreach (IMeleeFoe foe in _ring.Foes)
                    if (foe.Standing) s -= Mathf.Max(0f, 1.5f - ScenarioContext.Flat(foe.Place, end)) * 0.6f;
                if (s <= score) continue;
                score = s;
                best = way;
            }
            return best;
        }

        private float Room(Vector3 me, Vector3 way, float metres)
        {
            for (float m = metres; m > 0.2f; m -= 0.2f)
                if (_ring.Clear(me, me + way * (m + 0.4f))) return m;
            return 0f;
        }
    }

    /// <summary>Five rats, or as many as asked, in the corridor, all awake.</summary>
    private static async Task<Bout> FightRats(ScenarioContext c, string trade, int seed, bool attentive, int rats = 5)
    {
        MeleeYard yard = await LoadMeleeYard(c, trade, seed);
        yard.Put(new Vector3(-14f, 0.05f, 0f), -90f);   // he looks east
        c.Player.TakeStaff(yard.Ring);
        RatNest nest = yard.AddNest(new Vector3(-8f, 0f, 0f), rats);
        await c.Frames(4);
        nest.Wake();
        var man = new Fighter(c, yard.Ring, seed, attentive);
        bool won = await man.Fight(() => nest.Left == 0);
        return new Bout(trade, seed, won, c.Player.HealthValue, man.Time, c.Player.WoundCount, rats - nest.Left, man.Story);
    }

    /// <summary>So many men in the court, in front of him and to the sides, all awake.</summary>
    private static async Task<Bout> FightMen(ScenarioContext c, string trade, int seed, bool attentive, int men, bool patient = false)
    {
        MeleeYard yard = await LoadMeleeYard(c, trade, seed);
        yard.Put(MeleeYard.Court);
        c.Player.TakeStaff(yard.Ring);
        Swordsman[] all = RingOfMen(yard, men, 6f);
        await c.Frames(4);
        foreach (Swordsman man in all) man.Wake();
        var player = new Fighter(c, yard.Ring, seed, attentive, patient);
        bool won = await player.Fight(() => all.All(m => !m.Standing));
        return new Bout(trade, seed, won, c.Player.HealthValue, player.Time, c.Player.WoundCount, all.Count(m => !m.Standing), player.Story);
    }

    /// <summary>Men on an arc in front of the middle of the court, 45 degrees apart; eight close it.</summary>
    private static Swordsman[] RingOfMen(MeleeYard yard, int men, float metres)
    {
        var all = new Swordsman[men];
        for (int i = 0; i < men; i++)
        {
            float angle = Mathf.DegToRad(45f * (i - (men - 1) / 2f));
            all[i] = yard.AddMan(MeleeYard.Court with { Y = 0f } + Vector3.Forward.Rotated(Vector3.Up, angle) * metres);
        }
        return all;
    }

    private static int MeleeRuns(int least)
    {
        string arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--runs=", StringComparison.Ordinal));
        return arg == null ? least : arg["--runs=".Length..].ToInt();
    }

    private static string[] BenchTrades()
    {
        string arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--trade=", StringComparison.Ordinal));
        return arg == null ? MeleeTrades : new[] { arg["--trade=".Length..] };
    }

    private static async Task<List<Bout>> Bouts(ScenarioContext c, string what, string trade, int runs, Func<string, int, Task<Bout>> play)
    {
        var bouts = new List<Bout>();
        for (int i = 0; i < runs; i++) bouts.Add(await play(trade, ScenarioContext.DefaultSeed + FirstRun() + i));
        c.Note(FormattableString.Invariant($"{what}, {trade}: won {bouts.Count(b => b.Won)}/{runs}, with 40 of health {bouts.Count(b => b.Won && b.Health >= 40f)}; {bouts.Average(b => b.Seconds):0.0} s, {bouts.Average(b => b.Wounds):0.0} wounds, health {bouts.Average(b => b.Health):0}, felled {bouts.Average(b => b.Fallen):0.0}"));
        if (OS.GetCmdlineUserArgs().Contains("--stories")) foreach (Bout b in bouts) c.Note($"  seed {b.Seed}: {b.Story}");
        return bouts;
    }

    private static float Share(List<Bout> bouts, Func<Bout, bool> which) => bouts.Count == 0 ? 0f : 100f * bouts.Count(which) / bouts.Count;

    /// <summary>A3, A7: five rats in the corridor, the attentive player and the random one, every trade.</summary>
    private static Task MeleeRatsBench(ScenarioContext c) => WithOwnProfile(async () =>
    {
        int runs = MeleeRuns(10);
        var rates = new Dictionary<string, float>();
        foreach (string trade in BenchTrades())
        {
            List<Bout> good = await Bouts(c, "five rats, attentive", trade, runs, (t, s) => FightRats(c, t, s, true));
            List<Bout> bad = await Bouts(c, "five rats, random clicks", trade, runs, (t, s) => FightRats(c, t, s, false));
            rates[trade] = Share(good, b => b.Won && b.Health >= 40f);
            float random = Share(bad, b => b.Won && b.Health >= 40f);
            if (runs < JudgedRuns)
            {
                c.Check($"{trade}: reading the rats pays", rates[trade] > random, $"{rates[trade]:0} % against {random:0} %, {runs} seeds: not judged under {JudgedRuns}");
                continue;
            }
            c.Check($"{trade}: the attentive player beats five rats with 40 of health, 90 %", rates[trade] >= 90f, $"{rates[trade]:0} %");
            c.Check($"{trade}: random clicks do not, 50 % at most", random <= 50f, $"{random:0} % (won at all {Share(bad, b => b.Won):0} %)");
        }
        if (runs < JudgedRuns) return;
        if (rates.TryGetValue(MeleeTrades[0], out float own))
            c.Check("no trade under the default one by more than 5 points", rates.Values.All(r => r >= own - 5.001f), string.Join(", ", rates.Select(r => $"{r.Key} {r.Value:0}")));
    });

    /// <summary>
    /// A2: three rats and no staff. He walks up to the nest, they wake, he notices
    /// and runs: 14 m away with one bite at most, nine times in ten. Who stands still dies.
    /// </summary>
    private static Task RatsWithoutStaff(ScenarioContext c) => WithOwnProfile(async () =>
    {
        int runs = MeleeRuns(10);
        foreach (string trade in BenchTrades())
        {
            int away = 0, bites = 0, dead = 0;
            double slowest = 0;
            for (int i = 0; i < runs; i++)
            {
                (bool reached, int wounds, double _) = await MeetRats(c, trade, ScenarioContext.DefaultSeed + FirstRun() + i, runs: true);
                if (reached && wounds <= 1) away++;
                bites += wounds;
                (reached, wounds, double seconds) = await MeetRats(c, trade, ScenarioContext.DefaultSeed + FirstRun() + i, runs: false);
                if (!c.Player.Alive) dead++;
                slowest = Math.Max(slowest, seconds);
            }
            c.Check($"{trade}: who runs is 14 m away with one bite at most, 90 %", away >= 0.9f * runs, $"{away}/{runs}, {bites} bites in all");
            c.Check($"{trade}: who stands still dies", dead == runs, $"{dead}/{runs}, at most {slowest:0.0} s");
        }
    });

    /// <summary>
    /// Step 2b (request of the PM, 27 December 2026): three rats on the two sides
    /// of the corridor and a man without a staff who runs between them, from one end to
    /// the other. Who keeps straight on is bitten 0.3 to 0.9 times in the mean, twice at
    /// most, and lives; who turns as soon as he notices the warning, 0.3 at most.
    /// </summary>
    private static Task RatsBiteTheRunner(ScenarioContext c) => WithOwnProfile(async () =>
    {
        int runs = MeleeRuns(50);
        foreach (bool turns in new[] { false, true })
        {
            var bites = new List<int>();
            int dead = 0;
            for (int i = 0; i < runs; i++)
            {
                int seed = ScenarioContext.DefaultSeed + FirstRun() + i;
                bites.Add(await RunBetweenRats(c, seed, turns));
                if (!c.Player.Alive) dead++;
            }
            string how = FormattableString.Invariant($"{bites.Average():0.00} in the mean, {string.Join(" · ", Enumerable.Range(0, bites.Max() + 1).Select(n => $"{n}: {bites.Count(b => b == n)}"))}, {dead} dead");
            if (turns) c.Check("who turns at the warning is bitten 0.3 times at most", bites.Average() <= 0.3 && dead == 0, how);
            else
            {
                c.Check("who runs straight between them is bitten 0.3 to 0.9 times", bites.Average() is >= 0.3 and <= 0.9, how);
                c.Check("twice at most, and he lives", bites.Max() <= 2 && dead == 0, how);
            }
        }
    });

    private static async Task<int> RunBetweenRats(ScenarioContext c, int seed, bool turns)
    {
        MeleeYard yard = await LoadMeleeYard(c, "cutpurse", seed);
        var random = new Random(unchecked(seed * 31 + 7));
        yard.Put(new Vector3(-22f, 0.05f, (random.NextSingle() - 0.5f) * 1.0f), -90f);
        // Two on one side and one on the other, a metre or so apart along the way.
        float side = random.Next(2) == 0 ? 1f : -1f;
        for (int i = 0; i < 3; i++)
            yard.AddNest(new Vector3(-15f + 1.2f * (i - 1) + (random.NextSingle() - 0.5f) * 0.6f, 0f, (i == 1 ? -side : side) * (0.85f + random.NextSingle() * 0.2f)), 1);
        await c.Frames(4);
        PlayerController p = c.Player;
        Rat[] rats = yard.Ring.Foes.OfType<Rat>().ToArray();
        var noticeAt = new Dictionary<Rat, double>();
        double time = 0, turnUntil = -1;
        float lane = p.GlobalPosition.Z;
        Vector3 aside = Vector3.Zero;
        // Where he will be in a while if he turns that way now, as the legs of the player accelerate.
        Vector3 Reaches(Vector3 way, float seconds)
        {
            Vector3 at = p.GlobalPosition, v = p.Velocity;
            for (float t = 0f; t < seconds; t += 1f / 60f)
            {
                v = new Vector3(Mathf.MoveToward(v.X, way.X * p.RunSpeed, p.Acceleration / 60f), 0f, Mathf.MoveToward(v.Z, way.Z * p.RunSpeed, p.Acceleration / 60f));
                at += v / 60f;
                at.Z = Mathf.Clamp(at.Z, -0.95f, 0.95f);
            }
            return at;
        }
        Input.ActionPress(InputActions.Run);
        while (time < 8.0 && p.Alive && p.GlobalPosition.X < -4.6f)
        {
            Vector3 way = new(1f, 0f, Mathf.Clamp((lane - p.GlobalPosition.Z) * 2f, -0.4f, 0.4f));
            if (turns)
            {
                foreach (Rat rat in rats)
                {
                    if (rat.Now != Rat.Mood.Gathering) { noticeAt.Remove(rat); continue; }
                    if (!noticeAt.TryGetValue(rat, out double at)) { noticeAt[rat] = time + NoticeSeconds; continue; }
                    if (time < at || time < turnUntil) continue;
                    // Would it get him if he went on? Then he turns: of eight ways, the nearest to his own that is out of it.
                    var leap = new Danger(rat.Place, rat.LeapWay, rat.Def.LeapMetres + rat.Def.BiteMetres, rat.Def.BiteMetres);
                    float left = Math.Max(0f, rat.Def.WarnSeconds - NoticeSeconds) + rat.Def.LeapSeconds * 0.5f;
                    if (!leap.Threatens(Reaches(way.Normalized(), left), 0.05f)) continue;
                    foreach (float degrees in new[] { 45f, -45f, 90f, -90f, 135f, -135f, 180f })
                    {
                        aside = Vector3.Right.Rotated(Vector3.Up, Mathf.DegToRad(degrees));
                        if (!leap.Threatens(Reaches(aside, left), 0.05f)) break;
                    }
                    turnUntil = time + left + rat.Def.LeapSeconds * 0.5f;
                }
                if (time < turnUntil) way = aside;
            }
            PressTowards(way.Normalized());
            await c.Frames(1);
            time += ScenarioContext.Step;
        }
        Input.ActionRelease(InputActions.Run);
        ReleaseMovement();
        return p.WoundCount;
    }

    private static async Task<(bool Reached, int Wounds, double Seconds)> MeetRats(ScenarioContext c, string trade, int seed, bool runs)
    {
        MeleeYard yard = await LoadMeleeYard(c, trade, seed);
        yard.Put(new Vector3(-14f, 0.05f, 0f), -90f);
        var at = new Vector3(-6f, 0f, 0f);
        RatNest nest = yard.AddNest(at, 3);
        await c.Frames(4);
        PressTowards(Vector3.Right);
        double time = 0;
        while (nest.Rats.All(r => r.Now == Rat.Mood.Asleep) && time < 6.0) { await c.Frames(1); time += ScenarioContext.Step; }
        await c.Wait(NoticeSeconds);
        ReleaseMovement();
        time = 0;
        if (runs)
        {
            PressTowards(Vector3.Left);
            Input.ActionPress(InputActions.Run);
        }
        bool reached = false;
        while (time < 40.0 && c.Player.Alive && !reached)
        {
            await c.Frames(1);
            time += ScenarioContext.Step;
            reached = runs && ScenarioContext.Flat(c.Player.GlobalPosition, at) >= 14f;
        }
        Input.ActionRelease(InputActions.Run);
        ReleaseMovement();
        return (reached, c.Player.WoundCount, time);
    }

    /// <summary>
    /// A4, A5, A7, D-63: one man, two, three. The attentive player fells one most
    /// of the times and seldom two; random clicks seldom fell anybody.
    /// </summary>
    private static Task MeleeMenBench(ScenarioContext c) => WithOwnProfile(async () =>
    {
        int runs = MeleeRuns(5);
        var one = new Dictionary<string, float>();
        var patient = new Dictionary<string, List<Bout>>();
        foreach (string trade in BenchTrades())
        {
            one[trade] = Share(await Bouts(c, "one man, attentive", trade, runs, (t, s) => FightMen(c, t, s, true, 1)), b => b.Won);
            float random = Share(await Bouts(c, "one man, random clicks", trade, runs, (t, s) => FightMen(c, t, s, false, 1)), b => b.Won);
            float two = Share(await Bouts(c, "two men, attentive", trade, runs, (t, s) => FightMen(c, t, s, true, 2)), b => b.Won);
            float three = Share(await Bouts(c, "three men, attentive", trade, runs, (t, s) => FightMen(c, t, s, true, 3)), b => b.Won);
            patient[trade] = await Bouts(c, "one man, patient", trade, runs, (t, s) => FightMen(c, t, s, true, 1, patient: true));
            if (runs < JudgedRuns)
            {
                c.Check($"{trade}: reading the sword pays, and two men are too many", one[trade] > random && one[trade] > three, $"{one[trade]:0} % against {random:0} %; two {two:0} %, three {three:0} %; {runs} seeds: not judged under {JudgedRuns}");
                continue;
            }
            c.Check($"{trade}: the attentive player fells a man, 70 %", one[trade] >= 70f, $"{one[trade]:0} %");
            c.Check($"{trade}: random clicks do not, 15 % at most", random <= 15f, $"{random:0} %");
            // The garrotter knows how to fell a man (D-63): more is allowed to him.
            (float ofTwo, float ofThree) = trade == "garrotter" ? (40f, 10f) : (25f, 5f);
            c.Check($"{trade}: two men at once, {ofTwo:0} % at most", two <= ofTwo, $"{two:0.0} %");
            c.Check($"{trade}: three, {ofThree:0} % at most", three <= ofThree, $"{three:0.0} %");
        }
        if (runs < JudgedRuns) return;
        if (patient.TryGetValue("garrotter", out List<Bout> his) && patient.Count > 1)
        {
            float best = patient.Where(t => t.Key is "poisoner" or "roofrat").Max(t => Share(t.Value, b => b.Won));
            c.Check("who waits for the right moment is far better off as the garrotter (D-63)", Share(his, b => b.Won) >= best + 20f, $"{Share(his, b => b.Won):0} % against {best:0} %");
        }
        if (one.TryGetValue(MeleeTrades[0], out float own))
            c.Check("one man: no trade under the default one by more than 5 points", one.Values.All(r => r >= own - 5.001f), string.Join(", ", one.Select(r => $"{r.Key} {r.Value:0}")));
    });
}

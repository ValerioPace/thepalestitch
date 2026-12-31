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
/// The bench of the abbey channel (M2.16, D-09, A3, A4): from the foot of the
/// shaft to the open dam, with the keys and nothing else, in three ways.
///
/// The <b>careful</b> one creeps over the threads, keeps to the walkway beside
/// the rotten boards, waits for the lantern over a grating to go, runs from the
/// first rats, takes the staff and faces the others with it, and holds a ring
/// when he hears the water. He is a man: he understands everything
/// <see cref="CanalNotice"/> late or more, and now and then he misses a thread or the boards altogether.
/// The <b>straight</b> one runs down the middle to the dam and works at it, whatever happens. The <b>still</b> one never moves.
/// </summary>
public static partial class Scenarios
{
    private enum CanalPace { Careful, Straight, Still }

    /// <summary>He notices this late, seconds, and at most <see cref="CanalNoticeSpread"/> later still.</summary>
    private const float CanalNotice = 0.3f, CanalNoticeSpread = 0.15f;
    /// <summary>How often the careful one misses a thread, and the boards.</summary>
    private const double MissThread = 0.15, MissBoards = 0.1;
    /// <summary><c>--late</c>: twice as slow, and twice as absent-minded (a measure, not a criterion).</summary>
    private static double Slower => OS.GetCmdlineUserArgs().Contains("--late") ? 2.0 : 1.0;
    /// <summary>Nobody is that slow, seconds.</summary>
    private const double CanalLimit = 150.0;

    /// <summary>One way down the channel: how it ended and what it cost.</summary>
    private sealed record Descent(string Trade, int Seed, bool Reached, string End, double Seconds, float Health, int Bites, int Threads, int Floods, bool Fell, int Shouts, float Watch, string Story);

    /// <summary>Who plays it: he sees, late, and presses keys.</summary>
    private sealed class CanalMan
    {
        private readonly ScenarioContext _c;
        private readonly CanalLevel _level;
        private readonly CanalPace _pace;
        private readonly Random _hand;
        private readonly WrittenRoute _way;
        private readonly MeleeRing _ring;
        private readonly FloodWave _flood;
        private readonly LevelAttempt _attempt;
        private readonly RoofPursuit _watch;
        private readonly LockInteraction _dam;
        private readonly MudPit _pit;
        private readonly RatNest _basin;
        private readonly StaffPickup _staff;
        private readonly HoldRing[] _rings;
        private readonly (float At, bool Missed)[] _threads;
        private readonly (GratePatrol Grate, float At)[] _grates;
        private readonly Dictionary<IMeleeFoe, double> _noticed = new();
        private readonly List<string> _story = new();
        private readonly bool _missesBoards;
        private readonly float _error;
        private double _rumbled = -1, _heardAt, _glowSeen = -1;
        private Vector3 _ten;
        private bool _struck, _holding, _sneakKey, _lost, _resting;

        public double Time { get; private set; }
        public int Bites { get; private set; }
        public int Pulled { get; private set; }
        public int Floods { get; private set; }
        public int Shouts { get; private set; }
        public float NearestWatch { get; private set; } = float.PositiveInfinity;
        public string Story => string.Join(" → ", _story);
        private PlayerController Me => _c.Player;
        private bool Careful => _pace == CanalPace.Careful;

        public CanalMan(ScenarioContext c, CanalLevel level, int seed, CanalPace pace)
        {
            _c = c;
            _level = level;
            _pace = pace;
            _hand = new Random(unchecked(seed * 6007 + 29));
            _way = CanalWay(level);
            _ring = level.GetNode<MeleeRing>("Fight");
            _flood = level.GetNode<FloodWave>("Flood");
            _attempt = level.GetNode<LevelAttempt>("Attempt");
            _watch = level.GetNode<RoofPursuit>("Pursuit");
            _dam = level.GetNode<LockInteraction>("DamLock");
            _pit = level.GetNode<MudPit>("Pit");
            _basin = level.GetNode<RatNest>("Rats/NestH3");
            _staff = level.GetNode<StaffPickup>("StickNiche");
            _rings = level.GetNode("Rings").GetChildren().OfType<HoldRing>().ToArray();
            _threads = level.GetNode("Threads").GetChildren().OfType<TripWire>().Select(t => (_way.Nearest(t.GlobalPosition, out _), _hand.NextDouble() < MissThread * Slower)).ToArray();
            _grates = level.GetNode("Patrols").GetChildren().OfType<GratePatrol>().Select(g => (g, _way.Nearest(g.GlobalPosition, out _))).ToArray();
            _missesBoards = _hand.NextDouble() < MissBoards * Slower;
            _error = (float)(_hand.NextDouble() * 2 - 1);
            foreach (TripWire t in level.GetNode("Threads").GetChildren().OfType<TripWire>()) t.Rang += w => { Pulled++; Log($"{w.Name} rings"); };
            foreach ((GratePatrol g, float _) in _grates) g.Spotted += w => { Shouts++; Log($"seen at {w.Name}"); };
            foreach (Rat rat in level.GetNode("Rats").GetChildren().OfType<RatNest>().SelectMany(n => n.Rats)) rat.Bit += _ => { Bites++; Log($"bitten, {Me.HealthValue:0}"); };
            _flood.Rumbled += () => { _rumbled = Time; _heardAt = Time + Late(); };
            _flood.Swept += () => { Floods++; Log("swept"); };
            _pit.Fell += () => Log("in the pit");
            _watch.SetOut += () => Log("the watch comes down");
            _attempt.Caught += _ => _lost = true;
        }

        private double Late() => (CanalNotice + _hand.NextDouble() * CanalNoticeSpread) * Slower;

        private void Log(string what) => _story.Add(FormattableString.Invariant($"{Time:0.0} {what} ({_way.Nearest(Me.GlobalPosition, out _):0.0} m)"));

        public async Task<string> Play()
        {
            while (!_lost && !_level.Escaped && Time < CanalLimit)
            {
                _struck = Input.IsActionPressed(InputActions.Attack) || Input.IsActionPressed(InputActions.Jump);
                Input.ActionRelease(InputActions.Attack);
                Input.ActionRelease(InputActions.Jump);
                if (_pace == CanalPace.Straight) RunStraight();
                else if (Careful) TakeCare();
                await _c.Frames(1);
                Time += ScenarioContext.Step;
                // Stuck for ten seconds: the story says with whom.
                if (Careful && (int)(Time / 10) != (int)((Time - ScenarioContext.Step) / 10))
                {
                    if (_ten.DistanceTo(Me.GlobalPosition) < 1f)
                        Log(FormattableString.Invariant($"held up at {Me.GlobalPosition} moving {Me.Velocity} focus {Me.Focus?.Name} creeping {Me.SneakToggled} keys {Input.GetVector(InputActions.MoveLeft, InputActions.MoveRight, InputActions.MoveForward, InputActions.MoveBack)} ") + $"(breath {Me.StaminaValue:0}, staff {Me.Arm?.Now}, locked {Me.InputLocked}): " + string.Join(" ", _ring.Foes.OfType<Rat>().Where(r => r.Standing && r.Now != Rat.Mood.Asleep).Select(r => FormattableString.Invariant($"{r.Now} {ScenarioContext.Flat(r.Place, Me.GlobalPosition):0.0} m off at {_way.Nearest(r.Place, out _):0.0}"))));
                    _ten = Me.GlobalPosition;
                }
                if (_watch.Running)
                    foreach (Node child in _watch.GetChildren())
                        if (child is LanternBearer { Visible: true } man) NearestWatch = Mathf.Min(NearestWatch, man.GlobalPosition.DistanceTo(Me.GlobalPosition));
            }
            StopInCanal();
            Hold(false);
            Input.ActionRelease(InputActions.Attack);
            Input.ActionRelease(InputActions.Jump);
            if (Me.SneakToggled && !Me.InputLocked) await _c.Tap(InputActions.Sneak);
            string end = _level.Escaped ? "through" : !_lost ? "never" : !Me.Alive ? "dead" : "taken";
            Log(end);
            return end;
        }

        /// <summary>Metres from the middle of the channel.</summary>
        private float Off(Vector3 point) => ScenarioContext.Flat(point, _way.At(_way.Nearest(point, out _), out _));

        private float Along => _way.Nearest(Me.GlobalPosition, out _);

        private void Hold(bool on)
        {
            if (on == _holding) return;
            _holding = on;
            RoofBot.Interact(on);
        }

        private static void Pace(bool run)
        {
            if (run) Input.ActionPress(InputActions.Run); else Input.ActionRelease(InputActions.Run);
        }

        /// <summary>The creeping key, one stroke at a time.</summary>
        private void Creep(bool on)
        {
            if (_sneakKey) { Input.ParseInputEvent(new InputEventAction { Action = InputActions.Sneak, Pressed = false }); _sneakKey = false; }
            else if (Me.SneakToggled != on && !Me.InputLocked) { Input.ParseInputEvent(new InputEventAction { Action = InputActions.Sneak, Pressed = true }); _sneakKey = true; }
        }

        private void Towards(Vector3 point) => SteerInCanal(point - Me.GlobalPosition);

        /// <summary>On down the channel, so far beside its middle.</summary>
        private void Follow(float beside)
        {
            // Backed into a tunnel: out again, to the fork he can see.
            if (Off(Me.GlobalPosition) > 3.3f && CanalNodes.Where(n => _ring.Clear(Me.GlobalPosition, n.At)).OrderBy(n => ScenarioContext.Flat(n.At, Me.GlobalPosition)).FirstOrDefault() is { Name: not null } fork) Towards(fork.At);
            else Towards(_way.Beside(Along + 1.3f, beside));
        }

        private bool AtTheDam()
        {
            if (Me.Focus != _dam && !_dam.Picking) return false;
            StopInCanal();
            Hold(true);
            return true;
        }

        private void RunStraight()
        {
            if (Me.InputLocked && !_dam.Picking) { StopInCanal(); Hold(false); return; }
            if (AtTheDam()) return;
            Hold(false);
            Pace(true);
            Follow(0.35f * _error);
        }

        private void TakeCare()
        {
            float at = Along;
            // The water: to the nearest ring, and there he stays until it is gone.
            bool water = _flood.Running && Time >= _heardAt && !_flood.Carrying && !_flood.Wedged;
            if (water)
            {
                if (_rings.Any(r => r.Held)) { StopInCanal(); return; }
                if (Me.InputLocked) { Hold(false); return; }
                if (Me.Focus is HoldRing) { StopInCanal(); Hold(!_holding); return; }
                Hold(false);
                HoldRing near = _rings.MinBy(r => ScenarioContext.Flat(r.GlobalPosition, Me.GlobalPosition));
                float to = _way.Nearest(near.GlobalPosition, out float side);
                Creep(false);
                Pace(true);
                Towards(_way.Beside(Mathf.MoveToward(at, to, 1.2f), Mathf.Abs(at - to) < 2.5f ? side * 0.6f : 0f));
                return;
            }
            if (Me.InputLocked && !_dam.Picking) { StopInCanal(); Hold(false); return; }

            // The rats: from the first he runs, the others he faces.
            Rat[] awake = _ring.Foes.OfType<Rat>().Where(r => r.Standing && r.Now is not (Rat.Mood.Asleep or Rat.Mood.GoingHome)).ToArray();
            bool close = awake.Any(r => ScenarioContext.Flat(r.Place, Me.GlobalPosition) < 4.5f);
            if (Me.HasStaff && awake.Any(r => ScenarioContext.Flat(r.Place, Me.GlobalPosition) < 8f && (r.Sees || close)))
            {
                Hold(false);
                Input.ActionRelease(InputActions.MoveBack);
                if (_dam.Picking) { Input.ActionPress(InputActions.MoveBack); return; }   // he leaves the dam: the work stays
                Creep(false);
                Fight(awake);
                return;
            }

            if (AtTheDam()) return;

            // The staff, in the niche of the infirmary's fork.
            if (!Me.HasStaff && at > 27.6f && at < 31f)
            {
                Creep(false);
                Pace(close);
                if (Me.Focus == _staff) { StopInCanal(); Hold(!_holding); return; }
                Hold(false);
                Towards(ScenarioContext.Flat(Me.GlobalPosition, new Vector3(-73.8f, 0f, 8.8f)) > 0.5f && Me.GlobalPosition.Z < 8.6f ? new Vector3(-73.8f, 0f, 8.9f) : _staff.GlobalPosition);
                return;
            }
            Hold(false);

            // A thread he has seen is crept over.
            bool creep = _threads.Any(t => !t.Missed && at > t.At - 1.15f && at < t.At + 0.75f);
            Creep(creep);
            // A lantern over a grating: outside he waits, inside he hurries on.
            bool inside = false, wait = false;
            foreach ((GratePatrol grate, float where) in _grates)
            {
                if (at > where + 1.7f || at < where - 4f) continue;
                if (grate.Glow <= 0f) { _glowSeen = -1; continue; }
                if (_glowSeen < 0) _glowSeen = Time + Late();
                if (Time < _glowSeen) continue;
                if (at < where - 1.7f) wait = at > where - 2.6f; else inside = true;
            }
            if (wait) { StopInCanal(); return; }
            Pace(!creep && (close || inside));
            float walkway = at < 14.2f || at > 28.6f && at < 40.3f ? -0.8f : 0.8f;
            float beside = at is > 30f and < 36.4f ? (_missesBoards ? 0.1f : -0.8f + 0.06f * _error) : at is > 13f and < 16f or > 37f and < 43.5f or > 49.5f ? 0f : walkway;
            Follow(beside);
        }

        // ---- the staff

        private bool Threatens(Rat rat, Vector3 feet, float margin)
        {
            Vector3 way = rat.LeapWay, from = rat.Place;
            return Rules.MeleeRules.Cuts(new(from.X - way.X * margin, from.Z - way.Z * margin), new(way.X, way.Z), new(feet.X, feet.Z), rat.Def.LeapMetres + rat.Def.BiteMetres + 2f * margin, rat.Def.BiteMetres + margin);
        }

        /// <summary>The rotten boards, or the open pit, which he sees: he does not back into it, unless he has missed them.</summary>
        private bool OnBoards(Vector3 point)
        {
            float at = _way.Nearest(point, out float side);
            return !_missesBoards && at > 32.1f && at < 35.1f && side > -0.5f;
        }

        /// <summary>A step of the fight, never onto the boards.</summary>
        private void Step(Vector3 way)
        {
            way.Y = 0f;
            if (way.Length() > 0.02f && OnBoards(Me.GlobalPosition + way.Normalized() * 0.6f)) ReleaseMovement();
            else SteerInCanal(way);
        }

        private void Fight(Rat[] awake)
        {
            Pace(false);
            Vector3 me = Me.GlobalPosition;
            var leaping = new List<Rat>();
            foreach (Rat rat in awake)
            {
                if (rat.Now is not (Rat.Mood.Gathering or Rat.Mood.Leaping)) { _noticed.Remove(rat); continue; }
                if (!_noticed.TryGetValue(rat, out double when)) _noticed[rat] = when = Time + Late();
                if (Time >= when) leaping.Add(rat);
            }
            bool free = !_struck && Me.Arm is { Now: StaffArm.Phase.Ready };   // a key is let go for a step before it is pressed again
            if (leaping.Any(r => Threatens(r, me, 0.05f)))
            {
                Step(Escape(me, Me.Staff.StepMetres, awake, leaping));
                if (free && !Me.Exhausted) Input.ActionPress(InputActions.Jump);
                return;
            }
            if (Me.StaminaValue < 2f * Me.Staff.StrikeCost) _resting = true;
            else if (Me.StaminaValue > 0.6f * Me.StaminaMax) _resting = false;
            Rat near = awake.MinBy(r => ScenarioContext.Flat(r.Place, me));
            Rat prey = awake.Where(r => r.Now is Rat.Mood.Running or Rat.Mood.Pausing && ScenarioContext.Flat(r.Place, me) - Coming(r) * Me.Staff.StrikeSeconds < Me.Staff.Reach - 0.15f).MinBy(r => Turn(r.Place - me));
            if (free && prey != null && !_resting && leaping.Count == 0)
            {
                if (Turn(prey.Place - me) <= Me.Staff.AimHelpDegrees) { Input.ActionPress(InputActions.Attack); ReleaseMovement(); }
                else Step(prey.Place - me);
                return;
            }
            Vector3 to = near.Place - me;
            to.Y = 0f;
            if (leaping.Count > 0) ReleaseMovement();
            else if (_resting && to.Length() < 3f) Step(Escape(me, 1f, awake, leaping));
            else if (to.Length() < 1f) Step(-to);
            else if (to.Length() > 2.6f || Turn(to) > 40f) Step(to);
            else ReleaseMovement();
        }

        private float Turn(Vector3 way) => Rules.MeleeRules.Degrees(new(-Mathf.Sin(Me.Visual.Rotation.Y), -Mathf.Cos(Me.Visual.Rotation.Y)), new(way.X, way.Z));

        private float Coming(Rat rat)
        {
            Vector3 to = Me.GlobalPosition - rat.Place;
            to.Y = 0f;
            return to.Length() > 0.01f ? Mathf.Max(0f, rat.Velocity.Dot(to.Normalized())) : 0f;
        }

        private Vector3 Escape(Vector3 me, float metres, Rat[] awake, List<Rat> leaping)
        {
            Vector3 best = Vector3.Zero;
            float score = float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                Vector3 way = Vector3.Forward.Rotated(Vector3.Up, Mathf.Tau * i / 8f);
                float room = 0f;
                for (float m = metres; m > 0.2f && room == 0f; m -= 0.2f)
                    if (_ring.Clear(me, me + way * (m + 0.4f))) room = m;
                Vector3 end = me + way * room;
                float s = room * 0.5f - 5f * leaping.Count(r => Threatens(r, end, 0.1f)) - awake.Sum(r => Mathf.Max(0f, 1.5f - ScenarioContext.Flat(r.Place, end)) * 0.6f);
                if (OnBoards(me + way * 0.5f * room) || OnBoards(end)) s -= 4f;
                s -= 2f * Mathf.Max(0f, Off(end) - 2.4f);   // not into a tunnel he does not know
                if (s <= score) continue;
                score = s;
                best = way;
            }
            return best;
        }
    }

    private static async Task<Descent> Descend(ScenarioContext c, string trade, int seed, CanalPace pace, string section = CanalLevel.SectionCanal)
    {
        SetRoofTrade(trade);
        CanalLevel level = await LoadCanal(c, section, seed, quiet: false);
        var man = new CanalMan(c, level, seed, pace);
        string end = await man.Play();
        return new Descent(trade, seed, level.Escaped, end, man.Time, c.Player.HealthValue, man.Bites, man.Pulled, man.Floods, level.GetNode<MudPit>("Pit").Open, man.Shouts, man.NearestWatch, man.Story);
    }

    private static async Task<List<Descent>> DescendAll(ScenarioContext c, string trade, CanalPace pace, int runs, string section = CanalLevel.SectionCanal)
    {
        var all = new List<Descent>();
        for (int i = 0; i < runs; i++) all.Add(await Descend(c, trade, ScenarioContext.DefaultSeed + FirstRun() + i, pace, section));
        c.Note(FormattableString.Invariant($"{pace}, {trade}{(section == CanalLevel.SectionCanal ? "" : $", from {section}")}: {all.Count(d => d.Reached)}/{runs}, {string.Join(", ", all.GroupBy(d => d.End).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))}; {all.Average(d => d.Seconds):0.0} s (at most {all.Max(d => d.Seconds):0}), health {all.Average(d => d.Health):0}, {all.Average(d => d.Bites):0.0} bites, {all.Average(d => d.Threads):0.00} threads, {all.Average(d => d.Floods):0.00} times swept, pit {all.Count(d => d.Fell)}, {all.Average(d => d.Shouts):0.00} shouts, the watch at {all.Min(d => d.Watch):0.0} m"));
        bool stories = OS.GetCmdlineUserArgs().Contains("--stories");
        foreach (Descent d in all.Where(d => stories || d.Reached != (pace == CanalPace.Careful)).Take(stories ? 99 : 3)) c.Note($"  seed {d.Seed}, health {d.Health:0}: {d.Story}");
        return all;
    }

    // ------------------------------------------------ canal_reference

    /// <summary>
    /// A3. The careful way down gets through at least 80 % of the times, for every
    /// trade, the best no more than 10 points over the worst; from <c>basin</c> and <c>sluice</c> too. <c>--runs</c>, <c>--from=</c>, <c>--trade=</c>,
    /// <c>--stories</c> as for the market; <c>--late</c> makes him slow and absent-minded. With <c>--negative</c> he runs straight: the checks must fail.
    /// </summary>
    private static async Task CanalReference(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            var rates = new List<float>();
            CanalPace pace = ScenarioContext.Negative ? CanalPace.Straight : CanalPace.Careful;
            foreach (string trade in FlightTrades())
            {
                List<Descent> all = await DescendAll(c, trade, pace, Runs());
                float rate = (float)all.Count(d => d.Reached) / all.Count;
                rates.Add(rate);
                c.Check($"{trade}: gets through at least 80 % of the times (D-09)", rate >= 0.8f, FormattableString.Invariant($"{rate * 100:0} %"));
            }
            if (rates.Count > 1)
                c.Check("channel: best and worst trade within 10 points (D-54)", rates.Max() - rates.Min() <= 0.1001f, FormattableString.Invariant($"{(rates.Max() - rates.Min()) * 100:0} points"));
            foreach (string section in new[] { CanalLevel.SectionBasin, CanalLevel.SectionSluice })
            {
                List<Descent> all = await DescendAll(c, FlightTrades()[0], pace, Runs(), section);
                float rate = (float)all.Count(d => d.Reached) / all.Count;
                c.Check($"from {section}: at least 80 % of the times", rate >= 0.8f, FormattableString.Invariant($"{rate * 100:0} %"));
            }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ canal_careless

    /// <summary>
    /// A4. Whoever runs straight gets through at most 10 % of the times, whoever
    /// stands still never. 50 seeds at least. With <c>--negative</c> they take care: the checks must fail.
    /// </summary>
    private static async Task CanalCareless(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach (string trade in FlightTrades())
            {
                List<Descent> all = await DescendAll(c, trade, ScenarioContext.Negative ? CanalPace.Careful : CanalPace.Straight, Mathf.Max(ScenarioContext.Negative ? 10 : 50, Runs()));
                float rate = (float)all.Count(d => d.Reached) / all.Count;
                c.Check($"{trade}, running straight: gets through at most 10 % of the times (D-09)", rate <= 0.1001f, FormattableString.Invariant($"{rate * 100:0.0} %"));
            }
            List<Descent> still = await DescendAll(c, FlightTrades()[0], ScenarioContext.Negative ? CanalPace.Careful : CanalPace.Still, 10);
            c.Check("standing still: never through, taken", still.All(d => !d.Reached && d.End == "taken"), $"{still.Count(d => d.Reached)} of {still.Count}, at most {still.Max(d => d.Seconds):0} s");
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }
}

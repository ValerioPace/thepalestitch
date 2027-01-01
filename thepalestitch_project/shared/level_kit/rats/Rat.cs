using System;
using Godot;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A rat (M2.20, CR-070; Design n. 9 §4, §6). It sleeps at its place until the
/// man comes near or something wakes it (<see cref="Wake"/>); then it runs at
/// him, stops, gathers itself for a moment and leaps where he was going when it
/// began: whoever has turned, or sprung aside, is not bitten. One blow of the staff and it is out.
/// Too far from the nest it gives up and goes home, the way it came.
///
/// It passes through men, so it never blocks a drain; only its bite is felt.
/// The nest (<see cref="RatNest"/>) makes it and gives it its numbers.
/// </summary>
[GlobalClass]
public partial class Rat : MeleeFoe
{
    public enum Mood { Asleep, Running, Gathering, Leaping, Pausing, GoingHome, Out, Roaming, Listening, Searching, Flinching, Fleeing }

    /// <summary>The numbers: <c>rat.tres</c>; the nest gives them.</summary>
    [Export] public RatDef Def { get; set; }
    /// <summary>What it looks like, and in it what shows only while it gathers itself.</summary>
    [Export] public NodePath LookPath;
    [Export] public NodePath WarningPath;

    /// <summary>The nest it belongs to (M2.16, revision 4), and its number in the row.</summary>
    public RatNest Home { get; set; }
    public int Number { get; set; }

    /// <summary>Its nest: farther than the leash from here it gives up.</summary>
    public Vector3 Nest { get; set; }

    /// <summary>It bit him (scenarios, sounds).</summary>
    public event Action<Rat> Bit;

    /// <summary>Metres between two places it remembers on its way out, and how many: to go home.</summary>
    private const float StepBack = 0.5f;
    private const int Places = 200;
    /// <summary>Within this of its place it is home, metres; and it must be so much nearer than the leash to come out again.</summary>
    /// <summary>Farther than this from its place in the round it runs after it along the round, metres; a man is lit from this much light.</summary>
    private const float CatchUp = 1.2f, LitFrom = 0.35f;
    private const float AtHome = 0.3f, LeashSlack = 2f;
    /// <summary>With no way to him for so long it gives up, seconds.</summary>
    private const float LostAfter = 2f;
    /// <summary>How the body looks (presentation): squashed while it gathers itself, the height of the leap, m, and the roll once out.</summary>
    private static readonly Vector3 Gathered = new(1.25f, 0.62f, 0.72f), Stretched = new(0.85f, 0.95f, 1.3f);
    private const float LeapHeight = 0.38f, TailUp = 0.5f;

    private readonly Vector3[] _back = new Vector3[Places];
    private int _steps;
    private Vector3[] _flight = System.Array.Empty<Vector3>();
    private int _leg;
    private Node3D _look, _warning;
    private float _clock, _wait, _lost;
    private Vector3 _way;
    private Vector3 _bed;
    private bool _bit;
    private float _lead;

    public Mood Now { get; private set; } = Mood.Asleep;
    public override bool Standing => Now != Mood.Out;
    public override bool IsMan => false;
    public override bool Roused => Now is Mood.Running or Mood.Gathering or Mood.Leaping or Mood.Pausing;
    /// <summary>The water has risen round it: it swims (the level says so).</summary>
    public bool Swims { get; set; }
    /// <summary>How long it gathers itself, seconds: longer before a staff, and while it swims.</summary>
    public float Warning => Def.WarnSeconds * (Swims ? Def.SwimWarnScale : 1f) * (Ring.Target is { Armed: true } ? Def.StaffWarnScale : 1f);
    private bool MayLeap() => Def.StaffAttackers > 0 && Ring.Target is { Armed: true } ? Ring.Ask(this, Def.StaffAttackers) : Ring.Ask(this);
    private float Rest => Ring.Target is { Armed: true } ? Def.StaffPauseScale : 1f;
    private float Speed => Def.RunSpeed * (Swims ? Def.SwimSpeedScale : 1f);
    /// <summary>Whether it walks a round instead of sleeping.</summary>
    private bool Roams => Home is { HasRound: true };
    private bool Hunts => Home != null && Def.LostCorners > 0;
    protected override float Girth => Def.Girth;
    protected override float Acceleration => Def.Acceleration;

    /// <summary>Whether the warning shows (scenarios).</summary>
    public bool Warns => _warning is { Visible: true };
    /// <summary>Way of the leap it has chosen.</summary>
    public Vector3 LeapWay => _way;
    /// <summary>Bites so far.</summary>
    public int Bites { get; private set; }

    public override void _Ready()
    {
        base._Ready();
        _look = GetNodeOrNull<Node3D>(LookPath);
        _warning = GetNodeOrNull<Node3D>(WarningPath);
        if (Def == null)
        {
            GD.PushError($"Rat {Name}: Def (rat.tres) is needed.");
            SetPhysicsProcess(false);
            return;
        }
        _bed = GlobalPosition;
        if (Roams) Now = Mood.Roaming;
        Judge();
        if (_warning != null) _warning.Visible = false;
    }

    /// <summary>Something woke it: a bell, a blow, another rat.</summary>
    public void Wake()
    {
        if (Now is not (Mood.Asleep or Mood.GoingHome or Mood.Roaming or Mood.Listening or Mood.Searching or Mood.Fleeing)) return;
        bool slept = Now is Mood.Asleep or Mood.Roaming or Mood.Listening;
        Turn(Mood.Running, slept ? Dice.NextSingle() * Def.WakeSpread : 0f);
    }

    public override bool Struck(Vector3 from, StaffBlow blow)
    {
        if (!Standing) return false;
        Turn(Mood.Out);
        _way = GlobalPosition - from;
        _way.Y = 0f;
        _way = _way.LimitLength(1f);
        Ring.Down(this);
        return true;
    }

    /// <summary>The water has it.</summary>
    public void Drown()
    {
        if (!Standing) return;
        Turn(Mood.Out);
        _way = Vector3.Zero;
        Ring.Down(this);
    }

    private void Turn(Mood mood, float wait = 0f)
    {
        Now = mood;
        _clock = 0f;
        _wait = wait;
        _lost = 0f;
        if (_warning != null) _warning.Visible = mood == Mood.Gathering;
    }

    private float FromNest(Vector3 point) => ToFlat(point - Nest).Length();

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        Look();
        switch (Now)
        {
            case Mood.Out: Fall(dt); return;
            case Mood.Asleep: Sleep(); break;
            case Mood.Roaming: Roam(dt); break;
            case Mood.Running: Chase(dt); break;
            case Mood.Gathering: Gather(dt); break;
            case Mood.Leaping: Leap(dt); break;
            case Mood.Pausing: Pause(dt); break;
            case Mood.GoingHome: GoHome(dt); break;
            case Mood.Listening: Halt(dt); break;
            case Mood.Searching: Search(dt); break;
            case Mood.Flinching: DrawBack(dt); break;
            case Mood.Fleeing: Flee(dt); break;
        }
        Pose(dt);
    }

    private void Sleep()
    {
        if (Hunts) Senses(asleep: true);
        else if (Ring.Live && Sees && Far <= Def.WakeMetres) Wake();
    }

    /// <summary>Its place in the round; if it is elsewhere, along the round until it has caught up.</summary>
    private void Roam(float dt)
    {
        if (Senses()) return;
        Vector3 place = Home.PlaceInRound(Number);
        float off = ToFlat(place - GlobalPosition).Length();
        if (off > CatchUp) Go(Home.AheadOnRound(GlobalPosition), Def.RunSpeed * 0.8f, dt);
        else if (off > 0.08f) Go(place, Home.RoundSpeed * 1.6f, dt);
        else Halt(dt);
    }

    /// <summary>Whether it has just noticed him with its eyes or its whiskers: then the whole nest has. Asleep it has only whiskers, and its ears.</summary>
    private bool Senses(bool asleep = false)
    {
        if (!Ring.Live || !Sees || Home == null) return false;
        Vector3 to = Ring.Target.Feet - GlobalPosition, nose = -GlobalBasis.Z;
        if (!RatRules.Notices(new(nose.X, nose.Z), new(to.X, to.Z), !asleep && Lit(), Def.TouchMetres, Def.SeeMetres, Def.SeeHalfDegrees)) return false;
        Home.Notice();
        return true;
    }

    /// <summary>Whether it still has him with eyes or whiskers while it chases him: any way round, but no farther than on its round, and in the dark only close.</summary>
    private bool Tracks()
    {
        const float close = 2f;   // × the touch
        return Sees && RatRules.Notices(System.Numerics.Vector2.UnitY, ToFlat(Ring.Target.Feet - GlobalPosition), Lit(), Def.TouchMetres * close, Def.SeeMetres, 180f);
    }

    /// <summary>Whether the man stands in the light (revision 4: in the dark it needs to touch him).</summary>
    private bool Lit()
    {
        if (Ring.Target is not IPerceivable man) return true;
        for (int i = 0; i < man.BodyPointCount; i++)
            if (man.IsTorso(i) && man.PointSalience(i) > LitFrom) return true;
        return false;
    }

    /// <summary>All of them have gone still: something is there. The nest says when they come.</summary>
    public void Hush()
    {
        if (Now is Mood.Asleep or Mood.Roaming or Mood.Searching or Mood.GoingHome or Mood.Fleeing) Turn(Mood.Listening);
    }

    /// <summary>The trail has gone cold: to where he was last known, nosing about, then home.</summary>
    private void Search(float dt)
    {
        if (Senses()) return;
        if (_wait <= 0f)
        {
            if (Retrace(Home.LastCrumb, Def.RunSpeed * 0.6f, dt)) _wait = _clock + Def.SearchSeconds;
            return;
        }
        Halt(dt);
        Rotation += new Vector3(0f, Mathf.Sin(_clock * 2.6f + Number) * 1.8f * dt, 0f);
        if (_clock >= _wait) GiveUp();
    }

    public override void Flinch(Vector3 from)
    {
        if (!Standing || Now is Mood.Asleep || Def.FlinchSeconds <= 0f) return;
        Ring.Release(this);
        _way = GlobalPosition - from;
        _way.Y = 0f;
        _way = _way.LengthSquared() > 1e-4f ? _way.Normalized() : GlobalBasis.Z;
        Turn(Mood.Flinching);
    }

    /// <summary>It has felt the water: along those points, one after the other, and there it waits.</summary>
    public void FleeAlong(Vector3[] way)
    {
        if (Now != Mood.Roaming) return;
        _flight = way;
        _leg = 0;
        Turn(Mood.Fleeing);
    }

    /// <summary>The water has passed: back the way it came.</summary>
    public void ComeBack()
    {
        if (Now == Mood.Fleeing) Turn(Mood.GoingHome);
    }

    private void Flee(float dt)
    {
        if (Senses()) return;
        while (_leg < _flight.Length && ToFlat(_flight[_leg] - GlobalPosition).Length() < AtHome + Number * 0.4f) _leg++;
        if (_leg >= _flight.Length)
        {
            Halt(dt);
            return;
        }
        Remember();
        Go(_flight[_leg], Def.RunSpeed, dt);
    }

    private void DrawBack(float dt)
    {
        if (Ring.Ground(GlobalPosition + _way * 0.4f, out _)) Move(_way * Def.FlinchSpeed, dt); else Halt(dt);
        if (_clock >= Def.FlinchSeconds) Turn(Mood.Running);
    }

    /// <summary>Puts it somewhere else, as it is: only the level does, and only out of sight.</summary>
    public void Put(Vector3 place)
    {
        GlobalPosition = place;
        Velocity = Vector3.Zero;
        _steps = 0;
        ResetPhysicsInterpolation();
    }

    private void Chase(float dt)
    {
        if (!Ring.Live || FromNest(GlobalPosition) >= Def.LeashMetres)
        {
            GiveUp();
            return;
        }
        if (_clock < _wait) return;
        if (Hunts)
        {
            if (Tracks()) Home.Sensed(seen: true);
            if (Home.HasLost)
            {
                Ring.Release(this);
                Turn(Mood.Searching);
                return;
            }
        }
        Remember();
        // He has run out of its reach: somebody else may try.
        if (Far > Def.HoldMetres + Def.Girth) Ring.Release(this);
        Vector3 way = Meeting();
        if (Sees && way.LengthSquared() <= Def.LeapFrom * Def.LeapFrom && MayLeap())
        {
            _way = way.LengthSquared() > 1e-4f ? way.Normalized() : -GlobalBasis.Z;
            Turn(Mood.Gathering);
            return;
        }
        // No turn for it: it waits a little farther off, out of the staff's reach.
        if (Sees && Far <= Def.HoldMetres && !MayLeap())
        {
            Vector3 off = GlobalPosition - Ring.Target.Feet;
            off.Y = 0f;
            Vector3 spot = Ring.Target.Feet + (off.LengthSquared() > 1e-4f ? off.Normalized() : Vector3.Right) * Def.HoldMetres;
            Go(spot, Speed, dt);
            Face(-off, dt);
            return;
        }
        if (Pursue(Speed, dt)) _lost = 0f;
        // No trail in sight, but he is about the round: along it, the short way.
        else if (Roams && Home.TowardsOnRound(GlobalPosition, Ring.Target.Feet, out Vector3 next))
        {
            _lost = 0f;
            Go(next, Speed, dt);
        }
        else if ((_lost += dt) >= LostAfter) GiveUp();
    }

    /// <summary>The way to where he will be when the leap gets there, if he goes on as now; from above.</summary>
    private Vector3 Meeting()
    {
        Vector3 way = Ring.Target.Feet + Ring.Target.Motion * _lead - GlobalPosition;
        way.Y = 0f;
        return way;
    }

    private void Gather(float dt)
    {
        Halt(dt);
        Rotation = new Vector3(0f, Mathf.Atan2(-_way.X, -_way.Z), 0f);
        if (_clock < Warning) return;
        _bit = false;
        Turn(Mood.Leaping);
    }

    private void Leap(float dt)
    {
        Vector3 before = GlobalPosition;
        // Never over a drop, not even in the air.
        if (Ring.Ground(before + _way * (Def.LeapMetres / Def.LeapSeconds * dt + Def.BiteMetres), out _))
            Move(_way * (Def.LeapMetres / Def.LeapSeconds), dt);
        if (!_bit && Ring.Live && Mathf.Abs(Ring.Target.Feet.Y - GlobalPosition.Y) < 1f && Reaches(before, GlobalPosition))
        {
            _bit = true;
            Bites++;
            // No stagger: whoever runs goes on running.
            Ring.Target.Wound(Def.BiteDamage * Ring.Target.BiteScale * Ring.DamageScale, 0f);
            Bit?.Invoke(this);
        }
        if (_clock < Def.LeapSeconds - 1e-4f) return;
        Velocity = Vector3.Zero;
        Turn(Mood.Pausing, (Def.PauseSeconds + Dice.NextSingle() * Def.PauseSpread) * Rest);
    }

    /// <summary>How far ahead of him it will leap next time.</summary>
    private void Judge() => _lead = Def.LeadSeconds + Dice.NextSingle() * Def.LeadSpread;

    /// <summary>Whether he was within the bite on the stretch of this step.</summary>
    private bool Reaches(Vector3 before, Vector3 now)
    {
        Vector3 at = Geometry3D.GetClosestPointToSegment(Ring.Target.Feet with { Y = 0f }, before with { Y = 0f }, now with { Y = 0f });
        return ToFlat(Ring.Target.Feet - at).Length() <= Def.BiteMetres;
    }

    private void Pause(float dt)
    {
        Halt(dt);
        if (_clock < _wait) return;
        Ring.Release(this);
        Judge();
        Turn(Mood.Running);
    }

    /// <summary>It turns back: too far, nobody left, or no way to him.</summary>
    private void GiveUp()
    {
        Ring.Release(this);
        Turn(Mood.GoingHome);
    }

    private void GoHome(float dt)
    {
        if (Hunts)
        {
            if (Senses()) return;
        }
        else if (Ring.Live && Sees && Far <= Def.WakeMetres && FromNest(Ring.Target.Feet) < Def.LeashMetres - LeashSlack)
        {
            Wake();
            return;
        }
        while (_steps > 0 && ToFlat(_back[_steps - 1] - GlobalPosition).Length() < AtHome) _steps--;
        Vector3 next = _steps > 0 ? _back[_steps - 1] : _bed;
        if (_steps == 0 && (Roams || ToFlat(_bed - GlobalPosition).Length() < AtHome))
        {
            Velocity = Vector3.Zero;
            Turn(Roams ? Mood.Roaming : Mood.Asleep);
            return;
        }
        Go(next, Def.RunSpeed, dt);
    }

    /// <summary>The way back: a loop is cut where it closes, so the way home never grows for nothing.</summary>
    private void Remember()
    {
        Vector3 at = GlobalPosition;
        if (_steps > 0 && _back[_steps - 1].DistanceSquaredTo(at) < StepBack * StepBack) return;
        for (int i = 0; i < _steps - 1; i++)
            if (_back[i].DistanceSquaredTo(at) < StepBack * StepBack)
            {
                _steps = i + 1;
                return;
            }
        if (_steps < Places) _back[_steps++] = at;
    }

    /// <summary>Struck: it is thrown a little and lies still.</summary>
    private void Fall(float dt)
    {
        const float seconds = 0.35f, metres = 0.8f;
        if (_clock <= seconds) Move(_way * (metres / seconds), dt);
        if (_look == null) return;
        float share = Mathf.Clamp(_clock / seconds, 0f, 1f);
        _look.Position = new Vector3(0f, 0.12f * share + LeapHeight * 4f * share * (1f - share), 0f);
        _look.Rotation = new Vector3(0f, 0f, Mathf.Pi * share);
        _look.Scale = Vector3.One;
        if (share >= 1f) SetPhysicsProcess(false);
    }

    /// <summary>The body tells what it is about to do (presentation).</summary>
    private void Pose(float dt)
    {
        if (_look == null) return;
        Vector3 scale = Now switch { Mood.Gathering => Gathered, Mood.Leaping => Stretched, _ => Vector3.One };
        _look.Scale = _look.Scale.Lerp(scale, 1f - Mathf.Exp(-22f * dt));
        float share = Now == Mood.Leaping ? Mathf.Clamp(_clock / Def.LeapSeconds, 0f, 1f) : 0f;
        _look.Position = new Vector3(0f, LeapHeight * 4f * share * (1f - share), 0f);
        float pitch = Now switch { Mood.Gathering => TailUp, Mood.Pausing => -0.12f, _ => 0f };
        _look.Rotation = new Vector3(Mathf.Lerp(_look.Rotation.X, pitch, 1f - Mathf.Exp(-22f * dt)), 0f, 0f);
    }
}

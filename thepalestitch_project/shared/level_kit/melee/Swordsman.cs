using System;
using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A man with a sword (M2.20, CR-070; Design n. 9 §6). He goes after the target
/// of his <see cref="MeleeRing"/>, asks for his turn, raises the sword and
/// brings it down where the target stood when it went up: whoever steps aside
/// is not cut. Most blows are quick; one in three, from the seed, is charged:
/// the sword goes high and shines, and it kills.
///
/// Three blows of the staff put him down: alive, gravely hurt, a witness
/// (D-52); two of the garrotter's, if both find him open (D-63): after he has
/// missed and until he raises the sword again, or from behind. Left alone for a while he gets over one. A blow makes him lose the
/// quick one he was preparing, never the charged one.
///
/// He is not the watchman on his round and has none of his senses: he knows
/// where his man is. <see cref="Waiting"/> keeps him where he stands until he
/// is struck or called (<see cref="Wake"/>).
/// </summary>
[GlobalClass]
public partial class Swordsman : MeleeFoe
{
    public enum Mood { Idle, Coming, Raising, Open, Flinching, Down }

    /// <summary>The numbers: <c>swordsman.tres</c>.</summary>
    [Export] public SwordsmanDef Def { get; set; }
    /// <summary>What he looks like, his sword (it turns at the shoulder), and what of it shows only in a charged blow.</summary>
    [Export] public NodePath LookPath;
    [Export] public NodePath SwordPath;
    [Export] public NodePath ShinePath;
    /// <summary>He does not move, however near his man is, until he is struck or called.</summary>
    [Export] public bool Waiting { get; set; }

    /// <summary>He was struck while he waited: he and whoever listens fight from now on.</summary>
    public event Action<Swordsman> Provoked;
    /// <summary>His sword came down: whether it cut.</summary>
    public event Action<Swordsman, bool> BladeFell;

    /// <summary>The sword (presentation), radians about the shoulder: carried, raised for a quick blow, for a charged one, and down.</summary>
    private const float Carried = -0.9f, RaisedQuick = 0.75f, RaisedCharged = 0.15f, Lowered = -1.75f;
    /// <summary>Shares of the warning: the sword is up by the first and starts to fall at the second.</summary>
    private const float UpBy = 0.45f, FallsAt = 0.88f;
    /// <summary>Seconds he takes to fall, and how he lies, radians.</summary>
    private const float FallSeconds = 0.5f, Lying = 1.45f;

    private Node3D _look, _sword, _shine;
    private float _clock, _wait, _taken, _sinceBlow, _turnFor;
    private int _blow, _roll;
    private Vector3 _way;
    /// <summary>His last blow found nobody, and he has not raised the sword since: he is open (D-63).</summary>
    private bool _missed;

    public Mood Now { get; private set; } = Mood.Idle;
    public override bool Standing => Now != Mood.Down;
    public override bool IsMan => true;
    protected override float Girth => Def.Girth;
    protected override float Acceleration => Def.Acceleration;

    /// <summary>Blows he feels now.</summary>
    public float Taken => _taken;
    /// <summary>Blows he took while he was open (scenarios).</summary>
    public int WellPlaced { get; private set; }
    /// <summary>Whether a plain look says that he is open now: he has missed and not raised the sword since.</summary>
    public bool HasMissed => _missed;
    /// <summary>Whether the blow he is preparing is a charged one, and which way it falls.</summary>
    public bool Charging { get; private set; }
    public Vector3 BlowWay => _way;
    /// <summary>Whether the sword shines (scenarios).</summary>
    public bool Shines => _shine is { Visible: true };
    /// <summary>Blows brought down, charged ones among them, and those that cut (scenarios).</summary>
    public int BlowsStruck { get; private set; }
    public int ChargedStruck { get; private set; }
    public int Cuts { get; private set; }

    public override void _Ready()
    {
        base._Ready();
        _look = GetNodeOrNull<Node3D>(LookPath);
        _sword = GetNodeOrNull<Node3D>(SwordPath);
        _shine = GetNodeOrNull<Node3D>(ShinePath);
        if (_shine != null) _shine.Visible = false;
        if (_sword != null) _sword.Rotation = new Vector3(Carried, 0f, 0f);
        if (Def != null) return;
        GD.PushError($"Swordsman {Name}: Def (swordsman.tres) is needed.");
        SetPhysicsProcess(false);
    }

    /// <summary>He comes, wherever his man is.</summary>
    public void Wake()
    {
        Waiting = false;
        if (Now == Mood.Idle) Turn(Mood.Coming);
    }

    /// <summary>He lowers the sword and stays where he is, until he is called or struck. A blow already on its way goes on.</summary>
    public void StandOff()
    {
        Waiting = true;
        if (Now is Mood.Coming or Mood.Open or Mood.Flinching) Rest();
    }

    private void Rest()
    {
        Ring.Release(this);
        Turn(Mood.Idle);
    }

    public override bool OpenTo(Vector3 from) => Standing
        && MeleeRules.Open(_missed && Now != Mood.Raising, ToFlat(-GlobalBasis.Z), ToFlat(from - GlobalPosition), Def.OpenBeyondDegrees);

    public override bool Struck(Vector3 from, StaffBlow blow)
    {
        if (!Standing) return false;
        bool open = blow.Chosen || OpenTo(from);
        _taken += MeleeRules.Weight(open, blow.Plain, blow.WellPlaced);
        if (open) WellPlaced++;
        _sinceBlow = 0f;
        bool provoked = Waiting;
        Waiting = false;
        if (MeleeRules.Felled(_taken, Def.Blows))
        {
            _way = GlobalPosition - from;
            Turn(Mood.Down);
            CollisionLayer = 0;
            Ring.Down(this);
        }
        // The charged blow is already on its way: nothing stops it.
        else if (!(Now == Mood.Raising && Charging)) Turn(Mood.Flinching);
        if (provoked) Provoked?.Invoke(this);
        return !Standing;
    }

    private void Turn(Mood mood, float wait = 0f)
    {
        Now = mood;
        _clock = 0f;
        _wait = wait;
        _turnFor = 0f;
        if (mood == Mood.Raising) return;
        Charging = false;
        if (_shine != null) _shine.Visible = false;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        if (Now == Mood.Down)
        {
            Fall();
            return;
        }
        Look();
        if (_taken > 0f)
        {
            _sinceBlow += dt;
            float left = MeleeRules.Shaken(_taken, _sinceBlow, Def.ShakeSeconds);
            if (left < _taken) _sinceBlow = 0f;
            _taken = left;
        }
        switch (Now)
        {
            case Mood.Idle:
                Halt(dt);
                if (!Waiting && Ring.Live && Sees && Far <= Def.WakeMetres) Wake();
                break;
            case Mood.Coming: Come(dt); break;
            case Mood.Raising: Raise(dt); break;
            case Mood.Open:
                Halt(dt);
                if (_clock >= _wait) { Ring.Release(this); Turn(Mood.Coming); }
                break;
            case Mood.Flinching:
                Halt(dt);
                if (_clock >= Def.FlinchSeconds) Turn(Mood.Coming);
                break;
        }
        PoseSword(dt);
    }

    private void Come(float dt)
    {
        if (!Ring.Live)
        {
            Rest();
            return;
        }
        float far = Far;
        Vector3 to = Ring.Target.Feet - GlobalPosition;
        to.Y = 0f;
        float speed = far > Def.RunBeyond || !Sees ? Def.RunSpeed : Def.WalkSpeed;
        if (!Sees || far > Def.HoldMetres + Def.Girth)
        {
            Ring.Release(this);
            _turnFor = 0f;
            Pursue(speed, dt);
            return;
        }
        // The turn does not stay with who cannot use it.
        if (_turnFor >= Def.TurnSeconds)
        {
            Ring.Release(this);
            _turnFor = -Dice.NextSingle();
        }
        if (_turnFor < 0f) _turnFor = Mathf.Min(0f, _turnFor + dt);
        if (_turnFor < 0f || !Ring.Ask(this))
        {
            // Not his turn: he closes the ring and keeps his distance.
            Vector3 spot = Ring.Target.Feet - (far > 0.01f ? to / far : Vector3.Forward) * Def.HoldMetres;
            if (Mathf.Abs(far - Def.HoldMetres) > 0.15f || Crowded) Go(spot, Def.WalkSpeed, dt);
            else Halt(dt);
            Face(to, dt);
            return;
        }
        _turnFor += dt;
        if (far > Def.StrikeFrom)
        {
            Pursue(speed, dt);
            return;
        }
        if (_blow % Def.ChargedEvery == 0) _roll = Dice.Next(Def.ChargedEvery);
        bool charged = MeleeRules.Charged(_blow, Def.ChargedEvery, _roll);
        _missed = false;   // the sword goes up again: he is on his guard
        _blow++;
        _way = far > 0.01f ? to / far : -GlobalBasis.Z;
        Turn(Mood.Raising);
        Charging = charged;
        if (_shine != null) _shine.Visible = charged;
    }

    private void Raise(float dt)
    {
        Halt(dt);
        // From here on he does not follow.
        Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, Mathf.Atan2(-_way.X, -_way.Z), 1f - Mathf.Exp(-20f * dt)), 0f);
        if (_clock < (Charging ? Def.ChargedWarn : Def.QuickWarn) - 1e-4f) return;
        bool charged = Charging, cut = false;
        _missed = true;
        BlowsStruck++;
        if (charged) ChargedStruck++;
        if (Ring.Live && Mathf.Abs(Ring.Target.Feet.Y - GlobalPosition.Y) < 1.2f
            && MeleeRules.Cuts(ToFlat(GlobalPosition), ToFlat(_way), ToFlat(Ring.Target.Feet), Def.Reach, Def.HalfWidth)
            && Ring.Clear(GlobalPosition, Ring.Target.Feet))
        {
            cut = true;
            _missed = false;
            Cuts++;
            Ring.Target.Wound((charged ? Def.ChargedDamage : Def.QuickDamage) * Ring.DamageScale, Def.StaggerSeconds);
        }
        Turn(Mood.Open, Def.RecoverSeconds + Dice.NextSingle() * Def.RecoverSpread);
        BladeFell?.Invoke(this, cut);
        if (Waiting) Rest();
    }

    /// <summary>He goes down and lies there, breathing.</summary>
    private void Fall()
    {
        float share = Mathf.Clamp(_clock / FallSeconds, 0f, 1f);
        if (_look != null) _look.Rotation = new Vector3(Lying * share * share, 0f, 0f);
        if (_sword != null) _sword.Rotation = new Vector3(Mathf.Lerp(_sword.Rotation.X, Lowered, share), 0f, 0f);
        if (share >= 1f) SetPhysicsProcess(false);
    }

    /// <summary>The sword tells what he is about to do (presentation).</summary>
    private void PoseSword(float dt)
    {
        if (_sword == null) return;
        if (Now == Mood.Raising)
        {
            float share = Mathf.Clamp(_clock / (Charging ? Def.ChargedWarn : Def.QuickWarn), 0f, 1f);
            float up = Charging ? RaisedCharged : RaisedQuick;
            float angle = share < UpBy ? Mathf.Lerp(Carried, up, Mathf.SmoothStep(0f, 1f, share / UpBy))
                : share < FallsAt ? up
                : Mathf.Lerp(up, Lowered, (share - FallsAt) / (1f - FallsAt));
            _sword.Rotation = new Vector3(angle, 0f, 0f);
            return;
        }
        float rest = Now == Mood.Open && _clock < _wait * 0.6f ? Lowered : Carried;
        _sword.Rotation = new Vector3(Mathf.Lerp(_sword.Rotation.X, rest, 1f - Mathf.Exp(-10f * dt)), 0f, 0f);
    }
}

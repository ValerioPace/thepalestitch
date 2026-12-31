using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A rusted sluice picked by hand (M2.19, CR-065, D-62; Design n. 9 §5): an
/// <see cref="HandWork"/> with grooves to find one after the other. Left and
/// right turn the iron over half a circle; where it grips, a held push sets the
/// groove. Now and then the water strikes: the boards groan first, and whoever
/// is still pushing then is thrown out of the groove. Grooves already set stay.
///
/// The hand decides, not the character: what is going on is told by
/// <see cref="Grip"/>, <see cref="PushShare"/>, <see cref="Groaning"/> and
/// <see cref="Slipping"/>, for the eye (<see cref="GrooveLook"/>) and for the
/// ear alike. There is no bar.
///
/// As <see cref="LockInteraction"/> it knows no camera and no HUD, and advances
/// in the physics step (G8). Places and blows come from the seed of the attempt.
/// </summary>
[GlobalClass]
public partial class GrooveLock : HandWork
{
    /// <summary>The numbers: <c>groove.tres</c>.</summary>
    [Export] public GrooveDef Def { get; set; }

    /// <summary>What the trade changes, set by the level (D-54): the width of the groove, the seconds of a push, the warning of the water, the seconds lost in a slip.</summary>
    public float WidthScale { get; set; } = 1f;
    public float PushScale { get; set; } = 1f;
    public float WarningScale { get; set; } = 1f;
    public float SlipScale { get; set; } = 1f;

    /// <summary>A groove is set: how many are.</summary>
    public event Action<int> GrooveSet;
    /// <summary>Pushed out of place, the iron has slipped.</summary>
    public event Action Slipped;
    /// <summary>The boards begin to groan.</summary>
    public event Action Groaned;
    /// <summary>The water has struck: whether it found the iron pushed in.</summary>
    public event Action<bool> Struck;
    /// <summary>The last groove is set, once: the sluice is open.</summary>
    public event Action Opened;

    private Random _dice;
    private float _groove = -1f;
    private float _held, _wrong, _slip, _pressure;
    private bool _fresh;

    public bool IsOpen { get; private set; }
    /// <summary>Grooves set so far.</summary>
    public int Done { get; private set; }
    /// <summary>Where the iron points, degrees 0..180, and how fast it is turning, degrees a second.</summary>
    public float Angle { get; private set; } = GrooveRules.HalfCircle / 2f;
    public float Turning { get; private set; }
    /// <summary>How well it sits, 0..1 (<see cref="GrooveRules.Grip"/>).</summary>
    public float Grip { get; private set; }
    /// <summary>Whether he pushes now, and share of the push done.</summary>
    public bool Pushing { get; private set; }
    public float PushShare { get; private set; }
    /// <summary>The boards groan: the water is about to strike.</summary>
    public bool Groaning { get; private set; }
    /// <summary>The iron has slipped and the hand is getting it back.</summary>
    public bool Slipping => _slip > 0f;
    /// <summary>Where the groove is (scenarios).</summary>
    public float GrooveAt => _groove;
    /// <summary>Slips and grooves lost to the water (scenarios).</summary>
    public int Slips { get; private set; }
    public int Lost { get; private set; }

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        if (Def == null)
        {
            GD.PushError($"GrooveLock {Name}: Def (groove.tres) is needed.");
            return;
        }
        _dice = RunSeed.For(GetPath());
        NextGroove();
        NextBlow();
    }

    protected override bool HasNumbers => Def != null && !IsOpen;

    protected override void Taken()
    {
        // The key that put the iron in is still down: a push needs a new press.
        _fresh = false;
        _held = _wrong = _slip = 0f;
        // Never a blow at once.
        _pressure = Mathf.Max(_pressure, Def.PressureLeast / 2f);
    }

    protected override void Rested()
    {
        Pushing = Groaning = false;
        Turning = PushShare = _slip = 0f;
        SetPhysicsProcess(false);
    }

    private void NextGroove() =>
        _groove = GrooveRules.Place(_dice.NextSingle(), _groove, Def.MarginDegrees, Def.ApartDegrees);

    private void NextBlow() =>
        _pressure = GrooveRules.Wait(_dice.NextSingle(), Def.PressureLeast, Def.PressureMost);

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (Input.IsActionJustPressed(InputActions.MoveBack))
        {
            Leave();
            return;
        }

        bool down = Input.IsActionPressed(InputActions.Interact);
        if (!down) _fresh = true;
        if (_slip > 0f)
        {
            _slip = Mathf.Max(0f, _slip - dt);
            down = false;
        }
        Pushing = down && _fresh;
        Turn(dt);
        if (Push(dt)) return;
        Press(dt);
    }

    /// <summary>The iron turns, unless he pushes or has lost it.</summary>
    private void Turn(float dt)
    {
        float keys = Pushing || Slipping ? 0f : Input.GetAxis(InputActions.MoveLeft, InputActions.MoveRight);
        if (Mathf.IsZeroApprox(keys) || (Turning != 0f && Mathf.Sign(keys) != Mathf.Sign(Turning))) _held = 0f;
        Turning = 0f;
        if (!Mathf.IsZeroApprox(keys))
        {
            _held += dt;
            Turning = keys * GrooveRules.TurnSpeed(_held, Def.TurnSlow, Def.TurnFast, Def.TurnRamp, Grip, Def.Drag);
            float to = Mathf.Clamp(Angle + Turning * dt, 0f, GrooveRules.HalfCircle);
            if (to == Angle) Turning = 0f;
            Angle = to;
        }
        Grip = GrooveRules.Grip(Angle, _groove, Def.ExactDegrees * WidthScale, Def.WarningDegrees);
    }

    /// <summary>The push goes in, springs back, or slips. True when the sluice has opened.</summary>
    private bool Push(float dt)
    {
        bool seated = GrooveRules.Seated(Grip);
        PushShare = GrooveRules.Push(PushShare, Pushing && seated, Def.PushSeconds * PushScale, Def.SpringBack, dt);
        _wrong = Pushing && !seated ? _wrong + dt : 0f;
        if (_wrong >= Def.SlipAfter)
        {
            _wrong = 0f;
            _slip = Def.SlipSeconds * SlipScale;
            Pushing = false;
            Slips++;
            Noise(Def.SlipNoise, NoiseKind.Tool);
            Slipped?.Invoke();
        }
        if (PushShare < 1f) return false;

        PushShare = 0f;
        Done++;
        // The same press does not go on into the next one.
        _fresh = Pushing = false;
        GrooveSet?.Invoke(Done);
        if (Done >= Def.Grooves)
        {
            IsOpen = true;
            Enabled = false;
            Opened?.Invoke();
            Leave();
            return true;
        }
        NextGroove();
        Grip = GrooveRules.Grip(Angle, _groove, Def.ExactDegrees * WidthScale, Def.WarningDegrees);
        return false;
    }

    /// <summary>The water: a groan, then a blow. Whoever pushes in that moment loses the groove.</summary>
    private void Press(float dt)
    {
        _pressure -= dt;
        if (!Groaning && GrooveRules.Groans(_pressure, Def.PressureWarning * WarningScale))
        {
            Groaning = true;
            Groaned?.Invoke();
        }
        if (_pressure > 0f) return;
        bool caught = Pushing;
        Groaning = false;
        NextBlow();
        if (caught)
        {
            Lost++;
            PushShare = 0f;
            _fresh = Pushing = false;
            Angle = GrooveRules.Kicked(Angle, _dice.NextSingle(), Def.KickDegrees);
            Grip = GrooveRules.Grip(Angle, _groove, Def.ExactDegrees * WidthScale, Def.WarningDegrees);
            Noise(Def.KickNoise, NoiseKind.Impact);
        }
        Struck?.Invoke(caught);
    }

    private void Noise(float radius, NoiseKind kind) =>
        NoiseBus.Emit(Picker.GlobalPosition, radius * Picker.NoiseMultiplier, kind, Picker.NoiseSource);
}

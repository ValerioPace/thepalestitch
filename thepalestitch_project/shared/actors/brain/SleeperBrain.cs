using Godot;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Actors;

/// <summary>
/// The mind of a sleeper (M2.8, order §3): she sleeps, turns over at the first
/// noise, wakes at the second (the third at novice), sits up, lights a candle,
/// goes to look where the noise came from and goes back to bed; from then on
/// one noise is enough. On her feet she sees like anyone: a lit torso makes her
/// scream (D-05), a limb, a shape or someone near only makes her turn.
/// Every waking shows the <c>?</c> for at least the warning of D-06.
/// She has no alert levels: <see cref="Brain.Awareness"/> is null.
/// </summary>
public partial class SleeperBrain : Brain
{
    internal ArchetypeDef Def => Body.Archetype;
    internal SleepProfile Sleep => Body.Archetype.Sleep;
    internal LocomotionComponent Legs => Locomotion;
    internal Actor Self => Body;
    internal SleeperBody Figure { get; private set; }

    internal SleepingState Sleeping;
    internal SittingUpState SittingUp;
    internal LookingState Looking;
    internal ReturningState Returning;
    internal ScreamingState Screaming;

    private Vector3 _bed;
    private Vector3 _bedRotation;
    private bool _perceivedBefore;
    private bool _sawAMan;

    /// <summary>Where her head lies.</summary>
    public Vector3 Bed => _bed;

    /// <summary>She has already got up in this attempt: one noise wakes her now.</summary>
    public bool HasWoken { get; internal set; }

    /// <summary>Times she has sat up in this attempt (scenarios, bench).</summary>
    public int Wakings { get; internal set; }

    /// <summary>Noises that reached her ears in this attempt (scenarios).</summary>
    public int NoisesHeard { get; private set; }

    /// <summary>Seconds the sign had been showing when she last sat up (scenarios, A5).</summary>
    public float SignBeforeWaking { get; internal set; }

    /// <summary>Noises that wake her now.</summary>
    public int NoisesToWake => SleepRules.NoisesToWake(Sleep.NoisesToWake, Body.Pace.SleeperExtraNoises, HasWoken);

    /// <summary>The <c>?</c> shows from the first noise until she sleeps soundly again.</summary>
    public override bool Doubtful => !Alarmed && CurrentKind != StateKind.Asleep;

    /// <summary>On her feet with the candle: only then has she eyes.</summary>
    private bool EyesOpen => Current == Looking || Current == Returning;

    protected override State Setup()
    {
        _bed = Body.GlobalPosition;
        _bedRotation = Body.Rotation;
        Figure = Body.Get<SleeperBody>();
        Sleeping = new SleepingState(this);
        SittingUp = new SittingUpState(this);
        Looking = new LookingState(this);
        Returning = new ReturningState(this);
        Screaming = new ScreamingState();
        return Sleeping;
    }

    protected override Percepts Perceive()
    {
        if (EyesOpen) return base.Perceive();
        _perceivedBefore = false;
        return default;
    }

    /// <summary>
    /// A lit torso is a man in the house. Anything less makes her turn towards
    /// it once, when it begins: she does not stare at it for ever.
    /// </summary>
    protected override void Appraise(in Percepts p, float dt)
    {
        _sawAMan = SleepRules.Screams(p.Verdict);
        if (p.Perceived && !_perceivedBefore && !_sawAMan)
            LookAt(p.Verdict != Verdict.Nothing ? p.BestPoint : p.Peripheral ? p.PeripheralPoint : p.TargetChest);
        _perceivedBefore = p.Perceived;
    }

    protected override void Decide(in Percepts p, float dt)
    {
        if (!_sawAMan) return;
        Interest = p.TargetPosition;
        RaiseAlarm(Screaming);
    }

    /// <summary>
    /// Asleep, a noise troubles or wakes her; awake, it is a new point to go and
    /// see (PM, 27 December 2026), also when she was going back to bed.
    /// </summary>
    protected override void Hear(NoiseEvent noise, float distance)
    {
        NoisesHeard++;
        Interest = noise.Origin;
        if (Current == Sleeping) Sleeping.Disturb();
        else if (EyesOpen) GoAndLook();
    }

    /// <summary>Someone is touching her as she lies, or all but.</summary>
    internal bool Touched()
    {
        if (Perception.Target is not { } someone) return false;
        Vector3 feet = -Body.GlobalBasis.Z;
        Vector3 at = someone.GlobalPosition;
        float distance = SleepRules.DistanceToBody(at.X, at.Z, _bed.X, _bed.Z, feet.X, feet.Z, Sleep.BodyLength);
        if (!SleepRules.Touches(distance, Sleep.TouchRadius, at.Y - _bed.Y, Def.StoreyTolerance)) return false;
        Interest = at;
        return true;
    }

    internal float Warning => Gaze.ReactionTime;

    internal void SitUp() => SwitchTo(SittingUp);

    internal void GoAndLook()
    {
        Looking.Begin();
        SwitchTo(Looking);
    }

    internal void GoBack() => SwitchTo(Returning);

    /// <summary>Down on the pallet exactly where she lay (the ear counts in centimetres, order §2), the candle out.</summary>
    internal void LieDown()
    {
        BackOnThePallet();
        SwitchTo(Sleeping);
    }

    internal void BackOnThePallet()
    {
        Gaze.Cancel();
        Body.GlobalPosition = _bed;
        Body.Rotation = _bedRotation;
        Body.Velocity = Vector3.Zero;
        Body.ResetPhysicsInterpolation();
        Figure.CandleLit = false;
    }
}

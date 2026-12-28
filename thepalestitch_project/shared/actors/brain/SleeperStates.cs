using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Actors;

/// <summary>Base of the states of a <see cref="SleeperBrain"/>.</summary>
public abstract class SleeperState : State
{
    protected readonly SleeperBrain Brain;
    protected SleeperState(SleeperBrain brain) => Brain = brain;
}

/// <summary>
/// Asleep, sound or restless. Noises and a touch count here; when enough have
/// come, and the sign has shown for the warning, she sits up.
/// </summary>
public sealed class SleepingState : SleeperState
{
    private int _heard;
    private float _silence;
    private float _signShown;
    private bool _touched;

    public SleepingState(SleeperBrain brain) : base(brain) { }

    public override StateKind Kind => _heard > 0 || _touched ? StateKind.Restless : StateKind.Asleep;

    public override void Enter()
    {
        Settle();
        Brain.Figure.Take(SleeperPose.Lying);
    }

    /// <summary>A noise reached her ears.</summary>
    internal void Disturb()
    {
        if (Kind == StateKind.Asleep) Brain.Figure.TurnOver();
        _heard++;
        _silence = 0f;
    }

    public override Vector3 Tick(float dt)
    {
        if (!_touched && Brain.Touched())
        {
            if (Kind == StateKind.Asleep) Brain.Figure.TurnOver();
            _touched = true;
        }
        if (Kind == StateKind.Asleep) return Vector3.Zero;

        _signShown += dt;
        _silence += dt;
        if (_touched || SleepRules.AfterNoises(_heard, Brain.NoisesToWake) == SleepDepth.Awake)
        {
            if (!SleepRules.MaySitUp(_signShown, Brain.Warning)) return Vector3.Zero;
            Brain.SignBeforeWaking = _signShown;
            Brain.SitUp();
        }
        else if (SleepRules.Settles(_silence, Brain.Sleep.SettleSeconds)) Settle();
        return Vector3.Zero;
    }

    private void Settle()
    {
        _heard = 0;
        _silence = 0f;
        _signShown = 0f;
        _touched = false;
    }
}

/// <summary>Sits up in the dark; then the candle is lit and she goes to look.</summary>
public sealed class SittingUpState : SleeperState
{
    private float _left;

    public SittingUpState(SleeperBrain brain) : base(brain) { }
    public override StateKind Kind => StateKind.Waking;

    public override void Enter()
    {
        _left = Brain.Sleep.SitUpSeconds;
        Brain.HasWoken = true;
        Brain.Wakings++;
        Brain.Figure.Take(SleeperPose.Sitting);
    }

    public override Vector3 Tick(float dt)
    {
        _left -= dt;
        if (_left > 0f) return Vector3.Zero;
        Brain.Figure.CandleLit = true;
        Brain.Figure.Take(SleeperPose.Standing);
        Brain.GoAndLook();
        return Vector3.Zero;
    }
}

/// <summary>Walks to where the noise came from, looks about there, then goes back.</summary>
public sealed class LookingState : SleeperState
{
    private float _wait;
    private int _side;

    public LookingState(SleeperBrain brain) : base(brain) { }
    public override StateKind Kind => StateKind.Investigate;

    /// <summary>A point to see, new or not: the whole look still to do.</summary>
    internal void Begin()
    {
        _wait = Brain.Def.LookAroundTime;
        _side = 0;
    }

    public override Vector3 Tick(float dt)
    {
        Vector3 to = Brain.Interest - Brain.Self.GlobalPosition;
        if (Planar.Flat(to).Length() > Brain.Sleep.ArriveWithin || !ReconRules.SameStorey(to.Y, Brain.Def.StoreyTolerance))
            return Brain.Legs.StepTowards(Brain.Interest, Brain.Def.InvestigateSpeed, dt);

        // Which side she looks first is her own chance (G8).
        if (_side == 0) _side = Brain.Self.Random.Next(2) == 0 ? -1 : 1;
        Brain.Legs.Sweep(_side * _wait, dt);
        _wait -= dt;
        if (_wait <= 0f) Brain.GoBack();
        return Vector3.Zero;
    }
}

/// <summary>Back to the pallet, the candle still lit, eyes still open.</summary>
public sealed class ReturningState : SleeperState
{
    /// <summary>Near enough to lie down on the very spot, metres: less than a step.</summary>
    private const float AtThePallet = 0.1f;

    public ReturningState(SleeperBrain brain) : base(brain) { }
    public override StateKind Kind => StateKind.Return;

    public override Vector3 Tick(float dt)
    {
        if (Planar.Flat(Brain.Bed - Brain.Self.GlobalPosition).Length() > AtThePallet)
            return Brain.Legs.StepTowards(Brain.Bed, Brain.Def.InvestigateSpeed, dt);
        Brain.LieDown();
        return Vector3.Zero;
    }
}

/// <summary>She has seen a man: she stands and screams, the attempt is over.</summary>
public sealed class ScreamingState : State
{
    public override StateKind Kind => StateKind.Alert;
    public override Vector3 Tick(float dt) => Vector3.Zero;
}

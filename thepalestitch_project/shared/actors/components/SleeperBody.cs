using Godot;

namespace ThePaleStitch.Actors;

/// <summary>How a sleeper holds her body.</summary>
public enum SleeperPose
{
    Lying,
    Sitting,
    Standing,
}

/// <summary>
/// The body of a sleeper (M2.8): the pose moves her eyes and ears (the actor's
/// <c>Eyes</c>, heights of the <see cref="SleepProfile"/>) and shows one of the
/// three figures of her visual scene. The candle is a light of the
/// <c>stealth_light</c> group she carries: it lights the player for real.
/// Breathing, turning over and the height of the sign are only for show.
/// </summary>
public partial class SleeperBody : Node, IActorComponent, IActorPresenter
{
    // Presentation: nothing of the game reads these.
    private const float BreathSeconds = 3.6f, RestlessBreathSeconds = 1.6f, BreathDepth = 0.16f;
    private const float TurnedOver = 1.2f, TurnSmoothing = 5f;
    private static readonly float[] MarkHeights = { 1.1f, 1.6f, 2.2f };

    private Actor _actor;
    private Node3D _eyes;
    private Node3D _mark;
    private Node3D _roll;
    private Node3D _chest;
    private Light3D _candle;
    private readonly Node3D[] _figures = new Node3D[3];
    private float _breath;
    private float _side;

    public SleeperPose Pose { get; private set; }

    /// <summary>The candle burns: it lights her way, and whoever stands near it.</summary>
    public bool CandleLit
    {
        get => _candle.Visible;
        set => _candle.Visible = value;
    }

    /// <summary>The light of the candle, for the scenarios.</summary>
    public Light3D Candle => _candle;

    public void Attach(Actor actor)
    {
        _actor = actor;
        _eyes = actor.GetNode<Node3D>("Eyes");
        _mark = actor.GetNodeOrNull<Node3D>("Mark");
        _candle = actor.GetNode<Light3D>("Candle");
        for (int i = 0; i < _figures.Length; i++) _figures[i] = actor.GetNode<Node3D>($"Visual/{(SleeperPose)i}");
        _roll = _figures[(int)SleeperPose.Lying];
        _chest = _roll.GetNode<Node3D>("Blanket");
        CandleLit = false;
        Take(SleeperPose.Lying);
    }

    /// <summary>Takes <paramref name="pose"/> at once: eyes, ears and figure.</summary>
    public void Take(SleeperPose pose)
    {
        Pose = pose;
        SleepProfile sleep = _actor.Archetype.Sleep;
        _eyes.Position = Vector3.Up * pose switch
        {
            SleeperPose.Lying => sleep.EyesLying,
            SleeperPose.Sitting => sleep.EyesSitting,
            _ => sleep.EyesStanding,
        };
        if (_mark != null) _mark.Position = Vector3.Up * MarkHeights[(int)pose];
        for (int i = 0; i < _figures.Length; i++) _figures[i].Visible = i == (int)pose;
    }

    /// <summary>She turns over in her sleep, to the other side.</summary>
    public void TurnOver() => _side = _side > 0f ? -TurnedOver : TurnedOver;

    public void Present(float dt)
    {
        if (Pose != SleeperPose.Lying) return;
        float period = _actor.Brain.Doubtful ? RestlessBreathSeconds : BreathSeconds;
        _breath = Mathf.PosMod(_breath + dt / period, 1f);
        _chest.Scale = new Vector3(1f, 1f + BreathDepth * Mathf.Sin(_breath * Mathf.Tau), 1f);
        float roll = Mathf.Lerp(_roll.Rotation.Z, _side, 1f - Mathf.Exp(-TurnSmoothing * dt));
        _roll.Rotation = new Vector3(0f, 0f, roll);
    }
}

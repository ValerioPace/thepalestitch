using System;
using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A slow slide down something fixed to a wall (M2.15, CR-050; Design n. 6 §3:
/// the lead gutter of the chandler's shop). Used without <see cref="Greased"/>
/// it refuses (<see cref="Refused"/>): time is lost, not life. Greased, it takes
/// whoever used it over the edge to <see cref="TopPath"/>, then down to
/// <see cref="FootPath"/> at <see cref="Speed"/>, and lets him go there
/// (<see cref="Landed"/>). Once begun nothing stops it but <see cref="Stop"/>.
///
/// It carries a <see cref="CharacterBody3D"/> without knowing who he is (G5):
/// in every physics step, after his own (<c>process_physics_priority</c> 1, set
/// here), it puts him where he must be, so gravity never gathers. The level
/// locks his legs at <see cref="Started"/>, frees them at <see cref="Landed"/>
/// and tells the <see cref="FallZone"/> to spare him meanwhile.
/// No randomness, no allocation per step.
/// </summary>
[GlobalClass]
public partial class SlideDescent : Interactable
{
    /// <summary>Where he holds on, at the edge: a <see cref="Marker3D"/>, his feet.</summary>
    [Export] public NodePath TopPath;
    /// <summary>Where he lets go, on the ground: a <see cref="Marker3D"/>, his feet.</summary>
    [Export] public NodePath FootPath;
    /// <summary>Speed of the slide, m/s.</summary>
    [Export] public float Speed;
    /// <summary>Seconds to climb over the edge, before the slide.</summary>
    [Export] public float MountSeconds;

    /// <summary>Whether there is grease on the hands: without, it refuses.</summary>
    public bool Greased { get; set; }

    /// <summary>× the seconds of the slide, set by the level (the trade, D-54).</summary>
    public float TimeScale { get; set; } = 1f;

    /// <summary>Tried without grease.</summary>
    public event Action Refused;
    /// <summary>He is over the edge.</summary>
    public event Action<CharacterBody3D> Started;
    /// <summary>He is on the ground and free.</summary>
    public event Action<CharacterBody3D> Landed;

    /// <summary>Who is sliding now, or null.</summary>
    public CharacterBody3D Rider { get; private set; }

    /// <summary>Seconds of the slide alone, from the top to the foot.</summary>
    public float SlideSeconds => DescentRules.Seconds(_top.GlobalPosition.Y - _foot.GlobalPosition.Y, Speed, TimeScale);

    private Node3D _top;
    private Node3D _foot;
    private Vector3 _from;
    private float _clock;
    private float _seconds;

    public override void _EnterTree()
    {
        Interacted += OnInteracted;
        ProcessPhysicsPriority = 1;
    }

    public override void _ExitTree() => Interacted -= OnInteracted;

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        _top = GetNodeOrNull<Node3D>(TopPath);
        _foot = GetNodeOrNull<Node3D>(FootPath);
        if (_top != null && _foot != null && Speed > 0f) return;
        GD.PushError($"SlideDescent {Name}: TopPath, FootPath and a Speed above 0 are needed.");
        Enabled = false;
    }

    private void OnInteracted(Node3D who)
    {
        if (Rider != null || who is not CharacterBody3D body) return;
        if (!Greased)
        {
            Refused?.Invoke();
            return;
        }
        Rider = body;
        Enabled = false;
        _from = body.GlobalPosition;
        _clock = 0f;
        _seconds = SlideSeconds;
        SetPhysicsProcess(true);
        Started?.Invoke(body);
    }

    /// <summary>Lets go of him where he is, without an event: the attempt is over.</summary>
    public void Stop()
    {
        Rider = null;
        Enabled = false;
        SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        _clock += (float)delta;
        (float mount, float down) = DescentRules.At(_clock, MountSeconds, _seconds);
        Vector3 top = _top.GlobalPosition, foot = _foot.GlobalPosition;
        Rider.GlobalPosition = mount < 1f ? _from.Lerp(top, mount) : top.Lerp(foot, down);
        Rider.Velocity = Vector3.Zero;
        if (down < 1f) return;
        CharacterBody3D landed = Rider;
        Rider = null;
        SetPhysicsProcess(false);
        Landed?.Invoke(landed);
    }
}

using Godot;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A man of the watch who runs along a written path with a lantern (M2.14,
/// CR-064). He has no brain, no body and no senses of his own: whoever moves
/// him (<see cref="RoofPursuit"/>, <see cref="RouteRunner"/>) says where he is.
/// </summary>
[GlobalClass]
public partial class LanternBearer : Node3D
{
    [Export] public NodePath LanternPath;
    [Export] public NodePath EyesPath;
    /// <summary>What is seen of him: it turns to what he looks at, the body and the light stay with the run (M2.25).</summary>
    [Export] public NodePath LookPath;
    /// <summary>The lantern in his hand, in <see cref="LookPath"/>: up only when he stops to search.</summary>
    [Export] public NodePath GlassPath;
    /// <summary>How much higher the lantern goes when he searches, metres.</summary>
    [Export] public float RaiseHeight;
    /// <summary>Whether his lantern lights the player for whoever looks (the light sensor).</summary>
    [Export] public bool LightCounts;

    /// <summary>How fast the lantern goes up and down, m/s, and how fast he turns, 1/s (presentation).</summary>
    private const float RaiseSpeed = 2f, TurnRate = 10f;
    /// <summary>Slower than this he has stopped, m/s; how far and how fast he looks around then, radians and 1/s (presentation).</summary>
    private const float StoppedSpeed = 0.3f, SweepAngle = 0.9f, SweepRate = 1.8f, EyesRate = 20f;

    private OmniLight3D _lantern;
    private Node3D _eyes;
    private float _low;
    private Node3D _look;
    private Node3D _glass;
    private float _glassLow;
    private float _sweep;
    private float _yaw;

    /// <summary>Where he looks from.</summary>
    public Vector3 Eyes => _eyes.GlobalPosition;

    /// <summary>Whether the lantern is up: he searches.</summary>
    public bool Searching { get; set; }

    /// <summary>What he sees and keeps his eyes on; null = ahead. Looks only (M2.25).</summary>
    public Vector3? LooksAt { get; set; }

    /// <summary>He has stopped and looks around with the lantern up (scenarios).</summary>
    public bool LooksAround { get; private set; }

    /// <summary>Where what is seen of him is turned, on the flat (scenarios).</summary>
    public Vector3 Looking => -_look.GlobalBasis.Z;

    /// <summary>Metres the lantern is above its place (scenarios).</summary>
    public float Raised => _lantern.Position.Y - _low;

    public override void _Ready()
    {
        _lantern = GetNode<OmniLight3D>(LanternPath);
        _eyes = GetNode<Node3D>(EyesPath);
        _low = _lantern.Position.Y;
        _look = GetNode<Node3D>(LookPath);
        _glass = GetNode<Node3D>(GlassPath);
        _glassLow = _glass.Position.Y;
        if (LightCounts) _lantern.AddToGroup(LightSensor.LightGroup);
    }

    /// <summary>Puts him at <paramref name="feet"/>, turned to <paramref name="heading"/>; the lantern follows <see cref="Searching"/>.</summary>
    public void Stand(Vector3 feet, Vector3 heading, float dt)
    {
        bool stopped = Visible && GlobalPosition.DistanceTo(feet) < StoppedSpeed * dt;
        GlobalPosition = feet;
        if (heading != Vector3.Zero)
            Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, Mathf.Atan2(-heading.X, -heading.Z), 1f - Mathf.Exp(-TurnRate * dt)), 0f);
        Vector3 lantern = _lantern.Position;
        lantern.Y = Mathf.MoveToward(lantern.Y, Searching ? _low + RaiseHeight : _low, RaiseSpeed * dt);
        _lantern.Position = lantern;
        Look(stopped, dt);
    }

    /// <summary>
    /// The eyes on whoever he sees; the pose of the search only when he has really
    /// stopped: at a run he looks where he runs. The light of the game stays where it was.
    /// </summary>
    private void Look(bool stopped, float dt)
    {
        LooksAround = Searching && stopped && LooksAt == null;
        _sweep = LooksAround ? _sweep + dt * SweepRate : 0f;
        float yaw = Rotation.Y + SweepAngle * Mathf.Sin(_sweep);
        if (LooksAt is { } at)
        {
            Vector3 to = at - GlobalPosition;
            if (to.X * to.X + to.Z * to.Z > 0.01f) yaw = Mathf.Atan2(-to.X, -to.Z);
        }
        // Smoothed in the world, not on the body: a turn of the run does not take his eyes off.
        _yaw = Mathf.LerpAngle(_yaw, yaw, 1f - Mathf.Exp(-(LooksAt != null ? EyesRate : TurnRate) * dt));
        _look.Rotation = new Vector3(0f, _yaw - Rotation.Y, 0f);
        Vector3 glass = _glass.Position;
        glass.Y = Mathf.MoveToward(glass.Y, LooksAround ? _glassLow + RaiseHeight : _glassLow, RaiseSpeed * dt);
        _glass.Position = glass;
    }
}

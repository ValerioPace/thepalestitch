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
    /// <summary>How much higher the lantern goes when he searches, metres.</summary>
    [Export] public float RaiseHeight;
    /// <summary>Whether his lantern lights the player for whoever looks (the light sensor).</summary>
    [Export] public bool LightCounts;

    /// <summary>How fast the lantern goes up and down, m/s, and how fast he turns, 1/s (presentation).</summary>
    private const float RaiseSpeed = 2f, TurnRate = 10f;

    private OmniLight3D _lantern;
    private Node3D _eyes;
    private float _low;

    /// <summary>Where he looks from.</summary>
    public Vector3 Eyes => _eyes.GlobalPosition;

    /// <summary>Whether the lantern is up: he searches.</summary>
    public bool Searching { get; set; }

    /// <summary>Metres the lantern is above its place (scenarios).</summary>
    public float Raised => _lantern.Position.Y - _low;

    public override void _Ready()
    {
        _lantern = GetNode<OmniLight3D>(LanternPath);
        _eyes = GetNode<Node3D>(EyesPath);
        _low = _lantern.Position.Y;
        if (LightCounts) _lantern.AddToGroup(LightSensor.LightGroup);
    }

    /// <summary>Puts him at <paramref name="feet"/>, turned to <paramref name="heading"/>; the lantern follows <see cref="Searching"/>.</summary>
    public void Stand(Vector3 feet, Vector3 heading, float dt)
    {
        GlobalPosition = feet;
        if (heading != Vector3.Zero)
            Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, Mathf.Atan2(-heading.X, -heading.Z), 1f - Mathf.Exp(-TurnRate * dt)), 0f);
        Vector3 lantern = _lantern.Position;
        lantern.Y = Mathf.MoveToward(lantern.Y, Searching ? _low + RaiseHeight : _low, RaiseSpeed * dt);
        _lantern.Position = lantern;
    }
}

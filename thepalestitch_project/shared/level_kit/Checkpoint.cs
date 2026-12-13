using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The trigger of a section that does not start with a written fact (M2.6,
/// D-12, ADR-024): when the player's body enters the box <see cref="Size"/>
/// around this node, it calls <see cref="LevelAttempt.EnterSection"/> once,
/// and the attempt records the section as the checkpoint. Every declared
/// section is a checkpoint; a section that starts with a fact (a lock opened)
/// is entered by the level script and needs no trigger.
///
/// No physics body (no <c>Area3D</c>): the physics simulation never sees it.
/// It neither moves the player nor applies any state: the level does that on
/// <see cref="LevelAttempt.SectionStarted"/>, with the <see cref="LevelSection"/>.
/// It knows no player type: <see cref="PlayerPath"/> points to any body.
/// Place it in the gameplay scene (ADR-021).
/// </summary>
[GlobalClass]
public partial class Checkpoint : Node3D
{
    /// <summary>Id of the <see cref="LevelSection"/> this zone starts.</summary>
    [Export] public string SectionId = "";
    /// <summary>Size of the trigger box, in metres, centred on this node (in its local axes).</summary>
    [Export] public Vector3 Size = new(2f, 2f, 2f);
    /// <summary>The player's body.</summary>
    [Export] public NodePath PlayerPath;
    /// <summary>The level's <see cref="LevelAttempt"/>.</summary>
    [Export] public NodePath AttemptPath;

    private Node3D _player;
    private LevelAttempt _attempt;

    /// <summary>True once the zone has started its section in this attempt.</summary>
    public bool Fired { get; private set; }

    public override void _Ready()
    {
        _player = GetNodeOrNull<Node3D>(PlayerPath);
        _attempt = GetNodeOrNull<LevelAttempt>(AttemptPath);
        if (_player == null || _attempt == null)
            GD.PushError($"Checkpoint {Name}: PlayerPath and AttemptPath must point to a body and a LevelAttempt.");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Fired || _player == null || _attempt == null) return;
        // After a capture the attempt is over: nothing is reached any more.
        if (_attempt.Over) return;
        // Starting from this very section (restart from the checkpoint): already in it.
        if (_attempt.Section == SectionId) return;
        if (!Contains(_player.GlobalPosition)) return;
        Fired = true;
        _attempt.EnterSection(SectionId);
    }

    /// <summary>True if <paramref name="point"/> is inside the box.</summary>
    public bool Contains(Vector3 point)
    {
        Vector3 local = ToLocal(point);
        Vector3 half = Size * 0.5f;
        return Mathf.Abs(local.X) <= half.X && Mathf.Abs(local.Y) <= half.Y && Mathf.Abs(local.Z) <= half.Z;
    }
}

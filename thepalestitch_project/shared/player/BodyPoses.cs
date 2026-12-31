using Godot;

namespace ThePaleStitch.Player;

/// <summary>
/// The body tells what he is doing (M2.25, CR-072): the spring of a jump, the arms
/// wide in the air, the knees at the landing; on the tiles knees bent, chest back
/// up the slope, arms out for balance. Poses of the graybox <see cref="Mannequin"/>,
/// not final animations: at rest and walking the figure is as it was.
///
/// Looks only: it reads the player and turns the parts <b>inside</b>
/// <see cref="PlayerController.Visual"/>, never the node itself, whose turn places
/// the body points the guards look at. In the physics step, after the player, so
/// that the parts are interpolated with him. No randomness, no allocation.
/// </summary>
public partial class BodyPoses : Node
{
    /// <summary>What the body is doing (scenarios).</summary>
    public enum Pose
    {
        None,
        Spring,
        Fall,
        Land,
        Slide,
    }

    /// <summary>The numbers of a pose, degrees: the lean of the chest, the arms away from the body and forward, thighs forward and knees bent.</summary>
    private readonly record struct Shape(float Lean, float ArmOut, float ArmForward, float ThighLeft, float ThighRight, float KneeLeft, float KneeRight, float Legs)
    {
        public Shape Towards(in Shape to, float t) => new(
            Mathf.Lerp(Lean, to.Lean, t), Mathf.Lerp(ArmOut, to.ArmOut, t), Mathf.Lerp(ArmForward, to.ArmForward, t),
            Mathf.Lerp(ThighLeft, to.ThighLeft, t), Mathf.Lerp(ThighRight, to.ThighRight, t),
            Mathf.Lerp(KneeLeft, to.KneeLeft, t), Mathf.Lerp(KneeRight, to.KneeRight, t), Mathf.Lerp(Legs, to.Legs, t));
    }

    private static readonly Shape Rest = default;
    private static readonly Shape Springing = new(22f, 95f, -25f, 80f, -35f, 75f, 25f, 1f);
    private static readonly Shape Falling = new(6f, 125f, 10f, 45f, -5f, 50f, 20f, 1f);
    private static readonly Shape Landed = new(32f, 60f, 35f, 75f, 60f, 115f, 105f, 1f);
    private static readonly Shape OnTiles = new(30f, 88f, 0f, 62f, 40f, 95f, 75f, 1f);

    /// <summary>How fast a pose is taken, 1/s; how long the landing lasts and how long without ground before he falls, seconds; upward speed over which he still springs, m/s.</summary>
    private const float PoseRate = 16f, LandSeconds = 0.28f, OffGround = 0.12f, SpringSpeed = 0.5f;
    /// <summary>The arms seek the balance: degrees and 1/s.</summary>
    private const float SwayDegrees = 16f, SwayRate = 9f;
    /// <summary>Lengths of the leg, metres, and how much shorter the robe is drawn when the legs show.</summary>
    private const float Thigh = 0.32f, Shin = 0.3f, RobeShort = 0.42f;
    private const float Shown = 0.05f;

    private PlayerController _player;
    private Node3D _trunk, _robe, _armLeft, _armRight, _legLeft, _legRight, _kneeLeft, _kneeRight;
    private Vector3 _trunkAt, _robeAt, _robeScale, _legLeftAt, _legRightAt;
    private Shape _shape;
    private Vector3 _leanTo = Vector3.Forward;
    private float _air, _land, _clock;
    private bool _still = true;

    /// <summary>The pose of this step.</summary>
    public Pose Now { get; private set; }

    public override void _Ready()
    {
        _player = GetParent<PlayerController>();
        Node3D body = _player.GetNode<Node3D>("Visual");
        _trunk = body.GetNodeOrNull<Node3D>("Trunk");
        if (_trunk == null)
        {
            SetPhysicsProcess(false);
            return;
        }
        _robe = _trunk.GetNode<Node3D>("Body");
        _armLeft = _trunk.GetNode<Node3D>("ArmLeft");
        _armRight = _trunk.GetNode<Node3D>("ArmRight");
        _legLeft = body.GetNode<Node3D>("LegLeft");
        _legRight = body.GetNode<Node3D>("LegRight");
        _kneeLeft = _legLeft.GetNode<Node3D>("Knee");
        _kneeRight = _legRight.GetNode<Node3D>("Knee");
        _trunkAt = _trunk.Position;
        _robeAt = _robe.Position;
        _robeScale = _robe.Scale;
        _legLeftAt = _legLeft.Position;
        _legRightAt = _legRight.Position;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Now = Read(dt);
        if (Now == Pose.None && _still) return;
        _clock += dt;
        Shape wanted = Now switch
        {
            Pose.Spring => Springing,
            Pose.Fall => Falling,
            Pose.Land => Landed,
            Pose.Slide => OnTiles,
            _ => Rest,
        };
        _shape = _shape.Towards(wanted, 1f - Mathf.Exp(-PoseRate * dt));
        _still = Now == Pose.None && _shape.Legs < 0.01f;
        if (_still) _shape = Rest;
        Apply();
    }

    private Pose Read(float dt)
    {
        _land = Mathf.Max(0f, _land - dt);
        if (!_player.JumpEnabled) return Pose.None;
        if (!_player.IsOnFloor())
        {
            _air += dt;
            if (!_player.Airborne && _air < OffGround) return Now;
            LeanTowards(_player.Velocity);
            return _player.Airborne && _player.Velocity.Y > SpringSpeed ? Pose.Spring : Pose.Fall;
        }
        if (_air >= OffGround) _land = LandSeconds;
        _air = 0f;
        if (_player.Sliding)
        {
            // The chest goes up the slope, against the drift, whichever way he faces.
            LeanTowards(-_player.Drift);
            return Pose.Slide;
        }
        if (_land <= 0f) return Pose.None;
        LeanTowards(-_player.Visual.GlobalBasis.Z);
        return Pose.Land;
    }

    private void LeanTowards(Vector3 way)
    {
        way.Y = 0f;
        if (way.LengthSquared() > 0.01f) _leanTo = way.Normalized();
    }

    private void Apply()
    {
        bool legs = _shape.Legs > Shown;
        _armLeft.Visible = _armRight.Visible = _legLeft.Visible = _legRight.Visible = legs;

        // On the ground the longer leg stands: the hips go down by what the bent knees take.
        float reach = Mathf.Max(Reach(_shape.ThighLeft, _shape.KneeLeft), Reach(_shape.ThighRight, _shape.KneeRight));
        float down = Now is Pose.Spring or Pose.Fall ? 0f : (Thigh + Shin - reach) * _shape.Legs;
        Vector3 drop = Vector3.Down * down;
        Vector3 local = _leanTo.Rotated(Vector3.Up, -_player.Visual.GlobalRotation.Y);
        Vector3 axis = Vector3.Up.Cross(local).Normalized();
        _trunk.Transform = new Transform3D(new Basis(axis, Mathf.DegToRad(_shape.Lean)), _trunkAt + drop);
        float shorter = 1f - RobeShort * _shape.Legs;
        _robe.Scale = new Vector3(_robeScale.X, _robeScale.Y * shorter, _robeScale.Z);
        // The shoulders stay, the hem goes up.
        _robe.Position = _robeAt + Vector3.Up * (0.6f * (1f - shorter));

        float sway = Now == Pose.Slide ? SwayDegrees * Mathf.Sin(_clock * SwayRate) : 0f;
        _armLeft.RotationDegrees = new Vector3(_shape.ArmForward, 0f, -_shape.ArmOut + sway);
        _armRight.RotationDegrees = new Vector3(_shape.ArmForward, 0f, _shape.ArmOut + sway);
        _legLeft.Position = _legLeftAt + drop;
        _legRight.Position = _legRightAt + drop;
        _legLeft.RotationDegrees = new Vector3(_shape.ThighLeft, 0f, 0f);
        _legRight.RotationDegrees = new Vector3(_shape.ThighRight, 0f, 0f);
        _kneeLeft.RotationDegrees = new Vector3(-_shape.KneeLeft, 0f, 0f);
        _kneeRight.RotationDegrees = new Vector3(-_shape.KneeRight, 0f, 0f);
    }

    /// <summary>How far under the hip the foot is, metres.</summary>
    private static float Reach(float thigh, float knee) =>
        Thigh * Mathf.Cos(Mathf.DegToRad(thigh)) + Shin * Mathf.Cos(Mathf.DegToRad(thigh - knee));
}

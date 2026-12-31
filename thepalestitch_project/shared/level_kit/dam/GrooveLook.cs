using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// What a <see cref="GrooveLock"/> looks like while it is picked (M2.19; ORDINE
/// M2.19 §3, A6). Everything the ear is told, the eye is told too, and a single
/// still picture is enough:
///
/// <list type="bullet">
///   <item><b>away</b>: the iron stands far out of the plate, dull, and the hand shakes;</item>
///   <item><b>near</b>: it goes in half way, rust comes off around it, and the hand steadies;</item>
///   <item><b>in</b>: it sinks to the hilt, the hand is still, and light runs round it and along the rim where it points; pushed, the light beats;</item>
///   <item><b>the water is coming</b>: the plate shudders and spray comes in all round it.</item>
/// </list>
/// Looks only: it reads the lock and changes nothing of the game.
/// </summary>
[GlobalClass]
public partial class GrooveLook : Node3D
{
    [Export] public NodePath LockPath;
    /// <summary>The plate that shudders; the iron with the hand, which turns about its Z; the part of it that goes in and out.</summary>
    [Export] public NodePath PlatePath;
    [Export] public NodePath IronPath;
    [Export] public NodePath DepthPath;
    /// <summary>The rust that comes off near the groove, the shine in it, the spray of the water about to strike.</summary>
    [Export] public NodePath RustPath;
    [Export] public NodePath ShinePath;
    [Export] public NodePath SprayPath;
    /// <summary>The latches, one a groove: each drops when its own is set.</summary>
    [Export] public NodePath LatchesPath;
    /// <summary>What shows only while he works, with the iron: the wall behind, a light to see by, and the hand, which goes with the end of the iron without turning.</summary>
    [Export] public NodePath AtWorkPath;
    [Export] public NodePath HandPath;

    /// <summary>Depth of the iron out, near, in and pushed home, metres; how fast it goes there, 1/s.</summary>
    private const float Out = 0.13f, Near = 0.07f, In = 0.015f, Home = -0.06f, DepthRate = 14f;
    /// <summary>Shake of the hand away from the groove, radians, and what turning adds.</summary>
    private const float Shake = 0.035f, Rattle = 0.02f;
    /// <summary>How far a set latch drops, metres.</summary>
    private const float Drop = 0.055f;
    /// <summary>Where the hand holds the iron, metres from its axis and from its middle.</summary>
    private const float HandAt = 0.185f, HandOut = 0.12f;

    private GrooveLock _lock;
    private Node3D _plate, _iron, _depth, _rust, _shine, _spray, _latches, _work, _hand;
    private Vector3 _plateAt;
    private float _clock, _jolt;

    public override void _Ready()
    {
        // Moved every drawn frame from what the lock says: no physics interpolation on top.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _lock = GetNode<GrooveLock>(LockPath);
        _plate = GetNode<Node3D>(PlatePath);
        _iron = GetNode<Node3D>(IronPath);
        _depth = GetNode<Node3D>(DepthPath);
        _rust = GetNode<Node3D>(RustPath);
        _shine = GetNode<Node3D>(ShinePath);
        _spray = GetNode<Node3D>(SprayPath);
        _latches = GetNode<Node3D>(LatchesPath);
        _work = GetNode<Node3D>(AtWorkPath);
        _hand = GetNode<Node3D>(HandPath);
        _plateAt = _plate.Position;
        _depth.Position = new Vector3(0f, 0f, Out);
        _lock.Struck += OnStruck;
        _lock.Slipped += OnSlipped;
        Show(false);
    }

    public override void _ExitTree()
    {
        if (_lock == null || !IsInstanceValid(_lock)) return;
        _lock.Struck -= OnStruck;
        _lock.Slipped -= OnSlipped;
    }

    private void OnStruck(bool caught) => _jolt = caught ? 1f : 0.5f;
    private void OnSlipped() => _jolt = 0.6f;

    private void Show(bool working)
    {
        _work.Visible = _iron.Visible = working;
        _rust.Visible = _shine.Visible = _spray.Visible = false;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        for (int i = 0; i < _latches.GetChildCount(); i++)
            if (_latches.GetChild(i) is Node3D latch)
                latch.Position = latch.Position with { Y = Mathf.MoveToward(latch.Position.Y, i < _lock.Done ? -Drop : 0f, dt * 0.6f) };
        if (_work.Visible != _lock.Working) Show(_lock.Working);
        if (!_lock.Working) return;

        float grip = _lock.Slipping ? 0f : _lock.Grip;
        bool seated = GrooveRules.Seated(grip);
        _jolt = Mathf.MoveToward(_jolt, 0f, dt * 3f);

        // The hand: it shakes less and less, and not at all in the groove.
        float tremor = Shake * (1f - grip) * (Mathf.Sin(_clock * 31f) + 0.6f * Mathf.Sin(_clock * 47.3f));
        if (_lock.Turning != 0f) tremor += Rattle * (1f - 0.5f * grip) * Mathf.Sin(_clock * 71f);
        // 0 degrees is on the left, 180 on the right, over the top.
        _iron.Rotation = new Vector3(0f, 0f, Mathf.DegToRad(90f - _lock.Angle) + tremor + _jolt * 0.12f * Mathf.Sin(_clock * 60f));

        float to = _lock.Slipping ? Out : seated ? Mathf.Lerp(In, Home, _lock.PushShare) : grip > 0f ? Near : Out;
        if (_lock.Pushing && !seated) to -= 0.03f;   // it leans on the plate, and nothing gives
        _depth.Position = new Vector3(0f, 0f, Mathf.Lerp(_depth.Position.Z, to, 1f - Mathf.Exp(-DepthRate * dt)));

        // The hand goes with it, and leans a little the way the iron does.
        float tilt = _iron.Rotation.Z;
        _hand.Position = new Vector3(-Mathf.Sin(tilt) * HandAt, Mathf.Cos(tilt) * HandAt, _depth.Position.Z + HandOut);
        _hand.Rotation = new Vector3(0f, 0f, tilt * 0.55f);

        _rust.Visible = grip > 0f && !seated;
        if (_rust.Visible)
        {
            _rust.Scale = Vector3.One * (0.7f + 0.5f * grip);
            _rust.Rotation = new Vector3(0f, 0f, 0.35f * Mathf.Floor(_clock * 9f));
        }
        _shine.Visible = seated;
        if (seated) _shine.Scale = Vector3.One * (1f + 0.12f * _lock.PushShare * (1f + 0.5f * Mathf.Sin(_clock * 34f)));

        _spray.Visible = _lock.Groaning || _jolt > 0.45f;
        if (_spray.Visible) _spray.Scale = Vector3.One * (1f + 0.12f * Mathf.Sin(_clock * 40f));
        float shudder = (_lock.Groaning ? 0.006f : 0f) + _jolt * 0.02f;
        _plate.Position = _plateAt + new Vector3(shudder * Mathf.Sin(_clock * 83f), shudder * Mathf.Sin(_clock * 97f), 0f);
    }
}

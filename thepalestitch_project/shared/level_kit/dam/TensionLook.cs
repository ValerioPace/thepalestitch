using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// What a <see cref="TensionLine"/> looks like in the hands (M2.19; ORDINE
/// M2.19 §4). The rope runs down through the ring as it is eased, with a pale
/// knot at the end of each length: when the knot is in the ring, it is time to
/// let go. Water comes through the boards as much as they are strained, and
/// stops when they have settled. Looks only.
/// </summary>
[GlobalClass]
public partial class TensionLook : Node3D
{
    [Export] public NodePath LinePath;
    /// <summary>The knots, one above the other <see cref="KnotEvery"/> metres apart: they run down.</summary>
    [Export] public NodePath KnotsPath;
    [Export] public float KnotEvery;
    /// <summary>What lights up while the knot is in the ring.</summary>
    [Export] public NodePath RingPath;
    /// <summary>The water through the boards, and the boards themselves.</summary>
    [Export] public NodePath SprayPath;
    [Export] public NodePath BoardsPath;
    /// <summary>The rope as a whole, gone once it is lost; and what shows only while he works.</summary>
    [Export] public NodePath RopePath;
    [Export] public NodePath AtWorkPath;

    /// <summary>How far the boards bow at the limit, metres.</summary>
    private const float Bow = 0.06f;

    private TensionLine _line;
    private Node3D _knots, _ring, _spray, _boards, _rope, _work;
    private Vector3 _boardsAt;
    private float _clock, _run;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _line = GetNode<TensionLine>(LinePath);
        _knots = GetNode<Node3D>(KnotsPath);
        _ring = GetNode<Node3D>(RingPath);
        _spray = GetNode<Node3D>(SprayPath);
        _boards = GetNode<Node3D>(BoardsPath);
        _rope = GetNode<Node3D>(RopePath);
        _work = GetNode<Node3D>(AtWorkPath);
        _boardsAt = _boards.Position;
        _ring.Visible = _spray.Visible = _work.Visible = false;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        if (_work.Visible != _line.Working) _work.Visible = _line.Working;
        if (_rope.Visible == _line.IsGone) _rope.Visible = !_line.IsGone;
        float run = _line.Done + _line.Share;
        // A pull that was too short goes back.
        _run = run > _run ? run : Mathf.MoveToward(_run, run, dt * 4f);
        _knots.Position = new Vector3(0f, -KnotEvery * _run, 0f);
        _ring.Visible = _line.Running && _line.Share >= 1f;

        float strain = _line.IsGone ? 0f : _line.Strain;
        _spray.Visible = strain > 0f;
        if (strain > 0f) _spray.Scale = new Vector3(1f, 0.35f + 0.9f * strain, 0.35f + 0.9f * strain);
        float shudder = strain * 0.006f;
        _boards.Position = _boardsAt + new Vector3(shudder * Mathf.Sin(_clock * 71f), shudder * Mathf.Sin(_clock * 89f), Bow * strain);
    }
}

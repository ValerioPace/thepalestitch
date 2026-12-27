using System;
using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The archer of the corner (M2.15, CR-050; Design n. 6 §4, "di sbarramento"):
/// one arrow, once, into the ground of the lane past the corner. Whoever keeps
/// going gets there with it; whoever has stopped sees it fall in front of him
/// (<see cref="ArcherScoreDef.HaltAhead"/>): it cannot strike him. Then
/// <see cref="Spent"/> is raised and he looses no more.
///
/// Before that, while his man hangs on the gutter, he shoots at the wall beside
/// him (<see cref="Warn"/>): one arrow for each child of
/// <see cref="WarningsPath"/>, with the bow drawn as for any other. The places
/// are written so that none can strike.
/// </summary>
[GlobalClass]
public partial class BarrageArcher : LaneArcher
{
    /// <summary>Node whose <see cref="Marker3D"/> children are the places on the wall, in order; empty = no warning.</summary>
    [Export] public NodePath WarningsPath;
    /// <summary>Seconds from <see cref="Warn"/> to the first arrow, and from one to the next.</summary>
    [Export] public float WarnFirst;
    [Export] public float WarnEvery;

    /// <summary>His only arrow has left.</summary>
    public event Action Spent;

    /// <summary>That arrow struck him: he had not stopped.</summary>
    public event Action Struck;

    /// <summary>True once the arrow of the corner has left.</summary>
    public bool IsSpent { get; private set; }

    private Vector3[] _places = Array.Empty<Vector3>();
    private bool _warning;
    private int _next;
    private float _warnClock;
    private int _arrow = -1;

    public override void _Ready()
    {
        base._Ready();
        Loosed += OnLoosed;
        if (Pool != null) Pool.Ended += OnEnded;
        if (WarningsPath == null || WarningsPath.IsEmpty || GetNodeOrNull(WarningsPath) is not { } places) return;
        _places = new Vector3[places.GetChildCount()];
        for (int i = 0; i < _places.Length; i++) _places[i] = places.GetChild<Node3D>(i).GlobalPosition;
    }

    /// <summary>His one arrow waits for nobody.</summary>
    protected override bool Holds => false;

    public override void _ExitTree()
    {
        base._ExitTree();
        if (Pool != null && IsInstanceValid(Pool)) Pool.Ended -= OnEnded;
    }

    private void OnEnded(int arrow, bool struck)
    {
        if (arrow != _arrow) return;
        _arrow = -1;
        if (struck) Struck?.Invoke();
    }

    /// <summary>His man takes hold of the gutter: the arrows beside him start.</summary>
    public void Warn()
    {
        if (_places.Length == 0) return;
        _warning = true;
        _next = 0;
        _warnClock = 0f;
        SetPhysicsProcess(true);
    }

    public override void StandDown()
    {
        _warning = false;
        base.StandDown();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_warning)
        {
            base._PhysicsProcess(delta);
            return;
        }
        _warnClock += (float)delta;
        float at = WarnFirst + _next * WarnEvery;
        if (_warnClock >= at - Pool.Arrow.DrawSeconds)
        {
            Face(_places[_next]);
            SetDrawing(true);
        }
        if (_warnClock < at) return;
        SetDrawing(false);
        LooseAt(_places[_next]);
        if (++_next < _places.Length) return;
        _warning = false;
        SetPhysicsProcess(false);
    }

    /// <summary>Where the man gets if he keeps going, or in front of him if he has stopped.</summary>
    protected override Vector3 AimPoint(bool seen)
    {
        // What he does now counts, not the pace of a moment ago: he may be stopping.
        var now = new Vector2(Target.Motion.X, Target.Motion.Z);
        if (now.Length() < Score.HaltSpeed || Pace < Score.HaltSpeed) return Way.Beside(Along + Score.HaltAhead, 0f);
        return base.AimPoint(seen);
    }

    private void OnLoosed(ArcherPost archer)
    {
        if (_warning) return;
        IsSpent = true;
        _arrow = Pool.LastLoosed;
        SetPhysicsProcess(false);
        Spent?.Invoke();
    }
}

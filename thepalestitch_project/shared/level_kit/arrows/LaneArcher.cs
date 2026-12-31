using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// An archer who covers a bent lane between walls he knows (M2.15, CR-050; the
/// herb stalls). Like <see cref="ArcherPost"/>, but the man he leads runs along
/// <see cref="WayPath"/>, not straight on: the arrow falls round the bend too.
/// The bends of the lane save nobody: only a change of pace, a stop or a step
/// back does (Design n. 6 §4: what counts is to change, not to run).
/// </summary>
[GlobalClass]
public partial class LaneArcher : ArcherPost
{
    /// <summary>The middle of the lane, from its start: a <see cref="PatrolRoute"/>.</summary>
    [Export] public NodePath WayPath;
    /// <summary>How he reads a man who runs in it.</summary>
    [Export] public LaneReadingDef Reading { get; set; }

    /// <summary>The lane, measured once.</summary>
    protected WrittenRoute Way { get; private set; }

    public override void _Ready()
    {
        base._Ready();
        if (GetNodeOrNull<PointSetNode>(WayPath) is { Points.Length: > 1 } way) Way = new WrittenRoute(way.Points);
        else GD.PushError($"{GetType().Name} {Name}: WayPath needs a path of two points or more.");
        if (Pool != null) Pool.Ended += OnArrowEnded;
        if (Reading == null) GD.PushError($"{GetType().Name} {Name}: Reading is needed.");
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (Pool != null && IsInstanceValid(Pool)) Pool.Ended -= OnArrowEnded;
    }

    private void OnArrowEnded(int arrow, bool struck)
    {
        if (struck) _sinceWound = 0f;
    }

    /// <summary>The watch has been calling his way since the gutter: in shadow he reckons where he must be by now.</summary>
    protected override bool Sees => true;

    /// <summary>
    /// One arrow at a time in the lanes (order M2.15 §2): with another in the air he waits for it to fall.
    /// Nor does he loose at a man who staggers: nobody can tell where he goes. On the way in he draws, but he looses only on his own ground, the bend behind his man.
    /// </summary>
    protected override bool Holds => Pool.Flying > 0 || _sinceWound < Reading.AfterWound || !Score.Covers(Target.Feet);

    /// <summary>
    /// The ground under his feet to be, not the chest: in a lane an arrow that
    /// flew on past its mark would strike whoever stopped short of it. In
    /// shadow it is where he would be had he kept going since he was last
    /// seen: whoever stops in the dark is left behind by the arrow.
    /// </summary>
    protected override Vector3 AimPoint(bool seen) => Ahead(_pace * (_unseen + Score.FlightSeconds) - (_pace > 0f ? Score.ShortBy : 0f), _along, _side);

    /// <summary>What he knows of his man at every step: how far along the lane, how far beside its middle, at what pace.</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (_heard || !Target.InShadow) Look((float)delta);
        else if (_unseen + (float)delta < Reading.RemembersSeconds) _unseen += (float)delta;
        _heard = false;
        base._PhysicsProcess(delta);
    }

    /// <summary>
    /// The pace is the one kept up to now, not that of the moment: a bend slows
    /// the feet, not the run; whoever stops has no pace. Negative if he goes back.
    /// </summary>
    private void Look(float dt)
    {
        _unseen = 0f;
        _along = Way.Nearest(Target.Feet, out _side);
        var motion = new Vector2(Target.Motion.X, Target.Motion.Z);
        // Half a metre on as well: in a bend he already goes the next way.
        Way.At(_along, out Vector3 here);
        Way.At(_along + BendAhead, out Vector3 next);
        float sign = Mathf.Max(motion.Dot(new Vector2(here.X, here.Z)), motion.Dot(new Vector2(next.X, next.Z)));
        float now = motion.Length();
        _sinceWound += dt;
        // Just struck he staggers: the pace of before is gone.
        float kept = now < Reading.StopSpeed || _sinceWound < Pool.Arrow.StaggerSeconds ? now : Mathf.Max(now, Mathf.Abs(_pace) - Reading.PaceFade * dt);
        _pace = ArrowRules.AlongWay(kept, sign);
    }

    /// <summary>His pace, how far along the lane he is and how far beside its middle, as last known.</summary>
    protected float Pace => _pace;
    protected float Along => _along;
    protected float Side => _side;

    /// <summary>
    /// The point he gets to by running on for <paramref name="metres"/>. On the
    /// same stretch he keeps most of his distance from the middle; a bend costs
    /// him some ground and carries him to its outer side.
    /// </summary>
    protected Vector3 Ahead(float metres, float along, float side)
    {
        Way.At(along, out Vector3 here);
        Way.At(along + metres, out Vector3 there);
        float turn = here.X * there.Z - here.Z * there.X;
        if (Mathf.Abs(turn) > 0.1f) metres = Mathf.Max(0f, metres - Reading.BendCost);
        Way.At(along + metres, out there);
        turn = here.X * there.Z - here.Z * there.X;
        return Way.Beside(along + metres, Mathf.Abs(turn) > 0.1f ? -Mathf.Sign(turn) * Reading.BendWide : side * Reading.SideKept);
    }

    /// <summary>Metres on where a bend already counts for the way he goes.</summary>
    private const float BendAhead = 0.5f;

    /// <summary>A step in the dark tells him where and which way, as if he had seen it.</summary>
    protected override void OnHeard() => _heard = true;

    private bool _heard;
    private float _pace, _along, _side, _unseen, _sinceWound = float.PositiveInfinity;
}

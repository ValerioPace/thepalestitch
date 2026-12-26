using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using Num = System.Numerics.Vector3;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// An archer who stands at his post and covers a piece of ground (M2.14,
/// CR-064; Design n. 6 §4). While his man is in one of the zones of his
/// <see cref="Score"/> he draws, in sight, then looses where the man will be if
/// he keeps going; if the man is in shadow, where he last saw him. Never seen,
/// he does not loose. If the man leaves his ground while the bow is drawn he
/// lowers it: the next archer has him now. He draws already when the man takes
/// the way onto his ground (<see cref="ArcherScoreDef.Approaches"/>), but holds the
/// arrow while the man is in the air: whoever lands can still turn.
///
/// He is not an actor: no senses, no states, no alarm (D-05 is off on the
/// roofs, D-49). The clock runs in the physics step (G8), the error of the hand
/// comes from the seed of the attempt and his name.
/// </summary>
[GlobalClass]
public partial class ArcherPost : Node3D
{
    [Export] public ArcherScoreDef Score { get; set; }
    /// <summary>The arrows he takes from.</summary>
    [Export] public NodePath PoolPath;
    /// <summary>Where the arrow leaves from.</summary>
    [Export] public NodePath BowPath;
    /// <summary>Shown only while the bow is drawn: the warning.</summary>
    [Export] public NodePath DrawnPath;

    /// <summary>The bow is drawn (true) or lowered without loosing (false).</summary>
    public event Action<ArcherPost, bool> Drawn;

    /// <summary>An arrow left his bow.</summary>
    public event Action<ArcherPost> Loosed;

    private ArrowPool _pool;
    private Node3D _bow;
    private Node3D _drawnLook;
    private IArrowTarget _target;
    private Random _random;
    private float _clock;
    private float _since;
    private float _draw;
    private float _reload;
    private bool _drawing;
    private bool _seenOnce;
    private Vector3 _lastSeen;

    /// <summary>Whether the bow is drawn now.</summary>
    public bool Drawing => _drawing;

    /// <summary>Where his arrows leave from.</summary>
    public Vector3 Bow => _bow.GlobalPosition;

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        _pool = GetNodeOrNull<ArrowPool>(PoolPath);
        _bow = GetNodeOrNull<Node3D>(BowPath);
        _drawnLook = GetNodeOrNull<Node3D>(DrawnPath);
        if (Score == null || _pool == null || _bow == null)
            GD.PushError($"ArcherPost {Name}: Score, PoolPath and BowPath are needed.");
        if (_drawnLook != null) _drawnLook.Visible = false;
    }

    /// <summary>He starts watching <paramref name="target"/>: second 0 of the section. <paramref name="reloadScale"/> comes from the difficulty.</summary>
    public void Arm(IArrowTarget target, float reloadScale)
    {
        if (Score == null || _pool?.Arrow == null || _bow == null) return;
        _target = target;
        _random = RunSeed.For($"{Name}.Hand");
        _reload = _pool.Arrow.ReloadSeconds * reloadScale;
        _clock = 0f;
        _since = float.PositiveInfinity;
        _seenOnce = false;
        SetDrawing(false);
        SetPhysicsProcess(target != null);
    }

    /// <summary>He lowers the bow and looks no more: the attempt is over.</summary>
    public void StandDown()
    {
        SetDrawing(false);
        SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        _since += dt;
        bool seen = !_target.InShadow;
        if (seen)
        {
            _seenOnce = true;
            _lastSeen = _target.Chest;
        }

        bool mine = Score.Covers(_target.Feet) || Score.Approached(_target.Feet);
        if (_drawing)
        {
            if (!mine) { SetDrawing(false); return; }
            Face(_target.Feet);
            _draw -= dt;
            if (_draw <= 0f && !_target.InAir) Loose(seen);
            return;
        }
        if (!mine || !_seenOnce) return;
        ArrowDef arrow = _pool.Arrow;
        if (!ArrowRules.MayDraw(_clock, _since, arrow.FirstArrowSeconds, _reload, arrow.DrawSeconds)) return;
        _draw = arrow.DrawSeconds;
        SetDrawing(true);
    }

    private void Loose(bool seen)
    {
        SetDrawing(false);
        Num aim = seen
            ? ArrowRules.Lead(ToNum(_target.Chest), ToNum(_target.Motion), Score.FlightSeconds)
            : ToNum(_lastSeen);
        aim.Y = _pool.ChestOver(new Vector3(aim.X, aim.Y, aim.Z));
        aim = ArrowRules.Scatter(aim, _pool.Arrow.Scatter, _random.NextSingle(), _random.NextSingle());
        // Refused only with every arrow in flight: he tries again after a reload.
        if (_pool.Loose(_bow.GlobalPosition, new Vector3(aim.X, aim.Y, aim.Z), Score.FlightSeconds)) Loosed?.Invoke(this);
        _since = 0f;
    }

    private void SetDrawing(bool on)
    {
        if (_drawing == on) return;
        _drawing = on;
        if (_drawnLook != null) _drawnLook.Visible = on;
        Drawn?.Invoke(this, on);
    }

    /// <summary>He turns to his man (presentation: he covers all his ground whichever way he looks).</summary>
    private void Face(Vector3 point)
    {
        Vector3 to = point - GlobalPosition;
        if (to.X * to.X + to.Z * to.Z > 0.01f) Rotation = new Vector3(0f, Mathf.Atan2(-to.X, -to.Z), 0f);
    }

    private static Num ToNum(Vector3 v) => new(v.X, v.Y, v.Z);
}

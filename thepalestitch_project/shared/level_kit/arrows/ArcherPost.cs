using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;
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
    private float _first;
    private IArrowTarget _target;
    private Random _random;
    private float _clock;
    private float _since;
    private float _draw;
    private float _reload;
    private bool _drawing;
    private bool _seenOnce;
    private Vector3 _lastSeen;
    private bool _byEar;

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

    /// <summary>The arrows he takes from, and his man, for the archers with an aim of their own (M2.15).</summary>
    protected ArrowPool Pool => _pool;
    protected IArrowTarget Target => _target;

    /// <summary>Whether he keeps the arrow on the string though the bow is drawn.</summary>
    protected virtual bool Holds => false;

    /// <summary>Whether he can follow his man now.</summary>
    /// <summary>Noises of his man that reached him while he could not see him (scenarios).</summary>
    public int Heard { get; private set; }

    public override void _EnterTree() => NoiseBus.Emitted += OnNoise;

    public override void _ExitTree() => NoiseBus.Emitted -= OnNoise;

    /// <summary>
    /// A loud noise of his man on the ground he covers: in the light it tells him nothing new, in
    /// the shadow it tells him where (M2.25, D-65). Not the rule of the guards: from the covers of
    /// the roofs to the street there are 10 to 20 m and the edge of the house between, and no step
    /// would ever arrive. A walk stays under the threshold, a run and a leap go over it.
    /// </summary>
    private void OnNoise(NoiseEvent noise)
    {
        if (!IsPhysicsProcessing() || _target == null || !ReferenceEquals(noise.Source, _target) || !_target.InShadow) return;
        if (noise.Radius < _pool.Arrow.HeardRadius || !(Score.Covers(noise.Origin) || Score.Approached(noise.Origin))) return;
        Heard++;
        _byEar = true;
        _seenOnce = true;
        _lastSeen = noise.Origin + (_target.Chest - _target.Feet);
        OnHeard();
    }

    /// <summary>What else a noise tells whoever reckons more than a place.</summary>
    protected virtual void OnHeard() { }

    protected virtual bool Sees => !_target.InShadow;

    /// <summary>
    /// He starts watching <paramref name="target"/>: second 0 of the section. <paramref name="reloadScale"/> comes from the difficulty.
    /// No arrow leaves before <paramref name="firstSeconds"/>; negative = the arrows' own first second.
    /// </summary>
    public void Arm(IArrowTarget target, float reloadScale, float firstSeconds = -1f)
    {
        if (Score == null || _pool?.Arrow == null || _bow == null) return;
        _target = target;
        _random = RunSeed.For($"{Name}.Hand");
        _reload = _pool.Arrow.ReloadSeconds * reloadScale;
        _first = firstSeconds >= 0f ? firstSeconds : _pool.Arrow.FirstArrowSeconds;
        _clock = 0f;
        _since = float.PositiveInfinity;
        _seenOnce = _byEar = false;
        SetDrawing(false);
        SetPhysicsProcess(target != null);
    }

    /// <summary>He lowers the bow and looks no more: the attempt is over.</summary>
    public virtual void StandDown()
    {
        SetDrawing(false);
        SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        _since += dt;
        bool seen = Sees;
        if (seen)
        {
            _seenOnce = true;
            if (!_target.InShadow) _byEar = false;
            _lastSeen = _target.Chest;
        }

        bool mine = Score.Covers(_target.Feet) || Score.Approached(_target.Feet);
        if (_drawing)
        {
            if (!mine) { SetDrawing(false); return; }
            Face(_target.Feet);
            _draw -= dt;
            if (_draw <= 0f && !_target.InAir && !Holds) Loose(seen);
            return;
        }
        if (!mine || !_seenOnce) return;
        ArrowDef arrow = _pool.Arrow;
        if (!ArrowRules.MayDraw(_clock, _since, _first, _reload, arrow.DrawSeconds)) return;
        _draw = arrow.DrawSeconds;
        SetDrawing(true);
    }

    private void Loose(bool seen)
    {
        SetDrawing(false);
        Num aim = ArrowRules.Scatter(ToNum(AimPoint(seen)), _byEar ? _pool.Arrow.HeardScatter : _pool.Arrow.Scatter, _random.NextSingle(), _random.NextSingle());
        // Refused only with every arrow in flight: he tries again after a reload.
        LooseAt(new Vector3(aim.X, aim.Y, aim.Z));
        _since = 0f;
    }

    /// <summary>Looses an arrow at a point of the world.</summary>
    protected void LooseAt(Vector3 aim)
    {
        if (_pool.Loose(_bow.GlobalPosition, aim, Score.FlightSeconds)) Loosed?.Invoke(this);
    }

    /// <summary>
    /// Where he aims, before the error of the hand: the chest of his man where he will be if
    /// he keeps going, or, <paramref name="seen"/> no more, where he last saw him.
    /// </summary>
    protected virtual Vector3 AimPoint(bool seen)
    {
        if (!seen) return OverGround(_lastSeen);
        Num lead = ArrowRules.Lead(ToNum(_target.Chest), ToNum(_target.Motion), Score.FlightSeconds);
        return OverGround(new Vector3(lead.X, lead.Y, lead.Z));
    }

    /// <summary>A point at the height of the chest of whoever stands there.</summary>
    protected Vector3 OverGround(Vector3 point) => new(point.X, _pool.ChestOver(point), point.Z);

    protected void SetDrawing(bool on)
    {
        if (_drawing == on) return;
        _drawing = on;
        if (_drawnLook != null) _drawnLook.Visible = on;
        Drawn?.Invoke(this, on);
    }

    /// <summary>He turns to his man (presentation: he covers all his ground whichever way he looks).</summary>
    protected void Face(Vector3 point)
    {
        Vector3 to = point - GlobalPosition;
        if (to.X * to.X + to.Z * to.Z > 0.01f) Rotation = new Vector3(0f, Mathf.Atan2(-to.X, -to.Z), 0f);
    }

    private static Num ToNum(Vector3 v) => new(v.X, v.Y, v.Z);
}

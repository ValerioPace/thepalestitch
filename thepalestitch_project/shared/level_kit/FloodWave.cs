using System;
using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The flood of a channel (M2.16, Design n. 9 §4): let go
/// (<see cref="Release"/>), it rumbles and climbs for <see cref="RumbleSeconds"/>,
/// then surges for <see cref="SurgeSeconds"/>. Whoever stands in the channel
/// during the surge and holds on to nothing (<see cref="Holding"/>) is wounded
/// once and carried back to the node before him, along the written path
/// <see cref="WayPath"/>, with the drift every <see cref="IRoofWalker"/>
/// already accepts. Beyond <see cref="Reach"/> metres from the path (branches,
/// pipe tunnels) the water does not run. Someone wedged in a pit
/// (<see cref="Wedged"/>) is wounded and stays where he is.
///
/// It knows no player: the level hands it the man (<see cref="Watch"/>), says
/// when he holds on, and draws the water at <see cref="Level"/>. It moves
/// nobody itself: like <see cref="SlipEdge"/> it hands over a velocity in the
/// physics step, before the player's (<c>process_physics_priority</c> −1).
/// A second release while it runs follows the first. No randomness, no
/// allocation per step; the numbers are in the scene (G4).
/// </summary>
[GlobalClass]
public partial class FloodWave : Node3D
{
    /// <summary>The channel, node by node, the way the water runs (a <see cref="PointSetNode"/>).</summary>
    [Export] public NodePath WayPath;
    /// <summary>Seconds of silence after it is let go, before the rumble (revision 3).</summary>
    [Export] public float SilentSeconds;
    /// <summary>Seconds of rumble and rising water before the surge.</summary>
    [Export] public float RumbleSeconds;
    /// <summary>Seconds of the surge.</summary>
    [Export] public float SurgeSeconds;
    /// <summary>Seconds the water takes to fall after it (presentation).</summary>
    [Export] public float EbbSeconds;
    /// <summary>Speed at which it carries a man back, m/s.</summary>
    [Export] public float Speed;
    /// <summary>Health it takes, points.</summary>
    [Export] public float Damage;
    /// <summary>Stagger of that wound, seconds before the trade's factor.</summary>
    [Export] public float StaggerSeconds;
    /// <summary>Within this distance from the path the water runs, metres.</summary>
    [Export] public float Reach;
    /// <summary>Where it runs, box by box: the <see cref="CollisionShape3D"/> children of this node; empty = within <see cref="Reach"/> of the path.</summary>
    [Export] public NodePath ExtentPath;
    /// <summary>Whether it carries off the man it strikes; if not, it only wounds him (revision 4: whoever is not holding on drowns).</summary>
    [Export] public bool Carries = true;
    /// <summary>He is carried at least this far, metres: to the last node that far behind.</summary>
    [Export] public float LeastCarry;

    /// <summary>The silence is over: it can be heard.</summary>
    public event Action Rumbled;
    /// <summary>The surge begins.</summary>
    public event Action Surged;
    /// <summary>The surge is over: the water falls.</summary>
    public event Action Ebbed;
    /// <summary>It has taken the man: his legs are its own until <see cref="PutDown"/>.</summary>
    public event Action Swept;
    /// <summary>It has left him at a node.</summary>
    public event Action PutDown;

    /// <summary>He holds on to something: the level says so.</summary>
    public bool Holding { get; set; }
    /// <summary>He is stuck in a pit: the level says so.</summary>
    public bool Wedged { get; set; }

    /// <summary>Whether it rumbles or surges now.</summary>
    public bool Running { get; private set; }
    /// <summary>Whether it is carrying the man.</summary>
    public bool Carrying { get; private set; }
    /// <summary>How high the water stands, 0..1.</summary>
    public float Level { get; private set; }

    /// <summary>The water climbs to this share of its height before the surge (presentation).</summary>
    private const float Brim = 0.45f;
    /// <summary>He is at the node within this distance, metres.</summary>
    private const float Arrived = 0.3f;

    private WrittenRoute _way;
    private readonly System.Collections.Generic.List<(Transform3D In, Vector3 Half)> _extent = new();
    private float[] _marks = Array.Empty<float>();
    private Node3D _body;
    private IRoofWalker _walker;
    private IArrowTarget _man;
    private float _clock;
    private float _carriedTo;
    private bool _struck;
    private int _waiting;

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        if (GetNodeOrNull<PointSetNode>(WayPath) is not { } way)
        {
            GD.PushError($"FloodWave {Name}: no WayPath.");
            return;
        }
        if (ExtentPath is { IsEmpty: false } && GetNodeOrNull(ExtentPath) is { } extent)
            foreach (Node child in extent.GetChildren())
                if (child is CollisionShape3D { Shape: BoxShape3D box } shape) _extent.Add((shape.GlobalTransform.AffineInverse(), box.Size / 2f));
        Vector3[] points = way.Points;
        _way = new WrittenRoute(points);
        _marks = new float[points.Length];
        for (int i = 1; i < points.Length; i++)
            _marks[i] = _marks[i - 1] + new Vector2(points[i].X - points[i - 1].X, points[i].Z - points[i - 1].Z).Length();
    }

    /// <summary>The man it can take: a body that is an <see cref="IRoofWalker"/> and an <see cref="IArrowTarget"/>.</summary>
    public void Watch(Node3D body)
    {
        _body = body;
        _walker = body as IRoofWalker;
        _man = body as IArrowTarget;
    }

    /// <summary>Lets the water go; while it runs, once more after it.</summary>
    public void Release()
    {
        if (_way == null) return;
        if (Running)
        {
            _waiting++;
            return;
        }
        Begin();
    }

    private void Begin()
    {
        Running = true;
        _clock = -SilentSeconds;
        _struck = false;
        SetPhysicsProcess(true);
        if (SilentSeconds <= 0f) Rumbled?.Invoke();
    }

    /// <summary>The attempt is over: it touches nobody any more, the water stays as it is.</summary>
    public void Stop()
    {
        if (Carrying) _walker?.SetSlip(Vector3.Zero);
        Running = Carrying = false;
        _waiting = 0;
        SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        bool before = _clock < RumbleSeconds, silent = _clock < 0f;
        _clock += (float)delta;
        if (silent && _clock >= 0f) Rumbled?.Invoke();
        Level = CanalRules.Height(_clock, RumbleSeconds, SurgeSeconds, EbbSeconds, Brim);
        bool surges = Running && CanalRules.Surges(_clock, RumbleSeconds, SurgeSeconds);
        if (surges && before) Surged?.Invoke();
        if (surges && !_struck && !Holding && InTheWay(out float along)) Strike(along);
        if (Carrying) Carry();
        if (Running && !surges && _clock >= RumbleSeconds && !Carrying)
        {
            Running = false;
            Ebbed?.Invoke();
            if (_waiting > 0)
            {
                _waiting--;
                Begin();
                return;
            }
        }
        if (!Running && Level <= 0f) SetPhysicsProcess(false);
    }

    /// <summary>Whether the man stands where the water runs, and how far along.</summary>
    private bool InTheWay(out float along)
    {
        along = 0f;
        if (_body == null || _walker == null || _man == null) return false;
        along = _way.Nearest(_body.GlobalPosition, out _);
        return Runs(_body.GlobalPosition);
    }

    /// <summary>Whether the water runs at a point; above the boxes one is dry (a step).</summary>
    public bool Runs(Vector3 point)
    {
        if (_way == null) return false;
        if (_extent.Count > 0)
        {
            foreach ((Transform3D toBox, Vector3 half) in _extent)
            {
                Vector3 at = toBox * point;
                if (Mathf.Abs(at.X) <= half.X + 0.01f && Mathf.Abs(at.Z) <= half.Z + 0.01f && at.Y <= half.Y) return true;
            }
            return false;
        }
        Vector3 off = point - _way.At(_way.Nearest(point, out _), out _);
        return new Vector2(off.X, off.Z).Length() <= Reach;
    }

    private void Strike(float along)
    {
        _struck = true;
        if (Carries && !Wedged)
        {
            _carriedTo = CanalRules.CarriedTo(_marks, along, LeastCarry);
            Carrying = true;
            Swept?.Invoke();
        }
        _man.Wound(Damage, StaggerSeconds);
    }

    /// <summary>Back along the path, step by step, to the node.</summary>
    private void Carry()
    {
        Vector3 at = _body.GlobalPosition;
        float along = _way.Nearest(at, out _);
        if (along <= _carriedTo + Arrived)
        {
            Carrying = false;
            _walker.SetSlip(Vector3.Zero);
            PutDown?.Invoke();
            return;
        }
        // Towards the middle a little behind him, so that no corner holds him.
        Vector3 back = _way.At(Mathf.Max(_carriedTo, along - 1.5f), out _) - at;
        back.Y = 0f;
        _walker.SetSlip(back.Normalized() * Speed);
    }
}

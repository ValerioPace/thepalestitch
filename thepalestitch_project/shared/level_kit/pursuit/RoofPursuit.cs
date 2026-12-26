using System;
using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The chase over the roofs (M2.14, CR-064; Design n. 6 §5): its
/// <see cref="LanternBearer"/> children set out after a delay and run one behind
/// the other along a written path (<see cref="RoutePath"/>), with no navigation
/// and no states of the AI. Out of sight for a while they slow down and raise
/// the lanterns; as soon as one of them sees the man they run again. Within
/// reach he is taken: <see cref="Caught"/>, once. At the end of the path they stop.
///
/// A man who sees him on the same roof leaves the path and goes straight for
/// him, on the flat top only (never onto the tiles, <see cref="EdgesPath"/>);
/// meanwhile the others wait on the path. When he no longer sees him there, he
/// goes back to the nearest point ahead on the path.
///
/// The path gives the plan; the height is that of the roof under them, read
/// from the colliders, or of the path over a gap. Everything runs in the
/// physics step (G8), with no randomness and no allocation.
/// </summary>
[GlobalClass]
public partial class RoofPursuit : Node3D
{
    [Export] public PursuitDef Def { get; set; }
    /// <summary>The path: a node with <see cref="Marker3D"/> children, in order (<see cref="PatrolRoute"/>).</summary>
    [Export] public NodePath RoutePath;

    /// <summary>Node whose <see cref="SlipEdge"/> children are the tiles they keep off.</summary>
    [Export] public NodePath EdgesPath;

    /// <summary>One of them reached the man.</summary>
    public event Action Caught;

    /// <summary>The first of them is on the roofs.</summary>
    public event Action SetOut;

    /// <summary>The roof is looked for this far above and below the path, metres.</summary>
    private const float GroundSearch = 2f;
    /// <summary>How fast they climb or drop to a new height, m/s (presentation).</summary>
    private const float StepSpeed = 6f;
    /// <summary>Metres between the points of the path looked at when they go back to it.</summary>
    private const float RejoinGrid = 0.25f;
    /// <summary>This near to his place on the path he is back on it, metres.</summary>
    private const float OnPath = 0.05f;

    private readonly List<LanternBearer> _men = new();
    private readonly List<SlipEdge> _tiles = new();
    private Vector3[] _at = Array.Empty<Vector3>();
    private bool[] _off = Array.Empty<bool>();
    private bool _chased;
    private WrittenRoute _route;
    private RayCast3D _ray;
    private IArrowTarget _target;
    private float _clock;
    private float _delay;
    private float _unseen;

    /// <summary>Metres the first of them has run.</summary>
    public float Travelled { get; private set; }
    /// <summary>Metres of the path.</summary>
    public float RouteLength => _route?.Length ?? 0f;
    /// <summary>Whether they are on the roofs.</summary>
    public bool Running { get; private set; }
    /// <summary>Whether one of them has left the path and goes straight for him.</summary>
    public bool Chasing { get; private set; }
    /// <summary>Whether they see him now, and whether they have lost him.</summary>
    public bool Sees { get; private set; }
    public bool Lost { get; private set; }

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        foreach (Node child in GetChildren())
            if (child is LanternBearer man)
            {
                _men.Add(man);
                man.Visible = false;
            }
        if (Def == null || _men.Count == 0 || GetNodeOrNull<PointSetNode>(RoutePath) is not { } route)
        {
            GD.PushError($"RoofPursuit {Name}: Def, RoutePath and a LanternBearer child are needed.");
            return;
        }
        _route = new WrittenRoute(route.Points);
        _at = new Vector3[_men.Count];
        _off = new bool[_men.Count];
        if (GetNodeOrNull(EdgesPath) is { } edges)
            foreach (Node child in edges.GetChildren())
                if (child is SlipEdge edge) _tiles.Add(edge);
        _ray = new RayCast3D { Name = "Ray", Enabled = false, TopLevel = true, CollisionMask = PhysicsLayers.OccluderMask };
        AddChild(_ray);
    }

    /// <summary>Second 0 of the section: they set out after the delay × <paramref name="delayScale"/> (the difficulty).</summary>
    public void Begin(IArrowTarget target, float delayScale)
    {
        if (_route == null) return;
        _target = target;
        _delay = Def.DelaySeconds * delayScale;
        _clock = 0f;
        _unseen = 0f;
        Travelled = 0f;
        Running = Sees = Lost = Chasing = _chased = false;
        Array.Clear(_off);
        foreach (LanternBearer man in _men) man.Visible = false;
        SetPhysicsProcess(target != null);
    }

    /// <summary>They stop where they are: the attempt is over.</summary>
    public void Halt() => SetPhysicsProcess(false);

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        if (!Running)
        {
            if (_clock < _delay) return;
            Running = true;
            SetOut?.Invoke();
        }
        else if (!Chasing) Travelled = PursuitRules.Advance(Travelled, PursuitRules.Speed(Lost, Def.RunSpeed, Def.SearchSpeed), dt, _route.Length);

        float speed = PursuitRules.Speed(Lost, Def.RunSpeed, Def.SearchSpeed);
        Rid hisRoof = RoofUnder(_target.Feet);
        Sees = false;
        bool chasing = false;
        for (int i = 0; i < _men.Count; i++)
        {
            float at = Travelled - i * Def.Spacing;
            if (at < 0f) continue;
            LanternBearer man = _men[i];
            Vector3 place = _route.At(at, out Vector3 heading);
            bool arrived = man.Visible;
            Vector3 feet = arrived ? _at[i] : place;
            bool sees = arrived && !Blocked(man.Eyes, _target.Chest);
            Sees |= sees;
            if (sees && hisRoof.IsValid && RoofUnder(feet) == hisRoof && Towards(feet, _target.Feet, speed * dt) is { } nearer)
            {
                heading = Flat(_target.Feet - feet).Normalized();
                feet = nearer;
                _off[i] = chasing = true;
            }
            else if (_off[i])
            {
                heading = Flat(place - feet).Normalized();
                feet = new Vector3(place.X, feet.Y, place.Z) is var back && Flat(back - feet).Length() > OnPath ? feet.MoveToward(back, speed * dt) : back;
                _off[i] = Flat(place - feet).Length() > OnPath;
            }
            else feet = new Vector3(place.X, feet.Y, place.Z);
            float height = Height(new Vector3(feet.X, _off[i] ? feet.Y : place.Y, feet.Z));
            feet.Y = arrived ? Mathf.MoveToward(feet.Y, height, StepSpeed * dt) : height;
            _at[i] = feet;
            man.Searching = Lost;
            man.Stand(feet, heading, arrived ? dt : 1f);
            if (!arrived)
            {
                man.Visible = true;
                man.ResetPhysicsInterpolation();
            }
            if (feet.DistanceTo(_target.Feet) <= Def.CatchRadius)
            {
                Halt();
                Caught?.Invoke();
                return;
            }
        }
        if (_chased && !chasing) Rejoin();
        Chasing = _chased = chasing;
        _unseen = PursuitRules.Unseen(_unseen, Sees, dt);
        Lost = PursuitRules.Lost(_unseen, Def.LostAfterSeconds);
    }

    /// <summary>A step straight towards a point of the same roof; null if it would leave the roof or tread on the tiles.</summary>
    private Vector3? Towards(Vector3 from, Vector3 to, float metres)
    {
        Vector3 next = from.MoveToward(new Vector3(to.X, from.Y, to.Z), metres);
        for (int i = 0; i < _tiles.Count; i++)
            if (_tiles[i].Covers(next)) return null;
        return RoofUnder(next) == RoofUnder(from) ? next : null;
    }

    /// <summary>After a chase the path goes on from its nearest point ahead, on the roof where the first of them stands.</summary>
    private void Rejoin()
    {
        Rid roof = RoofUnder(_at[0]);
        float best = Travelled, nearest = float.PositiveInfinity;
        for (float s = Travelled; s <= _route.Length; s += RejoinGrid)
        {
            Vector3 point = _route.At(s, out _);
            if (RoofUnder(point) != roof) break;
            float far = Flat(point - _at[0]).Length();
            if (far >= nearest) continue;
            nearest = far;
            best = s;
        }
        Travelled = best;
        for (int i = 0; i < _off.Length; i++) _off[i] = _men[i].Visible;
    }

    private static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);

    /// <summary>The body whose top is under a point, invalid over a gap. Its Rid, not the node: no wrapper is made.</summary>
    private Rid RoofUnder(Vector3 point) =>
        Blocked(point + Vector3.Up * 0.3f, point + Vector3.Down * GroundSearch) ? _ray.GetColliderRid() : default;

    /// <summary>The roof under a point of the path, or the path itself over a gap.</summary>
    private float Height(Vector3 point) =>
        Blocked(point + Vector3.Up * GroundSearch, point + Vector3.Down * GroundSearch) ? _ray.GetCollisionPoint().Y : point.Y;

    private bool Blocked(Vector3 from, Vector3 to)
    {
        _ray.GlobalPosition = from;
        _ray.TargetPosition = to - from;
        _ray.ForceRaycastUpdate();
        return _ray.IsColliding();
    }
}

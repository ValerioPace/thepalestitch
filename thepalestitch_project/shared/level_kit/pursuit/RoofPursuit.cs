using System;
using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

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
/// From M2.15: where a plank they need is gone (<see cref="BridgePath"/>) they
/// stop, lay one of their own (<see cref="Bridged"/>) and cross on it. The man
/// who has gone down the gutter cannot be taken any more (<see cref="LetGo"/>):
/// they run on to the end of the path (<see cref="AtTheEnd"/>). On the ground
/// (<see cref="KeepsToPath"/>) they never leave the path, and
/// <see cref="BeginBehind"/> puts them at a given time from its end.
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

    /// <summary>The point of the path where a missing plank stops them; empty = none.</summary>
    [Export] public NodePath BridgePath;
    /// <summary>Seconds to lay a plank of their own.</summary>
    [Export] public float BridgeSeconds;
    /// <summary>They never leave the path to go straight for him.</summary>
    [Export] public bool KeepsToPath;
    /// <summary>
    /// They go along the path to where they last saw or heard him, not to its end (M2.25, D-65):
    /// there they stop and listen, then go through the rest of it at the pace of a search.
    /// </summary>
    [Export] public bool FollowsTraces;
    /// <summary>They leave the path only for a man this near, metres; 0 = however far he is (M2.16: round a pit in a tunnel).</summary>
    [Export] public float LeavesPathWithin;

    /// <summary>The plank they counted on is gone: they must lay their own.</summary>
    public bool BridgeGone { get; set; }

    /// <summary>They have laid their plank.</summary>
    public event Action Bridged;
    /// <summary>The first of them is at the end of the path, once.</summary>
    public event Action AtTheEnd;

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
    private float _bridgeAt = float.PositiveInfinity;
    private float _laying;
    private bool _bridged;
    private bool _ended;
    private bool _letGo;
    private readonly HearingProbe _probe = new();
    private float _trace;
    private float _listened;
    private int _searchWay = 1;

    /// <summary>Metres the first of them has run.</summary>
    public float Travelled { get; private set; }
    /// <summary>Metres of the path.</summary>
    public float RouteLength => _route?.Length ?? 0f;
    /// <summary>Whether they are on the roofs.</summary>
    public bool Running { get; private set; }
    /// <summary>Where the first of them is, or the start of the path before he sets out (the sound).</summary>
    public Vector3 FirstFeet => _men[0].Visible ? _at[0] : _route.At(Travelled, out _);
    /// <summary>Whether one of them has left the path and goes straight for him.</summary>
    public bool Chasing { get; private set; }
    /// <summary>Whether they see him now, and whether they have lost him.</summary>
    public bool Sees { get; private set; }
    public bool Lost { get; private set; }
    /// <summary>With <see cref="FollowsTraces"/>: they stand where they lost him and listen; noises of his that reached them (scenarios).</summary>
    public bool Listening { get; private set; }
    public int Heard { get; private set; }

    public override void _EnterTree() => NoiseBus.Emitted += OnNoise;

    public override void _ExitTree() => NoiseBus.Emitted -= OnNoise;

    /// <summary>A noise of his that reaches one of them, by the rule of the guards: they know where he is, and run.</summary>
    private void OnNoise(NoiseEvent noise)
    {
        if (!FollowsTraces || !Running || !IsPhysicsProcessing() || !ReferenceEquals(noise.Source, _target)) return;
        foreach (LanternBearer man in _men)
        {
            if (!man.Visible || !NoiseBus.CanHear(GetWorld3D().DirectSpaceState, noise, man.Eyes, _probe)) continue;
            Heard++;
            _unseen = 0f;
            Trace(noise.Origin);
            return;
        }
    }

    /// <summary>He is, or was, there: the place on the path nearest to it.</summary>
    private void Trace(Vector3 at)
    {
        _trace = _route.Nearest(at, out _);
        _listened = 0f;
        Listening = false;
    }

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
        if (BridgePath != null && !BridgePath.IsEmpty && GetNodeOrNull<Node3D>(BridgePath) is { } bridge) _bridgeAt = _route.Nearest(bridge.GlobalPosition, out _);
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
        Start(target, Def.DelaySeconds * delayScale, 0f);
    }

    /// <summary>They are already on their way: at a run, on him in <paramref name="seconds"/> if he stays where he is, beside the path (M2.15).</summary>
    public void BeginBehind(IArrowTarget target, float seconds)
    {
        if (_route == null) return;
        (float travelled, float delay) = PursuitRules.Lead(_route.Nearest(target.Feet, out _), Def.CatchRadius, Def.RunSpeed, seconds);
        Start(target, delay, travelled);
    }

    /// <summary>
    /// Something told them where he is (M2.16: a bell, a shout from a grating): they
    /// set out <paramref name="seconds"/> earlier. Once they are on their way it changes nothing.
    /// </summary>
    public void Hasten(float seconds)
    {
        if (!Running) _delay -= seconds;
    }

    /// <summary>Seconds before they set out, 0 once they are on their way (scenarios).</summary>
    public float Coming => Running ? 0f : Mathf.Max(0f, _delay - _clock);

    /// <summary>He is out of their reach for good: they run on to the end of the path and take nobody.</summary>
    public void LetGo() => _letGo = true;

    private void Start(IArrowTarget target, float delay, float travelled)
    {
        _target = target;
        _delay = delay;
        _clock = 0f;
        _unseen = 0f;
        Travelled = travelled;
        if (FollowsTraces && target != null) Trace(target.Feet);   // they saw him come down
        _searchWay = 1;
        _laying = 0f;
        _bridged = _ended = _letGo = false;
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
        else if (FollowsTraces) Follow(dt);
        else if (!Chasing) Advance(dt);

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
            bool sees = arrived && MakesOut(man.Eyes) && !Blocked(man.Eyes, _target.Chest);
            Sees |= sees;
            if (sees && !KeepsToPath && !_letGo && (LeavesPathWithin <= 0f || Flat(_target.Feet - feet).Length() <= LeavesPathWithin) && hisRoof.IsValid && RoofUnder(feet) == hisRoof && Towards(feet, _target.Feet, speed * dt) is { } nearer)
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
            man.Searching = Lost || Listening;
            man.LooksAt = sees ? _target.Chest : null;
            man.Stand(feet, heading, arrived ? dt : 1f);
            if (!arrived)
            {
                man.Visible = true;
                man.ResetPhysicsInterpolation();
            }
            if (!_letGo && feet.DistanceTo(_target.Feet) <= Def.CatchRadius)
            {
                Halt();
                Caught?.Invoke();
                return;
            }
        }
        if (FollowsTraces && Sees) Trace(_target.Feet);
        if (_chased && !chasing) Rejoin();
        Chasing = _chased = chasing;
        _unseen = PursuitRules.Unseen(_unseen, Sees, dt);
        Lost = PursuitRules.Lost(_unseen, Def.LostAfterSeconds);
    }

    /// <summary>Who follows traces loses a man who creeps far away (M2.25); the others see him however he goes, as before.</summary>
    private bool MakesOut(Vector3 eyes) =>
        !FollowsTraces || _target is not IPerceivable { Crouched: true } || eyes.DistanceTo(_target.Chest) <= Def.CreepingSight;

    /// <summary>To the last trace of him, either way along the path; there they listen; then they search it from end to end.</summary>
    private void Follow(float dt)
    {
        PursuitRules.Trail step = PursuitRules.Follow(Travelled, _trace, _listened, Def.ListenSeconds, Def.RunSpeed, Def.SearchSpeed, _searchWay, _route.Length, dt);
        Travelled = step.Travelled;
        _listened = step.Listened;
        _searchWay = step.Way;
        Listening = step.Listening;
        if (step.Searching) _trace = Travelled;
    }

    /// <summary>On along the path; at a gap with no plank they stop to lay theirs.</summary>
    private void Advance(float dt)
    {
        float to = PursuitRules.Advance(Travelled, PursuitRules.Speed(Lost, Def.RunSpeed, Def.SearchSpeed), dt, _route.Length);
        if (BridgeGone && !_bridged && Travelled <= _bridgeAt && to >= _bridgeAt)
        {
            Travelled = _bridgeAt;
            _laying += dt;
            if (_laying < BridgeSeconds) return;
            _bridged = true;
            Bridged?.Invoke();
            return;
        }
        Travelled = to;
        if (_ended || Travelled < _route.Length) return;
        _ended = true;
        AtTheEnd?.Invoke();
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

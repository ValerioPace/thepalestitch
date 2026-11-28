using System;
using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Actors;

/// <summary>
/// A man of the watch with a lantern. Walks a round, glances about, turns
/// sharply towards what he half-sees, half-hears or feels close by, and
/// searches the hiding places when something has unsettled him.
///
/// Perception (CR-023, CR-024, decision D-05):
/// - focal cone, long and narrow: each part of the body is judged on its own;
///   a lit torso close enough is recognised (instant alarm), a lit limb is a
///   strong suspicion, a dark shape a slow one;
/// - periphery, wide and short: light or movement makes him turn, never alarms;
/// - presence: a man standing within reach is felt from any side.
/// Every reaction starts with a short visible warning (D-06): he stops and
/// raises the lantern, then snaps round.
/// </summary>
public partial class Watchman : CharacterBody3D
{
    public const string Group = "guards";

    public enum State
    {
        Patrol,
        Investigate,
        /// <summary>Unsettled after an investigation: checks the hiding places nearby (CR-026, first part).</summary>
        Search,
        Alert,
    }

    /// <summary>Phases of a sharp look: warning (stands still, lantern up), then turn and hold.</summary>
    public enum LookPhase
    {
        None,
        Warning,
        Turning,
    }

    /// <summary>A Node3D whose Marker3D children are the round, walked in order.</summary>
    [Export] public NodePath PatrolPath;
    /// <summary>A Node3D whose Marker3D children are the hiding places worth checking (D-08).</summary>
    [Export] public NodePath SearchPath;
    /// <summary>Stands where placed instead of walking the round; still glances, investigates and searches.</summary>
    [Export] public bool Sentry;
    [Export] public float PatrolSpeed = 1.5f;
    [Export] public float InvestigateSpeed = 2.4f;
    [Export] public float WaitAtPoint = 1.5f;
    [Export] public float LookAroundTime = 3.5f;

    [ExportGroup("Senses")]
    [Export] public float ViewRange = 20f;
    [Export] public float ViewHalfAngleDegrees = 38f;
    [Export] public float PeripheralRange = 6f;
    [Export] public float PeripheralHalfAngleDegrees = 90f;
    /// <summary>Within this distance a lit torso is recognised: instant alarm (D-05).</summary>
    [Export] public float RecognizeRange = PerceptionRules.RecognizeRange;
    /// <summary>Suspicion per second when a fully lit body stands right in front of him.</summary>
    [Export] public float VisionGain = 1.6f;
    /// <summary>Suspicion per second at the edge of felt presence (more when closer).</summary>
    [Export] public float PresenceGain = 0.8f;
    /// <summary>Suspicion set at once by light or movement in the periphery.</summary>
    [Export] public float PeripheralSuspicion = 0.3f;
    /// <summary>Above this ground speed (m/s) a dim shape in the periphery catches the eye.</summary>
    [Export] public float MovementCatchesEye = 0.6f;
    [Export] public float Forget = 0.22f;
    [Export] public float BumpDistance = 1.3f;
    /// <summary>Suspicion at which he leaves his round to go and look.</summary>
    [Export] public float InvestigateAt = 0.4f;

    [ExportGroup("Reactions")]
    /// <summary>Warning before every sharp turn: he stops and raises the lantern (D-06).</summary>
    [Export] public float ReactionTime = 0.6f;
    /// <summary>Speed of the snap, radians per second.</summary>
    [Export] public float SnapTurnSpeed = 9f;
    /// <summary>Seconds he keeps staring after a turn caused by something he perceived.</summary>
    [Export] public float LookHold = 1.5f;
    /// <summary>Mean seconds between spontaneous glances when calm; halved when uneasy (D-06).</summary>
    [Export] public float GlanceMean = 10f;
    [Export] public float GlanceHold = 1.2f;

    [ExportGroup("Search")]
    /// <summary>Peak suspicion of an investigation above which he goes on to search (CR-026).</summary>
    [Export] public float SearchAt = 0.5f;
    [Export] public float SearchRadius = 12f;
    [Export] public int SearchPointsMax = 3;
    [Export] public float SearchSweep = 2f;

    /// <summary>0 = at ease, 1 = alarm.</summary>
    public float Suspicion { get; private set; }

    /// <summary>Highest salience seen in the focal cone in the last tick, 0..1 (debug overlay).</summary>
    public float LastSight { get; private set; }

    /// <summary>What the focal eyes concluded in the last tick.</summary>
    public Verdict LastVerdict { get; private set; }

    /// <summary>Where the guard sees and hears from.</summary>
    public Vector3 EyesPosition => _eyes.GlobalPosition;

    public State Current { get; private set; } = State.Patrol;
    public LookPhase Look { get; private set; } = LookPhase.None;
    public Vector3 LookPoint { get; private set; }

    /// <summary>Per body point, the zone it fell in during the last tick (Outside if hidden by a wall).</summary>
    public ViewZone[] PartZones { get; } = new ViewZone[PerceptionRules.Body.Length];

    /// <summary>Hiding places he knows of (debug overlay).</summary>
    public IReadOnlyList<Vector3> SearchPoints => _searchPoints;

    /// <summary>Makes him a sentry at <paramref name="post"/>, facing <paramref name="yaw"/> (levels, scenarios).</summary>
    public void PostAt(Vector3 post, float yaw)
    {
        Sentry = true;
        _post = post;
        GlobalPosition = post;
        Rotation = new Vector3(0f, yaw, 0f);
        Velocity = Vector3.Zero;
        ResetPhysicsInterpolation();
    }

    /// <summary>Number of glances so far (scenarios, overlay).</summary>
    public int Glances { get; private set; }

    /// <summary>Raised once, when suspicion reaches 1.</summary>
    public event Action<Watchman> RaisedAlarm;

    private readonly List<Vector3> _points = new();
    private readonly List<Vector3> _searchPoints = new();
    private readonly Queue<Vector3> _searchQueue = new();
    private NavigationAgent3D _agent;
    private Node3D _eyes;
    private Node3D _lantern;
    private float _lanternY;
    private Label3D _mark;
    private PlayerController _player;
    private Random _rng;
    private int _pointIndex;
    private float _wait;
    private Vector3 _interest;
    private float _peak;
    private float _gravity;
    private float _lookTimer;
    private float _lookHold;
    private float _glanceTimer = -1f;
    private Vector3 _post;

    public override void _EnterTree() => NoiseBus.Emitted += OnNoise;
    public override void _ExitTree() => NoiseBus.Emitted -= OnNoise;

    public override void _Ready()
    {
        AddToGroup(Group);
        _agent = GetNodeOrNull<NavigationAgent3D>("NavAgent");
        _eyes = GetNode<Node3D>("Eyes");
        _lantern = GetNodeOrNull<Node3D>("Lantern");
        _lanternY = _lantern?.Position.Y ?? 0f;
        _mark = GetNodeOrNull<Label3D>("Mark");
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
        _post = GlobalPosition;

        if (GetNodeOrNull(PatrolPath) is { } path)
            foreach (Node child in path.GetChildren())
                if (child is Node3D point) _points.Add(point.GlobalPosition);
        if (GetNodeOrNull(SearchPath) is { } search)
            foreach (Node child in search.GetChildren())
                if (child is Node3D point) _searchPoints.Add(point.GlobalPosition);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _player ??= GetTree().GetFirstNodeInGroup(PlayerController.Group) as PlayerController;
        _rng ??= RunSeed.For(Name);
        if (_glanceTimer < 0f) _glanceTimer = NextGlance();

        if (Current != State.Alert)
        {
            Sense(dt);
            Glance(dt);
        }

        Vector3 move = Vector3.Zero;
        if (Look != LookPhase.None && Current != State.Alert)
            UpdateLook(dt);
        else
            switch (Current)
            {
                case State.Patrol:
                    move = Patrol(dt);
                    break;
                case State.Investigate:
                    move = Investigate(dt);
                    break;
                case State.Search:
                    move = Search(dt);
                    break;
                case State.Alert:
                    if (_player != null) Face(_player.GlobalPosition - GlobalPosition, dt * 2f);
                    break;
            }

        Vector3 velocity = Velocity;
        velocity.X = move.X;
        velocity.Z = move.Z;
        velocity.Y = IsOnFloor() ? 0f : velocity.Y - _gravity * dt;
        Velocity = velocity;
        MoveAndSlide();

        UpdateLantern(dt);
        UpdateMark();
    }

    // ---------------------------------------------------------------- senses

    private void Sense(float dt)
    {
        if (_player == null) return;
        var space = GetWorld3D().DirectSpaceState;
        Vector3 eyes = _eyes.GlobalPosition;
        Vector3 forward = Flat(-GlobalBasis.Z).Normalized();

        float torso = 0f, limb = 0f, torsoDistance = float.MaxValue, bestDistance = 0f;
        Vector3 bestPoint = Vector3.Zero, peripheralPoint = Vector3.Zero;
        bool peripheral = false;
        bool moving = _player.GroundSpeed > MovementCatchesEye;

        for (int i = 0; i < PerceptionRules.Body.Length; i++)
        {
            PartZones[i] = ViewZone.Outside;
            Vector3 point = _player.BodyPointWorld(i);
            Vector3 to = point - eyes;
            float distance = to.Length();
            float angle = Mathf.RadToDeg(forward.AngleTo(Flat(to).Normalized()));
            ViewZone zone = PerceptionRules.Zone(angle, distance, ViewHalfAngleDegrees, ViewRange,
                PeripheralHalfAngleDegrees, PeripheralRange);
            if (zone == ViewZone.Outside || Blocked(space, eyes, point)) continue;
            PartZones[i] = zone;

            float salience = _player.PointSalience(i);
            if (zone == ViewZone.Focal)
            {
                bool torsoPart = PerceptionRules.Body[i].Torso;
                if (torsoPart && salience > torso)
                {
                    torso = salience;
                    torsoDistance = distance;
                }
                if (!torsoPart && salience > limb) limb = salience;
                if (salience >= Mathf.Max(torso, limb))
                {
                    bestPoint = point;
                    bestDistance = distance;
                }
            }
            else if (salience >= PerceptionRules.LitAt || (moving && salience >= PerceptionRules.MinSalience))
            {
                peripheral = true;
                peripheralPoint = point;
            }
        }

        // Focal sight, part by part (D-05).
        Verdict verdict = PerceptionRules.Judge(torso, limb, torsoDistance, RecognizeRange);
        LastVerdict = verdict;
        LastSight = Mathf.Max(torso, limb);
        float before = Suspicion;
        if (verdict != Verdict.Nothing)
        {
            float nearness = PerceptionRules.Nearness(bestDistance, ViewRange);
            Suspicion = PerceptionRules.SuspicionAfterSight(Suspicion, verdict, torso, limb, nearness, VisionGain, dt, moving);
            _interest = _player.GlobalPosition;
            if (verdict == Verdict.LitLimb && before < PerceptionRules.StrongSuspicion)
                React(bestPoint, LookHold);   // he stops and stares: is it a man or a glint?
        }

        // Periphery: something lit or moving at the edge of the eye.
        if (peripheral)
        {
            Suspicion = Mathf.Max(Suspicion, PeripheralSuspicion);
            _interest = _player.GlobalPosition;
            React(peripheralPoint, LookHold);
        }

        // Presence: a man standing within reach, from any side, unless a wall is between.
        float flatDistance = Flat(_player.GlobalPosition - GlobalPosition).Length();
        float presence = PerceptionRules.PresenceRadius(_player.Crouched);
        bool felt = flatDistance <= presence && !Blocked(space, eyes, _player.BodyPointWorld(0));
        if (felt)
        {
            Suspicion = PerceptionRules.SuspicionFromPresence(Suspicion, flatDistance, presence, PresenceGain, dt);
            _interest = _player.GlobalPosition;
            React(_player.BodyPointWorld(1), LookHold);
        }

        // Bumping into him: no doubt left, whatever the light.
        bool bumped = flatDistance < BumpDistance && !Blocked(space, eyes, _player.BodyPointWorld(1));
        if (bumped)
        {
            Suspicion = Mathf.Min(1f, Suspicion + VisionGain * dt);
            _interest = _player.GlobalPosition;
            React(_player.BodyPointWorld(1), LookHold);
        }

        bool perceived = verdict != Verdict.Nothing || peripheral || felt || bumped;
        if (!perceived)
            Suspicion = Mathf.Max(0f, Suspicion - Forget * (Current == State.Search ? 0.3f : 1f) * dt);

        if (Current is State.Investigate or State.Search) _peak = Mathf.Max(_peak, Suspicion);
        if (perceived && Suspicion >= InvestigateAt && (Current is State.Patrol or State.Search))
            StartInvestigating(_interest);

        if (Suspicion >= 1f)
        {
            Current = State.Alert;
            Look = LookPhase.None;
            RaisedAlarm?.Invoke(this);
        }
    }

    /// <summary>One reusable query: up to nine rays per tick, no garbage.</summary>
    private PhysicsRayQueryParameters3D _ray;

    private bool Blocked(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 to)
    {
        if (_ray == null)
        {
            var exclude = new Godot.Collections.Array<Rid> { GetRid() };
            if (_player != null) exclude.Add(_player.GetRid());
            _ray = PhysicsRayQueryParameters3D.Create(from, to, PhysicsLayers.OccluderMask, exclude);
        }
        _ray.From = from;
        _ray.To = to;
        return space.IntersectRay(_ray).Count > 0;
    }

    private void OnNoise(NoiseEvent noise)
    {
        if (noise.Source == this || Current == State.Alert || !IsInsideTree()) return;
        Vector3 ears = _eyes.GlobalPosition;
        if (!NoiseBus.CanHear(GetWorld3D().DirectSpaceState, noise, ears)) return;

        // A noise near the edge of hearing is a doubt; one close by is nearly a
        // certainty. Hearing never lowers suspicion and never raises the alarm.
        Suspicion = StealthRules.SuspicionAfterHearing(Suspicion, noise.Origin.DistanceTo(ears), noise.Radius, InvestigateAt);
        StartInvestigating(noise.Origin);
        React(noise.Origin + Vector3.Up, LookHold * 0.5f);
    }

    // ---------------------------------------------------------- sharp looks

    /// <summary>Begin a sharp look at <paramref name="point"/>, or retarget the one in progress.</summary>
    private void React(Vector3 point, float hold)
    {
        if (Current == State.Alert) return;
        LookPoint = point;
        if (Look == LookPhase.None)
        {
            Look = LookPhase.Warning;
            _lookTimer = ReactionTime;
        }
        _lookHold = Mathf.Max(_lookHold, hold);
    }

    private void UpdateLook(float dt)
    {
        if (Look == LookPhase.Warning)
        {
            _lookTimer -= dt;
            if (_lookTimer <= 0f) Look = LookPhase.Turning;
            return;
        }

        Vector3 to = Flat(LookPoint - GlobalPosition);
        if (to.LengthSquared() > 0.0001f)
        {
            float yaw = Mathf.Atan2(-to.X, -to.Z);
            float diff = Mathf.Wrap(yaw - Rotation.Y, -Mathf.Pi, Mathf.Pi);
            float step = Mathf.Clamp(diff, -SnapTurnSpeed * dt, SnapTurnSpeed * dt);
            Rotation = new Vector3(0f, Rotation.Y + step, 0f);
            if (Mathf.Abs(diff) > Mathf.DegToRad(4f)) return;
        }

        _lookHold -= dt;
        if (_lookHold <= 0f)
        {
            Look = LookPhase.None;
            _lookHold = 0f;
        }
    }

    /// <summary>Spontaneous glances while walking the round (CR-024, D-06).</summary>
    private void Glance(float dt)
    {
        if (Current != State.Patrol || Look != LookPhase.None) return;
        _glanceTimer -= dt;
        if (_glanceTimer > 0f) return;
        _glanceTimer = NextGlance();
        Glances++;
        React(GlanceTarget(), GlanceHold);
    }

    private float NextGlance() => PerceptionRules.NextGlanceDelay(_rng.NextDouble(), GlanceMean, uneasy: Suspicion >= 0.25f);

    /// <summary>Half the time a hiding place he is not looking at; otherwise over a shoulder or behind.</summary>
    private Vector3 GlanceTarget()
    {
        Vector3 forward = Flat(-GlobalBasis.Z).Normalized();
        var candidates = new List<Vector3>();
        foreach (Vector3 point in _searchPoints)
        {
            Vector3 to = Flat(point - GlobalPosition);
            if (to.Length() <= SearchRadius && Mathf.RadToDeg(forward.AngleTo(to.Normalized())) > 50f)
                candidates.Add(point);
        }
        if (candidates.Count > 0 && _rng.NextDouble() < 0.5)
            return candidates[_rng.Next(candidates.Count)] + Vector3.Up;

        float[] turns = { 180f, 90f, -90f };
        float angle = turns[_rng.Next(turns.Length)] + (float)(_rng.NextDouble() * 40.0 - 20.0);
        return GlobalPosition + forward.Rotated(Vector3.Up, Mathf.DegToRad(angle)) * 6f + Vector3.Up;
    }

    // -------------------------------------------------------------- moving

    private void StartInvestigating(Vector3 where)
    {
        _interest = where;
        _wait = LookAroundTime;
        if (Current == State.Patrol) _peak = Suspicion;
        Current = State.Investigate;
        _searchQueue.Clear();
    }

    private Vector3 Patrol(float dt)
    {
        if (Sentry)
        {
            if (Flat(_post - GlobalPosition).Length() > 0.4f) return StepTowards(_post, PatrolSpeed, dt);
            return Vector3.Zero;
        }
        if (_points.Count == 0) return Vector3.Zero;
        Vector3 target = _points[_pointIndex];
        if (Flat(target - GlobalPosition).Length() < 0.4f)
        {
            _wait -= dt;
            if (_wait <= 0f)
            {
                _pointIndex = (_pointIndex + 1) % _points.Count;
                _wait = WaitAtPoint;
            }
            return Vector3.Zero;
        }
        return StepTowards(target, PatrolSpeed, dt);
    }

    private Vector3 Investigate(float dt)
    {
        if (Flat(_interest - GlobalPosition).Length() > 1.2f)
            return StepTowards(_interest, InvestigateSpeed, dt);

        // Arrived: stand and sweep the lantern about.
        Sweep(dt);
        if (_wait <= 0f && Suspicion < InvestigateAt)
        {
            if (_peak >= SearchAt && BeginSearch()) return Vector3.Zero;
            BackToPatrol();
        }
        return Vector3.Zero;
    }

    /// <summary>Queue the hiding places nearest to where it happened (D-08).</summary>
    private bool BeginSearch()
    {
        var near = new List<Vector3>();
        foreach (Vector3 point in _searchPoints)
            if (Flat(point - _interest).Length() <= SearchRadius) near.Add(point);
        near.Sort((a, b) => Flat(a - _interest).Length().CompareTo(Flat(b - _interest).Length()));
        _searchQueue.Clear();
        for (int i = 0; i < near.Count && i < SearchPointsMax; i++) _searchQueue.Enqueue(near[i]);
        if (_searchQueue.Count == 0) return false;
        Current = State.Search;
        _wait = SearchSweep;
        return true;
    }

    private Vector3 Search(float dt)
    {
        if (_searchQueue.Count == 0)
        {
            BackToPatrol();
            return Vector3.Zero;
        }
        Vector3 target = _searchQueue.Peek();
        if (Flat(target - GlobalPosition).Length() > 0.8f)
            return StepTowards(target, InvestigateSpeed, dt);

        Sweep(dt);
        if (_wait <= 0f)
        {
            _searchQueue.Dequeue();
            _wait = SearchSweep;
        }
        return Vector3.Zero;
    }

    private void Sweep(float dt)
    {
        RotateY(Mathf.DegToRad(70f) * dt * Mathf.Sign(Mathf.Sin(_wait * 1.6f)));
        _wait -= dt;
    }

    private void BackToPatrol()
    {
        Current = State.Patrol;
        _wait = WaitAtPoint;
        _peak = 0f;
        _searchQueue.Clear();
    }

    private Vector3 StepTowards(Vector3 target, float speed, float dt)
    {
        Vector3 next = target;
        if (_agent != null && NavigationServer3D.MapGetIterationId(_agent.GetNavigationMap()) > 0)
        {
            _agent.TargetPosition = target;
            if (!_agent.IsNavigationFinished()) next = _agent.GetNextPathPosition();
        }

        Vector3 direction = Flat(next - GlobalPosition);
        if (direction.Length() < 0.05f) direction = Flat(target - GlobalPosition);
        if (direction.Length() < 0.05f) return Vector3.Zero;
        direction = direction.Normalized();
        Face(direction, dt);
        return direction * speed;
    }

    private void Face(Vector3 direction, float dt)
    {
        direction = Flat(direction);
        if (direction.LengthSquared() < 0.0001f) return;
        float yaw = Mathf.Atan2(-direction.X, -direction.Z);
        Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, yaw, 1f - Mathf.Exp(-6f * dt)), 0f);
    }

    // ------------------------------------------------------------ feedback

    /// <summary>The lantern goes up during the warning and the look: the tell the player can read.</summary>
    private void UpdateLantern(float dt)
    {
        if (_lantern == null) return;
        float target = _lanternY + (Look != LookPhase.None ? 0.35f : 0f);
        Vector3 position = _lantern.Position;
        position.Y = Mathf.Lerp(position.Y, target, 1f - Mathf.Exp(-14f * dt));
        _lantern.Position = position;
    }

    private void UpdateMark()
    {
        if (_mark == null) return;
        bool warning = Look == LookPhase.Warning;
        _mark.Text = Current == State.Alert ? "!" : warning || Suspicion > 0.25f ? "?" : "";
        _mark.Modulate = Current == State.Alert ? new Color("b3261e") : warning ? new Color("d9a441") : new Color("d9d2c0");
    }

    private static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
}

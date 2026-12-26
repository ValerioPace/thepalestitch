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

    /// <summary>One of them reached the man.</summary>
    public event Action Caught;

    /// <summary>The first of them is on the roofs.</summary>
    public event Action SetOut;

    /// <summary>The roof is looked for this far above and below the path, metres.</summary>
    private const float GroundSearch = 2f;
    /// <summary>How fast they climb or drop to a new height, m/s (presentation).</summary>
    private const float StepSpeed = 6f;

    private readonly List<LanternBearer> _men = new();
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
        Running = Sees = Lost = false;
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
        else Travelled = PursuitRules.Advance(Travelled, PursuitRules.Speed(Lost, Def.RunSpeed, Def.SearchSpeed), dt, _route.Length);

        Sees = false;
        for (int i = 0; i < _men.Count; i++)
        {
            float at = Travelled - i * Def.Spacing;
            if (at < 0f) continue;
            LanternBearer man = _men[i];
            Vector3 feet = _route.At(at, out Vector3 heading);
            feet.Y = Height(feet);
            bool arrived = man.Visible;
            if (arrived) feet.Y = Mathf.MoveToward(man.GlobalPosition.Y, feet.Y, StepSpeed * dt);
            man.Searching = Lost;
            man.Stand(feet, heading, arrived ? dt : 1f);
            if (!arrived)
            {
                man.Visible = true;
                man.ResetPhysicsInterpolation();
            }
            Sees |= !Blocked(man.Eyes, _target.Chest);
            if (feet.DistanceTo(_target.Feet) <= Def.CatchRadius)
            {
                Halt();
                Caught?.Invoke();
                return;
            }
        }
        _unseen = PursuitRules.Unseen(_unseen, Sees, dt);
        Lost = PursuitRules.Lost(_unseen, Def.LostAfterSeconds);
    }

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

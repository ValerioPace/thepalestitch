using Godot;

namespace ThePaleStitch.Actors;

/// <summary>
/// Walking on the navigation mesh, turning, gravity. The brain asks for a
/// step towards a point and gets back the horizontal velocity; the actor
/// applies it once per physics step with <see cref="Apply"/>.
/// </summary>
public partial class LocomotionComponent : Node, IActorComponent
{
    /// <summary>Smoothing of the turn towards the walking direction (Guide §5.3).</summary>
    [Export] public float TurnSmoothing = 6f;
    /// <summary>
    /// The path is recomputed only when the goal moves more than this, metres
    /// (FIX-013): Godot repaths on every assignment, even of the same point.
    /// 0 = only when it changes at all, which leaves every game identical; 0.5 m
    /// saves more but changes a game (measured), so it waits for M1.6.
    /// </summary>
    [Export] public float RetargetDistance = 0f;

    private Actor _actor;
    private NavigationAgent3D _agent;
    private float _gravity;
    private Vector3 _lastTarget;
    private bool _hasTarget;

    public void Attach(Actor actor)
    {
        _actor = actor;
        _agent = actor.GetNodeOrNull<NavigationAgent3D>("NavAgent");
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
    }

    /// <summary>Horizontal velocity to walk towards <paramref name="target"/> along the navigation mesh.</summary>
    public Vector3 StepTowards(Vector3 target, float speed, float dt)
    {
        Vector3 next = target;
        if (_agent != null && NavigationServer3D.MapGetIterationId(_agent.GetNavigationMap()) > 0)
        {
            if (!_hasTarget || target.DistanceTo(_lastTarget) > RetargetDistance)
            {
                _agent.TargetPosition = target;
                _lastTarget = target;
                _hasTarget = true;
            }
            if (!_agent.IsNavigationFinished()) next = _agent.GetNextPathPosition();
        }

        Vector3 direction = Planar.Flat(next - _actor.GlobalPosition);
        if (direction.Length() < 0.05f) direction = Planar.Flat(target - _actor.GlobalPosition);
        if (direction.Length() < 0.05f) return Vector3.Zero;
        direction = direction.Normalized();
        Face(direction, dt);
        return direction * speed;
    }

    /// <summary>Turn smoothly towards a horizontal direction; <paramref name="dt"/> may be scaled to turn faster.</summary>
    public void Face(Vector3 direction, float dt)
    {
        direction = Planar.Flat(direction);
        if (direction.LengthSquared() < 0.0001f) return;
        float yaw = Planar.Yaw(direction);
        _actor.Rotation = new Vector3(0f, Mathf.LerpAngle(_actor.Rotation.Y, yaw, 1f - Mathf.Exp(-TurnSmoothing * dt)), 0f);
    }

    /// <summary>Standing and sweeping the lantern about; the direction flips with <paramref name="phase"/>.</summary>
    public void Sweep(float phase, float dt) =>
        _actor.RotateY(Mathf.DegToRad(70f) * dt * Mathf.Sign(Mathf.Sin(phase * 1.6f)));

    /// <summary>Move with the horizontal velocity <paramref name="move"/>, falling if off the floor.</summary>
    public void Apply(Vector3 move, float dt)
    {
        Vector3 velocity = _actor.Velocity;
        velocity.X = move.X;
        velocity.Z = move.Z;
        velocity.Y = _actor.IsOnFloor() ? 0f : velocity.Y - _gravity * dt;
        _actor.Velocity = velocity;
        _actor.MoveAndSlide();
    }
}

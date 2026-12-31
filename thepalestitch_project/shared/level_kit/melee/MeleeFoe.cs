using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using Flat = System.Numerics.Vector2;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// What a rat and a swordsman have in common (M2.20, CR-070): a body that goes
/// after the target of its <see cref="MeleeRing"/>, by itself, with no brain and
/// no navigation mesh. What each of them does is in the class that inherits.
///
/// <b>The way.</b> Straight on while nothing stands between them; out of sight,
/// along the trail the target has left (<see cref="MeleeRing"/>), which a man has
/// walked and leads into no wall. Stuck on something he cannot see, he takes the
/// trail too. He never walks over a drop.
///
/// <b>The body.</b> It floats a hand over the ground, so a kerb does not stop
/// it, and its height is that of the ground under it. It moves in its own physics
/// step (G8), slides along the walls, and allocates nothing.
/// </summary>
public abstract partial class MeleeFoe : CharacterBody3D, IMeleeFoe
{
    /// <summary>The fight he belongs to; whoever makes him in code sets <see cref="Ring"/> instead.</summary>
    [Export] public NodePath RingPath;

    public MeleeRing Ring { get; set; }

    /// <summary>Steps between two looks at the target, and two searches of the trail.</summary>
    private const int LookEvery = 6, SearchEvery = 18;
    /// <summary>How far ahead he feels for the ground, metres.</summary>
    private const float FeelAhead = 0.4f;
    /// <summary>How fast the body follows the height of the ground, m/s, and how fast it turns, 1/s.</summary>
    private const float ClimbSpeed = 5f, TurnRate = 14f;
    /// <summary>A crumb is reached within this, metres.</summary>
    private const float AtCrumb = 0.3f;
    /// <summary>Stuck: for so many steps less than this share of the way asked; then he keeps to the trail for a while.</summary>
    private const int StuckAfter = 24, TrailFor = 60;
    private const float StuckShare = 0.25f;

    private int _tick;
    private int _crumb = -1;
    private int _stuck, _keepTrail;
    private bool _sees;

    /// <summary>His dice, from the seed of the attempt and his place in the scene.</summary>
    protected Random Dice { get; private set; }

    public Vector3 Place => GlobalPosition;
    public abstract bool Standing { get; }
    public abstract bool IsMan { get; }
    public abstract bool Struck(Vector3 from, StaffBlow blow);
    public virtual bool OpenTo(Vector3 from) => false;

    /// <summary>Metres he keeps from the others.</summary>
    protected abstract float Girth { get; }
    /// <summary>How fast he gets to speed, m/s².</summary>
    protected abstract float Acceleration { get; }

    /// <summary>Metres to the target, seen from above.</summary>
    protected float Far => Ring.Target == null ? float.PositiveInfinity : ToFlat(Ring.Target.Feet - GlobalPosition).Length();

    /// <summary>Whether nothing stands between him and the target.</summary>
    public bool Sees => _sees;

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;
        WallMinSlideAngle = 0f;
        Dice = RunSeed.For(GetPath());
        Ring ??= GetNodeOrNull<MeleeRing>(RingPath);
        if (Ring == null)
        {
            GD.PushError($"{GetType().Name} {Name}: RingPath is needed.");
            SetPhysicsProcess(false);
            return;
        }
        // Everyone looks on a step of his own: the rays do not come all together.
        _tick = Ring.Foes.Count;
        Ring.Join(this);
    }

    public override void _ExitTree()
    {
        if (Ring != null && IsInstanceValid(Ring)) Ring.Leave(this);
    }

    /// <summary>Looks for the target, once every few steps.</summary>
    protected void Look()
    {
        if (++_tick % LookEvery == 0) _sees = Ring.Target != null && Ring.Clear(GlobalPosition, Ring.Target.Feet);
        if (_keepTrail > 0) _keepTrail--;
    }

    /// <summary>The crumb he is making for, −1 while he goes straight.</summary>
    protected int OnCrumb => _crumb;

    /// <summary>Along the trail up to crumb <paramref name="last"/>, without looking for the man; true once there, or with no way there.</summary>
    protected bool Retrace(int last, float speed, float dt)
    {
        if (_crumb < 0 || !Ring.Kept(_crumb)) _crumb = Ring.CrumbSeenFrom(GlobalPosition, last);
        if (_crumb < 0 || _crumb > last) return true;
        if (ToFlat(Ring.Crumb(_crumb) - GlobalPosition).Length() < AtCrumb && ++_crumb > last) return true;
        Go(Ring.Crumb(_crumb), speed, dt);
        return false;
    }

    /// <summary>Goes after the target; false if there is no way he knows.</summary>
    protected bool Pursue(float speed, float dt)
    {
        if (_sees && _keepTrail == 0)
        {
            _crumb = -1;
            Go(Ring.Target.Feet, speed, dt);
            return true;
        }
        if (_crumb >= 0 && !Ring.Kept(_crumb)) _crumb = -1;
        if ((_crumb < 0 && _tick % LookEvery == 0) || _tick % SearchEvery == 0)
        {
            int seen = Ring.CrumbSeenFrom(GlobalPosition);
            if (seen > _crumb) _crumb = seen;
        }
        if (_crumb < 0)
        {
            Halt(dt);
            return false;
        }
        while (_crumb < Ring.Newest && ToFlat(Ring.Crumb(_crumb) - GlobalPosition).Length() < AtCrumb) _crumb++;
        Go(Ring.Crumb(_crumb), speed, dt);
        return true;
    }

    /// <summary>One step towards a point, keeping off the others and off a drop.</summary>
    protected void Go(Vector3 point, float speed, float dt)
    {
        Vector3 way = point - GlobalPosition;
        way.Y = 0f;
        float far = way.Length();
        way = far > 0.01f ? way / far : Vector3.Zero;
        Vector3 wanted = (way + Apart()).LimitLength(1f) * Mathf.Min(speed, far / dt);
        if (wanted != Vector3.Zero && !Ring.Ground(GlobalPosition + wanted.Normalized() * FeelAhead, out _))
        {
            _keepTrail = TrailFor;
            wanted = Vector3.Zero;
        }
        Vector3 before = GlobalPosition;
        Move(Velocity.MoveToward(wanted, Acceleration * dt), dt);
        if (way != Vector3.Zero) Face(way, dt);

        float asked = wanted.Length() * dt;
        _stuck = asked > 0.01f && (GlobalPosition - before).Length() < asked * StuckShare ? _stuck + 1 : 0;
        if (_stuck < StuckAfter) return;
        _stuck = 0;
        _keepTrail = TrailFor;
    }

    /// <summary>Slows down to a stop.</summary>
    protected void Halt(float dt) => Move(Velocity.MoveToward(Vector3.Zero, Acceleration * dt), dt);

    /// <summary>Moves the body with a horizontal velocity; the ground gives the height.</summary>
    protected void Move(Vector3 velocity, float dt)
    {
        velocity.Y = 0f;
        Velocity = velocity;
        if (velocity != Vector3.Zero)
        {
            MoveAndSlide();
            Velocity = new Vector3(Velocity.X, 0f, Velocity.Z);
        }
        Vector3 at = GlobalPosition;
        if (!Ring.Ground(at, out float ground) || Mathf.IsEqualApprox(at.Y, ground)) return;
        GlobalPosition = new Vector3(at.X, Mathf.MoveToward(at.Y, ground, ClimbSpeed * dt), at.Z);
    }

    /// <summary>Turns to a direction.</summary>
    protected void Face(Vector3 way, float dt)
    {
        if (way.X * way.X + way.Z * way.Z < 1e-6f) return;
        float yaw = Mathf.Atan2(-way.X, -way.Z);
        Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, yaw, 1f - Mathf.Exp(-TurnRate * dt)), 0f);
    }

    /// <summary>Whether somebody stands too near.</summary>
    protected bool Crowded => Apart() != Vector3.Zero;

    /// <summary>A push away from whoever stands too near.</summary>
    private Vector3 Apart()
    {
        Vector3 push = Vector3.Zero;
        for (int i = 0; i < Ring.Foes.Count; i++)
        {
            IMeleeFoe other = Ring.Foes[i];
            if (ReferenceEquals(other, this) || !other.Standing) continue;
            Vector3 way = GlobalPosition - other.Place;
            way.Y = 0f;
            float far = way.Length();
            if (far >= Girth) continue;
            // On the same spot: each to a side of his own.
            push += far > 0.01f ? way / far * (1f - far / Girth) : Vector3.Right.Rotated(Vector3.Up, i * 2.4f);
        }
        return push * 1.5f;
    }

    protected static Flat ToFlat(Vector3 v) => new(v.X, v.Z);
}

using System.Collections.Generic;
using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Actors;

/// <summary>Phases of a sharp look: warning (stands still, lantern up), then turn and hold.</summary>
public enum LookPhase
{
    None,
    Warning,
    Turning,
}

/// <summary>
/// Where the actor looks (CR-024, D-06). Every sharp turn starts with a short
/// visible warning, then a snap, then a hold; on top of that, spontaneous
/// glances at random intervals drawn from the actor's seeded generator (D-10).
/// While a look is in progress the brain does not walk: <see cref="Busy"/>.
/// </summary>
public partial class GazeComponent : Node, IActorComponent
{
    /// <summary>The numbers of the gaze, from the archetype.</summary>
    public GazeProfile Profile => _actor.Archetype.Gaze;

    /// <summary>The warning of this attempt: base <see cref="GazeProfile.ReactionTime"/> × <c>ReactionTimeScale</c> (D-06, D-22).</summary>
    public float ReactionTime => Profile.ReactionTime * _actor.Pace.ReactionTimeScale;

    /// <summary>Share of spontaneous glances aimed at a hiding place in this attempt: base <see cref="GazeProfile.HidingGlanceShare"/> × <c>HidingGlanceScale</c> (CR-026, D-22).</summary>
    public float HidingGlanceShare => Profile.HidingGlanceShare * _actor.Pace.HidingGlanceScale;

    public LookPhase Look { get; private set; } = LookPhase.None;
    public Vector3 LookPoint { get; private set; }
    public bool Busy => Look != LookPhase.None;

    /// <summary>Number of spontaneous glances so far (scenarios, overlay).</summary>
    public int Glances { get; private set; }

    private Actor _actor;
    private float _lookTimer;
    private float _lookHold;
    private float _glanceTimer = -1f;
    private bool _lookPerceived;
    private readonly List<Vector3> _candidates = new();
    private static readonly float[] Turns = { 180f, 90f, -90f };

    public void Attach(Actor actor) => _actor = actor;

    /// <summary>Draw the first glance delay, once, on the first step; <paramref name="halvings"/> is the exponent of D-06.</summary>
    public void Prime(int halvings)
    {
        if (_glanceTimer < 0f) _glanceTimer = NextGlance(halvings);
    }

    /// <summary>
    /// Begin a sharp look at <paramref name="point"/> caused by something
    /// perceived, or retarget the one in progress. True when this call starts
    /// a perceived look: a new one, or one that takes over a spontaneous glance
    /// (an event of unrest, CR-025); false when it only retargets.
    /// </summary>
    public bool React(Vector3 point, float hold) => Begin(point, hold, perceived: true);

    /// <summary>React with the hold of a turn caused by something perceived.</summary>
    public bool React(Vector3 point) => React(point, Profile.LookHold);

    private bool Begin(Vector3 point, float hold, bool perceived)
    {
        LookPoint = point;
        bool started = false;
        if (Look == LookPhase.None)
        {
            Look = LookPhase.Warning;
            _lookTimer = ReactionTime;
            _lookPerceived = perceived;
            started = perceived;
        }
        else if (perceived && !_lookPerceived)
        {
            _lookPerceived = true;
            started = true;
        }
        _lookHold = Mathf.Max(_lookHold, hold);
        return started;
    }

    /// <summary>Stop looking (the alarm takes over).</summary>
    public void Cancel() => Look = LookPhase.None;

    /// <summary>Advance the look in progress; the actor stands still meanwhile.</summary>
    public Vector3 Update(float dt)
    {
        if (Look == LookPhase.Warning)
        {
            _lookTimer -= dt;
            if (_lookTimer <= 0f) Look = LookPhase.Turning;
            return Vector3.Zero;
        }

        Vector3 to = Planar.Flat(LookPoint - _actor.GlobalPosition);
        if (to.LengthSquared() > 0.0001f)
        {
            float yaw = Mathf.Atan2(-to.X, -to.Z);
            float diff = Mathf.Wrap(yaw - _actor.Rotation.Y, -Mathf.Pi, Mathf.Pi);
            float step = Mathf.Clamp(diff, -Profile.SnapTurnSpeed * dt, Profile.SnapTurnSpeed * dt);
            _actor.Rotation = new Vector3(0f, _actor.Rotation.Y + step, 0f);
            if (Mathf.Abs(diff) > Mathf.DegToRad(4f)) return Vector3.Zero;
        }

        _lookHold -= dt;
        if (_lookHold <= 0f)
        {
            Look = LookPhase.None;
            _lookHold = 0f;
        }
        return Vector3.Zero;
    }

    /// <summary>
    /// A spontaneous glance when the timer runs out: with probability
    /// <see cref="HidingGlanceShare"/> at a hiding place within
    /// <paramref name="radius"/> he is not looking at, otherwise
    /// over a shoulder or behind (CR-024, D-06). The mean wait is halved
    /// <paramref name="halvings"/> times (<see cref="AwarenessRules.GlanceExponent"/>).
    /// </summary>
    public void Glance(float dt, int halvings, IReadOnlyList<Vector3> hidingPlaces, float radius)
    {
        if (Look != LookPhase.None) return;
        _glanceTimer -= dt;
        if (_glanceTimer > 0f) return;
        _glanceTimer = NextGlance(halvings);
        Glances++;
        Begin(GlanceTarget(hidingPlaces, radius), Profile.GlanceHold, perceived: false);
    }

    private float NextGlance(int halvings) =>
        PerceptionRules.NextGlanceDelay(_actor.Random.NextDouble(), Profile.GlanceMean, halvings);

    private Vector3 GlanceTarget(IReadOnlyList<Vector3> hidingPlaces, float radius)
    {
        var rng = _actor.Random;
        Vector3 forward = Planar.Flat(-_actor.GlobalBasis.Z).Normalized();
        _candidates.Clear();
        foreach (Vector3 point in hidingPlaces)
        {
            Vector3 to = Planar.Flat(point - _actor.GlobalPosition);
            if (to.Length() <= radius && Mathf.RadToDeg(forward.AngleTo(to.Normalized())) > 50f)
                _candidates.Add(point);
        }
        if (_candidates.Count > 0 && rng.NextDouble() < HidingGlanceShare)
            return _candidates[rng.Next(_candidates.Count)] + Vector3.Up;

        float angle = Turns[rng.Next(Turns.Length)] + (float)(rng.NextDouble() * 40.0 - 20.0);
        return _actor.GlobalPosition + forward.Rotated(Vector3.Up, Mathf.DegToRad(angle)) * 6f + Vector3.Up;
    }
}

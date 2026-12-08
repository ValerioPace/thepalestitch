using System.Collections.Generic;
using Godot;

namespace ThePaleStitch.Actors;

/// <summary>Base of the states of a <see cref="WatchBrain"/>.</summary>
public abstract class WatchState : State
{
    protected readonly WatchBrain Brain;
    protected WatchState(WatchBrain brain) => Brain = brain;
    protected Vector3 Position => Brain.Self.GlobalPosition;
    protected static Vector3 Flat(Vector3 v) => Planar.Flat(v);
}

/// <summary>Walks the round point by point, waiting at each; a sentry keeps his post.</summary>
public sealed class PatrolState : WatchState
{
    /// <summary>Seconds still to wait at the current point.</summary>
    public float Wait;
    private int _point;

    public PatrolState(WatchBrain brain) : base(brain) { }
    public override StateKind Kind => StateKind.Patrol;

    public override Vector3 Tick(float dt)
    {
        IWatchPost post = Brain.Post;
        if (post is { Sentry: true })
        {
            if (Flat(post.PostPosition - Position).Length() > 0.4f)
                return Brain.Legs.StepTowards(post.PostPosition, Brain.PatrolSpeed, dt);
            return Vector3.Zero;
        }
        List<Vector3> round = Brain.Round;
        if (round.Count == 0) return Vector3.Zero;
        Vector3 target = round[_point];
        if (Flat(target - Position).Length() < 0.4f)
        {
            Wait -= dt;
            if (Wait <= 0f)
            {
                _point = (_point + 1) % round.Count;
                Wait = Brain.PatrolWait;
            }
            return Vector3.Zero;
        }
        return Brain.Legs.StepTowards(target, Brain.PatrolSpeed, dt);
    }
}

/// <summary>Goes to the point of interest, then stands and sweeps the lantern about.</summary>
public sealed class InvestigateState : WatchState
{
    /// <summary>Seconds of looking about still to go once there.</summary>
    public float Wait;

    public InvestigateState(WatchBrain brain) : base(brain) { }
    public override StateKind Kind => StateKind.Investigate;

    public override Vector3 Tick(float dt)
    {
        Vector3 interest = Brain.Interest;
        if (Flat(interest - Position).Length() > 1.2f)
            return Brain.Legs.StepTowards(interest, Brain.Def.InvestigateSpeed, dt);

        Brain.Legs.Sweep(Wait, dt);
        Wait -= dt;
        if (Wait <= 0f && Brain.Mind.Suspicion < Brain.Mind.InvestigateAt)
        {
            Brain.EndInvestigation();
            if (Brain.Mind.Peak >= Brain.Def.SearchAt && Brain.BeginSearch()) return Vector3.Zero;
            Brain.BackToPatrol();
        }
        return Vector3.Zero;
    }
}

/// <summary>Visits the nearest hiding places one by one, sweeping the lantern at each (CR-026).</summary>
public sealed class SearchState : WatchState
{
    /// <summary>Seconds of sweeping still to go at the current hiding place.</summary>
    public float Wait;
    private readonly Queue<Vector3> _queue = new();
    private readonly List<Vector3> _near = new();

    public SearchState(WatchBrain brain) : base(brain) { }
    public override StateKind Kind => StateKind.Search;

    public void Clear() => _queue.Clear();

    /// <summary>Queue up to <paramref name="max"/> hiding places within <paramref name="radius"/> of <paramref name="around"/>, nearest first.</summary>
    public bool Plan(Vector3 around, IReadOnlyList<Vector3> places, float radius, int max)
    {
        _near.Clear();
        foreach (Vector3 point in places)
            if (Flat(point - around).Length() <= radius) _near.Add(point);
        _near.Sort((a, b) => Flat(a - around).Length().CompareTo(Flat(b - around).Length()));
        _queue.Clear();
        for (int i = 0; i < _near.Count && i < max; i++) _queue.Enqueue(_near[i]);
        return _queue.Count > 0;
    }

    public override Vector3 Tick(float dt)
    {
        if (_queue.Count == 0)
        {
            Brain.BackToPatrol();
            return Vector3.Zero;
        }
        Vector3 target = _queue.Peek();
        if (Flat(target - Position).Length() > 0.8f)
            return Brain.Legs.StepTowards(target, Brain.Def.InvestigateSpeed, dt);

        Brain.Legs.Sweep(Wait, dt);
        Wait -= dt;
        if (Wait <= 0f)
        {
            _queue.Dequeue();
            Wait = Brain.Def.SearchSweep;
        }
        return Vector3.Zero;
    }
}

/// <summary>The alarm: he faces the intruder and stays so (the level takes over).</summary>
public sealed class AlarmState : WatchState
{
    public AlarmState(WatchBrain brain) : base(brain) { }
    public override StateKind Kind => StateKind.Alert;

    public override Vector3 Tick(float dt)
    {
        if (Brain.Senses.Target is { } target)
            Brain.Legs.Face(target.GlobalPosition - Position, dt * 2f);
        return Vector3.Zero;
    }
}

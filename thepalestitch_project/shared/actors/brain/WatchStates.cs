using System.Collections.Generic;
using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Actors;

/// <summary>Base of the states of a <see cref="WatchBrain"/>.</summary>
public abstract class WatchState : State
{
    /// <summary>Close enough to a hiding place to sweep it with the lantern, metres (search, extra stops, hunt).</summary>
    protected const float HidingPlaceReach = 0.8f;

    protected readonly WatchBrain Brain;
    protected WatchState(WatchBrain brain) => Brain = brain;
    protected Vector3 Position => Brain.Self.GlobalPosition;
    protected static Vector3 Flat(Vector3 v) => Planar.Flat(v);

    /// <summary>
    /// <paramref name="place"/> is on his storey (ORDINE M2.9, S2): arrivals are
    /// measured on the ground plane, and a place over his head is not reached
    /// until he has climbed to it (<c>StoreyTolerance</c>).
    /// </summary>
    protected bool OnMyStorey(Vector3 place) => ReconRules.SameStorey(place.Y - Position.Y, Brain.Def.StoreyTolerance);

    /// <summary>Walk to <paramref name="place"/> at <paramref name="speed"/>, then sweep the lantern there; true once the sweep is over.</summary>
    protected bool SweepAt(Vector3 place, float speed, ref float wait, float dt, out Vector3 move)
    {
        if (Flat(place - Position).Length() > HidingPlaceReach || !OnMyStorey(place))
        {
            move = Brain.Legs.StepTowards(place, speed, dt);
            return false;
        }
        move = Vector3.Zero;
        Brain.Legs.Sweep(wait, dt);
        wait -= dt;
        return wait <= 0f;
    }
}

/// <summary>
/// Walks the round point by point, waiting at each; a sentry keeps his post.
/// When suspicious, after the rest at a point he makes the extra stops at the
/// hiding places nearest to it (CR-026), beginning each time with those he
/// did not check the time before.
/// </summary>
public sealed class PatrolState : WatchState
{
    /// <summary>Seconds still to wait at the current point, or to sweep at the current extra stop.</summary>
    public float Wait;
    private int _point;
    private int _extraLeft;

    public PatrolState(WatchBrain brain) : base(brain) { }
    public override StateKind Kind => StateKind.Patrol;

    /// <summary>Index of the point of the round he is walking to or resting at.</summary>
    public int Point => _point;

    /// <summary>Extra stops still to make at the current point.</summary>
    public int ExtraStopsLeft => _extraLeft;

    /// <summary>The extra stop he is heading to or sweeping, if any.</summary>
    public Vector3? Stop => _extraLeft > 0 ? Brain.ExtraStop(_point) : null;

    /// <summary>Take the round up again from point <paramref name="point"/>, without pending extra stops (down from the hunt).</summary>
    internal void ResumeAt(int point)
    {
        if (point >= 0) _point = point;
        _extraLeft = 0;
    }

    /// <summary>Back to the round: the rest of the point, or the sweep of the pending extra stop, at the current level.</summary>
    internal void Resume() => Wait = _extraLeft > 0 ? Brain.SearchSweep : Brain.PatrolWait;

    public override Vector3 Tick(float dt)
    {
        if (Brain.KeepsPost)
        {
            IWatchPost post = Brain.Post;
            if (Flat(post.PostPosition - Position).Length() > 0.4f || !OnMyStorey(post.PostPosition))
                return Brain.Legs.StepTowards(post.PostPosition, Brain.PatrolSpeed, dt);
            return Vector3.Zero;
        }
        List<Vector3> round = Brain.Round;
        if (round.Count == 0) return Vector3.Zero;

        if (_extraLeft > 0)
        {
            // No longer suspicious: the hiding places are left for a search (CR-026).
            if (!Brain.ExtendsRound)
            {
                _extraLeft = 0;
                NextPoint(round.Count);
                return Vector3.Zero;
            }
            if (SweepAt(Brain.ExtraStop(_point), Brain.PatrolSpeed, ref Wait, dt, out Vector3 move))
            {
                Brain.ExtraStopSwept(_point);
                _extraLeft--;
                if (_extraLeft > 0) Wait = Brain.SearchSweep;
                else NextPoint(round.Count);
            }
            return move;
        }

        Vector3 target = round[_point];
        if (Flat(target - Position).Length() < 0.4f && OnMyStorey(target))
        {
            Wait -= dt;
            if (Wait <= 0f)
            {
                _extraLeft = Brain.PlanExtraStops(_point);
                if (_extraLeft > 0) Wait = Brain.SearchSweep;
                else NextPoint(round.Count);
            }
            return Vector3.Zero;
        }
        return Brain.Legs.StepTowards(target, Brain.PatrolSpeed, dt);
    }

    private void NextPoint(int count)
    {
        _point = (_point + 1) % count;
        Wait = Brain.PatrolWait;
        Brain.LeftPoint(_point == 0);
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
        if (Flat(interest - Position).Length() > 1.2f || !OnMyStorey(interest))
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

    /// <summary>The hiding place he is heading to or sweeping, if any.</summary>
    public Vector3? Target => _queue.Count > 0 ? _queue.Peek() : null;

    public void Clear() => _queue.Clear();

    /// <summary>
    /// Queue up to <paramref name="max"/> hiding places within <paramref name="radius"/> of <paramref name="around"/>
    /// and on its storey (S2), nearest first.
    /// </summary>
    public bool Plan(Vector3 around, IReadOnlyList<Vector3> places, float radius, int max)
    {
        _near.Clear();
        float tolerance = Brain.Def.StoreyTolerance;
        foreach (Vector3 point in places)
            if (Flat(point - around).Length() <= radius && ReconRules.SameStorey(point.Y - around.Y, tolerance)) _near.Add(point);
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
        if (SweepAt(target, Brain.Def.InvestigateSpeed, ref Wait, dt, out Vector3 move))
        {
            _queue.Dequeue();
            Brain.Swept(target);
            Wait = Brain.SearchSweep;
        }
        return move;
    }
}

/// <summary>
/// Hunting (CR-025, CR-026): instead of the round, he checks every hiding place
/// he knows of in a cycle, beginning with the nearest and going on each time to
/// the nearest not yet checked, sweeping the lantern at each, at the step of the
/// level; then he begins the cycle again.
/// </summary>
public sealed class HuntState : WatchState
{
    /// <summary>Seconds of sweeping still to go at the current hiding place.</summary>
    public float Wait;
    private readonly int[] _cycle;
    private readonly bool[] _used;
    private int _count;
    private int _next;
    private Vector3 _call;
    private bool _called;

    /// <param name="places">How many hiding places he knows of: the buffers of the cycle are allocated once, here.</param>
    public HuntState(WatchBrain brain, int places) : base(brain)
    {
        _cycle = new int[places];
        _used = new bool[places];
    }

    public override StateKind Kind => StateKind.Hunt;

    /// <summary>Complete cycles so far.</summary>
    public int Laps { get; private set; }

    /// <summary>Position of the current hiding place in the cycle.</summary>
    public int Next => _next;

    /// <summary>The hiding place he is heading to or sweeping, if any.</summary>
    public Vector3? Target => _called ? _call : _count > 0 ? Brain.HidingPlaces[_cycle[_next]] : null;

    /// <summary>A companion's shout is pending: he checks its point before going on with the cycle (CR-034).</summary>
    public bool Called => _called;

    /// <summary>A new cycle from where he stands; whoever hunts in order goes on where he was called away.</summary>
    public override void Enter()
    {
        _called = false;
        Wait = Brain.SearchSweep;
        if (Brain.Def.HuntsInOrder && _count > 0) return;
        _count = Brain.PlanHunt(_cycle, _used);
        _next = 0;
    }

    /// <summary>
    /// A companion shouted from <paramref name="place"/> (CR-034, S2): it becomes
    /// the next place to check, then the cycle goes on where it was. A newer
    /// shout replaces one still pending.
    /// </summary>
    internal void Call(Vector3 place)
    {
        _call = place;
        _called = true;
        Wait = Brain.SearchSweep;
    }

    public override Vector3 Tick(float dt)
    {
        if (_called)
        {
            if (SweepAt(_call, Brain.PatrolSpeed, ref Wait, dt, out Vector3 called))
            {
                _called = false;
                Brain.Swept(_call);
                Wait = Brain.SearchSweep;
            }
            return called;
        }
        if (_count == 0) return Vector3.Zero;
        Vector3 target = Brain.HidingPlaces[_cycle[_next]];
        if (SweepAt(target, Brain.PatrolSpeed, ref Wait, dt, out Vector3 move))
        {
            Brain.Swept(target);
            if (++_next == _count)
            {
                _next = 0;
                Laps++;
            }
            Wait = Brain.SearchSweep;
        }
        return move;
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

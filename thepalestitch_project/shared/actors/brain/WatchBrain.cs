using System.Collections.Generic;
using Godot;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Actors;

/// <summary>
/// The mind of a man of the watch: walks a round (or keeps a post), glances
/// about, goes to look at what he half-saw or heard, searches the hiding
/// places when something has really unsettled him, and raises the alarm.
///
/// Where he acts (round, hiding places, post) comes from the actor instance
/// (<see cref="IWatchPost"/>); how he behaves is here and in the components.
/// Variants override <see cref="Decide"/> or add states (Architecture §13.4).
/// </summary>
public partial class WatchBrain : Brain
{
    [Export] public float PatrolSpeed = 1.5f;
    [Export] public float InvestigateSpeed = 2.4f;
    [Export] public float WaitAtPoint = 1.5f;
    [Export] public float LookAroundTime = 3.5f;

    [ExportGroup("Search")]
    /// <summary>Peak suspicion of an investigation above which he goes on to search (CR-026).</summary>
    [Export] public float SearchAt = 0.5f;
    [Export] public float SearchRadius = 12f;
    [Export] public int SearchPointsMax = 3;
    [Export] public float SearchSweep = 2f;
    /// <summary>Suspicion fades this much slower while searching: he expects to find something.</summary>
    [Export] public float SearchForgetRate = 0.3f;

    /// <summary>Hiding places he knows of (D-08).</summary>
    public IReadOnlyList<Vector3> HidingPlaces => _hidingPlaces;

    internal readonly List<Vector3> Round = new();
    private readonly List<Vector3> _hidingPlaces = new();

    internal PatrolState Patrolling;
    internal InvestigateState Investigating;
    internal SearchState Searching;
    internal AlarmState Alarm;

    internal IWatchPost Post { get; private set; }
    internal Actor Self => Body;
    internal LocomotionComponent Legs => Locomotion;
    internal AwarenessComponent Mind => Awareness;
    internal PerceptionComponent Senses => Perception;

    protected override State Setup()
    {
        Post = Body as IWatchPost;
        if (Post != null)
        {
            Round.AddRange(Post.RoundPoints());
            _hidingPlaces.AddRange(Post.HidingPlaces());
        }
        Patrolling = new PatrolState(this);
        Investigating = new InvestigateState(this);
        Searching = new SearchState(this);
        Alarm = new AlarmState(this);
        return Patrolling;
    }

    protected override float ForgetRate => CurrentKind == StateKind.Search ? SearchForgetRate : 1f;

    protected override void Decide(in Percepts p, float dt)
    {
        if (CurrentKind is StateKind.Investigate or StateKind.Search) Awareness.TrackPeak();
        if (p.Perceived && Awareness.Suspicion >= Awareness.InvestigateAt && CurrentKind is StateKind.Patrol or StateKind.Search)
            Investigate(Interest);
        if (Awareness.Alarming) RaiseAlarm(Alarm);
    }

    protected override void Idle(float dt)
    {
        if (CurrentKind == StateKind.Patrol)
            Gaze.Glance(dt, Awareness.Suspicion, _hidingPlaces, SearchRadius);
    }

    protected override void Hear(NoiseEvent noise, float distance)
    {
        // A noise near the edge of hearing is a doubt; one close by is nearly a
        // certainty. Hearing never lowers suspicion and never raises the alarm.
        Awareness.Hear(distance, noise.Radius);
        Investigate(noise.Origin);
        LookAt(noise.Origin + Vector3.Up, 0.5f);
    }

    /// <summary>Go and look at <paramref name="where"/>; from the round, the investigation starts its own peak.</summary>
    internal void Investigate(Vector3 where)
    {
        Interest = where;
        Investigating.Wait = LookAroundTime;
        if (CurrentKind == StateKind.Patrol) Awareness.Peak = Awareness.Suspicion;
        SwitchTo(Investigating);
        Searching.Clear();
    }

    /// <summary>Queue the hiding places nearest to where it happened (D-08); false if there are none.</summary>
    internal bool BeginSearch()
    {
        if (!Searching.Plan(Interest, _hidingPlaces, SearchRadius, SearchPointsMax)) return false;
        Searching.Wait = SearchSweep;
        SwitchTo(Searching);
        return true;
    }

    internal void BackToPatrol()
    {
        SwitchTo(Patrolling);
        Patrolling.Wait = WaitAtPoint;
        Awareness.Peak = 0f;
        Searching.Clear();
    }
}

/// <summary>The instance data of a watchman: where he walks and what he knows of the place.</summary>
public interface IWatchPost
{
    /// <summary>Keeps a post instead of walking the round.</summary>
    bool Sentry { get; }
    /// <summary>Where the post is.</summary>
    Vector3 PostPosition { get; }
    IEnumerable<Vector3> RoundPoints();
    IEnumerable<Vector3> HidingPlaces();
}

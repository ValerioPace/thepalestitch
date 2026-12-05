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
    /// <summary>The numbers of the conduct (speeds, rests, search), from the archetype.</summary>
    internal ArchetypeDef Def => Body.Archetype;
    public float SearchAt => Def.SearchAt;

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

    protected override float ForgetRate => CurrentKind == StateKind.Search ? Def.SearchForgetRate : 1f;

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
        {
            // CR-025: a quiet round calms him down, slowly.
            if (!PerceivedNow && !Awareness.Uneasy) Awareness.Settle(dt);
            Gaze.Glance(dt, Awareness.GlanceExponent, _hidingPlaces, Def.SearchRadius);
        }
    }

    protected override void Hear(NoiseEvent noise, float distance)
    {
        // A noise near the edge of hearing is a doubt; one close by is nearly a
        // certainty. Hearing never lowers suspicion and never raises the alarm.
        Awareness.Hear(distance, noise.Radius);
        Investigate(noise.Origin);
        LookAt(noise.Origin + Vector3.Up, Gaze.Profile.HearingHoldScale);
    }

    /// <summary>
    /// Go and look at <paramref name="where"/>; from the round, the
    /// investigation starts its own peak and unsettles him (CR-025).
    /// </summary>
    internal void Investigate(Vector3 where)
    {
        Interest = where;
        Investigating.Wait = Def.LookAroundTime;
        if (CurrentKind == StateKind.Patrol)
        {
            Awareness.Peak = Awareness.Suspicion;
            Awareness.OnInvestigationStarted();
        }
        SwitchTo(Investigating);
        Searching.Clear();
    }

    /// <summary>Queue the hiding places nearest to where it happened (D-08); false if there are none.</summary>
    internal bool BeginSearch()
    {
        if (!Searching.Plan(Interest, _hidingPlaces, Def.SearchRadius, Def.SearchPointsMax)) return false;
        Searching.Wait = Def.SearchSweep;
        SwitchTo(Searching);
        return true;
    }

    /// <summary>The investigation is over: a serious scare leaves him suspicious or hunting (CR-025).</summary>
    internal void EndInvestigation() => Awareness.OnInvestigationEnded(Def.SearchAt);

    /// <summary>Seconds of rest at a point of the round, at the current alert level.</summary>
    internal float PatrolWait => Def.WaitAtPoint * Awareness.WaitScale;

    /// <summary>Step of the round, at the current alert level.</summary>
    internal float PatrolSpeed => Def.PatrolSpeed * Awareness.SpeedScale;

    internal void BackToPatrol()
    {
        SwitchTo(Patrolling);
        Patrolling.Wait = PatrolWait;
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

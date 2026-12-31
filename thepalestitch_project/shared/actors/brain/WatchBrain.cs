using System.Collections.Generic;
using Godot;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;
using Ground = System.Numerics.Vector2;

namespace ThePaleStitch.Actors;

/// <summary>
/// The mind of a man of the watch: walks a round (or keeps a post), glances
/// about, goes to look at what he half-saw or heard, searches the hiding
/// places when something has really unsettled him, and raises the alarm.
/// His alert level shapes the round (CR-025, CR-026): calm or restless he
/// walks it as it is; suspicious he adds extra stops at the hiding places near
/// each point; hunting he leaves it and checks every hiding place in a cycle.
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
    internal HuntState Hunting;
    internal AlarmState Alarm;

    internal IWatchPost Post { get; private set; }
    internal Actor Self => Body;
    internal LocomotionComponent Legs => Locomotion;
    internal AwarenessComponent Mind => Awareness;
    internal PerceptionComponent Senses => Perception;

    // Reconnaissance (CR-026): built once at setup, read every step without allocating.
    private Ground[] _placesOnGround;
    private Ground[] _roundOnGround;
    private int[][] _extraCandidates;   // per point of the round: hiding places within reach, nearest first
    private int[] _extraStart;          // per point of the round: where the next visit begins (rotation)
    private bool _huntedLast;           // the last round walked was the hunt

    protected override State Setup()
    {
        Post = Body as IWatchPost;
        if (Post != null)
        {
            Round.AddRange(Post.RoundPoints());
            _hidingPlaces.AddRange(Post.HidingPlaces());
        }
        PlanReconnaissance();
        Patrolling = new PatrolState(this);
        Investigating = new InvestigateState(this);
        Searching = new SearchState(this);
        Hunting = new HuntState(this, _hidingPlaces.Count);
        Alarm = new AlarmState(this);
        return Patrolling;
    }

    /// <summary>The hiding places within <see cref="ExtraStopRadius"/> of each point of the round, nearest first (fixed for the attempt).</summary>
    private void PlanReconnaissance()
    {
        _placesOnGround = new Ground[_hidingPlaces.Count];
        for (int i = 0; i < _hidingPlaces.Count; i++) _placesOnGround[i] = OnGround(_hidingPlaces[i]);
        _roundOnGround = new Ground[Round.Count];
        _extraCandidates = new int[Round.Count][];
        _extraStart = new int[Round.Count];
        var near = new int[_hidingPlaces.Count];
        for (int p = 0; p < Round.Count; p++)
        {
            _roundOnGround[p] = OnGround(Round[p]);
            int n = ReconRules.NearestWithin(_placesOnGround, _roundOnGround[p], ExtraStopRadius, near);
            _extraCandidates[p] = new int[n];
            System.Array.Copy(near, _extraCandidates[p], n);
        }
    }

    private static Ground OnGround(Vector3 v) => new(v.X, v.Z);

    // ------------------------------------------------ effective numbers (D-22)

    /// <summary>Seconds of sweeping the lantern at a hiding place in this attempt: <c>SearchSweep</c> × <c>SweepScale</c>.</summary>
    public float SearchSweep => Def.SearchSweep * Body.Pace.SweepScale;

    /// <summary>Hiding places checked by a search in this attempt: <c>floor(SearchPointsMax × SearchPointsScale + 0.5)</c>.</summary>
    public int SearchPointsMax => ReconRules.ScaleCount(Def.SearchPointsMax, Body.Pace.SearchPointsScale);

    /// <summary>Reach of the extra stops around a point of the round in this attempt, metres: <c>ExtraStopRadius</c> × <c>ExtraStopRadiusScale</c>.</summary>
    public float ExtraStopRadius => Def.ExtraStopRadius * Body.Pace.ExtraStopRadiusScale;

    /// <summary>Extra stops per point of the round when suspicious, in this attempt (<c>ExtraStopsPerPoint</c>).</summary>
    public int ExtraStopsPerPoint => Body.Pace.ExtraStopsPerPoint;

    // ------------------------------------------------ what the scenarios read

    /// <summary>Index of the point of the round he is walking to or resting at.</summary>
    public int RoundPoint => Patrolling.Point;

    /// <summary>Times he has gone round the whole round.</summary>
    public int RoundLaps { get; private set; }

    /// <summary>Extra stops swept so far, in all.</summary>
    public int ExtraStops { get; private set; }

    /// <summary>Extra stops swept in the current lap of the round.</summary>
    public int ExtraStopsThisLap { get; private set; }

    /// <summary>Extra stops swept in the last complete lap of the round.</summary>
    public int ExtraStopsLastLap { get; private set; }

    /// <summary>Extra stops swept after the last rest at a point of the round (kept until the next rest ends).</summary>
    public int ExtraStopsAtPoint { get; private set; }

    /// <summary>The point of the round the last extra stop belonged to.</summary>
    public Vector3 LastExtraStopFrom { get; private set; }

    /// <summary>Hiding places swept so far, in a search, an extra stop or the hunt.</summary>
    public int HidingPlacesSwept { get; private set; }

    /// <summary>The last hiding place swept (valid once <see cref="HidingPlacesSwept"/> &gt; 0).</summary>
    public Vector3 LastHidingPlace { get; private set; }

    /// <summary>The hiding place he is heading to or sweeping now, if any.</summary>
    public Vector3? NextHidingPlace => Current switch
    {
        PatrolState patrol => patrol.Stop,
        SearchState search => search.Target,
        HuntState hunt => hunt.Target,
        _ => null,
    };

    /// <summary>Complete cycles of the hiding places while hunting.</summary>
    public int HuntLaps => Hunting.Laps;

    // ------------------------------------------------------------ the brain

    /// <summary>
    /// The news from his companions comes first (CR-034): what reached him
    /// before this step, never in it, so that the order of the actors does not
    /// matter (G8). Then the senses, as for any brain.
    /// </summary>
    protected override Percepts Perceive()
    {
        HearCompanions();
        return base.Perceive();
    }

    private void HearCompanions()
    {
        AlliesComponent allies = Body.Allies;
        if (allies == null) return;
        if (allies.TakeShout(out NoiseEvent shout)) AnswerShout(shout.Origin);
        // S3: one step per companion seen searching, never past suspicious.
        for (int seen = allies.SpotSearchingCompanions(); seen > 0; seen--) Awareness.SeeCompanion();
    }

    /// <summary>
    /// A companion shouted (S2): he goes to look at the point of the shout, not
    /// at the intruder he has not perceived; already hunting, he adds it to the
    /// hiding places to check, first. He turns towards it with the warning of
    /// any look (D-06), and the level goes at least to suspicious, last, so
    /// that the events of the investigation and the turn are counted as for
    /// any noise before it.
    /// </summary>
    private void AnswerShout(Vector3 where)
    {
        if (CurrentKind == StateKind.Hunt) Hunting.Call(where);
        else Investigate(where);
        LookAt(where + Vector3.Up, Gaze.Profile.HearingHoldScale);
        Awareness.HearShout();
    }

    protected override float ForgetRate => CurrentKind == StateKind.Search ? Def.SearchForgetRate : 1f;

    protected override void Decide(in Percepts p, float dt)
    {
        if (CurrentKind is StateKind.Investigate or StateKind.Search) Awareness.TrackPeak();
        if (p.Perceived && Awareness.Suspicion >= Awareness.InvestigateAt && CurrentKind is StateKind.Patrol or StateKind.Search or StateKind.Hunt)
            Investigate(Interest);
        if (Awareness.Alarming) RaiseAlarm(Alarm);
    }

    protected override void Idle(float dt)
    {
        if (CurrentKind is StateKind.Patrol or StateKind.Hunt)
        {
            // CR-026: the level chooses between the round and the hunt, at once.
            FollowLevel();
            // CR-025: a quiet round or hunt calms him down, slowly.
            if (!PerceivedNow && !Awareness.Uneasy) Awareness.Settle(dt);
            Gaze.Glance(dt, Awareness.GlanceExponent, _hidingPlaces, Def.SearchRadius);
        }
    }

    protected override void Hear(NoiseEvent noise, float distance)
    {
        // A noise near the edge of hearing is a doubt; one close by is nearly a
        // certainty. Hearing never lowers suspicion and never raises the alarm.
        Awareness.Hear(distance, noise.Radius);
        // M2.24: one goes to see, the other keeps the way out.
        bool covers = Def.CoversTheWay && Post?.CoverPoint is not null && Body.Allies != null && Body.Allies.CompanionNearer(noise.Origin);
        Investigate(covers ? Post.CoverPoint.Value : noise.Origin);
        LookAt(noise.Origin + Vector3.Up, Gaze.Profile.HearingHoldScale);
    }

    /// <summary>
    /// Go and look at <paramref name="where"/>; from the round or the hunt, the
    /// investigation starts its own peak and unsettles him (CR-025).
    /// </summary>
    internal void Investigate(Vector3 where)
    {
        Interest = where;
        Investigating.Wait = Def.LookAroundTime;
        if (CurrentKind is StateKind.Patrol or StateKind.Hunt)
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
        if (!Searching.Plan(Interest, _hidingPlaces, Def.SearchRadius, SearchPointsMax)) return false;
        Searching.Wait = SearchSweep;
        SwitchTo(Searching);
        return true;
    }

    /// <summary>The investigation is over: a serious scare leaves him suspicious or hunting (CR-025).</summary>
    internal void EndInvestigation() => Awareness.OnInvestigationEnded(Def.SearchAt);

    /// <summary>Seconds of rest at a point of the round, at the current alert level.</summary>
    internal float PatrolWait => Def.WaitAtPoint * Awareness.WaitScale;

    /// <summary>Step of the round and of the hunt, at the current alert level.</summary>
    internal float PatrolSpeed => Def.PatrolSpeed * Awareness.SpeedScale;

    /// <summary>
    /// He keeps a post instead of walking the round: the duty of his archetype
    /// is <see cref="GuardDuty.Post"/> (ORDINE M1.7, S1), or the instance forces
    /// it (<see cref="IWatchPost.Sentry"/>, which wins when true).
    /// </summary>
    public bool KeepsPost => Post != null && (Post.Sentry || Def.Duty == GuardDuty.Post);

    /// <summary>Hunting, and able to: a sentry keeps his post, and there must be hiding places to check.</summary>
    internal bool Hunts => Awareness.Level == AlertLevel.Hunting && !KeepsPost && _hidingPlaces.Count > 0;

    /// <summary>Suspicious (or above) with extra stops to make: the round is extended (CR-026).</summary>
    internal bool ExtendsRound => Awareness.Level >= AlertLevel.Suspicious && ExtraStopsPerPoint > 0;

    /// <summary>Back to the round after an investigation or a search: the hunt if hunting, otherwise the patrol.</summary>
    internal void BackToPatrol()
    {
        Awareness.Peak = 0f;
        Searching.Clear();
        EnterRound();
    }

    /// <summary>Round or hunt, whichever the level asks for; nothing when already there.</summary>
    private void FollowLevel()
    {
        if (Hunts != (CurrentKind == StateKind.Hunt)) EnterRound();
    }

    private void EnterRound()
    {
        if (Hunts)
        {
            _huntedLast = true;
            SwitchTo(Hunting);
            return;
        }
        // Down from the hunt: the round again, from its nearest point.
        if (_huntedLast && Round.Count > 0)
            Patrolling.ResumeAt(ReconRules.Nearest(_roundOnGround, OnGround(Body.GlobalPosition)));
        _huntedLast = false;
        SwitchTo(Patrolling);
        Patrolling.Resume();
    }

    // ---------------------------------------------------- extended round

    /// <summary>Extra stops to make now at point <paramref name="point"/> of the round (0 unless the round is extended).</summary>
    internal int PlanExtraStops(int point)
    {
        ExtraStopsAtPoint = 0;
        return ExtendsRound ? ReconRules.ExtraStops(ExtraStopsPerPoint, _extraCandidates[point].Length) : 0;
    }

    /// <summary>The next extra stop at point <paramref name="point"/>: the first hiding place not swept last time.</summary>
    internal Vector3 ExtraStop(int point)
    {
        int[] candidates = _extraCandidates[point];
        return _hidingPlaces[candidates[ReconRules.RotatedStop(_extraStart[point], 0, candidates.Length)]];
    }

    /// <summary>An extra stop at point <paramref name="point"/> is swept: the next visit begins after it.</summary>
    internal void ExtraStopSwept(int point)
    {
        Vector3 place = ExtraStop(point);
        _extraStart[point] = ReconRules.NextStart(_extraStart[point], 1, _extraCandidates[point].Length);
        ExtraStops++;
        ExtraStopsThisLap++;
        ExtraStopsAtPoint++;
        LastExtraStopFrom = Round[point];
        Swept(place);
    }

    /// <summary>He leaves a point of the round for the next one; <paramref name="lapDone"/> when the round starts again.</summary>
    internal void LeftPoint(bool lapDone)
    {
        if (!lapDone) return;
        RoundLaps++;
        ExtraStopsLastLap = ExtraStopsThisLap;
        ExtraStopsThisLap = 0;
    }

    /// <summary>The hunt cycle from where he stands: every hiding place, nearest first (CR-026).</summary>
    internal int PlanHunt(int[] order, bool[] used) =>
        Def.HuntsInOrder ? ReconRules.ListedCycle(_placesOnGround, order, Def.HuntTieMetres, Body.Random)
        : Def.HuntTieMetres > 0f
            ? ReconRules.HuntCycle(_placesOnGround, OnGround(Body.GlobalPosition), order, used, Def.HuntTieMetres, Body.Random)
            : ReconRules.HuntCycle(_placesOnGround, OnGround(Body.GlobalPosition), order, used);

    /// <summary>A hiding place has been swept, in a search, an extra stop or the hunt.</summary>
    internal void Swept(Vector3 place)
    {
        HidingPlacesSwept++;
        LastHidingPlace = place;
    }
}

/// <summary>The instance data of a watchman: where he walks and what he knows of the place.</summary>
public interface IWatchPost
{
    /// <summary>Forces a post instead of the round, whatever the duty of the archetype (scenarios).</summary>
    bool Sentry { get; }
    /// <summary>Where the post is.</summary>
    Vector3 PostPosition { get; }
    IEnumerable<Vector3> RoundPoints();
    IEnumerable<Vector3> HidingPlaces();
    /// <summary>Where he stands to keep the way out while a companion goes to a noise (M2.24); null if there is none.</summary>
    Vector3? CoverPoint { get; }
}

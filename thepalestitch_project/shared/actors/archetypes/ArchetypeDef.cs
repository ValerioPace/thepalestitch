using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Actors;

/// <summary>
/// A kind of actor as data (Architecture §13.5, decision D-17, guardrail G4):
/// its sense, awareness and gaze profiles, and the numbers of its conduct.
/// The actor in the scene says only which archetype it is and where it acts;
/// two identical guards share one archetype, a variant is a copy of the file.
/// </summary>
[GlobalClass]
public partial class ArchetypeDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public ArchetypeDef() => ResidentResources.Keep(this);

    [ExportGroup("Profiles")]
    [Export] public SenseProfile Senses { get; set; }
    [Export] public AwarenessProfile Awareness { get; set; }
    [Export] public GazeProfile Gaze { get; set; }
    /// <summary>
    /// Set only for an actor who sleeps (M2.8, <c>sleeper.tres</c>): then
    /// <see cref="Awareness"/> stays empty, and of the numbers below only those
    /// of a walk count (<see cref="InvestigateSpeed"/>, <see cref="LookAroundTime"/>,
    /// <see cref="StoreyTolerance"/> and the body's).
    /// </summary>
    [Export] public SleepProfile Sleep { get; set; }

    [ExportGroup("Conduct")]
    /// <summary>
    /// How he keeps watch (ORDINE M1.7, S1): walking the round, or standing at
    /// his post. A sentry is a watchman with <see cref="GuardDuty.Post"/>, no
    /// class of its own. The instance flag <c>Watchman.Sentry</c> still forces a
    /// post (scenarios) and wins when true.
    /// </summary>
    [Export] public GuardDuty Duty { get; set; }
    [Export] public float PatrolSpeed { get; set; }
    [Export] public float InvestigateSpeed { get; set; }
    /// <summary>Seconds of rest at each point of the round.</summary>
    [Export] public float WaitAtPoint { get; set; }
    /// <summary>Seconds of looking about once at the point of interest.</summary>
    [Export] public float LookAroundTime { get; set; }

    [ExportGroup("Search")]
    /// <summary>Peak suspicion of an investigation above which he goes on to search (CR-026).</summary>
    [Export] public float SearchAt { get; set; }
    [Export] public float SearchRadius { get; set; }
    [Export] public int SearchPointsMax { get; set; }
    /// <summary>Seconds of sweeping the lantern at each hiding place.</summary>
    [Export] public float SearchSweep { get; set; }
    /// <summary>Suspicion fades at this fraction of the normal rate while searching.</summary>
    [Export] public float SearchForgetRate { get; set; }
    /// <summary>
    /// Metres around a point of the round within which a suspicious guard makes
    /// his extra stops at the hiding places (CR-026); × <c>ExtraStopRadiusScale</c>.
    /// </summary>
    [Export] public float ExtraStopRadius { get; set; }
    /// <summary>
    /// Metres within which two hiding places count as equally near in the cycle
    /// of the hunt, the choice then left to his own generator (M2.5, revision 3:
    /// the guards of the trap, <c>trap_watchman.tres</c>, differ from seed to
    /// seed). 0, left out of every other archetype, keeps the fixed order.
    /// </summary>
    [Export] public float HuntTieMetres { get; set; }
    /// <summary>
    /// He hunts through the hiding places in the order the level lists them, and called away he goes on
    /// where he was (M2.24, the trap). False: from the nearest, anew each time.
    /// </summary>
    [Export] public bool HuntsInOrder { get; set; }
    /// <summary>
    /// Of two who hear the same noise the nearer goes straight to it and the other to
    /// his <see cref="IWatchPost.CoverPoint"/>, if the level gives him one: the way out (M2.24).
    /// </summary>
    [Export] public bool CoversTheWay { get; set; }
    /// <summary>
    /// Metres of height within which a place is on his storey (ORDINE M2.9, S2):
    /// he has reached a stop, a point of the round or the point of interest only
    /// when he stands within this height of it, and a search takes only the hiding
    /// places within it of where it happened. Half a storey (D-24).
    /// </summary>
    [Export] public float StoreyTolerance { get; set; }

    [ExportGroup("Body")]
    /// <summary>Smoothing of the turn towards the walking direction (Guide §5.3).</summary>
    [Export] public float TurnSmoothing { get; set; }
    /// <summary>The path is recomputed only when the goal moves more than this, metres (FIX-013).</summary>
    [Export] public float RetargetDistance { get; set; }
    /// <summary>
    /// He carries the lantern of his body scene (ORDINE M1.7, S1). False: the
    /// lantern is hidden at setup and lights nothing (the light sensor skips
    /// hidden lights); a sentry relies on the torches of his post.
    /// </summary>
    [Export] public bool CarriesLantern { get; set; }
    /// <summary>How far the lantern goes up while looking, metres (0 for an actor without one).</summary>
    [Export] public float LanternRaise { get; set; }
    [Export] public float LanternSmoothing { get; set; }

    [ExportGroup("Allies")]
    /// <summary>
    /// Who his companions are (CR-034, ORDINE M1.7 §4.3): the actors of the same
    /// faction hear each other's shouts, see each other search and ignore each
    /// other's footsteps (<c>AlertNetwork</c>). Never <see cref="Faction.Unset"/>.
    /// </summary>
    [Export] public Faction Faction { get; set; }
    /// <summary>
    /// How far his shout carries in open air, metres (CR-034, S2): he shouts when
    /// he enters the hunt or raises the alarm, a <c>Voice</c> noise damped by the
    /// walls like any other.
    /// </summary>
    [Export] public float ShoutRadius { get; set; }

    /// <summary>Everything wrong with this archetype; empty when it can be used.</summary>
    public List<string> Validate()
    {
        var errors = new List<string>();
        string owner = string.IsNullOrEmpty(ResourcePath) ? "archetype" : ResourcePath;
        if (Senses == null) errors.Add($"{owner}: Senses missing"); else Senses.Check(owner, errors);
        if (Gaze == null) errors.Add($"{owner}: Gaze missing"); else Gaze.Check(owner, errors);
        Archetypes.Positive(errors, owner, nameof(InvestigateSpeed), InvestigateSpeed);
        Archetypes.Positive(errors, owner, nameof(LookAroundTime), LookAroundTime);
        Archetypes.Positive(errors, owner, nameof(StoreyTolerance), StoreyTolerance);
        Archetypes.Positive(errors, owner, nameof(TurnSmoothing), TurnSmoothing);
        Archetypes.Between(errors, owner, nameof(RetargetDistance), RetargetDistance, 0f, 5f);
        if (Sleep != null)
        {
            Sleep.Check(owner, errors);
            if (Awareness != null) errors.Add($"{owner}: Awareness must be empty for a sleeper");
        }
        else CheckWatch(owner, errors);
        return errors;
    }

    /// <summary>The numbers of the men of the watch: awareness, duty, round, search, lantern, companions.</summary>
    private void CheckWatch(string owner, List<string> errors)
    {
        if (Awareness == null) errors.Add($"{owner}: Awareness missing"); else Awareness.Check(owner, errors);
        if (Duty is not (GuardDuty.Patrol or GuardDuty.Post)) errors.Add($"{owner}: {nameof(Duty)} must be Patrol or Post (is {Duty})");
        Archetypes.Positive(errors, owner, nameof(PatrolSpeed), PatrolSpeed);
        Archetypes.Between(errors, owner, nameof(WaitAtPoint), WaitAtPoint, 0f, 60f);
        if (Awareness != null)
        {
            Archetypes.Between(errors, owner, nameof(SearchAt), SearchAt, Awareness.InvestigateAt, 1f);
            // A scare that sends him hunting is at least one that makes him search (CR-025).
            Archetypes.Between(errors, owner, "Awareness.HuntAt", Awareness.HuntAt, SearchAt, 1f);
        }
        Archetypes.Positive(errors, owner, nameof(SearchRadius), SearchRadius);
        Archetypes.Between(errors, owner, nameof(SearchPointsMax), SearchPointsMax, 0f, 20f);
        Archetypes.Positive(errors, owner, nameof(SearchSweep), SearchSweep);
        Archetypes.Between(errors, owner, nameof(SearchForgetRate), SearchForgetRate, 0f, 1f);
        Archetypes.Between(errors, owner, nameof(ExtraStopRadius), ExtraStopRadius, 0.5f, 30f);
        Archetypes.Between(errors, owner, nameof(LanternRaise), LanternRaise, 0f, 1f);
        Archetypes.Between(errors, owner, nameof(HuntTieMetres), HuntTieMetres, 0f, 5f);
        if (!CarriesLantern && LanternRaise != 0f) errors.Add($"{owner}: {nameof(LanternRaise)} must be 0 without a lantern (is {LanternRaise})");
        Archetypes.Positive(errors, owner, nameof(LanternSmoothing), LanternSmoothing);
        if (Faction == Faction.Unset) errors.Add($"{owner}: {nameof(Faction)} must be set (is {Faction})");
        Archetypes.Between(errors, owner, nameof(ShoutRadius), ShoutRadius, 1f, 60f);
    }
}

/// <summary>
/// How an archetype keeps watch (ORDINE M1.7, S1). <see cref="Unset"/> is not a
/// duty: it is what a file without the value would read, and the validation
/// rejects it, so the duty always comes from the .tres (G4).
/// </summary>
public enum GuardDuty
{
    Unset = 0,
    /// <summary>Walks the round of the instance.</summary>
    Patrol = 1,
    /// <summary>Keeps the post where the instance stands; glances, investigates and searches near it, never hunts.</summary>
    Post = 2,
}

/// <summary>
/// The side an actor is on (CR-034, ORDINE M1.7 §4.3). <see cref="Unset"/> is
/// not a faction: it is what a file without the value would read, and the
/// validation rejects it, so the faction always comes from the .tres (G4).
/// </summary>
public enum Faction
{
    Unset = 0,
    /// <summary>The city watch: watchmen and sentries.</summary>
    Watch = 1,
}

/// <summary>Small checks shared by the archetype resources.</summary>
public static class Archetypes
{
    /// <summary>Folder of the archetype files (validated by the scenario <c>archetypes_are_valid</c>).</summary>
    public const string Folder = "res://shared/actors/archetypes";

    public static void Positive(List<string> errors, string owner, string name, float value)
    {
        if (!(value > 0f)) errors.Add($"{owner}: {name} must be > 0 (is {value})");
    }

    public static void Between(List<string> errors, string owner, string name, float value, float min, float max)
    {
        if (!(value >= min && value <= max)) errors.Add($"{owner}: {name} must be in [{min}, {max}] (is {value})");
    }
}

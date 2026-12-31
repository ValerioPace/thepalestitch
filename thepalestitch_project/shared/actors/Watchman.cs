using System.Collections.Generic;
using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Actors;

/// <summary>
/// A man of the watch with a lantern (CR-023, CR-024, CR-026, decision D-05).
/// Since M1.3 (CR-030) he is an <see cref="Actor"/>: what he can do is in his
/// components (Watchman.tscn: Perception, Awareness, Gaze, Locomotion,
/// LightCarrier, Mark), how he thinks is in his <see cref="WatchBrain"/>.
/// This class keeps only the instance data, where he acts (round, hiding
/// places, post), and a read-only view of his state for the HUD, the level
/// and the tools. The alarm is announced through <c>GameEvents.AlarmRaised</c>.
/// </summary>
public partial class Watchman : Actor, IWatchPost
{
    public const string Group = "guards";

    /// <summary>A Node3D whose Marker3D children are the round, walked in order.</summary>
    [Export] public NodePath PatrolPath;
    /// <summary>A Node3D whose Marker3D children are the hiding places worth checking (D-08).</summary>
    [Export] public NodePath SearchPath;
    /// <summary>Where he keeps the way out while a companion goes to a noise (M2.24, <c>CoversTheWay</c>); empty: nowhere.</summary>
    [Export] public NodePath CoverPath;
    /// <summary>
    /// Forces a post where placed instead of the round; still glances, investigates
    /// and searches. The usual way to make a sentry is the archetype
    /// (<c>Duty = Post</c>, <c>sentry.tres</c>): this flag wins when true.
    /// </summary>
    [Export] public bool Sentry { get; set; }

    /// <summary>
    /// Comes in already hunting (M2.5, the trap): at <c>_Ready</c> his awareness
    /// is roused to the hunt (<see cref="AwarenessComponent.Rouse"/>), and he
    /// checks the hiding places of <see cref="SearchPath"/> from the nearest,
    /// without knowing where the intruder is. Instance data, like <see cref="Sentry"/>.
    /// </summary>
    [Export] public bool StartsHunting { get; set; }

    public Vector3 PostPosition { get; private set; }

    /// <summary>His mind, for the scenarios and the overlay: reconnaissance numbers and counters (CR-026).</summary>
    public WatchBrain Watch => (WatchBrain)Brain;

    // ------------------------------------------------ view of his state

    /// <summary>0 = at ease, 1 = alarm.</summary>
    public float Suspicion => Awareness.Suspicion;
    public float LastSight => Awareness.LastSight;
    public Verdict LastVerdict => Awareness.LastVerdict;
    public Vector3 EyesPosition => Perception.Eyes;
    public StateKind Current => Brain.CurrentKind;
    public LookPhase Look => Gaze.Look;
    public Vector3 LookPoint => Gaze.LookPoint;
    public ViewZone[] PartZones => Perception.PartZones;
    public IReadOnlyList<Vector3> SearchPoints => Watch.HidingPlaces;
    public int Glances => Gaze.Glances;
    public float SearchAt => Watch.SearchAt;
    /// <summary>Keeps a post, by the duty of his archetype or by the instance flag (ORDINE M1.7, S1).</summary>
    public bool KeepsPost => Watch.KeepsPost;
    /// <summary>The alert level (D-07), forced or not.</summary>
    public AlertLevel AlertLevel => Awareness.Level;

    // ------------------------------------------------------- lifecycle

    public override void _Ready()
    {
        AddToGroup(Group);
        PostPosition = GlobalPosition;
        base._Ready();
        if (StartsHunting) Awareness.Rouse(AlertLevel.Hunting);
    }

    /// <summary>Makes him a sentry at <paramref name="post"/>, facing <paramref name="yaw"/> (levels, scenarios).</summary>
    public void PostAt(Vector3 post, float yaw)
    {
        Sentry = true;
        PostPosition = post;
        GlobalPosition = post;
        Rotation = new Vector3(0f, yaw, 0f);
        Velocity = Vector3.Zero;
        ResetPhysicsInterpolation();
    }

    public IEnumerable<Vector3> RoundPoints() => Children(PatrolPath);
    public IEnumerable<Vector3> HidingPlaces() => Children(SearchPath);

    public Vector3? CoverPoint => CoverPath is { IsEmpty: false } && GetNodeOrNull<Node3D>(CoverPath) is { } point ? point.GlobalPosition : null;

    private IEnumerable<Vector3> Children(NodePath path)
    {
        if (GetNodeOrNull(path) is not { } parent) yield break;
        foreach (Node child in parent.GetChildren())
            if (child is Node3D point) yield return point.GlobalPosition;
    }
}

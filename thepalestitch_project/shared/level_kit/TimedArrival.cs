using System;
using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Actors who come after a written time (M2.5, the trap; reinforcements and
/// alarms in the chapters). The level calls <see cref="Arrive"/> with the
/// difficulty's <c>ScriptedGraceScale</c>; from then on the clock runs in the
/// physics step: <see cref="WarnBefore"/> seconds before the arrival it raises
/// <see cref="Warned"/>, at <c>Seconds × scale</c> it instantiates
/// <see cref="Arrivals"/> as its own child and raises <see cref="Arrived"/>
/// (times in <see cref="ArrivalRules"/>). Once per attempt.
///
/// The actors exist only from then on: before, the scene holds none of them,
/// so nothing before the call can change. The names of the nodes in
/// <see cref="Arrivals"/> are fixed, so their random generators
/// (<c>RunSeed.For(Name)</c>) are stable (G8). It knows no actor (G5): whatever
/// the scene holds, it only adds it. Declare its <c>process_physics_priority</c>
/// in the level scene. No pool (Architecture §13.11, rule 6).
/// </summary>
[GlobalClass]
public partial class TimedArrival : Node3D
{
    /// <summary>The scene instantiated on arrival, as a child of this node.</summary>
    [Export] public PackedScene Arrivals;

    /// <summary>Written seconds from the call to the arrival, before the difficulty's scale.</summary>
    [Export] public float Seconds;

    /// <summary>Seconds before the arrival at which <see cref="Warned"/> is raised.</summary>
    [Export] public float WarnBefore;

    /// <summary>Raised once, <see cref="WarnBefore"/> seconds before the arrival.</summary>
    public event Action Warned;

    /// <summary>Raised once, in the step the arrivals are added to the scene.</summary>
    public event Action<Node> Arrived;

    /// <summary>True once <see cref="Arrive"/> has been called in this attempt.</summary>
    public bool Called { get; private set; }

    /// <summary>True once the arrivals are in the scene.</summary>
    public bool HasArrived { get; private set; }

    /// <summary>True once the warning has been raised.</summary>
    public bool HasWarned { get; private set; }

    /// <summary>Seconds of play since <see cref="Arrive"/>, summed in the physics step.</summary>
    public float Elapsed { get; private set; }

    /// <summary>Seconds from the call to the warning in this attempt.</summary>
    public float WarnAt { get; private set; }

    /// <summary>Seconds from the call to the arrival in this attempt.</summary>
    public float ArriveAt { get; private set; }

    /// <summary>The instance of <see cref="Arrivals"/>, once arrived.</summary>
    public Node Instance { get; private set; }

    public override void _Ready() => SetPhysicsProcess(false);

    /// <summary>
    /// Starts the clock, scaled by <paramref name="scale"/> (the difficulty's
    /// <c>ScriptedGraceScale</c>). A second call does nothing.
    /// </summary>
    public void Arrive(float scale)
    {
        if (Called) return;
        Called = true;
        Elapsed = 0f;
        ArriveAt = ArrivalRules.ArriveAt(Seconds, scale);
        WarnAt = ArrivalRules.WarnAt(Seconds, scale, WarnBefore);
        SetPhysicsProcess(true);
    }

    public override void _PhysicsProcess(double delta)
    {
        Elapsed += (float)delta;
        if (!HasWarned && ArrivalRules.Due(Elapsed, WarnAt))
        {
            HasWarned = true;
            Warned?.Invoke();
        }
        if (HasArrived || !ArrivalRules.Due(Elapsed, ArriveAt)) return;
        HasArrived = true;
        SetPhysicsProcess(false);
        if (Arrivals != null)
        {
            Instance = Arrivals.Instantiate();
            AddChild(Instance);
        }
        else GD.PushError($"{Name}: no Arrivals scene");
        Arrived?.Invoke(Instance);
    }
}

using System;
using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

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
///
/// With <see cref="StaggerMax"/> above 0 (M2.5, revision 3) each direct child
/// of the arrivals comes in on its own, 0 to <see cref="StaggerMax"/> seconds
/// after the arrival, the delay drawn from <c>RunSeed.For(name + ".Entry")</c>:
/// it changes with the seed of the attempt and is the same for the same seed (G8).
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

    /// <summary>Most seconds a child of the arrivals may come in after the arrival; 0 = all together.</summary>
    [Export] public float StaggerMax;

    /// <summary>Raised once, <see cref="WarnBefore"/> seconds before the arrival.</summary>
    public event Action Warned;

    /// <summary>Raised once, in the step the arrivals are added to the scene.</summary>
    public event Action<Node> Arrived;

    /// <summary>Raised for each child of the arrivals as it comes into the scene (at the arrival or after its delay).</summary>
    public event Action<Node> Entered;

    private readonly List<(float At, Node Child)> _pending = new();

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
        if (HasArrived)
        {
            EnterDue();
            return;
        }
        if (!ArrivalRules.Due(Elapsed, ArriveAt)) return;
        HasArrived = true;
        var now = new List<Node>();
        if (Arrivals != null)
        {
            Instance = Arrivals.Instantiate();
            foreach (Node child in Instance.GetChildren())
            {
                float delay = StaggerMax > 0f ? ArrivalRules.Stagger(RunSeed.For($"{child.Name}.Entry").NextDouble(), StaggerMax) : 0f;
                if (delay <= 0f) now.Add(child);
                else _pending.Add((ArriveAt + delay, child));
            }
            foreach (var (_, child) in _pending)
            {
                // Its owner is the arrivals' root: unset it, or re-adding it later leaves the owner inconsistent.
                child.Owner = null;
                Instance.RemoveChild(child);
            }
            AddChild(Instance);
        }
        else GD.PushError($"{Name}: no Arrivals scene");
        Arrived?.Invoke(Instance);
        foreach (Node child in now) Entered?.Invoke(child);
        if (_pending.Count == 0) SetPhysicsProcess(false);
    }

    /// <summary>Adds the delayed children whose time has come, in their order in the arrivals scene.</summary>
    private void EnterDue()
    {
        for (int i = 0; i < _pending.Count; i++)
        {
            if (!ArrivalRules.Due(Elapsed, _pending[i].At)) continue;
            Node child = _pending[i].Child;
            _pending.RemoveAt(i--);
            Instance.AddChild(child);
            Entered?.Invoke(child);
        }
        if (_pending.Count == 0) SetPhysicsProcess(false);
    }

    public override void _ExitTree()
    {
        // Children never added are not in the tree: free them with the arrival.
        foreach (var (_, child) in _pending) child.Free();
        _pending.Clear();
    }
}

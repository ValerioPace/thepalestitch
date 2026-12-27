using System;
using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Actors;

/// <summary>
/// A body that perceives and acts (Architecture §13.3, decision D-16). The
/// capabilities are child nodes, one responsibility each (<see cref="IActorComponent"/>):
/// senses, awareness, gaze, locomotion, lantern, mark. The way of thinking is
/// a <see cref="Brain"/>, also a child.
///
/// The components have no process callbacks of their own: the actor drives
/// them in a fixed order every physics step (brain, then movement, then what
/// the player sees). A fixed order is what keeps a run a pure function of its
/// seed (guardrail G8) and the golden runs identical through refactors (G2).
/// </summary>
public abstract partial class Actor : CharacterBody3D
{
    private readonly List<IActorComponent> _components = new();
    private readonly List<IActorPresenter> _presenters = new();
    private Random _random;
    private float _reportedSuspicion;
    private AlertLevel _reportedLevel = AlertLevel.Calm;

    /// <summary>What kind of actor this is: all its numbers (D-17). Set in the scene of the body.</summary>
    [Export] public ArchetypeDef Archetype { get; set; }

    /// <summary>The way of thinking of this actor.</summary>
    public Brain Brain { get; private set; }

    public PerceptionComponent Perception { get; private set; }
    public AwarenessComponent Awareness { get; private set; }
    public GazeComponent Gaze { get; private set; }
    public LocomotionComponent Locomotion { get; private set; }
    /// <summary>His place in the alert network of his faction (CR-034); null for an actor without companions.</summary>
    public AlliesComponent Allies { get; private set; }

    /// <summary>
    /// The effective difficulty factors of this attempt (D-22, Architecture §13.5):
    /// the active <see cref="DifficultyDef"/> resolved at the progression of the
    /// game, once, when the brain is set up. Immutable for the whole attempt:
    /// every component reads its multipliers here, and a change of difficulty or
    /// progression takes effect from the next attempt.
    /// </summary>
    public DifficultyFactors Pace { get; private set; }

    /// <summary>Whether noises reach him at all (M2.8: a sleeper outside her hour hears nothing).</summary>
    public virtual bool Attentive => true;

    /// <summary>This actor's generator, derived from the run seed and its name (D-10, ADR-016).</summary>
    public Random Random => _random ??= RunSeed.For(Name);

    /// <summary>First component of type <typeparamref name="T"/>, or null.</summary>
    public T Get<T>() where T : class
    {
        foreach (IActorComponent component in _components)
            if (component is T found) return found;
        return null;
    }

    public override void _Ready()
    {
        if (Archetype == null) throw new InvalidOperationException($"{Name}: an actor needs an Archetype.");
        foreach (string error in Archetype.Validate()) GD.PushError($"{Name}: {error}");

        foreach (Node child in GetChildren())
        {
            if (child is IActorComponent component) _components.Add(component);
            if (child is IActorPresenter presenter) _presenters.Add(presenter);
        }
        Brain = Get<Brain>() ?? throw new InvalidOperationException($"{Name}: an actor needs a Brain child.");
        Perception = Get<PerceptionComponent>();
        Awareness = Get<AwarenessComponent>();
        Gaze = Get<GazeComponent>();
        Locomotion = Get<LocomotionComponent>();
        Allies = Get<AlliesComponent>();

        // The brain is attached last: it may rely on every other component.
        foreach (IActorComponent component in _components)
            if (component != Brain) component.Attach(this);
        Brain.Attach(this);
    }

    /// <summary>Fix <see cref="Pace"/> for this attempt; called once by <see cref="Brain.Attach"/> before its setup.</summary>
    internal void ResolvePace()
    {
        GameState state = GameState.Instance;
        if (state?.Difficulty == null) throw new InvalidOperationException($"{Name}: no difficulty profile (GameState.Difficulty).");
        Pace = state.Difficulty.Resolve(state.Progression);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector3 move = Brain.Tick(dt);
        Locomotion.Apply(move, dt);
        foreach (IActorPresenter presenter in _presenters) presenter.Present(dt);
        // CR-034: a shout when the step has just led into the hunt or the alarm.
        // The companions use it on their next step, whatever the order of the actors (G8).
        Allies?.AfterStep();

        if (Awareness != null && Awareness.Suspicion != _reportedSuspicion)
        {
            _reportedSuspicion = Awareness.Suspicion;
            GameEvents.Suspicion(this, _reportedSuspicion);
        }

        // Only at a change of level (CR-025): a value for listeners, never a decision (G2).
        if (Awareness != null && Awareness.Level != _reportedLevel)
        {
            _reportedLevel = Awareness.Level;
            GameEvents.AlertLevel(this, _reportedLevel);
        }
    }

    public override void _ExitTree() => GameEvents.Left(this);

    /// <summary>Called once by the brain when the actor raises the alarm: the level and the HUD learn it from <see cref="GameEvents"/>.</summary>
    protected internal virtual void OnAlarm() => GameEvents.Alarm(this);
}

/// <summary>A capability of an <see cref="Actor"/>: a child node with one responsibility.</summary>
public interface IActorComponent
{
    /// <summary>Called once from the actor's _Ready, after every child is in the tree.</summary>
    void Attach(Actor actor);
}

/// <summary>A component that shows the actor's state to the player, after the actor has moved.</summary>
public interface IActorPresenter
{
    void Present(float dt);
}

/// <summary>Geometry on the ground plane, shared by the components.</summary>
public static class Planar
{
    public static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);

    /// <summary>Yaw that makes a node look along the horizontal direction (−Z is forward).</summary>
    public static float Yaw(Vector3 direction) => Mathf.Atan2(-direction.X, -direction.Z);
}

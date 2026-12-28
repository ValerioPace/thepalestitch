using Godot;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Actors;

/// <summary>What an actor is doing, for whoever needs a name for it (HUD, overlay, tests).</summary>
public enum StateKind
{
    Patrol,
    Investigate,
    /// <summary>Unsettled after an investigation: checks the hiding places nearby (CR-026, first part).</summary>
    Search,
    Alert,
    /// <summary>Hunting (alert level, CR-025): instead of the round, checks every hiding place in a cycle (CR-026).</summary>
    Hunt,
    /// <summary>Sound asleep (M2.8): no eyes, only ears.</summary>
    Asleep,
    /// <summary>Asleep, disturbed by a noise: the next one may wake her.</summary>
    Restless,
    /// <summary>Awake, sitting up: the candle is not lit yet.</summary>
    Waking,
    /// <summary>On the way back to bed.</summary>
    Return,
}

/// <summary>
/// A state of a brain (Architecture §13.4): a class with its own data, reused
/// across archetypes. <see cref="Tick"/> returns the horizontal velocity wanted.
/// </summary>
public abstract class State
{
    public abstract StateKind Kind { get; }
    public virtual void Enter() { }
    public abstract Vector3 Tick(float dt);
    public virtual void Exit() { }
    public override string ToString() => Kind.ToString();
}

/// <summary>
/// The way of thinking of an actor (Architecture §13.4, decision D-16). The
/// skeleton of the reasoning is fixed and the same for every actor that is
/// never stupid (guardrail G3); archetypes vary the steps:
/// <list type="number">
///   <item><see cref="Perceive"/>: the senses report (<see cref="Percepts"/>);</item>
///   <item><see cref="Appraise"/>: how worrying is it, and where to look;</item>
///   <item><see cref="Decide"/>: the archetype chooses what to do (the main variation point);</item>
///   <item><see cref="Idle"/>: what an unworried mind does by itself (glances);</item>
///   <item><see cref="Act"/>: the gaze or the current state acts.</item>
/// </list>
/// Before them the awareness passes the step's time (the time part of the
/// alert, CR-025). The order of these steps is part of the contract of the
/// golden runs (G2).
/// </summary>
public abstract partial class Brain : Node, IActorComponent
{
    protected Actor Body { get; private set; }
    protected PerceptionComponent Perception { get; private set; }
    /// <summary>Null for an actor without alert levels (a sleeper, M2.8).</summary>
    protected AwarenessComponent Awareness { get; private set; }
    protected GazeComponent Gaze { get; private set; }
    protected LocomotionComponent Locomotion { get; private set; }

    public State Current { get; private set; }
    public StateKind CurrentKind => Current.Kind;
    public bool Alarmed => Current?.Kind == StateKind.Alert;

    /// <summary>Something troubles him that his suspicion does not say (M2.8, a disturbed sleep): the <c>?</c> shows.</summary>
    public virtual bool Doubtful => false;

    /// <summary>Where the last thing worth a look happened.</summary>
    public Vector3 Interest { get; protected set; }

    public void Attach(Actor actor)
    {
        Body = actor;
        Perception = actor.Perception;
        Awareness = actor.Awareness;
        Gaze = actor.Gaze;
        Locomotion = actor.Locomotion;
        Perception.Heard += (noise, distance) => Hear(noise, distance);
        // One resolution of the difficulty per attempt (D-22): before the
        // states are built, so that every one of them sees the same pace.
        actor.ResolvePace();
        Current = Setup();
    }

    /// <summary>Build the states and return the first one.</summary>
    protected abstract State Setup();

    /// <summary>Anything at all came to the senses in this step (false when there is no one to perceive).</summary>
    protected bool PerceivedNow { get; private set; }

    /// <summary>One physics step of thought. Not virtual: the order is the contract.</summary>
    public Vector3 Tick(float dt)
    {
        Perception.Acquire();
        // CR-025: time in the level counts before anything is perceived, so
        // that the whole step sees the same time part. No randomness here.
        Awareness?.PassTime(dt);
        Gaze.Prime(Awareness?.GlanceExponent ?? 0);

        if (!Alarmed)
        {
            Percepts p = Perceive();
            PerceivedNow = p.Valid && p.Perceived;
            if (p.Valid)
            {
                Appraise(p, dt);
                Decide(p, dt);
            }
            Idle(dt);
        }
        return Act(dt);
    }

    protected virtual Percepts Perceive() => Perception.Sense();

    /// <summary>
    /// The appraisal of a wary human (D-05, CR-024): focal sight, periphery,
    /// presence, bump, then forgetting. Each thing perceived updates the
    /// suspicion and draws a sharp look towards it.
    /// </summary>
    protected virtual void Appraise(in Percepts p, float dt)
    {
        float before = Awareness.Suspicion;
        Awareness.See(p, dt);
        if (p.Verdict != Verdict.Nothing)
        {
            Interest = p.TargetPosition;
            if (p.Verdict == Verdict.LitLimb && before < PerceptionRules.StrongSuspicion)
                LookAt(p.BestPoint);   // he stops and stares: is it a man or a glint?
        }

        if (p.Peripheral)
        {
            Awareness.CatchPeripheral();
            Interest = p.TargetPosition;
            LookAt(p.PeripheralPoint);
        }

        if (p.Felt)
        {
            Awareness.FeelPresence(p.FlatDistance, p.PresenceRadius, dt);
            Interest = p.TargetPosition;
            LookAt(p.TargetChest);
        }

        if (p.Bumped)
        {
            Awareness.Bump(dt);
            Interest = p.TargetPosition;
            LookAt(p.TargetChest);
        }

        if (!p.Perceived) Awareness.Fade(ForgetRate, dt);
    }

    /// <summary>How fast suspicion fades in the current state (1 = normal).</summary>
    protected virtual float ForgetRate => 1f;

    /// <summary>Choose what to do after the appraisal.</summary>
    protected abstract void Decide(in Percepts p, float dt);

    protected virtual void Idle(float dt) { }

    /// <summary>A look in progress wins over walking; in alarm the state alone acts.</summary>
    protected virtual Vector3 Act(float dt) =>
        Gaze.Busy && !Alarmed ? Gaze.Update(dt) : Current.Tick(dt);

    /// <summary>A noise reached the ears (event from <see cref="PerceptionComponent.Heard"/>).</summary>
    protected abstract void Hear(NoiseEvent noise, float distance);

    /// <summary>A sharp look caused by something perceived; one that begins unsettles the actor (CR-025).</summary>
    protected void LookAt(Vector3 point, float holdScale = 1f)
    {
        if (Alarmed) return;
        if (Gaze.React(point, Gaze.Profile.LookHold * holdScale)) Awareness?.OnGlimpse();
    }

    protected void SwitchTo(State next)
    {
        if (next == Current) return;
        Current?.Exit();
        Current = next;
        next.Enter();
    }

    /// <summary>Into the alarm: no more looks, the actor tells whoever listens.</summary>
    protected void RaiseAlarm(State alarm)
    {
        SwitchTo(alarm);
        Gaze.Cancel();
        Body.OnAlarm();
    }
}

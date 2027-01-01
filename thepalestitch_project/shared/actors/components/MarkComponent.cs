using Godot;

namespace ThePaleStitch.Actors;

/// <summary>
/// The sign above the head: nothing, an ochre <c>?</c> during the warning or
/// when uneasy, a red <c>!</c> in alarm. Lives on the actor's <c>Mark</c> label.
/// </summary>
public partial class MarkComponent : Label3D, IActorComponent, IActorPresenter
{
    private static readonly Color Alarm = new("b3261e");
    private static readonly Color Warning = new("d9a441");
    private static readonly Color Calm = new("d9d2c0");

    private Actor _actor;

    /// <summary>Scene group of the signs: what is drawn of a house decides whether they show (M2.23).</summary>
    public const string SignGroup = "actor_sign";

    public void Attach(Actor actor)
    {
        _actor = actor;
        AddToGroup(SignGroup);
    }

    public void Present(float dt)
    {
        bool alarm = _actor.Brain.Alarmed;
        bool warning = _actor.Gaze.Look == LookPhase.Warning || _actor.Brain.Doubtful;
        bool uneasy = _actor.Awareness != null && _actor.Awareness.Suspicion > _actor.Archetype.Awareness.UneasyAt;
        Text = alarm ? "!" : warning || uneasy ? "?" : "";
        Modulate = alarm ? Alarm : warning ? Warning : Calm;
    }

    /// <summary>The red <c>!</c> without an alarm: a scream of the level's script that changes nothing (M2.8, the trap).</summary>
    public void Scream()
    {
        Text = "!";
        Modulate = Alarm;
    }

    /// <summary>The sign of a scream goes out, for who is not presented any more (M2.23).</summary>
    public void Clear() => Text = "";
}

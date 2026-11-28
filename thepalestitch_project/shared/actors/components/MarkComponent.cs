using Godot;

namespace ThePaleStitch.Actors;

/// <summary>
/// The sign above the head: nothing, an ochre <c>?</c> during the warning or
/// when uneasy, a red <c>!</c> in alarm. Lives on the actor's <c>Mark</c> label.
/// </summary>
public partial class MarkComponent : Label3D, IActorComponent, IActorPresenter
{
    /// <summary>Suspicion above which the <c>?</c> shows.</summary>
    [Export] public float UneasyAt = 0.25f;

    private static readonly Color Alarm = new("b3261e");
    private static readonly Color Warning = new("d9a441");
    private static readonly Color Calm = new("d9d2c0");

    private Actor _actor;

    public void Attach(Actor actor) => _actor = actor;

    public void Present(float dt)
    {
        bool alarm = _actor.Brain.Alarmed;
        bool warning = _actor.Gaze.Look == LookPhase.Warning;
        Text = alarm ? "!" : warning || _actor.Awareness.Suspicion > UneasyAt ? "?" : "";
        Modulate = alarm ? Alarm : warning ? Warning : Calm;
    }
}

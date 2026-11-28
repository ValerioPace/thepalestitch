using Godot;

namespace ThePaleStitch.Actors;

/// <summary>
/// The lantern (a light in the <c>stealth_light</c> group, so it lights the
/// player for real). It goes up during the warning and the look: the tell the
/// player can read (D-06). Optional: an actor without a <c>Lantern</c> child
/// simply carries no light.
/// </summary>
public partial class LightCarrierComponent : Node, IActorComponent, IActorPresenter
{
    /// <summary>How far the lantern is raised while looking, metres.</summary>
    [Export] public float RaiseBy = 0.35f;
    [Export] public float RaiseSmoothing = 14f;

    private Actor _actor;
    private Node3D _lantern;
    private float _restY;

    public void Attach(Actor actor)
    {
        _actor = actor;
        _lantern = actor.GetNodeOrNull<Node3D>("Lantern");
        _restY = _lantern?.Position.Y ?? 0f;
    }

    public void Present(float dt)
    {
        if (_lantern == null) return;
        float target = _restY + (_actor.Gaze.Busy ? RaiseBy : 0f);
        Vector3 position = _lantern.Position;
        position.Y = Mathf.Lerp(position.Y, target, 1f - Mathf.Exp(-RaiseSmoothing * dt));
        _lantern.Position = position;
    }
}

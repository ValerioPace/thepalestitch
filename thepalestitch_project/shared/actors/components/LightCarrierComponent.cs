using Godot;

namespace ThePaleStitch.Actors;

/// <summary>
/// The lantern (a light in the <c>stealth_light</c> group, so it lights the
/// player for real). It goes up during the warning and the look: the tell the
/// player can read (D-06). Optional: an actor without a <c>Lantern</c> child
/// simply carries no light, and neither does one whose archetype says
/// <c>CarriesLantern = false</c>: the lantern is hidden once, at setup.
/// </summary>
public partial class LightCarrierComponent : Node, IActorComponent, IActorPresenter
{
    private Actor _actor;
    private Node3D _lantern;
    private float _restY;

    public void Attach(Actor actor)
    {
        _actor = actor;
        _lantern = actor.GetNodeOrNull<Node3D>("Lantern");
        if (_lantern != null && !actor.Archetype.CarriesLantern)
        {
            _lantern.Visible = false;
            _lantern = null;
        }
        _restY = _lantern?.Position.Y ?? 0f;
    }

    public void Present(float dt)
    {
        if (_lantern == null) return;
        float target = _restY + (_actor.Gaze.Busy ? _actor.Archetype.LanternRaise : 0f);
        Vector3 position = _lantern.Position;
        position.Y = Mathf.Lerp(position.Y, target, 1f - Mathf.Exp(-_actor.Archetype.LanternSmoothing * dt));
        _lantern.Position = position;
    }
}

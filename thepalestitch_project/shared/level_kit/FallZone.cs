using System;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The fall from the roofs (M2.7, CR-050): when an <see cref="IRoofWalker"/>
/// enters the area it raises <see cref="Fallen"/>, once per attempt. It knows
/// neither the player nor the attempt: the level listens and calls
/// <see cref="LevelAttempt.Fail"/>.
///
/// The entry is noted when the physics engine reports it and the event is
/// raised in the next <c>_PhysicsProcess</c> of the zone, the same physics
/// frame (area signals come before the physics step, G8), as
/// <see cref="TutorialTrigger"/> does. Like it, it sits on the interactables
/// layer, its mask is the player layer, and it is not monitorable.
/// </summary>
[GlobalClass]
public partial class FallZone : Area3D
{
    /// <summary>Raised once, with the body that fell.</summary>
    public event Action<Node3D> Fallen;

    /// <summary>
    /// Whoever goes down through the zone without falling (M2.15: on the gutter,
    /// held by a <see cref="SlideDescent"/>); null = nobody. The level sets it
    /// when he takes hold and clears it when he is down.
    /// </summary>
    public Node3D Spared { get; set; }

    /// <summary>True once <see cref="Fallen"/> has been raised.</summary>
    public bool Fired { get; private set; }

    private Node3D _entered;

    public override void _EnterTree()
    {
        CollisionLayer = PhysicsLayers.Interactables;
        CollisionMask = PhysicsLayers.Player;
        Monitoring = true;
        Monitorable = false;
        BodyEntered += OnBodyEntered;
    }

    public override void _Ready() => SetPhysicsProcess(false);

    public override void _ExitTree() => BodyEntered -= OnBodyEntered;

    private void OnBodyEntered(Node3D body)
    {
        if (Fired || _entered != null || body == Spared || body is not IRoofWalker) return;
        _entered = body;
        SetPhysicsProcess(true);
    }

    public override void _PhysicsProcess(double delta)
    {
        Fired = true;
        SetPhysicsProcess(false);
        Node3D body = _entered;
        _entered = null;
        Fallen?.Invoke(body);
    }
}

using System;
using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The leaf of a door that blocks the way until it is opened (M2.4, CR-014):
/// a static body on the world layer whose colliders are switched off when it
/// opens. It makes no noise (the sound of doors is M2.10's). The look of the
/// leaf is a node of the visual scene (ADR-021), hidden when the door opens:
/// M2.3 will turn it instead. An <see cref="InteriorOpening"/> reads it as an
/// <see cref="IDoor"/>.
///
/// The navigation mesh is baked once, with the doors shut (FIX-020): a door
/// lets the actors through by a <see cref="NavigationLink3D"/> across its
/// opening (<see cref="LinkPath"/>), off while the door is shut and switched
/// on when it opens.
/// </summary>
[GlobalClass]
public partial class DoorLeaf : StaticBody3D, IDoor
{
    /// <summary>The node of the visual scene that draws this leaf (same name, ADR-021); empty = none.</summary>
    [Export] public NodePath VisualPath;

    /// <summary>The navigation link across the opening (FIX-020); empty = none. Off while shut, on once open.</summary>
    [Export] public NodePath LinkPath;

    /// <summary>True once the door is open.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Raised once, when the door opens.</summary>
    public event Action Opened;

    public override void _Ready() => SetLink(IsOpen);

    /// <summary>
    /// Opens the door: its colliders stop blocking from the next physics step
    /// (switched off deferred, so it is safe inside a physics callback), and its
    /// look is hidden, and its navigation link is switched on. A second call does nothing.
    /// </summary>
    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        foreach (Node child in GetChildren())
            if (child is CollisionShape3D shape) shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        if (VisualPath != null && !VisualPath.IsEmpty && GetNodeOrNull<Node3D>(VisualPath) is { } look) look.Visible = false;
        SetLink(true);
        Opened?.Invoke();
    }

    /// <summary>Switches the navigation link of the opening, if there is one.</summary>
    private void SetLink(bool on)
    {
        if (LinkPath != null && !LinkPath.IsEmpty && GetNodeOrNull<NavigationLink3D>(LinkPath) is { } link) link.Enabled = on;
    }
}

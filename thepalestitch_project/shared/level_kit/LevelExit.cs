using System;
using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The way out of a level (M2.4, CR-014): using it raises <see cref="Used"/>,
/// and the level decides what happens (the prologue ends at the dormer).
/// </summary>
[GlobalClass]
public partial class LevelExit : Interactable
{
    /// <summary>Raised when someone uses the exit, with who.</summary>
    public event Action<Node3D> Used;

    public override void _EnterTree() => Interacted += OnInteracted;

    public override void _ExitTree() => Interacted -= OnInteracted;

    private void OnInteracted(Node3D who) => Used?.Invoke(who);
}

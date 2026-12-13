using System;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A keyhole to look through (M2.4, Design n. 4 §3 D): using it cuts to a
/// camera of the game scene behind the lock; <c>toggle_view</c> (V) or
/// <c>move_back</c> (S) cut back. Only a look: it changes nothing in the game
/// (no time taken, no noise). The cut is instant (D-35); the transition is
/// M2.2's. The level locks the controls and shows the vignette on
/// <see cref="Started"/>, and gives them back on <see cref="Ended"/>.
/// </summary>
[GlobalClass]
public partial class PeepHole : Interactable
{
    /// <summary>The Camera3D behind the lock.</summary>
    [Export] public NodePath ViewPath;

    /// <summary>True while someone looks through.</summary>
    public bool Looking { get; private set; }

    /// <summary>The look starts.</summary>
    public event Action Started;
    /// <summary>The look ends.</summary>
    public event Action Ended;

    private Camera3D _previous;

    public override void _EnterTree() => Interacted += OnInteracted;

    public override void _ExitTree() => Interacted -= OnInteracted;

    private void OnInteracted(Node3D who) => Begin();

    /// <summary>Starts looking (nothing if already looking or without a camera).</summary>
    public void Begin()
    {
        if (Looking || GetNodeOrNull<Camera3D>(ViewPath) is not { } view) return;
        _previous = GetViewport().GetCamera3D();
        view.MakeCurrent();
        Looking = true;
        Started?.Invoke();
    }

    /// <summary>Stops looking and gives the view back to the camera that had it.</summary>
    public void End()
    {
        if (!Looking) return;
        Looking = false;
        if (_previous != null && IsInstanceValid(_previous)) _previous.MakeCurrent();
        _previous = null;
        Ended?.Invoke();
    }

    /// <summary>The keys that close the look are read in the physics step, like the lock's (FIX-007).</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (!Looking) return;
        if (Input.IsActionJustPressed(InputActions.ToggleView) || Input.IsActionJustPressed(InputActions.MoveBack))
            End();
    }
}

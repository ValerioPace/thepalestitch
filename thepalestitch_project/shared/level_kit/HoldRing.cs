using System;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// An iron ring in the wall to hold on to (M2.16, Design n. 9 §4): used, it is
/// held as long as the interact action is, and let go with it. It knows no
/// player and no water: the level listens, stops the legs and tells the flood.
/// It advances in <c>_PhysicsProcess</c> (G8) and only while it is held.
/// </summary>
[GlobalClass]
public partial class HoldRing : Interactable
{
    /// <summary>A hand is on it.</summary>
    public event Action Grabbed;
    /// <summary>Let go.</summary>
    public event Action LetGo;

    /// <summary>True while the action is held on this ring.</summary>
    public bool Held { get; private set; }

    public override void _EnterTree() => Interacted += OnInteracted;

    public override void _ExitTree() => Interacted -= OnInteracted;

    public override void _Ready() => SetPhysicsProcess(false);

    private void OnInteracted(Node3D who)
    {
        if (Held) return;
        Held = true;
        SetPhysicsProcess(true);
        Grabbed?.Invoke();
    }

    /// <summary>Lets go without an event and refuses new hands: the attempt is over.</summary>
    public void Stop()
    {
        Held = false;
        Enabled = false;
        SetPhysicsProcess(false);
    }

    /// <summary>The hand opens by itself: out of breath.</summary>
    public void LetSlip()
    {
        if (!Held) return;
        Held = false;
        SetPhysicsProcess(false);
        LetGo?.Invoke();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Input.IsActionPressed(InputActions.Interact)) return;
        Held = false;
        SetPhysicsProcess(false);
        LetGo?.Invoke();
    }
}

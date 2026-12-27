using System;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Something to take by holding the interact action (M2.15, CR-050: the pot of
/// grease on the chandler's roof). Letting go before the time gives it up and
/// the next try starts again. With a hold of 0 seconds
/// (<see cref="HoldScale"/> 0, the light-fingered trade) it is taken at the
/// touch, and <see cref="Started"/> is never raised: the legs need not stop.
///
/// It knows no player, HUD or look: the level listens to the C# events, stops
/// the legs between <see cref="Started"/> and the end, and hides the mesh. It
/// advances in <c>_PhysicsProcess</c> (G8) and only while it is being taken.
/// </summary>
[GlobalClass]
public partial class PickupItem : Interactable
{
    /// <summary>Seconds to hold the action, before <see cref="HoldScale"/>.</summary>
    [Export] public float HoldSeconds;

    /// <summary>× <see cref="HoldSeconds"/>, set by the level (the trade, D-54). 0 = taken at the touch.</summary>
    public float HoldScale { get; set; } = 1f;

    /// <summary>The hand is on it: the level stops the legs. Not raised when it is taken at the touch.</summary>
    public event Action Started;
    /// <summary>Share of the take done, 0..1, at every step of it.</summary>
    public event Action<float> Progress;
    /// <summary>Let go before the time.</summary>
    public event Action Cancelled;
    /// <summary>Taken, once: from now on it is out of reach.</summary>
    public event Action Taken;

    /// <summary>True while the action is held.</summary>
    public bool Taking { get; private set; }
    /// <summary>True once taken.</summary>
    public bool IsTaken { get; private set; }

    private float _held;

    public override void _EnterTree() => Interacted += OnInteracted;

    public override void _ExitTree() => Interacted -= OnInteracted;

    public override void _Ready() => SetPhysicsProcess(false);

    private void OnInteracted(Node3D who)
    {
        if (Taking || IsTaken) return;
        _held = 0f;
        if (HoldRules.Taken(0f, HoldRules.Seconds(HoldSeconds, HoldScale)))
        {
            Take();
            return;
        }
        Taking = true;
        SetPhysicsProcess(true);
        Started?.Invoke();
    }

    /// <summary>Gives up any take without an event: the attempt is over.</summary>
    public void Stop()
    {
        Taking = false;
        Enabled = false;
        SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Input.IsActionPressed(InputActions.Interact))
        {
            Taking = false;
            SetPhysicsProcess(false);
            Cancelled?.Invoke();
            return;
        }
        float seconds = HoldRules.Seconds(HoldSeconds, HoldScale);
        _held += (float)delta;
        Progress?.Invoke(HoldRules.Share(_held, seconds));
        if (HoldRules.Taken(_held, seconds)) Take();
    }

    private void Take()
    {
        IsTaken = true;
        Taking = false;
        Enabled = false;
        SetPhysicsProcess(false);
        Taken?.Invoke();
    }
}

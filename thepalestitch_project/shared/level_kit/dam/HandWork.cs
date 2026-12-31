using System;
using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Something worked by hand in first person (M2.19): the sluice
/// (<see cref="GrooveLock"/>) and the rope of a dam (<see cref="TensionLine"/>).
/// Used by an <see cref="ILockpicker"/> it raises <see cref="Started"/>: the
/// level puts him at <see cref="StandPoint"/>, so that the work is always framed
/// the same way, and goes to first person; at <see cref="Left"/> it comes back.
/// </summary>
public abstract partial class HandWork : Interactable
{
    /// <summary>Where his feet are while he works; empty = where he is.</summary>
    [Export] public NodePath StandPath;

    /// <summary>He begins.</summary>
    public event Action<HandWork> Started;
    /// <summary>He is no longer at it: done, or given up. What is done stays done.</summary>
    public event Action<HandWork> Left;

    private bool _stopped;

    protected ILockpicker Picker { get; private set; }

    /// <summary>Whether he is at it.</summary>
    public bool Working { get; private set; }

    /// <summary>Where his feet go, or null.</summary>
    public Vector3? StandPoint => StandPath is { IsEmpty: false } && GetNodeOrNull<Node3D>(StandPath) is { } stand ? stand.GlobalPosition : null;

    public override void _EnterTree() => Interacted += OnInteracted;

    public override void _ExitTree() => Interacted -= OnInteracted;

    private void OnInteracted(Node3D who)
    {
        if (who is ILockpicker picker) Begin(picker);
    }

    /// <summary>He begins. Ignored while he is at it, once done, or after <see cref="Stop"/>.</summary>
    public void Begin(ILockpicker picker)
    {
        if (Working || _stopped || !Enabled || picker == null || !HasNumbers) return;
        Picker = picker;
        Working = true;
        Taken();
        SetPhysicsProcess(true);
        Started?.Invoke(this);
    }

    /// <summary>Ends any work without events and refuses new one: the attempt is over.</summary>
    public void Stop()
    {
        _stopped = true;
        Working = false;
        Rested();
        SetPhysicsProcess(false);
    }

    /// <summary>He takes his hands off.</summary>
    protected void Leave()
    {
        Working = false;
        Rested();
        Left?.Invoke(this);
    }

    /// <summary>Whether it has its numbers.</summary>
    protected abstract bool HasNumbers { get; }
    /// <summary>He has just put his hands on it, or taken them off.</summary>
    protected abstract void Taken();
    protected abstract void Rested();
}

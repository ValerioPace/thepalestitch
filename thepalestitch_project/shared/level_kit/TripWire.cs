using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A thread stretched across the way at the height of the calf (M2.16, Design
/// n. 9 §4). Creeping one steps over it; walking or running it is pulled and
/// <see cref="Rang"/> is raised, once: the thread is down. It knows neither the
/// player nor what the bell brings: it reads <see cref="IPerceivable.Crouched"/>,
/// and the level listens. The check runs in the physics step while someone is
/// in the area (G8): whoever stops creeping half way over pulls it too.
/// Like <see cref="TutorialTrigger"/> it sits on the interactables layer, its
/// mask is the player layer, and it is not monitorable.
/// </summary>
[GlobalClass]
public partial class TripWire : Area3D
{
    /// <summary>Pulled, once, with the thread.</summary>
    public event Action<TripWire> Rang;

    /// <summary>True once pulled.</summary>
    public bool Down { get; private set; }

    /// <summary>While true nobody pulls it (the flood carries a man over it).</summary>
    public bool Slack { get; set; }

    private IPerceivable _over;

    public override void _EnterTree()
    {
        CollisionLayer = PhysicsLayers.Interactables;
        CollisionMask = PhysicsLayers.Player;
        Monitoring = true;
        Monitorable = false;
        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;
    }

    public override void _Ready() => SetPhysicsProcess(false);

    public override void _ExitTree()
    {
        BodyEntered -= OnBodyEntered;
        BodyExited -= OnBodyExited;
    }

    private void OnBodyEntered(Node3D body)
    {
        if (Down || body is not IPerceivable man) return;
        _over = man;
        SetPhysicsProcess(true);
    }

    private void OnBodyExited(Node3D body)
    {
        if (!ReferenceEquals(body, _over)) return;
        _over = null;
        SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Slack && CanalRules.Rings(_over.Crouched, _over.GroundSpeed)) Pull();
    }

    /// <summary>Pulls it, whoever does (M2.16, revision 4: a rat).</summary>
    public void Pull()
    {
        if (Down || Slack) return;
        Down = true;
        _over = null;
        SetPhysicsProcess(false);
        Rang?.Invoke(this);
    }
}

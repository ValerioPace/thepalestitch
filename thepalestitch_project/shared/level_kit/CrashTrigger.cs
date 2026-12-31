using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Something old gives way behind whoever walks past (M2.16, revision 4: the
/// grating that starts the run). The first <see cref="IRoofWalker"/> in the area
/// raises <see cref="Fell"/>, once, in the physics step (G8), with a noise of
/// <see cref="NoiseRadius"/> metres where the thing stood (<see cref="FromPath"/>).
/// What falls is the level's (ADR-021). Layers like <see cref="TutorialTrigger"/>.
/// </summary>
[GlobalClass]
public partial class CrashTrigger : Area3D
{
    /// <summary>Where the noise is heard from; empty = here.</summary>
    [Export] public NodePath FromPath;
    /// <summary>Radius of the noise, metres (G4).</summary>
    [Export] public float NoiseRadius;

    /// <summary>It came down, once.</summary>
    public event Action Fell;

    /// <summary>True once it has come down.</summary>
    public bool Down { get; private set; }

    public override void _EnterTree()
    {
        CollisionLayer = PhysicsLayers.Interactables;
        CollisionMask = PhysicsLayers.Player;
        Monitoring = true;
        Monitorable = false;
        BodyEntered += OnBodyEntered;
    }

    public override void _ExitTree() => BodyEntered -= OnBodyEntered;

    public override void _Ready() => SetPhysicsProcess(false);

    private void OnBodyEntered(Node3D body)
    {
        if (!Down && body is IRoofWalker) SetPhysicsProcess(true);
    }

    public override void _PhysicsProcess(double delta)
    {
        SetPhysicsProcess(false);
        Down = true;
        Vector3 from = FromPath is { IsEmpty: false } && GetNodeOrNull<Node3D>(FromPath) is { } place ? place.GlobalPosition : GlobalPosition;
        NoiseBus.Emit(from, NoiseRadius, NoiseKind.Impact, this);
        Fell?.Invoke();
    }
}

using System;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>Where a body is inside a building: building, floor (0 ground, 1 first, 2 attic) and room.</summary>
public readonly record struct InteriorPlace(string Building, int Floor, string Room);

/// <summary>
/// The volume of one room (or stairwell) of a building (M2.4, CR-014, ADR-023).
/// It reports who enters and leaves, with the place: whoever listens (the roofs
/// that open, M2.3) keeps the count. The zones of a room do not overlap. Like
/// <see cref="TutorialTrigger"/> it sits on the interactables layer, its mask is
/// the player layer, and it is not monitorable: it changes nothing in the game.
/// </summary>
[GlobalClass]
public partial class InteriorZone : Area3D
{
    /// <summary>Group of every interior zone of the scene.</summary>
    public const string Group = "interior_zone";

    /// <summary>Id of the building (e.g. "merchant_house").</summary>
    [Export] public string Building = "";
    /// <summary>Floor: 0 ground, 1 first, 2 attic.</summary>
    [Export] public int Floor;
    /// <summary>Id of the room (e.g. "study").</summary>
    [Export] public string Room = "";

    /// <summary>The three values together.</summary>
    public InteriorPlace Place => new(Building, Floor, Room);

    /// <summary>A body of the player layer entered the zone.</summary>
    public event Action<InteriorZone, Node3D> Entered;
    /// <summary>A body of the player layer left the zone.</summary>
    public event Action<InteriorZone, Node3D> Exited;

    public override void _EnterTree()
    {
        AddToGroup(Group);
        CollisionLayer = PhysicsLayers.Interactables;
        CollisionMask = PhysicsLayers.Player;
        Monitoring = true;
        Monitorable = false;
        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;
    }

    public override void _ExitTree()
    {
        BodyEntered -= OnBodyEntered;
        BodyExited -= OnBodyExited;
    }

    private void OnBodyEntered(Node3D body) => Entered?.Invoke(this, body);

    private void OnBodyExited(Node3D body) => Exited?.Invoke(this, body);
}

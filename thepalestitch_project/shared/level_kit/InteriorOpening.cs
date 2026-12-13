using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>A door of the level kit that an <see cref="InteriorOpening"/> can ask whether it is open.</summary>
public interface IDoor
{
    /// <summary>True once the door is open.</summary>
    bool IsOpen { get; }
}

/// <summary>
/// An opening between two rooms of a building, or between a room and the
/// outside (M2.4, ADR-023): door, open arch, window. Data only: the graph of
/// rooms and openings will serve the sound that turns corners (CR-002, M4).
/// </summary>
[GlobalClass]
public partial class InteriorOpening : Marker3D
{
    /// <summary>Id of the building, as in its <see cref="InteriorZone"/>s.</summary>
    [Export] public string Building = "";
    /// <summary>Room on one side.</summary>
    [Export] public string RoomA = "";
    /// <summary>Room on the other side; empty = the outside.</summary>
    [Export] public string RoomB = "";
    /// <summary>The door of the opening (an <see cref="IDoor"/>); empty = always open.</summary>
    [Export] public NodePath DoorPath;

    /// <summary>True if the opening has no door, or its door is open.</summary>
    public bool IsOpen => DoorPath == null || DoorPath.IsEmpty || (GetNodeOrNull(DoorPath) is IDoor door && door.IsOpen);

    /// <summary>True if the opening leads outside the building.</summary>
    public bool ToOutside => string.IsNullOrEmpty(RoomB);
}

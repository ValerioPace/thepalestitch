using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Senses;

/// <summary>
/// The reusable ray query of one listener's ears (M2.9, G-2, C-2; ADR-022,
/// rule 5): the query and its exclusion list are made once, when the listener
/// is attached, and reused for every noise, instead of a new query and a new
/// array per wall crossed. One per listener, owned by its perception, never
/// static: a Godot object held by a static would outlive the scene (rule 3).
/// </summary>
public sealed class HearingProbe
{
    /// <summary>The ray, from the noise to the ears; on the occluders only.</summary>
    internal PhysicsRayQueryParameters3D Query { get; } = new() { CollisionMask = PhysicsLayers.OccluderMask };

    /// <summary>The walls already crossed by the current ray. Emptied at every noise.</summary>
    internal Godot.Collections.Array<Rid> Exclude { get; } = new();
}

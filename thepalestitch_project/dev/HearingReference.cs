using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// The hearing of before M2.9, copied word for word from <c>NoiseBus</c> at
/// <c>b9870ae</c> (with its allocation: a query and an array per call), to prove
/// that the early exit and the reusable probe change nothing (scenario
/// <c>hearing_is_unchanged</c>, ORDINE M2.9 §4.5). It also counts the rays it
/// casts. A dev tool: never used by the game.
/// </summary>
public static class HearingReference
{
    private const int MaxWalls = 3;

    /// <summary>Rays cast by the reference since the last reset.</summary>
    public static int Rays { get; set; }

    public static float AudibleRadius(PhysicsDirectSpaceState3D space, NoiseEvent noise, Vector3 listener)
    {
        float radius = noise.Radius;
        Vector3 from = noise.Origin + Vector3.Up * 1.0f;
        Vector3 to = listener;
        var exclude = new Godot.Collections.Array<Rid>();

        for (int wall = 0; wall < MaxWalls; wall++)
        {
            var query = PhysicsRayQueryParameters3D.Create(from, to, PhysicsLayers.OccluderMask, exclude);
            var hit = space.IntersectRay(query);
            Rays++;
            if (hit.Count == 0) break;

            radius *= StealthRules.WallDamping;
            exclude.Add(hit["rid"].AsRid());
        }

        return radius;
    }

    public static bool CanHear(PhysicsDirectSpaceState3D space, NoiseEvent noise, Vector3 listener) =>
        AudibleRadius(space, noise, listener) >= noise.Origin.DistanceTo(listener);

    /// <summary>
    /// A wrong early exit, for the negative of the scenario: it gives up at a
    /// distance equal to the radius (non-strict), where the hearing of before
    /// still casts its ray and, with no wall, hears.
    /// </summary>
    public static bool LooseCanHear(PhysicsDirectSpaceState3D space, NoiseEvent noise, Vector3 listener, HearingProbe probe)
    {
        float distance = noise.Origin.DistanceTo(listener);
        if (distance >= noise.Radius) return false;
        return NoiseBus.AudibleRadius(space, noise, listener, probe) >= distance;
    }
}

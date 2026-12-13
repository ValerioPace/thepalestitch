using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Senses;

public enum NoiseKind
{
    Footstep,
    Tool,
    Impact,
    Voice,
}

/// <summary>One sound made in the world: where, how far it carries in open air, who made it.</summary>
public readonly record struct NoiseEvent(Vector3 Origin, float Radius, NoiseKind Kind, Node3D Source);

/// <summary>
/// The sound propagation model, first pass.
///
/// A noise is a sphere of a given radius. Before it is emitted it is shrunk by
/// the ambient mask (rain, bells, a crowd). Each listener then asks
/// <see cref="AudibleRadius"/> how far that noise reaches *towards them*: every
/// wall on the straight line between source and listener damps it.
///
/// Subscribers must unsubscribe in _ExitTree: the event is static and outlives scenes.
/// </summary>
public static class NoiseBus
{
    private const int MaxWalls = 3;

    public static event Action<NoiseEvent> Emitted;

    /// <summary>0 = dead silence, 1 = the loudest ambient cover (a tolling bell overhead).</summary>
    public static float AmbientMask { get; set; }

    /// <summary>Call when a level starts so nothing leaks from the previous one.</summary>
    public static void Reset() => AmbientMask = 0f;

    /// <summary>Radius a noise of <paramref name="radius"/> has right now, after the ambient mask.</summary>
    public static float Masked(float radius) => StealthRules.MaskedRadius(radius, AmbientMask);

    /// <summary>
    /// Publish a noise. Returns the radius it was emitted with (after the
    /// ambient mask), so the emitter can show the same number the guards get.
    /// </summary>
    public static float Emit(Vector3 origin, float radius, NoiseKind kind, Node3D source)
    {
        float masked = Masked(radius);
        if (masked > 0.05f)
            Emitted?.Invoke(new NoiseEvent(origin, masked, kind, source));
        return masked;
    }

    /// <summary>
    /// Radius of <paramref name="noise"/> in the direction of <paramref name="listener"/>,
    /// after the walls in between. The listener hears it when this is at least the distance.
    /// With a <paramref name="probe"/> the listener's query is reused and nothing is
    /// allocated but the engine's result; without one a query is made per wall, as before
    /// M2.9 (tools of <c>dev/</c>).
    /// </summary>
    public static float AudibleRadius(PhysicsDirectSpaceState3D space, NoiseEvent noise, Vector3 listener, HearingProbe probe = null)
    {
        float radius = noise.Radius;
        Vector3 from = noise.Origin + Vector3.Up * 1.0f;
        Vector3 to = listener;
        if (probe != null) return Damped(space, probe, from, to, radius);
        var exclude = new Godot.Collections.Array<Rid>();

        for (int wall = 0; wall < MaxWalls; wall++)
        {
            var query = PhysicsRayQueryParameters3D.Create(from, to, PhysicsLayers.OccluderMask, exclude);
            var hit = space.IntersectRay(query);
            if (hit.Count == 0) break;

            radius *= StealthRules.WallDamping;
            exclude.Add(hit["rid"].AsRid());
        }

        return radius;
    }

    /// <summary>The same walls and damping as above, with the listener's reusable query.</summary>
    private static float Damped(PhysicsDirectSpaceState3D space, HearingProbe probe, Vector3 from, Vector3 to, float radius)
    {
        PhysicsRayQueryParameters3D query = probe.Query;
        Godot.Collections.Array<Rid> exclude = probe.Exclude;
        exclude.Clear();
        query.From = from;
        query.To = to;
        // The getter of Exclude returns a copy: the list is assigned again after every change.
        query.Exclude = exclude;
        for (int wall = 0; wall < MaxWalls; wall++)
        {
            // The result is a fresh dictionary owned here: released now, not left to the finalizer.
            using Godot.Collections.Dictionary hit = space.IntersectRay(query);
            if (hit.Count == 0) break;

            radius *= StealthRules.WallDamping;
            exclude.Add(hit["rid"].AsRid());
            query.Exclude = exclude;
        }
        return radius;
    }

    /// <summary>
    /// The listener at <paramref name="listener"/> hears <paramref name="noise"/>.
    /// Hearing is in 3D (the vertical band of sight does not apply, D-43). Walls can
    /// only shrink a noise (<c>WallDamping</c> &lt; 1), so beyond its radius no ray can
    /// make it audible: it is not heard, and no ray is cast (G-2). At exactly the
    /// radius the ray is cast as before (strict comparison).
    /// </summary>
    public static bool CanHear(PhysicsDirectSpaceState3D space, NoiseEvent noise, Vector3 listener, HearingProbe probe = null)
    {
        float distance = noise.Origin.DistanceTo(listener);
        if (distance > noise.Radius) return false;
        return AudibleRadius(space, noise, listener, probe) >= distance;
    }
}

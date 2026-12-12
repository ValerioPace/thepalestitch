using System.Collections.Generic;
using Godot;

namespace ThePaleStitch.Core;

/// <summary>
/// The registry of the global data resources that stay loaded for the whole run
/// (ADR-021, Architecture §13.11): the archetypes and their profiles, and the
/// difficulty profiles. Each of their resource classes calls <see cref="Keep"/>
/// from its constructor, so every loaded file is registered once, like a
/// preloaded resource: every scene and every <c>ResourceLoader.Load</c> of its
/// file gets the same live object.
///
/// Why: a resource with a C# script is freed through its managed wrapper. When
/// the last scene that used it is freed, only that wrapper still holds it, and
/// the engine leaves it to the garbage collector. If the collector has taken the
/// wrapper but its finalizer has not run yet, the native resource is still in the
/// resource cache: a scene loaded in that window takes it from the cache without
/// its script instance (an actor finds a null <c>Archetype</c>), and the late
/// finalizer then crashes the engine (<c>gchandle.is_released()</c> in
/// <c>mono_object_disposed_baseref</c>). A resource kept here is never left to the
/// collector, so that window cannot open; no collection is forced and no
/// finalizer is touched.
///
/// Only small immutable data shared through the cache belongs here: it is never
/// disposed and never duplicated at run time. The registry lives in Core so that
/// Core resources can use it without knowing the actors (G5). The lock is there
/// because the loader may build resources on a worker thread.
/// </summary>
public static class ResidentResources
{
    private static readonly List<Resource> Resident = new();
    private static readonly object Gate = new();

    /// <summary>Keeps <paramref name="resource"/> loaded until the program ends.</summary>
    public static void Keep(Resource resource)
    {
        lock (Gate) Resident.Add(resource);
    }
}

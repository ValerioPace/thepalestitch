using System;

namespace ThePaleStitch.Core;

/// <summary>
/// The start of a declared section of a level (G-3): the scene, the id of its
/// <c>LevelSection</c> and its order along the level (the index among the
/// children of <c>Sections</c>). Only strings and integers (ADR-022).
/// </summary>
public readonly record struct SectionStart(string ScenePath, string SectionId, int Order);

/// <summary>
/// Memory of the checkpoints of the game in progress (D-12, D-41): the last
/// section start reached. Caught
/// after a checkpoint, the player restarts from it; every other way out of the
/// level (menu, end of the level, next level) forgets it, because the
/// <c>SceneRouter</c> calls <see cref="SceneChanging"/> before every scene
/// change and a restart of the same scene keeps it. Since D-46 a new start is
/// also written to disk by <c>SaveStore</c>, through <see cref="Reached"/>;
/// the memory itself stays here.
///
/// One value or none: no nodes, no resources, no scene objects (ADR-022).
/// Pure C#: no Godot types, so the tests can compile it in.
/// </summary>
public static class Checkpoints
{
    /// <summary>The section start held, or <c>null</c> when there is none.</summary>
    public static SectionStart? Current { get; private set; }

    /// <summary>
    /// Raised when <see cref="Reach"/> holds a <b>new</b> section start (D-46):
    /// a later section, or a section of another scene. Never raised by a
    /// restart from the same section (same scene, same order), by an earlier
    /// section, nor by <see cref="Restore"/> (a start read back from disk is not
    /// a new one). The save store listens to it to write the save file.
    /// Static: only global, long-lived listeners subscribe, once.
    /// </summary>
    public static event Action<SectionStart> Reached;

    /// <summary>
    /// Records that the player reached section <paramref name="sectionId"/> of
    /// <paramref name="scenePath"/>. Held only if <paramref name="order"/> is
    /// beyond the one already held for the same scene: going back to an earlier
    /// section does not move the checkpoint back. A different scene replaces it.
    /// Raises <see cref="Reached"/> when the start held changes.
    /// </summary>
    public static void Reach(string scenePath, string sectionId, int order)
    {
        if (Hold(scenePath, sectionId, order))
            Reached?.Invoke(Current.Value);
    }

    /// <summary>
    /// Puts back in memory a section start read from disk (D-46), with the same
    /// rule as <see cref="Reach"/> on the same order. Does not raise <see cref="Reached"/>.
    /// </summary>
    public static void Restore(SectionStart start) => Hold(start.ScenePath, start.SectionId, start.Order);

    /// <summary>The common rule of <see cref="Reach"/> and <see cref="Restore"/>: true if the start held changed.</summary>
    private static bool Hold(string scenePath, string sectionId, int order)
    {
        if (string.IsNullOrEmpty(scenePath) || string.IsNullOrEmpty(sectionId))
            return false;
        if (Current is { } held && held.ScenePath == scenePath && order <= held.Order)
            return false;
        Current = new SectionStart(scenePath, sectionId, order);
        return true;
    }

    /// <summary>The id of the section held for <paramref name="scenePath"/>, or <c>null</c>.</summary>
    public static string For(string scenePath) =>
        Current is { } held && held.ScenePath == scenePath ? held.SectionId : null;

    /// <summary>
    /// Called before every scene change: forgets the checkpoint unless the
    /// scene about to load is the one it belongs to (a restart after a capture).
    /// </summary>
    public static void SceneChanging(string scenePath)
    {
        if (Current is { } held && held.ScenePath != scenePath)
            Current = null;
    }

    /// <summary>Forgets the checkpoint.</summary>
    public static void Clear() => Current = null;
}

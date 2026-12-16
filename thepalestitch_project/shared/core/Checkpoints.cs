namespace ThePaleStitch.Core;

/// <summary>
/// The start of a declared section of a level (G-3): the scene, the id of its
/// <c>LevelSection</c> and its order along the level (the index among the
/// children of <c>Sections</c>). Only strings and integers (ADR-022).
/// </summary>
public readonly record struct SectionStart(string ScenePath, string SectionId, int Order);

/// <summary>
/// Memory of the checkpoints of the game in progress (D-12, D-41): the last
/// section start reached, kept in memory only, never written to disk. Caught
/// after a checkpoint, the player restarts from it; every other way out of the
/// level (menu, end of the level, next level) forgets it, because the
/// <c>SceneRouter</c> calls <see cref="SceneChanging"/> before every scene
/// change and a restart of the same scene keeps it.
///
/// One value or none: no nodes, no resources, no scene objects (ADR-022).
/// Pure C#: no Godot types, so the tests can compile it in.
/// </summary>
public static class Checkpoints
{
    /// <summary>The section start held, or <c>null</c> when there is none.</summary>
    public static SectionStart? Current { get; private set; }

    /// <summary>
    /// Records that the player reached section <paramref name="sectionId"/> of
    /// <paramref name="scenePath"/>. Held only if <paramref name="order"/> is
    /// beyond the one already held for the same scene: going back to an earlier
    /// section does not move the checkpoint back. A different scene replaces it.
    /// </summary>
    public static void Reach(string scenePath, string sectionId, int order)
    {
        if (string.IsNullOrEmpty(scenePath) || string.IsNullOrEmpty(sectionId))
            return;
        if (Current is { } held && held.ScenePath == scenePath && order <= held.Order)
            return;
        Current = new SectionStart(scenePath, sectionId, order);
    }

    /// <summary>
    /// Puts back in memory a section start read from disk (D-46), with the same
    /// rule as <see cref="Reach"/> on the same order.
    /// </summary>
    public static void Restore(SectionStart start) => Reach(start.ScenePath, start.SectionId, start.Order);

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

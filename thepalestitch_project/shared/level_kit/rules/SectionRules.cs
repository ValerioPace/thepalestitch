namespace ThePaleStitch.LevelKit;

/// <summary>
/// The pure decision of where an attempt starts (M2.7, revision 1.2 of the
/// order): the section asked for by the previous scene, or the checkpoint
/// held for this scene, or its start. No Godot types, so the unit tests
/// compile it in.
/// </summary>
public static class SectionRules
{
    /// <summary>
    /// The section a level loaded from <paramref name="scenePath"/> starts from.
    /// A request (<paramref name="requestedSection"/>, not empty) wins when it
    /// names no scene (<paramref name="requestedScene"/> null or empty: the
    /// scenarios and the benches, valid for any scene) or names this one; a
    /// request for another scene (left by <c>LevelAttempt.LeaveTo</c> whose
    /// scene never loaded, for instance because the player went back to the
    /// menu during the fade) is ignored. Otherwise the checkpoint held for this
    /// scene, <paramref name="heldSection"/>; null = "", the start of the level.
    /// The caller clears the request in any case.
    /// </summary>
    public static string StartSection(string requestedSection, string requestedScene, string scenePath, string heldSection)
    {
        bool forThisScene = string.IsNullOrEmpty(requestedScene) || requestedScene == scenePath;
        if (!string.IsNullOrEmpty(requestedSection) && forThisScene) return requestedSection;
        return heldSection ?? "";
    }
}

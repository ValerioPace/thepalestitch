namespace ThePaleStitch.LevelKit;

/// <summary>
/// The pure decisions behind a tutorial line (CR-014): when it may appear.
/// No Godot types, so the unit tests compile it in.
/// </summary>
public static class TutorialRules
{
    /// <summary>
    /// True when a line must be shown now: it was never shown, nothing pauses
    /// the tutorial (the lock-picking does), someone stands in its area and the
    /// initial delay has passed.
    /// </summary>
    public static bool ShouldShow(bool alreadyShown, bool paused, bool occupied, float clock, float notBefore)
    {
        if (alreadyShown || paused || !occupied) return false;
        return clock >= notBefore;
    }

    /// <summary>A negative duration counts as zero.</summary>
    public static float SafeSeconds(float seconds) => seconds < 0f ? 0f : seconds;

    /// <summary>Keeps a count of bodies in an area from going below zero.</summary>
    public static int Leave(int inside) => inside > 0 ? inside - 1 : 0;
}

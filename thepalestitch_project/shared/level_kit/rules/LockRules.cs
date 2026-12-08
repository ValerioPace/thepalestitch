namespace ThePaleStitch.LevelKit;

/// <summary>
/// The arithmetic of picking a lock, without Godot (CR-014). The float
/// operations are exactly those of the prologue before the kit, in the same
/// order: the reference games depend on them bit for bit.
/// </summary>
public static class LockRules
{
    /// <summary>Phase of the scrape timer when an attempt starts: the first held tick scrapes at once.</summary>
    public const float FirstScrapeTimer = 0f;

    /// <summary>Progress after <paramref name="dt"/> seconds of held work (0 = closed, 1 = open).</summary>
    public static float Advance(float progress, float dt, float lockpickSeconds) =>
        progress + dt / lockpickSeconds;

    /// <summary>True once the lock gives.</summary>
    public static bool IsOpen(float progress) => progress >= 1f;

    /// <summary>
    /// Runs the scrape timer down by <paramref name="dt"/>. Returns true when a
    /// scrape is due, and then rewinds the timer to <paramref name="every"/>.
    /// </summary>
    public static bool ScrapeDue(ref float timer, float dt, float every)
    {
        timer -= dt;
        if (timer > 0f) return false;
        timer = every;
        return true;
    }

    /// <summary>Open-air radius of one scrape for a character with <paramref name="noiseMultiplier"/>.</summary>
    public static float ScrapeRadius(float radius, float noiseMultiplier) => radius * noiseMultiplier;
}

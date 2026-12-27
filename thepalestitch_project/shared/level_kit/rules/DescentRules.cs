using System;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Pure rules of the slide down a gutter (M2.15, CR-050; Design n. 6 §3): the
/// <c>SlideDescent</c>. No Godot types; covered by unit tests.
/// </summary>
public static class DescentRules
{
    /// <summary>Seconds to slide <paramref name="height"/> metres at <paramref name="speed"/> m/s, × <paramref name="scale"/> (the trade).</summary>
    public static float Seconds(float height, float speed, float scale)
    {
        if (!(speed > 0f)) throw new ArgumentOutOfRangeException(nameof(speed), "the slide must go down");
        return Math.Max(0f, height) / speed * Math.Max(0f, scale);
    }

    /// <summary>
    /// Where the slide is after <paramref name="clock"/> seconds: first the
    /// climb over the edge (<c>Mount</c> 0..1 in <paramref name="mountSeconds"/>),
    /// then down (<c>Down</c> 0..1, even, in <paramref name="slideSeconds"/>).
    /// </summary>
    public static (float Mount, float Down) At(float clock, float mountSeconds, float slideSeconds)
    {
        float mount = mountSeconds > 0f ? Math.Clamp(clock / mountSeconds, 0f, 1f) : 1f;
        float after = clock - Math.Max(0f, mountSeconds);
        float down = after < 0f ? 0f : slideSeconds > 0f ? Math.Clamp(after / slideSeconds, 0f, 1f) : 1f;
        return (mount, down);
    }
}

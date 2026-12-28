using System;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Pure rules of the river bank (M2.21, CR-070; Design n. 9 §7): how far along
/// the way the thief is, who comes when, and when he may give himself up. No
/// Godot types, so the unit tests compile it in; the numbers come from the scene.
/// </summary>
public static class RiverRules
{
    /// <summary>
    /// Metres along the broken line <paramref name="way"/> (x, z of each point in
    /// turn) of the point of it nearest to (<paramref name="x"/>, <paramref name="z"/>).
    /// </summary>
    public static float Along(ReadOnlySpan<float> way, float x, float z)
    {
        float best = float.PositiveInfinity, at = 0f, walked = 0f;
        for (int i = 0; i + 3 < way.Length; i += 2)
        {
            float dx = way[i + 2] - way[i], dz = way[i + 3] - way[i + 1];
            float length = MathF.Sqrt(dx * dx + dz * dz);
            if (length <= 0f) continue;
            float share = Math.Clamp(((x - way[i]) * dx + (z - way[i + 1]) * dz) / (length * length), 0f, 1f);
            float ex = way[i] + dx * share - x, ez = way[i + 1] + dz * share - z;
            float off = ex * ex + ez * ez;
            if (off < best) (best, at) = (off, walked + share * length);
            walked += length;
        }
        return at;
    }

    /// <summary>The watch is there: far enough along the way, or late enough.</summary>
    public static bool WatchComes(float along, float seconds, float afterMetres, float afterSeconds) =>
        along >= afterMetres || seconds >= afterSeconds;

    /// <summary>The silent men come out: far enough along the way, and never later than the watch.</summary>
    public static bool SilentCome(float along, float afterMetres, bool watchThere) => watchThere || along >= afterMetres;

    /// <summary>He stands in the circle of the lanterns.</summary>
    public static bool InTheCircle(float metres, float radius) => metres <= radius;

    /// <summary>
    /// He may give himself up: only in the circle, only after the shout, and not
    /// to men he has struck.
    /// </summary>
    public static bool MayYield(float metres, float radius, bool shouted, bool struckTheWatch) =>
        shouted && !struckTheWatch && InTheCircle(metres, radius);

    /// <summary>The sergeant says what to do, to whoever has died here often enough.</summary>
    public static bool SergeantInsists(int deaths, int after) => deaths >= after;
}

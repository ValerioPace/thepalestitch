using System;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Pure rules of the dangers of the abbey channel (M2.16, CR-065, Design n. 9
/// §4): the thread, the flood, the pit under the boards, the watch at the
/// grating. No Godot types, so the unit tests compile it in. The clocks are
/// summed in the physics step by the components, the step's time added before
/// the rule is asked (G8).
/// </summary>
public static class CanalRules
{
    // ---- the thread (TripWire)

    /// <summary>Slower than this, m/s, nobody pulls a thread: he stands beside it.</summary>
    private const float Moves = 0.3f;

    /// <summary>Whether a man in the thread makes it ring: he crosses it, and not creeping.</summary>
    public static bool Rings(bool crept, float speed) => !crept && speed > Moves;

    // ---- the flood (FloodWave)

    /// <summary>Whether the water runs, <paramref name="clock"/> seconds after it was let go: after the rumble, for the seconds of the surge.</summary>
    public static bool Surges(float clock, float rumble, float surge) => clock >= rumble && clock < rumble + surge;

    /// <summary>
    /// How high the water stands, 0..1: it climbs to <paramref name="brim"/> through the
    /// rumble, is whole through the surge, and falls in <paramref name="ebb"/> seconds after it.
    /// </summary>
    public static float Height(float clock, float rumble, float surge, float ebb, float brim)
    {
        if (clock <= 0f) return 0f;
        if (clock < rumble) return brim * clock / rumble;
        if (clock < rumble + surge) return 1f;
        return ebb > 0f ? Math.Max(0f, 1f - (clock - rumble - surge) / ebb) : 0f;
    }

    /// <summary>
    /// Metres along the channel to which the surge carries a man back: the last
    /// node (<paramref name="marks"/>, growing) at least <paramref name="least"/> metres behind him, or the first.
    /// </summary>
    public static float CarriedTo(ReadOnlySpan<float> marks, float along, float least)
    {
        float to = marks.Length > 0 ? marks[0] : 0f;
        foreach (float mark in marks)
            if (mark <= along - least) to = mark;
        return Math.Min(to, along);
    }

    // ---- the pit (MudPit)

    /// <summary>Share of the climb out done, 0..1: he is stuck, and climbs in the last <paramref name="climb"/> of the <paramref name="stuck"/> seconds.</summary>
    public static float Climbed(float clock, float stuck, float climb) =>
        climb > 0f ? Math.Clamp((clock - (stuck - climb)) / climb, 0f, 1f) : clock >= stuck ? 1f : 0f;

    // ---- the watch at the grating (GratePatrol)

    /// <summary>
    /// The lantern over a grating, <paramref name="clock"/> seconds into its round of
    /// <paramref name="every"/>: 1 while it stands there (the last <paramref name="seconds"/> of the round), between 0
    /// and 1 while it comes (<paramref name="warn"/> seconds before), 0 otherwise.
    /// </summary>
    public static float Glow(float clock, float every, float seconds, float warn)
    {
        if (!(every > 0f)) return 0f;
        float at = clock % every, on = every - seconds;
        if (at >= on) return 1f;
        return warn > 0f ? Math.Max(0f, 1f - (on - at) / warn) : 0f;
    }

    /// <summary>Whether the lantern stands over the grating and lights all under it: he is seen there, not while it comes.</summary>
    public static bool Shines(float glow) => glow >= 1f;
}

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
    /// How high the water stands at a point, 0..1: everywhere it climbs to <paramref name="brim"/> through the rumble
    /// (<paramref name="clock"/>); it is whole once the front has come there (<paramref name="here"/>, the clock of that point, later by
    /// the way of the front) and through the surge, and falls in <paramref name="ebb"/> seconds after it.
    /// </summary>
    public static float Height(float here, float clock, float rumble, float surge, float ebb, float brim)
    {
        if (clock <= 0f) return 0f;
        if (here < rumble) return brim * Math.Min(1f, clock / rumble);
        if (here < rumble + surge) return 1f;
        return ebb > 0f ? Math.Max(0f, 1f - (here - rumble - surge) / ebb) : 0f;
    }
}

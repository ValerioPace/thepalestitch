using System;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Pure rules of a timed arrival (M2.5, <see cref="TimedArrival"/>): when the
/// warning and the arrival fall, counted from the call. No Godot, unit tested.
/// </summary>
public static class ArrivalRules
{
    /// <summary>Seconds from the call to the arrival: the written <paramref name="seconds"/> × <paramref name="scale"/> (the difficulty's <c>ScriptedGraceScale</c>), never below 0.</summary>
    public static float ArriveAt(float seconds, float scale) => Math.Max(0f, seconds * scale);

    /// <summary>Seconds from the call to the warning: <paramref name="warnBefore"/> before the arrival, never before the call.</summary>
    public static float WarnAt(float seconds, float scale, float warnBefore) =>
        Math.Max(0f, ArriveAt(seconds, scale) - Math.Max(0f, warnBefore));

    /// <summary>
    /// True once the clock has reached <paramref name="at"/>: the first physics
    /// step at or past the moment (the caller raises it once).
    /// </summary>
    public static bool Due(float elapsed, float at) => elapsed >= at;

    /// <summary>Delay of one arrival after the others, seconds: <paramref name="unit"/> (0..1, from the seeded generator) × <paramref name="max"/>, never below 0.</summary>
    public static float Stagger(double unit, float max) => (float)Math.Clamp(unit, 0.0, 1.0) * Math.Max(0f, max);
}

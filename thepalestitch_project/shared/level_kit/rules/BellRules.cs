using System;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Pure rules of a tolling ambient source (the abbey bell): no Godot, unit tested.
/// </summary>
public static class BellRules
{
    /// <summary>
    /// Ambient cover (0..1) at progress <paramref name="t"/> (0..1) of a toll:
    /// swells in at <paramref name="rise"/> per unit of t, holds, dies away at
    /// <paramref name="fall"/> per unit of (1 - t).
    /// </summary>
    public static float Envelope(float t, float rise, float fall) =>
        Math.Clamp(Math.Min(t * rise, (1f - t) * fall), 0f, 1f);
}

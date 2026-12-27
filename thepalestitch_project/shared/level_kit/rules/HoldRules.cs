using System;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Pure rules of a thing taken by holding the action (M2.15, CR-050): the
/// <c>PickupItem</c>. No Godot types, so the unit tests compile it in. The
/// clock is summed in the physics step by the component, the step's time added
/// before the rule is asked (G8).
/// </summary>
public static class HoldRules
{
    /// <summary>Seconds to hold for a whole take: those of the scene × <paramref name="scale"/> (the trade); never below 0.</summary>
    public static float Seconds(float seconds, float scale) => Math.Max(0f, seconds * scale);

    /// <summary>Whether the thing is taken after <paramref name="held"/> seconds; with nothing to hold it is taken at once.</summary>
    public static bool Taken(float held, float seconds) => held >= seconds;

    /// <summary>Share of the take done, 0..1.</summary>
    public static float Share(float held, float seconds) => seconds > 0f ? Math.Clamp(held / seconds, 0f, 1f) : 1f;
}

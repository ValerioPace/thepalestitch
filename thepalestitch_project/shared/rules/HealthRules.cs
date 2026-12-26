using System;

namespace ThePaleStitch.Rules;

/// <summary>
/// Pure arithmetic of the health (M2.14, CR-063, D-48, D-51; Design n. 6 §4
/// bis): points that a wound takes away and nothing gives back during an
/// attempt, and the stagger after a wound. The numbers are in
/// <c>shared/player/health.tres</c> and in the arrows' data. No Godot types, no
/// state; covered by unit tests.
/// </summary>
public static class HealthRules
{
    /// <summary>Health after a wound, never below zero.</summary>
    public static float Wound(float value, float damage) => MathF.Max(0f, value - MathF.Max(0f, damage));

    /// <summary>Whether the wounds are too many.</summary>
    public static bool Dead(float value) => value <= 0f;

    /// <summary>Seconds of stagger of a wound: the base × the trade's factor (D-54, the garrotter grits his teeth).</summary>
    public static float Stagger(float seconds, float tradeScale) => MathF.Max(0f, seconds * tradeScale);

    /// <summary>Stagger left after a step.</summary>
    public static float Recover(float left, float dt) => MathF.Max(0f, left - dt);

    /// <summary>Share of the health thread still sewn, 0..1.</summary>
    public static float Share(float value, float max) => max > 0f ? Math.Clamp(value / max, 0f, 1f) : 0f;
}

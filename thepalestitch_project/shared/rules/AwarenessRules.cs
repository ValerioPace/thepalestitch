using System;

namespace ThePaleStitch.Rules;

/// <summary>The four alert levels of an actor (CR-025, D-07): read from his conduct and the sign above the head, never from the HUD (D-07b).</summary>
public enum AlertLevel
{
    Calm,
    Restless,
    Suspicious,
    Hunting,
}

/// <summary>
/// Pure arithmetic of the alert levels (CR-025, D-07, D-22; Technical Guide §22.7).
/// Behind the four levels there is a hidden number, the unrest (0..3), made of
/// two parts: the time part, which never goes down, and the event part, which
/// rises with what the actor perceives and fades slowly. The level is the whole
/// part of the unrest. No Godot types, no state; covered by unit tests.
/// </summary>
public static class AwarenessRules
{
    /// <summary>Highest unrest: the top of <see cref="AlertLevel.Hunting"/> (D-07, four levels). Structural, not a tuning value.</summary>
    public const float MaxUnrest = 3f;

    /// <summary>
    /// The time part: <c>min(cap, max(0, t − grace) × rate)</c>. It never goes
    /// down while <paramref name="elapsed"/> grows; <paramref name="cap"/> is
    /// the highest level that time alone can reach (<c>TimeUnrestCap</c>).
    /// </summary>
    public static float TimeUnrest(float elapsed, float grace, float rate, float cap) =>
        MathF.Max(0f, MathF.Min(cap, MathF.Max(0f, elapsed - grace) * rate));

    /// <summary>The unrest: <c>min(3, time + events)</c>.</summary>
    public static float Unrest(float timeUnrest, float eventUnrest) =>
        MathF.Min(MaxUnrest, timeUnrest + eventUnrest);

    /// <summary>The level of an unrest: its whole part, 0..3 (D-07).</summary>
    public static AlertLevel Level(float unrest)
    {
        if (float.IsNaN(unrest)) return AlertLevel.Calm;
        return (AlertLevel)Math.Clamp((int)MathF.Floor(unrest), 0, (int)AlertLevel.Hunting);
    }

    /// <summary>
    /// An event adds <paramref name="amount"/> to the event part, which never
    /// exceeds <see cref="MaxUnrest"/>: more would only delay the return to calm
    /// without changing any level.
    /// </summary>
    public static float AddEvent(float eventUnrest, float amount) =>
        MathF.Min(MaxUnrest, eventUnrest + MathF.Max(0f, amount));

    /// <summary>
    /// The smallest event part that brings the unrest at least to
    /// <paramref name="total"/> (or keeps the current one if already higher):
    /// a serious scare leads to a level whatever the time part is. The result
    /// is nudged up by the last float bits so that <c>time + events ≥ total</c>
    /// holds exactly in single precision.
    /// </summary>
    public static float AtLeast(float eventUnrest, float timeUnrest, float total)
    {
        float target = MathF.Min(MaxUnrest, total);
        if (timeUnrest + eventUnrest >= target) return eventUnrest;
        float events = target - timeUnrest;
        while (timeUnrest + events < target) events = MathF.BitIncrement(events);
        return MathF.Min(MaxUnrest, events);
    }

    /// <summary>
    /// The event part at the end of an investigation: a peak at or above
    /// <paramref name="huntAt"/> brings the unrest at least to 3 (hunting), one
    /// at or above <paramref name="searchAt"/> at least to 2 (suspicious);
    /// otherwise nothing changes. The time cap does not apply here: a serious
    /// scare counts at every difficulty.
    /// </summary>
    public static float AfterInvestigation(float eventUnrest, float timeUnrest, float peak, float searchAt, float huntAt)
    {
        if (peak >= huntAt) return AtLeast(eventUnrest, timeUnrest, (float)AlertLevel.Hunting);
        if (peak >= searchAt) return AtLeast(eventUnrest, timeUnrest, (float)AlertLevel.Suspicious);
        return eventUnrest;
    }

    /// <summary>The event part after <paramref name="dt"/> seconds of quiet: <c>− fade × dt</c>, never below 0.</summary>
    public static float FadeEvents(float eventUnrest, float fade, float dt) =>
        MathF.Max(0f, eventUnrest - fade * dt);

    /// <summary>
    /// How many times the mean between spontaneous glances is halved (D-06):
    /// <c>n = max(level, 1 if uneasy else 0)</c>. Calm and at ease gives 0, the
    /// behaviour before the alert levels.
    /// </summary>
    public static int GlanceExponent(AlertLevel level, bool uneasy) =>
        Math.Max((int)level, uneasy ? 1 : 0);

    /// <summary>Degrees added on each side of the focal cone: the bonus of the level × <c>LevelEffectScale</c>.</summary>
    public static float ViewHalfAngleBonus(float bonusDegrees, float levelEffectScale) =>
        bonusDegrees * levelEffectScale;

    /// <summary>Multiplier of the focal sight gain: <c>1 + (VisionGainScale − 1) × LevelEffectScale</c>.</summary>
    public static float VisionGainFactor(float visionGainScale, float levelEffectScale) =>
        1f + (visionGainScale - 1f) * levelEffectScale;
}

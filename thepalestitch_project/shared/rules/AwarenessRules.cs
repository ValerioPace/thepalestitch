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
    /// <summary>
    /// Highest unrest: the float just below <see cref="AlertLevel.Hunting"/> + 1,
    /// so that a scare can hold the hunt for a whole step of fading while the
    /// level never goes past hunting (D-07, four levels). Structural, not a tuning value.
    /// </summary>
    public static readonly float MaxUnrest = TopOf(AlertLevel.Hunting);

    /// <summary>The highest unrest still inside <paramref name="level"/>: the float just below <c>level + 1</c>.</summary>
    public static float TopOf(AlertLevel level) => MathF.BitDecrement((float)level + 1f);

    /// <summary>
    /// The time part: <c>min(cap, max(0, t − grace) × rate)</c>. It never goes
    /// down while <paramref name="elapsed"/> grows; <paramref name="cap"/> is
    /// the highest level that time alone can reach (<c>TimeUnrestCap</c>).
    /// </summary>
    public static float TimeUnrest(float elapsed, float grace, float rate, float cap) =>
        MathF.Max(0f, MathF.Min(cap, MathF.Max(0f, elapsed - grace) * rate));

    /// <summary>The unrest: <c>min(<see cref="MaxUnrest"/>, time + events)</c>, just below 4.</summary>
    public static float Unrest(float timeUnrest, float eventUnrest) =>
        MathF.Min(MaxUnrest, timeUnrest + eventUnrest);

    /// <summary>The level of an unrest: <c>min(3, floor(unrest))</c>, from calm to hunting (D-07).</summary>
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
    /// The event part that brings the unrest up to the top of
    /// <paramref name="level"/> (<see cref="TopOf"/>), or the current one if the
    /// unrest is already there or higher: a serious scare leads to a level
    /// whatever the time part is. In single precision <c>time + events</c> can
    /// round past the top into the next level, so the result is nudged by the
    /// last float bits until the sum lies inside <paramref name="level"/>, as
    /// close to its top as the floats allow.
    /// </summary>
    public static float ToTopOf(float eventUnrest, float timeUnrest, AlertLevel level)
    {
        float top = TopOf(level);
        float bottom = (float)level;
        if (timeUnrest + eventUnrest >= top) return eventUnrest;
        float events = MathF.Min(MaxUnrest, top - timeUnrest);
        while (timeUnrest + events > top) events = MathF.BitDecrement(events);
        while (timeUnrest + events < bottom) events = MathF.BitIncrement(events);
        return MathF.Max(eventUnrest, events);
    }

    /// <summary>
    /// The event part at the end of an investigation: a peak at or above
    /// <paramref name="huntAt"/> brings the unrest at least to the top of
    /// hunting, one at or above <paramref name="searchAt"/> at least to the top
    /// of suspicious (<see cref="TopOf"/>, just below N + 1); otherwise nothing
    /// changes. So the scare holds its level for a whole <c>1/EventFade</c>,
    /// then the level goes down one step every <c>1/EventFade</c> (decision of
    /// 5 December 2026). The time cap does not apply here: a serious scare
    /// counts at every difficulty.
    /// </summary>
    public static float AfterInvestigation(float eventUnrest, float timeUnrest, float peak, float searchAt, float huntAt)
    {
        if (peak >= huntAt) return ToTopOf(eventUnrest, timeUnrest, AlertLevel.Hunting);
        if (peak >= searchAt) return ToTopOf(eventUnrest, timeUnrest, AlertLevel.Suspicious);
        return eventUnrest;
    }

    /// <summary>
    /// The event part of an actor roused to <paramref name="level"/> by the
    /// level's script (M2.5: guards who come in already hunting): the top of
    /// that level, as after a serious scare (<see cref="ToTopOf"/>), so the
    /// level holds for a whole <c>1/EventFade</c> and then goes down one step at
    /// a time (note to D-22). Never lowers the event part: an actor already
    /// higher stays where he is.
    /// </summary>
    public static float Rouse(float eventUnrest, float timeUnrest, AlertLevel level) =>
        ToTopOf(eventUnrest, timeUnrest, level);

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

    /// <summary>
    /// Suspicion after bumping into the actor for <paramref name="dt"/> seconds:
    /// <c>min(1, current + baseGain × dt)</c>. The gain is the archetype's base one,
    /// never scaled by difficulty or progression: contact is always immediate.
    /// </summary>
    public static float BumpSuspicion(float current, float baseGain, float dt) =>
        MathF.Min(1f, current + baseGain * dt);
}

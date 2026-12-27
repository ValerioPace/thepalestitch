using System;

namespace ThePaleStitch.Rules;

/// <summary>What the body is doing, as far as breath is concerned (M2.7, CR-063, D-48).</summary>
public enum Effort
{
    /// <summary>Running and moving: breath goes.</summary>
    Run,
    /// <summary>Walking and moving: breath slowly comes back.</summary>
    Walk,
    /// <summary>Creeping, standing still, or legs locked by an action: breath comes back fast.</summary>
    Rest,
}

/// <summary>
/// Pure arithmetic of the stamina, the breath of the character (M2.7, CR-063,
/// D-48; Design n. 6 §4 bis; Technical Guide §18.6). It holds everywhere, in
/// the street too, and only matters at zero: then the run is off until the
/// breath is back to a threshold, and holding Shift only walks. The numbers are
/// in <c>shared/player/stamina.tres</c>. No Godot types, no state; covered by unit tests.
/// </summary>
public static class StaminaRules
{
    /// <summary>The most breath a character has: <c>base + perSinew × Sinew</c> (85 + 5 × Nerbo: 95 for the cutpurse, 105 for the roof rat).</summary>
    public static float Max(float baseMax, float perSinew, int sinew) => baseMax + perSinew * sinew;

    /// <summary>
    /// The effort of a step: <see cref="Effort.Rest"/> when not
    /// <paramref name="moving"/>, otherwise by stance (creeping and a locked
    /// body count as rest).
    /// </summary>
    public static Effort EffortOf(bool running, bool walking, bool moving) =>
        !moving ? Effort.Rest
        : running ? Effort.Run
        : walking ? Effort.Walk
        : Effort.Rest;

    /// <summary>Change of breath per second for an effort: <c>−runCost</c>, <c>+walkGain</c> or <c>+restGain</c>.</summary>
    public static float Rate(Effort effort, float runCost, float walkGain, float restGain) => effort switch
    {
        Effort.Run => -runCost,
        Effort.Walk => walkGain,
        _ => restGain,
    };

    /// <summary>Breath after <paramref name="dt"/> seconds at <paramref name="rate"/>, kept within 0..max.</summary>
    public static float Advance(float value, float max, float rate, float dt) =>
        Math.Clamp(value + rate * dt, 0f, max);

    /// <summary>Breath after a one-off cost (the jump), never below zero.</summary>
    public static float Spend(float value, float cost) => MathF.Max(0f, value - cost);

    /// <summary>What a jump costs this trade (M2.18, D-59): <paramref name="cost"/> × <paramref name="tradeScale"/>.</summary>
    public static float JumpCost(float cost, float tradeScale) => cost * tradeScale;

    /// <summary>
    /// Breath per second at rest (M2.18, D-59): × <paramref name="tradeScale"/> only
    /// <paramref name="onRoofs"/>, where the level turns the jump on. Anywhere
    /// else the ordered number comes back untouched, the same for every trade.
    /// </summary>
    public static float RestGain(float gain, float tradeScale, bool onRoofs) => onRoofs ? gain * tradeScale : gain;

    /// <summary>
    /// Whether the character is out of breath: from the moment the breath
    /// reaches zero until it is back to <paramref name="recoverAt"/>.
    /// </summary>
    public static bool Exhausted(bool wasExhausted, float value, float recoverAt) =>
        value <= 0f || (wasExhausted && value < recoverAt);

    /// <summary>
    /// The second wind (D-54, the poisoner): the first time the breath reaches
    /// zero, it comes back at once to <paramref name="secondWind"/> instead of
    /// leaving the character out of breath. Once per attempt
    /// (<paramref name="used"/>); a second wind of 0 is none.
    /// </summary>
    public static bool TakesSecondWind(float value, float secondWind, bool used) =>
        value <= 0f && secondWind > 0f && !used;

    /// <summary>Whether a held run key runs: only with breath. Out of breath it walks.</summary>
    public static bool CanRun(bool exhausted) => !exhausted;
}

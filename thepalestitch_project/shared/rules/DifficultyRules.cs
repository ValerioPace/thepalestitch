using System;

namespace ThePaleStitch.Rules;

/// <summary>
/// One set of difficulty factors (decision D-22, Technical Guide §22.8): the
/// multipliers applied to the base numbers of the archetypes, which are those
/// of a guard at <i>normal</i> difficulty at the end of the game. A profile
/// holds two sets, one for the start and one for the end of the game; the
/// effective set of an attempt is <see cref="DifficultyRules.Resolve"/>.
/// Every field but <see cref="TimeUnrestCap"/>, <see cref="ExtraStopsPerPoint"/> and <see cref="SleeperExtraNoises"/>
/// (and <see cref="SleeperExtraNoises"/>) is a factor (1 = base value).
/// </summary>
/// <param name="ReactionTimeScale">Reaction: × the warning before a sharp turn (D-06).</param>
/// <param name="SuspicionGainScale">Reaction: × the growth of suspicion from sight and presence; never touches the instant alarm of D-05.</param>
/// <param name="ForgetScale">Reaction: × the speed of forgetting (higher forgets sooner).</param>
/// <param name="AlertGraceScale">Unrest: × the grace before time starts to count (CR-025).</param>
/// <param name="AlertTimeRateScale">Unrest: × the rate of time-driven unrest after the grace.</param>
/// <param name="EventUnrestScale">Unrest: × the weight of investigations and glimpses.</param>
/// <param name="EventFadeScale">Unrest: × the speed at which event unrest fades (higher calms sooner).</param>
/// <param name="TimeUnrestCap">Unrest: highest unrest, 0..3, reachable through time alone (a value, not a factor).</param>
/// <param name="LevelEffectScale">Unrest: intensity of the effects of the alert levels on cone and sight.</param>
/// <param name="ExtraStopsPerPoint">Reconnaissance: hiding places visited after each round point when suspicious (an integer).</param>
/// <param name="ExtraStopRadiusScale">Reconnaissance: × the radius of those extra stops.</param>
/// <param name="SearchPointsScale">Reconnaissance: × the hiding places checked by a search.</param>
/// <param name="HidingGlanceScale">Reconnaissance: × the share of glances aimed at hiding places.</param>
/// <param name="SweepScale">Reconnaissance: × the length of a lantern sweep.</param>
/// <param name="HeldWorkScale">Scripted moments: × the fixed seconds of a held work of the level (the dormer shutter to force, M2.5).</param>
/// <param name="ScriptedGraceScale">Scripted moments: × the written times of a level's scripted moments (the arrival of the guards in the trap, M2.5).</param>
/// <param name="ArrowReloadScale">Roofs: × the seconds between two arrows of an archer (M2.14).</param>
/// <param name="ArrowDamageScale">Roofs: × the health an arrow takes (M2.14).</param>
/// <param name="PursuitDelayScale">Roofs: × the seconds before the pursuers set out (M2.14).</param>
/// <param name="DescentDelayScale">Channel: × the seconds before the watch comes down the shaft (M2.16).</param>
/// <param name="SleeperExtraNoises">House: noises a sleeper bears beyond those of her archetype before she wakes the first time (an integer, M2.8).</param>
public readonly record struct DifficultyFactors(
    float ReactionTimeScale,
    float SuspicionGainScale,
    float ForgetScale,
    float AlertGraceScale,
    float AlertTimeRateScale,
    float EventUnrestScale,
    float EventFadeScale,
    float TimeUnrestCap,
    float LevelEffectScale,
    int ExtraStopsPerPoint,
    float ExtraStopRadiusScale,
    float SearchPointsScale,
    float HidingGlanceScale,
    float SweepScale,
    float ScriptedGraceScale,
    float HeldWorkScale,
    float ArrowReloadScale,
    float ArrowDamageScale,
    float PursuitDelayScale,
    float DescentDelayScale,
    int SleeperExtraNoises);

/// <summary>
/// Pure arithmetic of the difficulty profile (D-22): the effective factors of
/// an attempt are a linear interpolation between the factors at the start and
/// at the end of the game, by the progression through the game (0 = prologue,
/// 1 = end). No Godot types, no state; covered by unit tests.
/// </summary>
public static class DifficultyRules
{
    /// <summary>The progression actually used: clamped to [0, 1] (a value outside means a caller error, not a harder game).</summary>
    public static float Progression(float progression) =>
        float.IsNaN(progression) ? 0f : Math.Clamp(progression, 0f, 1f);

    /// <summary>
    /// Linear interpolation from <paramref name="start"/> to <paramref name="end"/>;
    /// <paramref name="t"/> is clamped to [0, 1]. Written so that both ends are exact.
    /// </summary>
    public static float Lerp(float start, float end, float t)
    {
        t = Progression(t);
        return start * (1f - t) + end * t;
    }

    /// <summary>Interpolation of an integer field, rounded half up: <c>floor(lerp + 0.5)</c>.</summary>
    public static int LerpInt(int start, int end, float t) =>
        (int)MathF.Floor(Lerp(start, end, t) + 0.5f);

    /// <summary>The effective factors at <paramref name="progression"/> through the game.</summary>
    public static DifficultyFactors Resolve(in DifficultyFactors start, in DifficultyFactors end, float progression)
    {
        float t = Progression(progression);
        return new DifficultyFactors(
            Lerp(start.ReactionTimeScale, end.ReactionTimeScale, t),
            Lerp(start.SuspicionGainScale, end.SuspicionGainScale, t),
            Lerp(start.ForgetScale, end.ForgetScale, t),
            Lerp(start.AlertGraceScale, end.AlertGraceScale, t),
            Lerp(start.AlertTimeRateScale, end.AlertTimeRateScale, t),
            Lerp(start.EventUnrestScale, end.EventUnrestScale, t),
            Lerp(start.EventFadeScale, end.EventFadeScale, t),
            Lerp(start.TimeUnrestCap, end.TimeUnrestCap, t),
            Lerp(start.LevelEffectScale, end.LevelEffectScale, t),
            LerpInt(start.ExtraStopsPerPoint, end.ExtraStopsPerPoint, t),
            Lerp(start.ExtraStopRadiusScale, end.ExtraStopRadiusScale, t),
            Lerp(start.SearchPointsScale, end.SearchPointsScale, t),
            Lerp(start.HidingGlanceScale, end.HidingGlanceScale, t),
            Lerp(start.SweepScale, end.SweepScale, t),
            Lerp(start.ScriptedGraceScale, end.ScriptedGraceScale, t),
            Lerp(start.HeldWorkScale, end.HeldWorkScale, t),
            Lerp(start.ArrowReloadScale, end.ArrowReloadScale, t),
            Lerp(start.ArrowDamageScale, end.ArrowDamageScale, t),
            Lerp(start.PursuitDelayScale, end.PursuitDelayScale, t),
            Lerp(start.DescentDelayScale, end.DescentDelayScale, t),
            LerpInt(start.SleeperExtraNoises, end.SleeperExtraNoises, t));
    }
}

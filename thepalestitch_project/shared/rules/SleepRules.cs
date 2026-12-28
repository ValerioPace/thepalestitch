using System;

namespace ThePaleStitch.Rules;

/// <summary>How deeply a sleeper sleeps (M2.8).</summary>
public enum SleepDepth
{
    /// <summary>Sound asleep.</summary>
    Sound,
    /// <summary>A noise has made her turn over: the <c>?</c> shows, another one may wake her.</summary>
    Restless,
    /// <summary>Awake: someone who listens and, once on her feet, sees.</summary>
    Awake,
}

/// <summary>
/// Pure arithmetic of the sleeper (M2.8, CR-003, CR-036): how many noises wake
/// her, when she settles, when she may sit up, how close is too close. No Godot
/// types, no state; the numbers come from <c>SleepProfile</c> and the difficulty.
/// </summary>
public static class SleepRules
{
    /// <summary>
    /// Noises that wake her now: the archetype's plus the difficulty's the first
    /// time; one alone once she has already got up in this attempt.
    /// </summary>
    public static int NoisesToWake(int archetype, int extra, bool hasWoken) =>
        hasWoken ? 1 : Math.Max(1, archetype + extra);

    /// <summary>Her sleep after <paramref name="heard"/> noises without a long enough silence between them.</summary>
    public static SleepDepth AfterNoises(int heard, int toWake) =>
        heard >= toWake ? SleepDepth.Awake : heard > 0 ? SleepDepth.Restless : SleepDepth.Sound;

    /// <summary>After this much silence she sleeps soundly again, and the noises before it no longer count.</summary>
    public static bool Settles(float silence, float settleSeconds) => silence >= settleSeconds;

    /// <summary>
    /// She may sit up: the sign has been over her head for at least the warning
    /// (D-06), however close together the noises came.
    /// </summary>
    public static bool MaySitUp(float signShown, float warning) => signShown >= warning;

    /// <summary>
    /// Distance on the floor from (<paramref name="x"/>, <paramref name="z"/>) to a
    /// body lying from the pillow (<paramref name="headX"/>, <paramref name="headZ"/>)
    /// along the unit direction (<paramref name="towardsX"/>, <paramref name="towardsZ"/>)
    /// for <paramref name="length"/> metres.
    /// </summary>
    public static float DistanceToBody(float x, float z, float headX, float headZ, float towardsX, float towardsZ, float length)
    {
        float dx = x - headX, dz = z - headZ;
        float along = Math.Clamp(dx * towardsX + dz * towardsZ, 0f, length);
        dx -= along * towardsX;
        dz -= along * towardsZ;
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>Close enough to touch her: strictly within <paramref name="radius"/>, on her storey.</summary>
    public static bool Touches(float distance, float radius, float height, float storeyTolerance) =>
        distance < radius && MathF.Abs(height) <= storeyTolerance;

    /// <summary>
    /// What she makes of what her eyes catch by candlelight (D-05): a lit head or
    /// chest is a man in the house, at any distance she can see.
    /// </summary>
    public static bool Screams(Verdict verdict) => verdict is Verdict.Recognised or Verdict.LitTorsoFar;
}

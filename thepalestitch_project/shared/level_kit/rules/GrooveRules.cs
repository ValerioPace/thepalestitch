using System;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Pure rules of the sluice picked by hand (M2.19, CR-065, D-62; ORDINE M2.19
/// §3): an iron turned over half a circle, a groove to feel for, a push, and the
/// water that strikes back. Angles are degrees, 0 to 180. No Godot types; the
/// numbers are in <c>shared/level_kit/dam/groove.tres</c>.
/// </summary>
public static class GrooveRules
{
    /// <summary>The iron turns over this many degrees.</summary>
    public const float HalfCircle = 180f;

    /// <summary>
    /// How well the iron sits, 0..1: 0 away from the groove, growing from the
    /// edge of the warning to the edge of the groove, 1 in it. Both widths are
    /// whole ones, from side to side.
    /// </summary>
    public static float Grip(float angle, float groove, float exact, float warning)
    {
        float off = MathF.Abs(angle - groove);
        if (off <= exact / 2f) return 1f;
        if (off >= warning / 2f) return 0f;
        // Never 1 outside the groove: near is not in.
        return 0.8f * (warning / 2f - off) / (warning / 2f - exact / 2f);
    }

    /// <summary>Whether a push goes in.</summary>
    public static bool Seated(float grip) => grip >= 1f;

    /// <summary>
    /// Where the next groove is: <paramref name="roll"/> 0..1 over what is left of the
    /// half circle, a <paramref name="margin"/> off its ends and at least
    /// <paramref name="apart"/> from <paramref name="previous"/> (negative = there is none).
    /// </summary>
    public static float Place(float roll, float previous, float margin, float apart)
    {
        float from = margin, to = HalfCircle - margin;
        if (previous < 0f) return from + roll * (to - from);
        float below = MathF.Max(0f, previous - apart - from), above = MathF.Max(0f, to - (previous + apart));
        if (below + above <= 0f) return previous < HalfCircle / 2f ? to : from;
        float at = roll * (below + above);
        return at < below ? from + at : previous + apart + (at - below);
    }

    /// <summary>Degrees a second: a touch is slow and fine, a held key gets faster over <paramref name="ramp"/> seconds; the iron drags where it grips.</summary>
    public static float TurnSpeed(float held, float slow, float fast, float ramp, float grip, float drag)
    {
        float share = ramp > 0f ? Math.Clamp(held / ramp, 0f, 1f) : 1f;
        return (slow + (fast - slow) * share) * (1f - drag * grip);
    }

    /// <summary>Share of the push after a step: it grows while pushed in, and springs back when let go.</summary>
    public static float Push(float share, bool pushing, float seconds, float springBack, float dt) =>
        pushing ? MathF.Min(1f, share + dt / seconds) : MathF.Max(0f, share - springBack * dt);

    /// <summary>Seconds between two blows of the water.</summary>
    public static float Wait(float roll, float least, float most) => least + roll * (most - least);

    /// <summary>Whether the boards groan now: the last <paramref name="warning"/> seconds before the blow.</summary>
    public static bool Groans(float left, float warning) => left <= warning;

    /// <summary>The iron after a blow of the water found it pushed in: knocked aside, inside the half circle.</summary>
    public static float Kicked(float angle, float roll, float degrees)
    {
        float side = roll < 0.5f ? -1f : 1f;
        float to = angle + side * degrees;
        return to is >= 0f and <= HalfCircle ? to : angle - side * degrees;
    }
}

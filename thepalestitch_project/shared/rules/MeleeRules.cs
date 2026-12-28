using System;
using System.Numerics;

namespace ThePaleStitch.Rules;

/// <summary>
/// Pure arithmetic of the fight (M2.20, CR-070; Design n. 9 §6): who a blow
/// reaches, how long it takes, when a man goes down and when the staff breaks.
/// Everything is seen from above: a <see cref="Vector2"/> is (X, Z) in metres,
/// and a facing is a vector, of any length. The numbers are in the .tres of
/// <c>shared/player/staff.tres</c>, <c>shared/level_kit/melee/</c> and
/// <c>shared/level_kit/rats/</c>. No Godot types, no state; covered by unit tests.
/// </summary>
public static class MeleeRules
{
    /// <summary>Points of blows are compared with this much slack: two blows of 1.5 are three.</summary>
    private const float Slack = 1e-3f;

    /// <summary>Seconds of a part of the swing: out of breath it takes <paramref name="windedScale"/> times as long.</summary>
    public static float Seconds(float seconds, bool winded, float windedScale) => winded ? seconds * windedScale : seconds;

    /// <summary>Degrees, 0..180, between a facing and the way to a point; 0 if the point is where he stands.</summary>
    public static float Degrees(Vector2 facing, Vector2 to)
    {
        float lengths = facing.Length() * to.Length();
        if (lengths < 1e-6f) return 0f;
        return MathF.Acos(Math.Clamp(Vector2.Dot(facing, to) / lengths, -1f, 1f)) * 180f / MathF.PI;
    }

    /// <summary>Whether a sweep of <paramref name="arcDegrees"/> centred on <paramref name="facing"/> reaches a point, from axis to axis.</summary>
    public static bool Sweeps(Vector2 from, Vector2 facing, Vector2 to, float reach, float arcDegrees)
    {
        Vector2 way = to - from;
        return way.LengthSquared() <= reach * reach && Degrees(facing, way) <= arcDegrees / 2f;
    }

    /// <summary>
    /// Whether a blade that comes down along <paramref name="facing"/> cuts a
    /// point: within reach, and no more than <paramref name="halfWidth"/> off
    /// the line. Whoever steps aside is out of the line, however near.
    /// </summary>
    public static bool Cuts(Vector2 from, Vector2 facing, Vector2 to, float reach, float halfWidth)
    {
        Vector2 way = to - from;
        if (way.LengthSquared() > reach * reach) return false;
        float length = facing.Length();
        if (length < 1e-6f) return false;
        Vector2 along = facing / length;
        if (Vector2.Dot(way, along) < 0f) return false;
        return MathF.Abs(way.X * along.Y - way.Y * along.X) <= halfWidth;
    }

    /// <summary>Which way a step goes: where the keys say, or backwards with no key.</summary>
    public static Vector2 StepWay(Vector2 keys, Vector2 facing)
    {
        Vector2 way = keys.LengthSquared() > 0.01f ? keys : -facing;
        float length = way.Length();
        return length < 1e-6f ? Vector2.Zero : way / length;
    }

    /// <summary>
    /// Whether a man is open to a blow (D-63): his own has just missed, or it
    /// comes from more than <paramref name="beyondDegrees"/> away from where he
    /// looks, from behind or well to the side.
    /// </summary>
    public static bool Open(bool hasMissed, Vector2 facing, Vector2 toStriker, float beyondDegrees) =>
        hasMissed || Degrees(facing, toStriker) > beyondDegrees;

    /// <summary>What a blow counts for: more if well placed, for the trade that knows how (D-63).</summary>
    public static float Weight(bool open, float plain, float wellPlaced) => open ? wellPlaced : plain;

    /// <summary>Whether the blows taken put him down.</summary>
    public static bool Felled(float taken, float needed) => taken >= needed - Slack;

    /// <summary>Blows still felt: after <paramref name="seconds"/> without a new one, one is gone (then the count starts again).</summary>
    public static float Shaken(float taken, float since, float seconds) =>
        since >= seconds ? MathF.Max(0f, taken - 1f) : taken;

    /// <summary>Whether the staff breaks: on the blow that fells the last man it can fell.</summary>
    public static bool Breaks(int menFelled, int menPerStaff) => menPerStaff > 0 && menFelled >= menPerStaff;

    /// <summary>Whether one more may attack now.</summary>
    public static bool MayAttack(int attacking, int most) => attacking < most;

    /// <summary>
    /// Whether blow number <paramref name="blow"/> (from 0) is a charged one:
    /// one in every <paramref name="every"/>, at the place <paramref name="roll"/>
    /// (0..every−1, from the seed, drawn anew for each group).
    /// </summary>
    public static bool Charged(int blow, int every, int roll) => every > 0 && blow % every == roll;
}

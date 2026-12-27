using System;
using System.Numerics;

namespace ThePaleStitch.Rules;

/// <summary>
/// Pure arithmetic of the arrows (M2.14, CR-064; Design n. 6 §4): the flight is
/// a formula, not a physics body. The time of flight T is chosen, the launch
/// velocity follows, and the arrow at any time t of its flight is known.
/// No Godot types, no state; covered by unit tests. The numbers are in
/// <c>shared/level_kit/arrows/*.tres</c>.
/// </summary>
public static class ArrowRules
{
    /// <summary>
    /// Launch velocity that brings an arrow from <paramref name="from"/> to
    /// <paramref name="target"/> in <paramref name="flight"/> seconds:
    /// <c>(target − from − ½·g·T²) ÷ T</c>, with g the vector of gravity.
    /// </summary>
    public static Vector3 Launch(Vector3 from, Vector3 target, Vector3 gravity, float flight)
    {
        if (!(flight > 0f)) throw new ArgumentOutOfRangeException(nameof(flight), "the flight must last more than 0 s");
        return (target - from - 0.5f * flight * flight * gravity) / flight;
    }

    /// <summary>Where the arrow is <paramref name="t"/> seconds after the launch.</summary>
    public static Vector3 At(Vector3 from, Vector3 launch, Vector3 gravity, float t) =>
        from + launch * t + 0.5f * t * t * gravity;

    /// <summary>Velocity of the arrow <paramref name="t"/> seconds after the launch: where its point looks.</summary>
    public static Vector3 VelocityAt(Vector3 launch, Vector3 gravity, float t) => launch + gravity * t;

    /// <summary>
    /// Where a target will be in <paramref name="flight"/> seconds if it keeps
    /// going as now, on its own height: only the horizontal velocity counts.
    /// </summary>
    public static Vector3 Lead(Vector3 position, Vector3 velocity, float flight) =>
        position + new Vector3(velocity.X, 0f, velocity.Z) * flight;

    /// <summary>Speed along a lane, m/s: that of the man, negative if he goes back (<paramref name="towards"/> below 0).</summary>
    public static float AlongWay(float speed, float towards) => towards < 0f ? -speed : speed;

    /// <summary>
    /// The error of the hand: a point within <paramref name="radius"/> of
    /// <paramref name="target"/>, on its height, even over the disc. The two
    /// rolls are 0..1, from the seed of the attempt.
    /// </summary>
    public static Vector3 Scatter(Vector3 target, float radius, float rollAngle, float rollRadius)
    {
        float r = radius * MathF.Sqrt(Math.Clamp(rollRadius, 0f, 1f));
        float a = 2f * MathF.PI * rollAngle;
        return target + new Vector3(r * MathF.Cos(a), 0f, r * MathF.Sin(a));
    }

    /// <summary>
    /// Shortest distance between the path of an arrow in one step
    /// (<paramref name="a0"/> → <paramref name="a1"/>) and a body, the segment
    /// <paramref name="b0"/> → <paramref name="b1"/> from its feet to its head;
    /// <paramref name="share"/> is how far along the step, 0..1, it is reached.
    /// </summary>
    public static float Distance(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, out float share)
    {
        Vector3 u = a1 - a0, v = b1 - b0, w = a0 - b0;
        float a = Vector3.Dot(u, u), b = Vector3.Dot(u, v), c = Vector3.Dot(v, v);
        float d = Vector3.Dot(u, w), e = Vector3.Dot(v, w);
        float den = a * c - b * b;
        const float eps = 1e-9f;
        float s = a <= eps ? 0f : den > eps ? Math.Clamp((b * e - c * d) / den, 0f, 1f) : 0f;
        float t = c <= eps ? 0f : (b * s + e) / c;
        // The point on the body is clamped first, then the one on the arrow follows it.
        if (t < 0f || t > 1f || c <= eps)
        {
            t = Math.Clamp(t, 0f, 1f);
            s = a <= eps ? 0f : Math.Clamp((t * b - d) / a, 0f, 1f);
        }
        share = s;
        return Vector3.Distance(a0 + u * s, b0 + v * t);
    }

    /// <summary>Whether an archer may loose: his first arrow, his last one and the bow drawn, all in seconds of the section.</summary>
    /// <param name="clock">Seconds since the section started.</param>
    /// <param name="sinceLoosed">Seconds since his last arrow; infinite if he never loosed.</param>
    public static bool MayDraw(float clock, float sinceLoosed, float firstArrow, float reload, float draw) =>
        clock + draw >= firstArrow && sinceLoosed + draw >= reload;

    /// <summary>
    /// The arrow to use next out of a fixed set (CR-059): a free one if there
    /// is any, else the one stuck for longest; −1 if every arrow is in flight.
    /// <paramref name="stuckAt"/> holds, per arrow, a growing number given when
    /// it stuck, <see cref="Free"/> or <see cref="Flying"/>.
    /// </summary>
    public static int Next(ReadOnlySpan<long> stuckAt)
    {
        int best = -1;
        for (int i = 0; i < stuckAt.Length; i++)
        {
            if (stuckAt[i] == Free) return i;
            if (stuckAt[i] == Flying) continue;
            if (best < 0 || stuckAt[i] < stuckAt[best]) best = i;
        }
        return best;
    }

    /// <summary>State of an arrow never loosed, or gone.</summary>
    public const long Free = 0;
    /// <summary>State of an arrow in the air: never taken.</summary>
    public const long Flying = -1;
}

using System;

namespace ThePaleStitch.Rules;

/// <summary>The parts of a body a guard can catch sight of (CR-023).</summary>
public enum BodyPart
{
    Head,
    Chest,
    ShoulderLeft,
    ShoulderRight,
    Hip,
    KneeLeft,
    KneeRight,
}

/// <summary>
/// A sampled point of the body, relative to the feet: <see cref="Side"/> metres
/// to the body's right, <see cref="Height"/> metres up when standing.
/// <see cref="Torso"/> marks head and chest: the parts that give a man away.
/// </summary>
public readonly record struct BodyPoint(BodyPart Part, float Side, float Height, bool Torso);

/// <summary>What a guard makes of what his focal eyes catch in one instant.</summary>
public enum Verdict
{
    /// <summary>Nothing he can make out.</summary>
    Nothing,
    /// <summary>A dark shape: suspicion creeps up, faster the more it stands out and if it moves.</summary>
    Shape,
    /// <summary>A lit shoulder, arm or leg: strong suspicion, not certainty (D-05).</summary>
    LitLimb,
    /// <summary>A lit torso too far to recognise: suspicion climbs fast, the alarm is possible.</summary>
    LitTorsoFar,
    /// <summary>A lit torso close enough to recognise the face: instant alarm (D-05).</summary>
    Recognised,
}

/// <summary>Where a point falls in a guard's field of view.</summary>
public enum ViewZone
{
    Outside,
    /// <summary>Wide and short: catches light and movement, makes him turn, never raises the alarm.</summary>
    Peripheral,
    /// <summary>Narrow and long: where he actually looks.</summary>
    Focal,
}

/// <summary>
/// Pure perception arithmetic for the guards (CR-023, CR-024): which parts of
/// the body are sampled, how bright a part looks to a guard, what he concludes
/// from it and how often he glances about. No Godot types, no state; covered by
/// unit tests. Default thresholds live here; the guard exposes the tunable ones
/// to the Inspector.
/// </summary>
public static class PerceptionRules
{
    /// <summary>Seven points that follow the posture: head, chest, shoulders, hip, knees.</summary>
    public static readonly BodyPoint[] Body =
    {
        new(BodyPart.Head, 0f, 1.60f, true),
        new(BodyPart.Chest, 0f, 1.20f, true),
        new(BodyPart.ShoulderLeft, -0.24f, 1.40f, false),
        new(BodyPart.ShoulderRight, 0.24f, 1.40f, false),
        new(BodyPart.Hip, 0f, 0.90f, false),
        new(BodyPart.KneeLeft, -0.12f, 0.45f, false),
        new(BodyPart.KneeRight, 0.12f, 0.45f, false),
    };

    /// <summary>Index of the head and of the chest in <see cref="Body"/>: presence is felt at the head, a turn aims at the chest.</summary>
    public const int HeadIndex = 0, ChestIndex = 1;

    /// <summary>Heights shrink to this share when creeping (the model crouches to the same 82 %).</summary>
    public const float CrouchScale = 0.82f;

    /// <summary>A part at or above this salience is "caught in the light".</summary>
    public const float LitAt = 0.30f;

    /// <summary>Below this salience a part cannot be made out at all.</summary>
    public const float MinSalience = 0.08f;

    /// <summary>Within this distance a lit torso is a face he recognises.</summary>
    public const float RecognizeRange = 10f;

    /// <summary>Suspicion set at once by a lit limb in the focal cone.</summary>
    public const float StrongSuspicion = 0.6f;

    /// <summary>Limbs, the periphery and presence never push suspicion past this: the alarm needs the torso.</summary>
    public const float WithoutTorsoCap = 0.9f;

    /// <summary>A dark limb counts this much of a dark torso.</summary>
    public const float DarkLimbWeight = 0.5f;

    /// <summary>Within this radius a standing man is felt even outside the cone: breath, cloth, a shadow (D-05).</summary>
    public const float PresenceStanding = 2.5f;

    /// <summary>Same, crouched and creeping: you must be all but touching him.</summary>
    public const float PresenceCrouched = 1.0f;

    /// <summary>Shortest wait between two spontaneous glances, seconds.</summary>
    public const float MinGlanceGap = 2.5f;

    /// <summary>Longest wait between two glances, as a multiple of the mean: no guard daydreams for a minute.</summary>
    public const float MaxGlanceGapOfMean = 2.5f;

    /// <summary>
    /// A point <paramref name="dy"/> metres above the eyes (negative: below) is
    /// within the vertical band of sight, presence and bump (D-43): true when
    /// <c>−below ≤ dy ≤ above</c>, edges included. On one floor it always is:
    /// eyes at 1.62 m, body points between about 0.1 and 1.7 m, so |dy| ≤ 1.52 m.
    /// </summary>
    public static bool InBand(float dy, float below, float above) => dy >= -below && dy <= above;

    /// <summary>Height of a sampled point, scaled by posture.</summary>
    public static float PointHeight(BodyPoint point, bool crouched) => point.Height * (crouched ? CrouchScale : 1f);

    /// <summary>How bright a part looks to a guard, 0..1: light on it × garb and trade × stance.</summary>
    public static float Salience(float light, float characterVisibility, float stanceFactor) =>
        Math.Clamp(light * characterVisibility * stanceFactor, 0f, 1f);

    /// <summary>1 at the eyes, 0.25 at the end of the cone: far things are harder to make out.</summary>
    public static float Nearness(float distance, float range) =>
        0.25f + 0.75f * Math.Clamp(1f - distance / MathF.Max(range, 0.01f), 0f, 1f);

    /// <summary>Which part of the field of view a point falls in.</summary>
    /// <param name="angleDegrees">Horizontal angle between the guard's facing and the point.</param>
    public static ViewZone Zone(float angleDegrees, float distance,
        float focalHalfAngle, float focalRange, float peripheralHalfAngle, float peripheralRange)
    {
        float angle = MathF.Abs(angleDegrees);
        if (angle <= focalHalfAngle && distance <= focalRange) return ViewZone.Focal;
        if (angle <= peripheralHalfAngle && distance <= peripheralRange) return ViewZone.Peripheral;
        return ViewZone.Outside;
    }

    /// <summary>
    /// What the focal eyes make of the brightest visible torso point and the
    /// brightest visible limb point (decision D-05).
    /// </summary>
    public static Verdict Judge(float torsoSalience, float limbSalience, float distance, float recognizeRange = RecognizeRange)
    {
        if (torsoSalience >= LitAt) return distance <= recognizeRange ? Verdict.Recognised : Verdict.LitTorsoFar;
        if (limbSalience >= LitAt) return Verdict.LitLimb;
        if (MathF.Max(torsoSalience, limbSalience) >= MinSalience) return Verdict.Shape;
        return Verdict.Nothing;
    }

    /// <summary>
    /// Suspicion after one instant of focal sight. Only a torso can reach the
    /// alarm (1); everything else stops at <see cref="WithoutTorsoCap"/>.
    /// </summary>
    public static float SuspicionAfterSight(float current, Verdict verdict, float torsoSalience, float limbSalience,
        float nearness, float gain, float dt, bool moving = false)
    {
        switch (verdict)
        {
            case Verdict.Recognised:
                return 1f;
            case Verdict.LitTorsoFar:
                return MathF.Min(1f, current + torsoSalience * nearness * gain * dt);
            case Verdict.LitLimb:
            {
                float raised = MathF.Max(current, StrongSuspicion);
                return MathF.Max(current, MathF.Min(WithoutTorsoCap, raised + limbSalience * nearness * gain * dt));
            }
            case Verdict.Shape:
            {
                float evidence = MathF.Max(torsoSalience, limbSalience * DarkLimbWeight) * ShapeContrast(MathF.Max(torsoSalience, limbSalience));
                if (moving) evidence *= MovingShapeFactor;
                float limit = torsoSalience >= MinSalience ? 1f : WithoutTorsoCap;
                return MathF.Max(current, MathF.Min(limit, current + evidence * nearness * gain * dt));
            }
            default:
                return current;
        }
    }

    /// <summary>A moving dark shape catches the eye this many times more than a still one.</summary>
    public const float MovingShapeFactor = 2f;

    /// <summary>
    /// How much a dark shape stands out from the dark, 0..1: nothing at
    /// <see cref="MinSalience"/>, fully at <see cref="LitAt"/>. A figure barely
    /// above the threshold, standing still in deep shade, is almost never made out.
    /// </summary>
    public static float ShapeContrast(float salience) =>
        Math.Clamp((salience - MinSalience) / (LitAt - MinSalience), 0f, 1f);

    /// <summary>Radius within which the guard feels someone standing near him.</summary>
    public static float PresenceRadius(bool crouched) => crouched ? PresenceCrouched : PresenceStanding;

    /// <summary>
    /// Suspicion after an instant of felt presence: grows faster the closer,
    /// never reaches the alarm.
    /// </summary>
    public static float SuspicionFromPresence(float current, float distance, float radius, float gain, float dt)
    {
        if (distance > radius) return current;
        float closeness = Math.Clamp(1f - distance / MathF.Max(radius, 0.01f), 0f, 1f);
        return MathF.Max(current, MathF.Min(WithoutTorsoCap, current + (0.25f + 0.75f * closeness) * gain * dt));
    }

    /// <summary>
    /// Seconds to the next spontaneous glance: exponential, so glances cannot
    /// be timed, clamped between <see cref="MinGlanceGap"/> and 2.5 × the mean, with mean
    /// <c><paramref name="calmMean"/> × 0.5^<paramref name="halvings"/></c> (decision D-06): the exponent
    /// is <see cref="AwarenessRules.GlanceExponent"/>, 0 when calm and at ease, 1 when uneasy, the alert
    /// level above. <paramref name="uniform"/> is a draw in [0, 1).
    /// </summary>
    public static float NextGlanceDelay(double uniform, float calmMean, int halvings)
    {
        float mean = calmMean;
        for (int i = 0; i < halvings; i++) mean *= 0.5f;
        double u = Math.Clamp(uniform, 0.0, 0.999999);
        float delay = (float)(-mean * Math.Log(1.0 - u));
        return Math.Clamp(delay, MinGlanceGap, MathF.Max(MinGlanceGap, mean * MaxGlanceGapOfMean));
    }
}

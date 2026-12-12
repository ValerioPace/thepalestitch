namespace ThePaleStitch.Rules;

/// <summary>
/// Pure arithmetic of the alert network (CR-034, ORDINE M1.7 §4.3, scelte S2
/// e S3; Technical Guide §22.8). What an actor gets from a companion of his
/// faction, a shout heard or a companion seen searching, is a step of the
/// alert level, never the position of the intruder. No Godot types, no state;
/// covered by unit tests.
/// </summary>
public static class GroupRules
{
    /// <summary>The highest level the sight of a companion can lead to (S3): never the hunt.</summary>
    public const AlertLevel SightCeiling = AlertLevel.Suspicious;

    /// <summary>The level a shout of a companion leads to, at least (S2).</summary>
    public const AlertLevel ShoutFloor = AlertLevel.Suspicious;

    /// <summary>
    /// An actor shouts when he enters the hunt from below, or when he raises
    /// the alarm (S2); once, even when both happen in the same step.
    /// </summary>
    public static bool Shouts(AlertLevel before, AlertLevel after, bool wasAlarmed, bool alarmed) =>
        (alarmed && !wasAlarmed) || (after == AlertLevel.Hunting && before != AlertLevel.Hunting);

    /// <summary>The level after a companion's shout: at least <see cref="ShoutFloor"/>, never lower.</summary>
    public static AlertLevel LevelAfterShout(AlertLevel level) =>
        level >= ShoutFloor ? level : ShoutFloor;

    /// <summary>The level after seeing a companion search: one step up, at most <see cref="SightCeiling"/>, never lower.</summary>
    public static AlertLevel LevelAfterSight(AlertLevel level) =>
        level >= SightCeiling ? level : level + 1;

    /// <summary>
    /// The event part of the unrest after a companion's shout: the unrest goes
    /// up to the top of <see cref="ShoutFloor"/> (<see cref="AwarenessRules.ToTopOf"/>),
    /// as after a serious scare, so the level holds for a whole <c>1/EventFade</c>;
    /// an unrest already there or higher does not change.
    /// </summary>
    public static float EventsAfterShout(float eventUnrest, float timeUnrest) =>
        AwarenessRules.ToTopOf(eventUnrest, timeUnrest, ShoutFloor);

    /// <summary>
    /// The event part of the unrest after seeing a companion search: the unrest
    /// goes up to the top of the next level (<see cref="LevelAfterSight"/>);
    /// at <see cref="SightCeiling"/> or above nothing changes.
    /// </summary>
    public static float EventsAfterSight(float eventUnrest, float timeUnrest)
    {
        AlertLevel level = AwarenessRules.Level(AwarenessRules.Unrest(timeUnrest, eventUnrest));
        if (level >= SightCeiling) return eventUnrest;
        return AwarenessRules.ToTopOf(eventUnrest, timeUnrest, LevelAfterSight(level));
    }

    /// <summary>A noise is ignored when it is a footstep of a companion; shouts never are.</summary>
    public static bool Ignores(bool footstep, bool fromCompanion) => footstep && fromCompanion;
}

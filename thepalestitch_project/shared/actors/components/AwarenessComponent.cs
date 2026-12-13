using Godot;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Actors;

/// <summary>
/// How worried the actor is: suspicion from 0 (at ease) to 1 (alarm), the peak
/// reached during the current investigation, and the alert level (CR-025, D-07):
/// calm, restless, suspicious, hunting. Each method is one way the senses or
/// the brain can feed it; the formulas are in <see cref="PerceptionRules"/>,
/// <see cref="StealthRules"/> and <see cref="AwarenessRules"/>. The brain drives
/// it inside its step: no process callback of its own (G8).
/// </summary>
public partial class AwarenessComponent : Node, IActorComponent
{
    /// <summary>The numbers of awareness, from the archetype.</summary>
    public AwarenessProfile Profile => _actor.Archetype.Awareness;

    /// <summary>Suspicion per second from focal sight in this attempt: base × <c>SuspicionGainScale</c> (D-22). The instant alarm of D-05 does not depend on it.</summary>
    public float VisionGain => Profile.VisionGain * _actor.Pace.SuspicionGainScale;

    /// <summary>Suspicion per second from felt presence in this attempt: base × <c>SuspicionGainScale</c> (D-22).</summary>
    public float PresenceGain => Profile.PresenceGain * _actor.Pace.SuspicionGainScale;

    /// <summary>Suspicion lost per second in this attempt: base × <c>ForgetScale</c> (D-22).</summary>
    public float Forget => Profile.Forget * _actor.Pace.ForgetScale;

    /// <summary>Suspicion at which the actor leaves what he is doing to go and look.</summary>
    public float InvestigateAt => Profile.InvestigateAt;

    /// <summary>Uneasy: the ? shows and glances come more often.</summary>
    public bool Uneasy => Suspicion >= Profile.UneasyAt;

    private Actor _actor;

    /// <summary>0 = at ease, 1 = alarm.</summary>
    public float Suspicion { get; private set; }

    /// <summary>Highest suspicion of the current investigation (CR-026: above a threshold he searches).</summary>
    public float Peak { get; set; }

    /// <summary>What the focal eyes concluded in the last step.</summary>
    public Verdict LastVerdict { get; private set; }

    /// <summary>Highest salience seen in the focal cone in the last step, 0..1 (debug overlay).</summary>
    public float LastSight { get; private set; }

    public bool Alarming => Suspicion >= 1f;

    public void Attach(Actor actor) => _actor = actor;

    /// <summary>The focal eyes concluded something (D-05); the gain is that of the alert level.</summary>
    public void See(in Percepts p, float dt)
    {
        LastVerdict = p.Verdict;
        LastSight = Mathf.Max(p.Torso, p.Limb);
        if (p.Verdict != Verdict.Nothing)
            Suspicion = PerceptionRules.SuspicionAfterSight(Suspicion, p.Verdict, p.Torso, p.Limb, p.Nearness, FocalGain, dt, p.Moving);
    }

    /// <summary>Light or movement at the edge of the eye: at least a doubt.</summary>
    public void CatchPeripheral() => Suspicion = Mathf.Max(Suspicion, Profile.PeripheralSuspicion);

    /// <summary>A man within reach is felt, more strongly the closer he is.</summary>
    public void FeelPresence(float distance, float radius, float dt) =>
        Suspicion = PerceptionRules.SuspicionFromPresence(Suspicion, distance, radius, PresenceGain, dt);

    /// <summary>
    /// Bumping into him: no doubt left, whatever the light. Uses the archetype's
    /// base focal gain, not <see cref="VisionGain"/>: contact stays immediate at
    /// every difficulty and progression (ORDINE M1.6 §11).
    /// </summary>
    public void Bump(float dt) => Suspicion = AwarenessRules.BumpSuspicion(Suspicion, Profile.VisionGain, dt);

    /// <summary>Nothing perceived: suspicion fades, slower when <paramref name="rate"/> is below 1.</summary>
    public void Fade(float rate, float dt) => Suspicion = Mathf.Max(0f, Suspicion - Forget * rate * dt);

    /// <summary>A noise heard at <paramref name="distance"/> from the ears; never lowers suspicion, never alarms.</summary>
    public void Hear(float distance, float radius) =>
        Suspicion = StealthRules.SuspicionAfterHearing(Suspicion, distance, radius, Profile.InvestigateAt);

    public void TrackPeak() => Peak = Mathf.Max(Peak, Suspicion);

    // ------------------------------------------------------------ companions (CR-034)

    /// <summary>A companion's shout was heard: the level goes at least to suspicious (<see cref="GroupRules.EventsAfterShout"/>). Suspicion does not change: he has not perceived the intruder.</summary>
    public void HearShout() =>
        _eventUnrest = GroupRules.EventsAfterShout(_eventUnrest, _timeUnrest);

    /// <summary>A companion was seen searching: one step up, at most suspicious (<see cref="GroupRules.EventsAfterSight"/>).</summary>
    public void SeeCompanion() =>
        _eventUnrest = GroupRules.EventsAfterSight(_eventUnrest, _timeUnrest);

    // ------------------------------------------------------------ alert (CR-025)

    private float _elapsed;
    private float _timeUnrest;
    private float _eventUnrest;
    private bool _timeFrozen;
    private AlertLevel? _forced;

    /// <summary>Seconds of play since the actor entered the level, summed with the brain's step (stops while <see cref="TimeFrozen"/>).</summary>
    public float Elapsed => _elapsed;

    /// <summary>The time part of the unrest: never goes down, stops at <see cref="TimeUnrestCap"/>.</summary>
    public float TimeUnrest => _timeUnrest;

    /// <summary>The event part of the unrest: rises with investigations and sharp turns, fades in a quiet round.</summary>
    public float EventUnrest => _eventUnrest;

    /// <summary>The hidden number behind the levels, 0..3: <c>min(3, time + events)</c>.</summary>
    public float Unrest => AwarenessRules.Unrest(_timeUnrest, _eventUnrest);

    /// <summary>The level given by <see cref="Unrest"/>, whatever is forced.</summary>
    public AlertLevel NaturalLevel => AwarenessRules.Level(Unrest);

    /// <summary>The alert level (D-07): the only thing the conduct depends on. A forced level (development) wins.</summary>
    public AlertLevel Level => _forced ?? NaturalLevel;

    /// <summary>How many times the mean between glances is halved now (D-06).</summary>
    public int GlanceExponent => AwarenessRules.GlanceExponent(Level, Uneasy);

    /// <summary>Effective grace of this attempt, seconds: base × <c>AlertGraceScale</c>.</summary>
    public float AlertGrace => Profile.AlertGrace * _actor.Pace.AlertGraceScale;

    /// <summary>Effective rate of the time part, per second: base × <c>AlertTimeRateScale</c>. Its inverse is the time per level.</summary>
    public float AlertTimeRate => Profile.AlertTimeRate * _actor.Pace.AlertTimeRateScale;

    /// <summary>Highest unrest time alone can give in this attempt (<c>TimeUnrestCap</c>, a value).</summary>
    public float TimeUnrestCap => _actor.Pace.TimeUnrestCap;

    /// <summary>Effective unrest of an investigation started from the round: base × <c>EventUnrestScale</c>.</summary>
    public float InvestigateUnrest => Profile.InvestigateUnrest * _actor.Pace.EventUnrestScale;

    /// <summary>Effective unrest of a sharp turn caused by something perceived: base × <c>EventUnrestScale</c>.</summary>
    public float GlimpseUnrest => Profile.GlimpseUnrest * _actor.Pace.EventUnrestScale;

    /// <summary>Effective fade of the event part, per second: base × <c>EventFadeScale</c>. Its inverse is the time to lose one level.</summary>
    public float EventFade => Profile.EventFade * _actor.Pace.EventFadeScale;

    /// <summary>Intensity of the level's effects on cone and sight in this attempt (<c>LevelEffectScale</c>).</summary>
    public float LevelEffectScale => _actor.Pace.LevelEffectScale;

    /// <summary>The effects of the current level; null when calm (base values).</summary>
    public AlertLevelProfile LevelEffects => Profile.Effects(Level);

    /// <summary>× the rest at the points of the round (not scaled by the difficulty).</summary>
    public float WaitScale => LevelEffects?.WaitScale ?? 1f;

    /// <summary>× the step of the round (not scaled by the difficulty).</summary>
    public float SpeedScale => LevelEffects?.SpeedScale ?? 1f;

    /// <summary>Degrees added on each side of the focal cone: level bonus × <c>LevelEffectScale</c>.</summary>
    public float ViewHalfAngleBonus =>
        LevelEffects is { } fx ? AwarenessRules.ViewHalfAngleBonus(fx.ViewHalfAngleBonusDegrees, LevelEffectScale) : 0f;

    /// <summary>× the focal sight gain from the level: <c>1 + (VisionGainScale − 1) × LevelEffectScale</c>.</summary>
    public float SightGainFactor =>
        LevelEffects is { } fx ? AwarenessRules.VisionGainFactor(fx.VisionGainScale, LevelEffectScale) : 1f;

    /// <summary>Gain of focal sight now: <see cref="VisionGain"/> × <see cref="SightGainFactor"/>.</summary>
    public float FocalGain => VisionGain * SightGainFactor;

    /// <summary>The level is forced (development only).</summary>
    public AlertLevel? ForcedLevel => _forced;

    /// <summary>The time part is frozen (development only).</summary>
    public bool TimeFrozen => _timeFrozen;

    /// <summary>One step of the brain: time in the level goes on and the time part follows it.</summary>
    public void PassTime(float dt)
    {
        if (_timeFrozen) return;
        _elapsed += dt;
        _timeUnrest = AwarenessRules.TimeUnrest(_elapsed, AlertGrace, AlertTimeRate, TimeUnrestCap);
    }

    /// <summary>An investigation starts from the round or the hunt.</summary>
    public void OnInvestigationStarted() =>
        _eventUnrest = AwarenessRules.AddEvent(_eventUnrest, InvestigateUnrest);

    /// <summary>A sharp turn caused by something perceived began.</summary>
    public void OnGlimpse() =>
        _eventUnrest = AwarenessRules.AddEvent(_eventUnrest, GlimpseUnrest);

    /// <summary>An investigation ended with <see cref="Peak"/>: a serious scare raises the unrest to suspicious or hunting.</summary>
    public void OnInvestigationEnded(float searchAt) =>
        _eventUnrest = AwarenessRules.AfterInvestigation(_eventUnrest, _timeUnrest, Peak, searchAt, Profile.HuntAt);

    /// <summary>
    /// The level's script rouses him to <paramref name="level"/> (M2.5: he comes
    /// in already hunting). A move of the game, not the development-only
    /// <see cref="ForceLevel"/>: the event part goes to the top of the level
    /// (<see cref="AwarenessRules.Rouse"/>) and then fades like any scare. It
    /// knows no position of the intruder.
    /// </summary>
    public void Rouse(AlertLevel level) =>
        _eventUnrest = AwarenessRules.Rouse(_eventUnrest, _timeUnrest, level);

    /// <summary>A quiet step of the round or the hunt: the event part fades.</summary>
    public void Settle(float dt) =>
        _eventUnrest = AwarenessRules.FadeEvents(_eventUnrest, EventFade, dt);

    // ---------------------------------------------------------- development only

    /// <summary>
    /// DEVELOPMENT ONLY (scenarios and debug panel in <c>dev/</c>; never called
    /// by the game): fixes the level to <paramref name="level"/>, or frees it
    /// with null. Unrest, time and events keep evolving underneath and are
    /// readable; the forced level drives every effect (cone, sight, glances,
    /// rests, step) and the <c>AlertLevelChanged</c> event.
    /// </summary>
    public void ForceLevel(AlertLevel? level) => _forced = level;

    /// <summary>
    /// DEVELOPMENT ONLY (scenarios in <c>dev/</c>; never called by the game):
    /// stops (<c>true</c>) or restarts (<c>false</c>) the clock of the level, so
    /// that <see cref="Elapsed"/> and <see cref="TimeUnrest"/> stay as they are
    /// while the event part alone rises and fades.
    /// </summary>
    public void FreezeTime(bool frozen) => _timeFrozen = frozen;
}

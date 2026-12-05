using Godot;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Actors;

/// <summary>
/// How worried the actor is: suspicion from 0 (at ease) to 1 (alarm), and the
/// peak reached during the current investigation. Each method is one way the
/// senses can feed it; the formulas are in <see cref="PerceptionRules"/> and
/// <see cref="StealthRules"/>. The alert levels of CR-025 (D-07) will live here.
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

    /// <summary>The focal eyes concluded something (D-05).</summary>
    public void See(in Percepts p, float dt)
    {
        LastVerdict = p.Verdict;
        LastSight = Mathf.Max(p.Torso, p.Limb);
        if (p.Verdict != Verdict.Nothing)
            Suspicion = PerceptionRules.SuspicionAfterSight(Suspicion, p.Verdict, p.Torso, p.Limb, p.Nearness, VisionGain, dt, p.Moving);
    }

    /// <summary>Light or movement at the edge of the eye: at least a doubt.</summary>
    public void CatchPeripheral() => Suspicion = Mathf.Max(Suspicion, Profile.PeripheralSuspicion);

    /// <summary>A man within reach is felt, more strongly the closer he is.</summary>
    public void FeelPresence(float distance, float radius, float dt) =>
        Suspicion = PerceptionRules.SuspicionFromPresence(Suspicion, distance, radius, PresenceGain, dt);

    /// <summary>Bumping into him: no doubt left, whatever the light.</summary>
    public void Bump(float dt) => Suspicion = Mathf.Min(1f, Suspicion + VisionGain * dt);

    /// <summary>Nothing perceived: suspicion fades, slower when <paramref name="rate"/> is below 1.</summary>
    public void Fade(float rate, float dt) => Suspicion = Mathf.Max(0f, Suspicion - Forget * rate * dt);

    /// <summary>A noise heard at <paramref name="distance"/> from the ears; never lowers suspicion, never alarms.</summary>
    public void Hear(float distance, float radius) =>
        Suspicion = StealthRules.SuspicionAfterHearing(Suspicion, distance, radius, Profile.InvestigateAt);

    public void TrackPeak() => Peak = Mathf.Max(Peak, Suspicion);
}

using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Actors;

/// <summary>
/// How fast an archetype worries and forgets, and how its alert level rises
/// and falls (Architecture §13.5; CR-025, D-07, Technical Guide §22.7). The
/// values are the base ones (normal difficulty, end of the game); the
/// difficulty profile multiplies some of them per attempt (D-22).
/// </summary>
[GlobalClass]
public partial class AwarenessProfile : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-021).</summary>
    public AwarenessProfile() => ResidentResources.Keep(this);

    [ExportGroup("Suspicion")]
    /// <summary>Suspicion per second when a fully lit body stands right in front.</summary>
    [Export] public float VisionGain { get; set; }
    /// <summary>Suspicion per second at the edge of felt presence (more when closer).</summary>
    [Export] public float PresenceGain { get; set; }
    /// <summary>Suspicion set at once by light or movement in the periphery.</summary>
    [Export] public float PeripheralSuspicion { get; set; }
    /// <summary>Suspicion lost per second when nothing is perceived.</summary>
    [Export] public float Forget { get; set; }
    /// <summary>Suspicion above which the actor is uneasy: the ? shows, glances come at least twice as often.</summary>
    [Export] public float UneasyAt { get; set; }
    /// <summary>Suspicion at which the actor leaves what he is doing to go and look.</summary>
    [Export] public float InvestigateAt { get; set; }

    [ExportGroup("Alert")]
    /// <summary>Seconds in the level before time starts to unsettle him (× <c>AlertGraceScale</c>).</summary>
    [Export] public float AlertGrace { get; set; }
    /// <summary>Unrest per second from time after the grace (× <c>AlertTimeRateScale</c>); its inverse is the time per level.</summary>
    [Export] public float AlertTimeRate { get; set; }
    /// <summary>Unrest added when an investigation starts from the round or the hunt (× <c>EventUnrestScale</c>).</summary>
    [Export] public float InvestigateUnrest { get; set; }
    /// <summary>Unrest added by a sharp turn caused by something perceived (× <c>EventUnrestScale</c>).</summary>
    [Export] public float GlimpseUnrest { get; set; }
    /// <summary>Peak suspicion of an investigation from which he goes hunting (unrest at least 3).</summary>
    [Export] public float HuntAt { get; set; }
    /// <summary>Event unrest lost per second of quiet round (× <c>EventFadeScale</c>); its inverse is the time to lose one level of events.</summary>
    [Export] public float EventFade { get; set; }

    [ExportGroup("Alert levels")]
    [Export] public AlertLevelProfile Restless { get; set; }
    [Export] public AlertLevelProfile Suspicious { get; set; }
    [Export] public AlertLevelProfile Hunting { get; set; }

    /// <summary>The effects of <paramref name="level"/>; null for calm, which uses the base values.</summary>
    public AlertLevelProfile Effects(AlertLevel level) => level switch
    {
        AlertLevel.Restless => Restless,
        AlertLevel.Suspicious => Suspicious,
        AlertLevel.Hunting => Hunting,
        _ => null,
    };

    public void Check(string owner, List<string> errors)
    {
        Archetypes.Positive(errors, owner, nameof(VisionGain), VisionGain);
        Archetypes.Positive(errors, owner, nameof(PresenceGain), PresenceGain);
        Archetypes.Between(errors, owner, nameof(PeripheralSuspicion), PeripheralSuspicion, 0f, 0.99f);
        Archetypes.Positive(errors, owner, nameof(Forget), Forget);
        Archetypes.Between(errors, owner, nameof(UneasyAt), UneasyAt, 0.01f, InvestigateAt);
        Archetypes.Between(errors, owner, nameof(InvestigateAt), InvestigateAt, 0.01f, 0.99f);

        Archetypes.Between(errors, owner, nameof(AlertGrace), AlertGrace, 0f, 3600f);
        Archetypes.Positive(errors, owner, nameof(AlertTimeRate), AlertTimeRate);
        Archetypes.Between(errors, owner, nameof(InvestigateUnrest), InvestigateUnrest, 0f, AwarenessRules.MaxUnrest);
        Archetypes.Between(errors, owner, nameof(GlimpseUnrest), GlimpseUnrest, 0f, AwarenessRules.MaxUnrest);
        Archetypes.Between(errors, owner, nameof(HuntAt), HuntAt, InvestigateAt, 1f);
        Archetypes.Positive(errors, owner, nameof(EventFade), EventFade);

        CheckLevel(owner, nameof(Restless), Restless, errors);
        CheckLevel(owner, nameof(Suspicious), Suspicious, errors);
        CheckLevel(owner, nameof(Hunting), Hunting, errors);
    }

    private static void CheckLevel(string owner, string name, AlertLevelProfile level, List<string> errors)
    {
        if (level == null) errors.Add($"{owner}: {name} missing");
        else level.Check($"{owner} {name}", errors);
    }
}

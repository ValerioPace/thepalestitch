using System.Collections.Generic;
using Godot;

namespace ThePaleStitch.Actors;

/// <summary>
/// How fast an archetype worries and forgets (Architecture §13.5). The alert
/// levels of CR-025 (D-07) will be added here.
/// </summary>
[GlobalClass]
public partial class AwarenessProfile : Resource
{
    /// <summary>Suspicion per second when a fully lit body stands right in front.</summary>
    [Export] public float VisionGain { get; set; }
    /// <summary>Suspicion per second at the edge of felt presence (more when closer).</summary>
    [Export] public float PresenceGain { get; set; }
    /// <summary>Suspicion set at once by light or movement in the periphery.</summary>
    [Export] public float PeripheralSuspicion { get; set; }
    /// <summary>Suspicion lost per second when nothing is perceived.</summary>
    [Export] public float Forget { get; set; }
    /// <summary>Suspicion above which the actor is uneasy: the ? shows, glances come twice as often.</summary>
    [Export] public float UneasyAt { get; set; }
    /// <summary>Suspicion at which the actor leaves what he is doing to go and look.</summary>
    [Export] public float InvestigateAt { get; set; }

    public void Check(string owner, List<string> errors)
    {
        Archetypes.Positive(errors, owner, nameof(VisionGain), VisionGain);
        Archetypes.Positive(errors, owner, nameof(PresenceGain), PresenceGain);
        Archetypes.Between(errors, owner, nameof(PeripheralSuspicion), PeripheralSuspicion, 0f, 0.99f);
        Archetypes.Positive(errors, owner, nameof(Forget), Forget);
        Archetypes.Between(errors, owner, nameof(UneasyAt), UneasyAt, 0.01f, InvestigateAt);
        Archetypes.Between(errors, owner, nameof(InvestigateAt), InvestigateAt, 0.01f, 0.99f);
    }
}

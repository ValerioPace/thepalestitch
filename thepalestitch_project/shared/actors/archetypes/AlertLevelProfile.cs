using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Actors;

/// <summary>
/// The effects of one alert level above calm (CR-025, D-07; Technical Guide §22.7):
/// longer rests, a quicker step, a wider focal cone, a sharper eye. Calm uses
/// the base values of the archetype. Referenced by <see cref="AwarenessProfile"/>
/// (<c>Restless</c>, <c>Suspicious</c>, <c>Hunting</c>). Cone and sight are
/// scaled by the <c>LevelEffectScale</c> of the difficulty (D-22); rests and
/// step are not.
/// </summary>
[GlobalClass]
public partial class AlertLevelProfile : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public AlertLevelProfile() => ResidentResources.Keep(this);

    /// <summary>× the rest at each point of the round (<c>WaitAtPoint</c>).</summary>
    [Export] public float WaitScale { get; set; }
    /// <summary>× the step of the round (and, from CR-026, of the hunt).</summary>
    [Export] public float SpeedScale { get; set; }
    /// <summary>Degrees added on each side of the focal cone, over the base half-angle.</summary>
    [Export] public float ViewHalfAngleBonusDegrees { get; set; }
    /// <summary>× the gain of focal sight; 1 leaves it as it is.</summary>
    [Export] public float VisionGainScale { get; set; }

    public void Check(string owner, List<string> errors)
    {
        Archetypes.Between(errors, owner, nameof(WaitScale), WaitScale, 0.1f, 10f);
        Archetypes.Between(errors, owner, nameof(SpeedScale), SpeedScale, 0.1f, 3f);
        Archetypes.Between(errors, owner, nameof(ViewHalfAngleBonusDegrees), ViewHalfAngleBonusDegrees, 0f, 30f);
        Archetypes.Between(errors, owner, nameof(VisionGainScale), VisionGainScale, 0.1f, 3f);
    }
}

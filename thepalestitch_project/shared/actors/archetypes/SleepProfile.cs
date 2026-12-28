using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Actors;

/// <summary>
/// How an archetype sleeps (M2.8, D-17): how many noises wake her, how long she
/// stays restless, how she gets up. An archetype with this profile is a sleeper:
/// she has no awareness profile, no round and no search. The formulas are in
/// <c>Rules/SleepRules</c>.
/// </summary>
[GlobalClass]
public partial class SleepProfile : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public SleepProfile() => ResidentResources.Keep(this);

    [ExportGroup("Sleep")]
    /// <summary>Noises heard that wake her from a sound sleep, before the difficulty's <c>SleeperExtraNoises</c>. After the first waking one is enough.</summary>
    [Export] public int NoisesToWake { get; set; }
    /// <summary>Seconds of silence after which a restless sleeper sleeps soundly again.</summary>
    [Export] public float SettleSeconds { get; set; }
    /// <summary>Seconds she sits up before the candle is lit and she stands.</summary>
    [Export] public float SitUpSeconds { get; set; }

    [ExportGroup("Body")]
    /// <summary>Someone within this distance of her lying body wakes her, metres.</summary>
    [Export] public float TouchRadius { get; set; }
    /// <summary>From the pillow to her feet, metres.</summary>
    [Export] public float BodyLength { get; set; }
    /// <summary>Height of eyes and ears over the floor, metres: lying, sitting, standing.</summary>
    [Export] public float EyesLying { get; set; }
    [Export] public float EyesSitting { get; set; }
    [Export] public float EyesStanding { get; set; }
    /// <summary>She has reached the point of the noise within this distance, metres.</summary>
    [Export] public float ArriveWithin { get; set; }

    public void Check(string owner, List<string> errors)
    {
        Archetypes.Between(errors, owner, nameof(NoisesToWake), NoisesToWake, 1f, 10f);
        Archetypes.Positive(errors, owner, nameof(SettleSeconds), SettleSeconds);
        Archetypes.Positive(errors, owner, nameof(SitUpSeconds), SitUpSeconds);
        Archetypes.Positive(errors, owner, nameof(TouchRadius), TouchRadius);
        Archetypes.Positive(errors, owner, nameof(BodyLength), BodyLength);
        Archetypes.Positive(errors, owner, nameof(EyesLying), EyesLying);
        Archetypes.Between(errors, owner, nameof(EyesSitting), EyesSitting, EyesLying, EyesStanding);
        Archetypes.Positive(errors, owner, nameof(EyesStanding), EyesStanding);
        Archetypes.Positive(errors, owner, nameof(ArriveWithin), ArriveWithin);
    }
}

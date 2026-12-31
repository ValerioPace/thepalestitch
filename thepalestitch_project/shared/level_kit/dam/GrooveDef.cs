using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The numbers of a sluice picked by hand (M2.19, CR-065, D-62; ORDINE M2.19
/// §3), as data: <c>shared/level_kit/dam/groove.tres</c>. No number has a
/// default here (G4); the arithmetic is in <see cref="GrooveRules"/>.
/// </summary>
[GlobalClass]
public partial class GrooveDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public GrooveDef() => ResidentResources.Keep(this);

    /// <summary>Grooves to find, one after the other.</summary>
    [Export] public int Grooves { get; set; }
    /// <summary>Width of a groove and of the warning around it, degrees from side to side.</summary>
    [Export] public float ExactDegrees { get; set; }
    [Export] public float WarningDegrees { get; set; }
    /// <summary>A groove is this far from the ends of the half circle and from the one before, degrees.</summary>
    [Export] public float MarginDegrees { get; set; }
    [Export] public float ApartDegrees { get; set; }

    /// <summary>The iron turns this fast at a touch and when the key is held, degrees a second, and gets there in so many seconds.</summary>
    [Export] public float TurnSlow { get; set; }
    [Export] public float TurnFast { get; set; }
    [Export] public float TurnRamp { get; set; }
    /// <summary>Share of its speed that the iron loses where it grips: it is felt in the hand.</summary>
    [Export] public float Drag { get; set; }

    /// <summary>Seconds of push that set a groove, and the share of it lost in a second when let go before.</summary>
    [Export] public float PushSeconds { get; set; }
    [Export] public float SpringBack { get; set; }
    /// <summary>Pushed out of place, it slips after so many seconds, loses so many more and is heard this far, metres.</summary>
    [Export] public float SlipAfter { get; set; }
    [Export] public float SlipSeconds { get; set; }
    [Export] public float SlipNoise { get; set; }

    /// <summary>Seconds between two blows of the water, at least and at most, from the seed; and how long the boards groan before.</summary>
    [Export] public float PressureLeast { get; set; }
    [Export] public float PressureMost { get; set; }
    [Export] public float PressureWarning { get; set; }
    /// <summary>A blow that finds the iron pushed in knocks it aside this much, degrees, and is heard this far, metres.</summary>
    [Export] public float KickDegrees { get; set; }
    [Export] public float KickNoise { get; set; }
}

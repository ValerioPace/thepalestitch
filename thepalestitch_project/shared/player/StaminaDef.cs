using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Player;

/// <summary>
/// The numbers of the stamina (M2.7, CR-063, D-48; Design n. 6 §4 bis), as
/// data: <c>shared/player/stamina.tres</c>, referenced by <c>Player.tscn</c>.
/// No number has a default here (G4); the arithmetic is in <see cref="Rules.StaminaRules"/>.
/// </summary>
[GlobalClass]
public partial class StaminaDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public StaminaDef() => ResidentResources.Keep(this);

    /// <summary>Breath of a character with Sinew 0.</summary>
    [Export] public float BaseMax { get; set; }
    /// <summary>Breath added by each point of Sinew (Nerbo).</summary>
    [Export] public float MaxPerSinew { get; set; }
    /// <summary>Breath lost per second running and moving.</summary>
    [Export] public float RunCostPerSecond { get; set; }
    /// <summary>Breath lost by a jump.</summary>
    [Export] public float JumpCost { get; set; }
    /// <summary>Breath gained per second walking and moving.</summary>
    [Export] public float WalkGainPerSecond { get; set; }
    /// <summary>Breath gained per second creeping, standing still or busy.</summary>
    [Export] public float RestGainPerSecond { get; set; }
    /// <summary>Out of breath, the run comes back at this value.</summary>
    [Export] public float RecoverAt { get; set; }
}

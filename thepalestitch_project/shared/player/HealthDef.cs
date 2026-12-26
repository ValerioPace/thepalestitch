using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Player;

/// <summary>
/// The numbers of the health (M2.14, CR-063, D-48; Design n. 6 §4 bis), as
/// data: <c>shared/player/health.tres</c>, referenced by <c>Player.tscn</c>.
/// What a wound takes is in the data of what wounds. No number has a default
/// here (G4); the arithmetic is in <see cref="Rules.HealthRules"/>.
/// </summary>
[GlobalClass]
public partial class HealthDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public HealthDef() => ResidentResources.Keep(this);

    /// <summary>Health at the start of every attempt.</summary>
    [Export] public float Max { get; set; }
}

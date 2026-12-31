using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// What a makeshift dam does when it gives (M2.19, CR-065; ORDINE M2.19 §2), as
/// data: <c>shared/level_kit/dam/dam.tres</c>. No number has a default here
/// (G4); the choice is in <see cref="DamRules"/>.
/// </summary>
[GlobalClass]
public partial class DamDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public DamDef() => ResidentResources.Keep(this);

    /// <summary>Seconds between the rope that no longer holds and the water: time to take hold of something.</summary>
    [Export] public float GiveSeconds { get; set; }
    /// <summary>Health lost with no drain open.</summary>
    [Export] public float Lethal { get; set; }
    /// <summary>With some open: rope eased, rope eased and he holds on, rope lost.</summary>
    [Export] public float PartEased { get; set; }
    [Export] public float PartEasedHeld { get; set; }
    [Export] public float PartCut { get; set; }
    /// <summary>With all open: rope lost.</summary>
    [Export] public float AllCut { get; set; }
    /// <summary>Seconds of stagger of who is hurt.</summary>
    [Export] public float StaggerSeconds { get; set; }
    /// <summary>Share of the water left with every drain open, and seconds it takes to go from full to there.</summary>
    [Export] public float DryLevel { get; set; }
    [Export] public float DrainSeconds { get; set; }
}

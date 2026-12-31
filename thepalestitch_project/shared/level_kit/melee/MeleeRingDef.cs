using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The numbers of a fight as a whole (M2.20, CR-070), as data:
/// <c>shared/level_kit/melee/ring.tres</c>. No number has a default here (G4).
/// </summary>
[GlobalClass]
public partial class MeleeRingDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public MeleeRingDef() => ResidentResources.Keep(this);

    /// <summary>How many attack at the same time, men or rats: the others keep their distance.</summary>
    [Export] public int MostAttackers { get; set; }
    /// <summary>Metres between two crumbs of the trail the target leaves, and how many are kept.</summary>
    [Export] public float TrailSpacing { get; set; }
    [Export] public int TrailLength { get; set; }
    /// <summary>With so many of them upon the target, within so many metres, his pace is only this share (M2.16, revision 4); 0 = never.</summary>
    [Export] public int SwarmCount { get; set; }
    [Export] public float SwarmMetres { get; set; }
    [Export] public float SwarmPace { get; set; }
}

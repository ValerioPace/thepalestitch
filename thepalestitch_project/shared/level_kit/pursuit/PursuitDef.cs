using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The numbers of the pursuers (M2.14, CR-064; ORDINE M2.14 §5), as data:
/// <c>shared/level_kit/pursuit/pursuit.tres</c>. No number has a default here
/// (G4); the arithmetic is in <see cref="Rules.PursuitRules"/>.
/// </summary>
[GlobalClass]
public partial class PursuitDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public PursuitDef() => ResidentResources.Keep(this);

    /// <summary>Seconds from the start of the section to the first of them on the roofs.</summary>
    [Export] public float DelaySeconds { get; set; }
    /// <summary>Their speed while they see him, m/s.</summary>
    [Export] public float RunSpeed { get; set; }
    /// <summary>Their speed once they have lost him, m/s.</summary>
    [Export] public float SearchSpeed { get; set; }
    /// <summary>Seconds out of sight before they slow down.</summary>
    [Export] public float LostAfterSeconds { get; set; }
    /// <summary>For men who follow what they see and hear (<see cref="RoofPursuit.FollowsTraces"/>): seconds they stop and listen where they lost him.</summary>
    [Export] public float ListenSeconds { get; set; }
    /// <summary>For the same men: farther than this they do not make out a man who creeps, metres.</summary>
    [Export] public float CreepingSight { get; set; }
    /// <summary>Within this distance he is taken, metres.</summary>
    [Export] public float CatchRadius { get; set; }
    /// <summary>Metres between one pursuer and the next.</summary>
    [Export] public float Spacing { get; set; }
}

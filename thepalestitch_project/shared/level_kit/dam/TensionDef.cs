using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The numbers of the taut rope of a dam (M2.19, CR-065; ORDINE M2.19 §4), as
/// data: <c>shared/level_kit/dam/tension.tres</c>. No number has a default here
/// (G4); the arithmetic is in <see cref="TensionRules"/>.
/// </summary>
[GlobalClass]
public partial class TensionDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public TensionDef() => ResidentResources.Keep(this);

    /// <summary>Lengths of rope to let out, and the seconds each one takes.</summary>
    [Export] public int Pulls { get; set; }
    [Export] public float PullSeconds { get; set; }
    /// <summary>Strain at which the rope is lost, seconds of rope; and how much of it goes in a second once let go.</summary>
    [Export] public float LostAt { get; set; }
    [Export] public float EaseRate { get; set; }
    /// <summary>Radius of the noise of a rope lost, metres.</summary>
    [Export] public float LostNoise { get; set; }
}

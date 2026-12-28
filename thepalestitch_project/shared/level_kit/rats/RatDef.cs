using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The numbers of a rat (M2.20, CR-070; ORDINE M2.20 §2), as data:
/// <c>shared/level_kit/rats/rat.tres</c>. No number has a default here (G4);
/// the arithmetic is in <see cref="Rules.MeleeRules"/>.
/// </summary>
[GlobalClass]
public partial class RatDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public RatDef() => ResidentResources.Keep(this);

    /// <summary>How fast it runs, m/s, and how fast it gets there, m/s².</summary>
    [Export] public float RunSpeed { get; set; }
    [Export] public float Acceleration { get; set; }
    /// <summary>It wakes with the man this near, metres.</summary>
    [Export] public float WakeMetres { get; set; }
    /// <summary>Seconds, at most, before one that woke sets off: each its own, from the seed.</summary>
    [Export] public float WakeSpread { get; set; }
    /// <summary>This near it gathers itself to leap, metres.</summary>
    [Export] public float LeapFrom { get; set; }
    /// <summary>It leaps where he will be in this many seconds if he keeps going as he is when it gathers itself, and at most how many more, drawn anew for every leap: not every rat judges well.</summary>
    [Export] public float LeadSeconds { get; set; }
    [Export] public float LeadSpread { get; set; }
    /// <summary>Seconds it gathers itself: the warning. The way of the leap is chosen when it begins.</summary>
    [Export] public float WarnSeconds { get; set; }
    /// <summary>The leap: metres and seconds.</summary>
    [Export] public float LeapMetres { get; set; }
    [Export] public float LeapSeconds { get; set; }
    /// <summary>In the leap it bites within this distance, metres, for so much health.</summary>
    [Export] public float BiteMetres { get; set; }
    [Export] public float BiteDamage { get; set; }
    /// <summary>Seconds it needs after a leap, and at most how many more, from the seed.</summary>
    [Export] public float PauseSeconds { get; set; }
    [Export] public float PauseSpread { get; set; }
    /// <summary>Waiting for its turn it keeps this far, metres.</summary>
    [Export] public float HoldMetres { get; set; }
    /// <summary>It goes no farther than this from its nest, metres.</summary>
    [Export] public float LeashMetres { get; set; }
    /// <summary>Metres between one rat and the next.</summary>
    [Export] public float Girth { get; set; }
}

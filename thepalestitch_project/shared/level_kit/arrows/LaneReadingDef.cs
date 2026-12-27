using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// How an archer reads a man who runs along a lane (M2.15, CR-050), as data:
/// <c>shared/level_kit/arrows/lane_reading.tres</c>. Measured on the bench of the
/// market: where a man who never changes pace really is when the arrow falls.
/// No number has a default here (G4).
/// </summary>
[GlobalClass]
public partial class LaneReadingDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public LaneReadingDef() => ResidentResources.Keep(this);

    /// <summary>How fast a pace no longer kept is forgotten, m/s².</summary>
    [Export] public float PaceFade { get; set; }
    /// <summary>Below this speed he has stopped, m/s.</summary>
    [Export] public float StopSpeed { get; set; }
    /// <summary>Share of his distance from the middle of the lane he still has when the arrow falls.</summary>
    [Export] public float SideKept { get; set; }
    /// <summary>Metres a bend costs a man who runs through it.</summary>
    [Export] public float BendCost { get; set; }
    /// <summary>How far to the outer side a bend carries him, metres.</summary>
    [Export] public float BendWide { get; set; }
    /// <summary>He aims this much short of where a running man will be, metres: the arrow comes down across his legs, and one that is a little late still strikes.</summary>
    [Export] public float ShortBy { get; set; }
    /// <summary>Seconds he goes on reckoning a man in shadow.</summary>
    [Export] public float RemembersSeconds { get; set; }
}

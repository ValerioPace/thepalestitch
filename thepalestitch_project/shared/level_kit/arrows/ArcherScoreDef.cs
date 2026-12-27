using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The score of an archer (M2.14, CR-064; Design n. 6 §4): what he covers and
/// how long his arrows fly. The time of flight decides whether a cover covers:
/// a slow arrow falls over it (ORDINE M2.14 §4). No number has a default here (G4).
/// </summary>
[GlobalClass]
public partial class ArcherScoreDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public ArcherScoreDef() => ResidentResources.Keep(this);

    /// <summary>Seconds an arrow flies.</summary>
    [Export] public float FlightSeconds { get; set; }

    /// <summary>
    /// The ground he covers: rectangles in world X (x) and Z (y), any height.
    /// The zones of two archers never overlap: never two on the same cover.
    /// </summary>
    [Export] public Godot.Collections.Array<Rect2> Zones { get; set; }

    /// <summary>
    /// The ways onto his ground, the gap or the plank before it, same rectangles:
    /// when his man takes one the archer draws (PM, M2.14, lever a).
    /// </summary>
    [Export] public Godot.Collections.Array<Rect2> Approaches { get; set; }

    /// <summary>
    /// For a <see cref="LaneArcher"/>: how much short of where a running man will be he aims, metres. In front of
    /// him, down the lane, the arrow comes down across his legs and one a little late still strikes; from the side, 0.
    /// </summary>
    [Export] public float ShortBy { get; set; }

    /// <summary>For a <see cref="BarrageArcher"/>: below this speed, m/s, his man counts as stopped.</summary>
    [Export] public float HaltSpeed { get; set; }

    /// <summary>For a <see cref="BarrageArcher"/>: how far in front of a stopped man the arrow falls, metres along the lane.</summary>
    [Export] public float HaltAhead { get; set; }

    /// <summary>Whether a point falls in one of the zones.</summary>
    public bool Covers(Vector3 point) => Holds(Zones, point);

    /// <summary>Whether a point falls in one of the ways onto the zones.</summary>
    public bool Approached(Vector3 point) => Holds(Approaches, point);

    private static bool Holds(Godot.Collections.Array<Rect2> areas, Vector3 point)
    {
        var flat = new Vector2(point.X, point.Z);
        int n = areas?.Count ?? 0;
        for (int i = 0; i < n; i++)
            if (areas[i].HasPoint(flat)) return true;
        return false;
    }
}

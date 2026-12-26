using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Player;

/// <summary>
/// The numbers of the jump (M2.7, CR-050; Design n. 6 §3), as data:
/// <c>shared/player/jump.tres</c>, referenced by <c>Player.tscn</c>. No number
/// has a default here (G4); the arithmetic is in <see cref="Rules.JumpRules"/>.
/// </summary>
[GlobalClass]
public partial class JumpDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public JumpDef() => ResidentResources.Keep(this);

    /// <summary>Vertical speed of the take-off, m/s (4.2 → 0.9 m high).</summary>
    [Export] public float Push { get; set; }
    /// <summary>Seconds after leaving an edge in which the jump still counts.</summary>
    [Export] public float CoyoteSeconds { get; set; }
    /// <summary>Seconds before touching ground in which a press is kept for the landing.</summary>
    [Export] public float BufferSeconds { get; set; }
    /// <summary>Radius of the <c>Impact</c> noise of the landing, metres.</summary>
    [Export] public float LandingNoise { get; set; }
}

using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Player;

/// <summary>
/// The numbers of the staff in hand (M2.20, CR-070; ORDINE M2.20 §2), as data:
/// <c>shared/player/staff.tres</c>, referenced by <c>Player.tscn</c>. No number
/// has a default here (G4); the arithmetic is in <see cref="Rules.MeleeRules"/>.
/// </summary>
[GlobalClass]
public partial class StaffDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public StaffDef() => ResidentResources.Keep(this);

    /// <summary>Seconds from the press to the blow, and from the blow to being ready again: meanwhile he is open.</summary>
    [Export] public float StrikeSeconds { get; set; }
    [Export] public float RecoverSeconds { get; set; }
    /// <summary>How far the blow reaches, metres from axis to axis, and how wide it sweeps, degrees.</summary>
    [Export] public float Reach { get; set; }
    [Export] public float ArcDegrees { get; set; }
    /// <summary>Breath a swing costs.</summary>
    [Export] public float StrikeCost { get; set; }
    /// <summary>× the seconds of the swing when out of breath.</summary>
    [Export] public float WindedScale { get; set; }
    /// <summary>× the walking speed while he swings.</summary>
    [Export] public float StrikeMoveScale { get; set; }
    /// <summary>The swing turns to the nearest foe within this many degrees of where the body looks, and this near, metres.</summary>
    [Export] public float AimHelpDegrees { get; set; }
    [Export] public float AimHelpMetres { get; set; }

    /// <summary>The step: metres, seconds, breath.</summary>
    [Export] public float StepMetres { get; set; }
    [Export] public float StepSeconds { get; set; }
    [Export] public float StepCost { get; set; }

    /// <summary>A press this long before he is ready still counts, seconds.</summary>
    [Export] public float BufferSeconds { get; set; }

    /// <summary>Radius of the noise of a swing in the air and of a blow that lands, metres.</summary>
    [Export] public float SwingNoise { get; set; }
    [Export] public float HitNoise { get; set; }

    /// <summary>The staff breaks on the blow that fells this many men.</summary>
    [Export] public int MenPerStaff { get; set; }
}

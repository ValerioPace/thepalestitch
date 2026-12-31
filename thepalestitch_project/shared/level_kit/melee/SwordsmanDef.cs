using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The numbers of a man with a sword (M2.20, CR-070; ORDINE M2.20 §2), as data:
/// <c>shared/level_kit/melee/swordsman.tres</c>. No number has a default here
/// (G4); the arithmetic is in <see cref="Rules.MeleeRules"/>.
/// </summary>
[GlobalClass]
public partial class SwordsmanDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public SwordsmanDef() => ResidentResources.Keep(this);

    /// <summary>He walks when near and runs when far, m/s; and how fast he gets there, m/s².</summary>
    [Export] public float WalkSpeed { get; set; }
    [Export] public float RunSpeed { get; set; }
    [Export] public float Acceleration { get; set; }
    /// <summary>Farther than this he runs, metres.</summary>
    [Export] public float RunBeyond { get; set; }
    /// <summary>He wakes with the man this near and in sight, metres; 0 = only when he is called.</summary>
    [Export] public float WakeMetres { get; set; }

    /// <summary>Blows that put him down, and the seconds without one after which he gets over the last.</summary>
    [Export] public float Blows { get; set; }
    [Export] public float ShakeSeconds { get; set; }
    /// <summary>A blow from farther than this from where he looks finds him open, degrees; so does any blow after he has missed, until he raises the sword again.</summary>
    [Export] public float OpenBeyondDegrees { get; set; }
    /// <summary>Seconds a blow stops him, unless a charged one of his is already on its way.</summary>
    [Export] public float FlinchSeconds { get; set; }

    /// <summary>This near he raises the sword, metres. Which way it falls is chosen then.</summary>
    [Export] public float StrikeFrom { get; set; }
    /// <summary>How far the blade reaches, metres from axis to axis, and half the width of its cut.</summary>
    [Export] public float Reach { get; set; }
    [Export] public float HalfWidth { get; set; }
    /// <summary>The quick blow: seconds of warning and health it takes.</summary>
    [Export] public float QuickWarn { get; set; }
    [Export] public float QuickDamage { get; set; }
    /// <summary>The charged blow: one in every so many, from the seed.</summary>
    [Export] public float ChargedWarn { get; set; }
    [Export] public float ChargedDamage { get; set; }
    [Export] public int ChargedEvery { get; set; }
    /// <summary>Seconds of stagger of a wound, before the trade's factor.</summary>
    [Export] public float StaggerSeconds { get; set; }
    /// <summary>Seconds he is open after a blow, and at most how many more, from the seed.</summary>
    [Export] public float RecoverSeconds { get; set; }
    [Export] public float RecoverSpread { get; set; }

    /// <summary>Waiting for his turn he keeps this far, metres.</summary>
    [Export] public float HoldMetres { get; set; }
    /// <summary>He has the turn for this long at most without raising the sword, seconds: then somebody else tries.</summary>
    [Export] public float TurnSeconds { get; set; }
    /// <summary>Metres between one man and the next.</summary>
    [Export] public float Girth { get; set; }
}

using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The numbers of the arrows and of the hand that looses them (M2.14, CR-064;
/// ORDINE M2.14 §5), as data: <c>shared/level_kit/arrows/arrow.tres</c>. No number has a
/// default here (G4); the arithmetic is in <see cref="Rules.ArrowRules"/>.
/// </summary>
[GlobalClass]
public partial class ArrowDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public ArrowDef() => ResidentResources.Keep(this);

    /// <summary>An arrow passing within this distance of the body strikes, metres.</summary>
    [Export] public float HitRadius { get; set; }
    /// <summary>Greatest error of the aim, metres.</summary>
    [Export] public float Scatter { get; set; }
    /// <summary>A noise of at least this radius, on the ground he covers, is heard from the post, metres (M2.25).</summary>
    [Export] public float HeardRadius { get; set; }
    /// <summary>Greatest error of the aim at a man heard and not seen, metres (M2.25).</summary>
    [Export] public float HeardScatter { get; set; }
    /// <summary>Seconds the bow is drawn, in sight, before the arrow leaves.</summary>
    [Export] public float DrawSeconds { get; set; }
    /// <summary>Seconds from an arrow to the next of the same archer.</summary>
    [Export] public float ReloadSeconds { get; set; }
    /// <summary>No arrow leaves before this second of the section.</summary>
    [Export] public float FirstArrowSeconds { get; set; }
    /// <summary>Health an arrow takes.</summary>
    [Export] public float Damage { get; set; }
    /// <summary>Seconds of stagger after a wound.</summary>
    [Export] public float StaggerSeconds { get; set; }
    /// <summary>Seconds a stuck arrow stays in sight, then it fades away (M2.23).</summary>
    [Export] public float StuckSeconds { get; set; }
}

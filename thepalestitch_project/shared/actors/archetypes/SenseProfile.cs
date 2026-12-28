using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Actors;

/// <summary>
/// How an archetype perceives (Architecture §13.5, decision D-17): cones,
/// recognition, eye for movement, contact. Shared by every actor of the
/// archetype; a variant is a copy with some numbers changed. The thresholds
/// common to everyone (light, salience) stay in <c>Rules/PerceptionRules</c>.
/// </summary>
[GlobalClass]
public partial class SenseProfile : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public SenseProfile() => ResidentResources.Keep(this);

    [ExportGroup("Focal cone")]
    [Export] public float ViewRange { get; set; }
    [Export] public float ViewHalfAngleDegrees { get; set; }
    /// <summary>Within this distance a lit torso is recognised: instant alarm (D-05).</summary>
    [Export] public float RecognizeRange { get; set; }

    [ExportGroup("Periphery")]
    [Export] public float PeripheralRange { get; set; }
    [Export] public float PeripheralHalfAngleDegrees { get; set; }
    /// <summary>Above this ground speed (m/s) a dim shape in the periphery catches the eye.</summary>
    [Export] public float MovementCatchesEye { get; set; }

    [ExportGroup("Contact")]
    [Export] public float BumpDistance { get; set; }

    [ExportGroup("Vertical band")]
    /// <summary>
    /// Metres above and below the eyes within which sight, presence and bump
    /// reach (D-43): a body point outside the band is not seen, felt or bumped,
    /// whatever the distance (a man on the gallery above, a guard on the street
    /// below the roofs). Hearing is not limited: it stays in 3D.
    /// </summary>
    [Export] public float VerticalBand { get; set; }

    [ExportGroup("Hearing")]
    /// <summary>
    /// × the radius of every noise for these ears (M2.8): 1 for the watch, more
    /// for the maid who sleeps lightly. The noise itself does not change.
    /// </summary>
    [Export] public float HearingScale { get; set; }

    public void Check(string owner, List<string> errors)
    {
        Archetypes.Positive(errors, owner, nameof(ViewRange), ViewRange);
        Archetypes.Between(errors, owner, nameof(ViewHalfAngleDegrees), ViewHalfAngleDegrees, 1f, 180f);
        Archetypes.Between(errors, owner, nameof(RecognizeRange), RecognizeRange, 0f, ViewRange);
        Archetypes.Positive(errors, owner, nameof(PeripheralRange), PeripheralRange);
        Archetypes.Between(errors, owner, nameof(PeripheralHalfAngleDegrees), PeripheralHalfAngleDegrees, ViewHalfAngleDegrees, 180f);
        Archetypes.Positive(errors, owner, nameof(MovementCatchesEye), MovementCatchesEye);
        Archetypes.Positive(errors, owner, nameof(BumpDistance), BumpDistance);
        Archetypes.Positive(errors, owner, nameof(VerticalBand), VerticalBand);
        Archetypes.Positive(errors, owner, nameof(HearingScale), HearingScale);
    }
}

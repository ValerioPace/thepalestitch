using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Actors;

/// <summary>How an archetype looks about: warning, snap, hold, spontaneous glances (D-06).</summary>
[GlobalClass]
public partial class GazeProfile : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public GazeProfile() => ResidentResources.Keep(this);

    /// <summary>Warning before every sharp turn: he stops and raises the lantern (D-06).</summary>
    [Export] public float ReactionTime { get; set; }
    /// <summary>Speed of the snap, radians per second.</summary>
    [Export] public float SnapTurnSpeed { get; set; }
    /// <summary>Seconds he keeps staring after a turn caused by something he perceived.</summary>
    [Export] public float LookHold { get; set; }
    /// <summary>A turn towards a noise holds this fraction of <see cref="LookHold"/>.</summary>
    [Export] public float HearingHoldScale { get; set; }
    /// <summary>Mean seconds between spontaneous glances when calm; halved when uneasy (D-06).</summary>
    [Export] public float GlanceMean { get; set; }
    [Export] public float GlanceHold { get; set; }
    /// <summary>
    /// Share of spontaneous glances aimed at a hiding place within reach, 0..1
    /// (CR-024, D-06); × <c>HidingGlanceScale</c> of the difficulty (D-22).
    /// </summary>
    [Export] public float HidingGlanceShare { get; set; }

    public void Check(string owner, List<string> errors)
    {
        Archetypes.Positive(errors, owner, nameof(ReactionTime), ReactionTime);
        Archetypes.Positive(errors, owner, nameof(SnapTurnSpeed), SnapTurnSpeed);
        Archetypes.Positive(errors, owner, nameof(LookHold), LookHold);
        Archetypes.Between(errors, owner, nameof(HearingHoldScale), HearingHoldScale, 0.01f, 1f);
        Archetypes.Positive(errors, owner, nameof(GlanceMean), GlanceMean);
        Archetypes.Positive(errors, owner, nameof(GlanceHold), GlanceHold);
        Archetypes.Between(errors, owner, nameof(HidingGlanceShare), HidingGlanceShare, 0f, 1f);
    }
}

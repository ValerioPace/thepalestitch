using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Player;

/// <summary>
/// What the trade changes of the body on the roofs (M2.7, D-54, revision 2 of
/// ORDINE M2.7), as data: <c>shared/player/trade_traits.tres</c>, referenced by
/// <c>Player.tscn</c>. One table per number, keyed by the Id of the trade
/// (<c>CharacterCatalog.Trades</c>); a trade missing from a table is an error.
/// The jump and the speeds are the same for every trade: a longer jump would
/// open shortcuts. The most breath is not here: it is 85 + 5 × Sinew for all.
/// No number has a default here (G4).
/// </summary>
[GlobalClass]
public partial class TradeTraitsDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public TradeTraitsDef() => ResidentResources.Keep(this);

    /// <summary>× the drift of the tiles received through <c>IRoofWalker.SetSlip</c>.</summary>
    [Export] public Godot.Collections.Dictionary SlipScale { get; set; }
    /// <summary>× the hold of a giving plank (<c>BreakablePlank.HoldSeconds</c> &gt; 0) first touched.</summary>
    [Export] public Godot.Collections.Dictionary PlankHoldScale { get; set; }
    /// <summary>× the radius of the landing noise.</summary>
    [Export] public Godot.Collections.Dictionary LandingNoiseScale { get; set; }
    /// <summary>Breath given back, once per attempt, the first time it reaches zero; 0 = none.</summary>
    [Export] public Godot.Collections.Dictionary SecondWind { get; set; }

    /// <summary>× the seconds of stagger after a wound (M2.14: the garrotter grits his teeth).</summary>
    [Export] public Godot.Collections.Dictionary StaggerScale { get; set; }

    /// <summary>× the breath a jump costs (M2.18, D-59: 5 instead of 8 for the roof rat).</summary>
    [Export] public Godot.Collections.Dictionary JumpCostScale { get; set; }

    /// <summary>× the breath got back standing or creeping, only on the roofs (M2.18, D-59: 18 a second instead of 14 for the roof rat).</summary>
    [Export] public Godot.Collections.Dictionary RoofRestScale { get; set; }

    /// <summary>× the seconds to take the grease (M2.15: 0 for the cutpurse, who takes it without stopping).</summary>
    [Export] public Godot.Collections.Dictionary GreaseHoldScale { get; set; }

    /// <summary>× the seconds of the slide down the gutter (M2.15: 4.2 s instead of 4.7 for the poisoner, who needs less grease).</summary>
    [Export] public Godot.Collections.Dictionary DescentTimeScale { get; set; }

    /// <summary>× the seconds to force the drain (M2.15: 2 instead of 3 for the garrotter).</summary>
    [Export] public Godot.Collections.Dictionary DrainWorkScale { get; set; }

    /// <summary>× the seconds after a blow of the staff (M2.20: the cutpurse is quick with his hands).</summary>
    [Export] public Godot.Collections.Dictionary StaffRecoverScale { get; set; }

    /// <summary>× the breath a step back costs (M2.20: half for the roof rat).</summary>
    [Export] public Godot.Collections.Dictionary StepCostScale { get; set; }

    /// <summary>What any blow of the staff counts for on a man (M2.20: 1 for all, over three).</summary>
    [Export] public Godot.Collections.Dictionary ManBlowWeight { get; set; }

    /// <summary>What a well placed one counts for: on a man who has just missed, or from behind (D-63: two of the garrotter's make three).</summary>
    [Export] public Godot.Collections.Dictionary OpenBlowWeight { get; set; }

    /// <summary>× what a rat's bite takes (M2.20: the rats fear the poisoner).</summary>
    [Export] public Godot.Collections.Dictionary BiteScale { get; set; }

    /// <summary>× the width of a groove of a sluice (M2.19: 24 degrees instead of 18 for the cutpurse).</summary>
    [Export] public Godot.Collections.Dictionary GrooveWidthScale { get; set; }

    /// <summary>× the seconds of the push that sets it (M2.19: the poisoner is patient and exact).</summary>
    [Export] public Godot.Collections.Dictionary GroovePushScale { get; set; }

    /// <summary>× the warning before the water strikes (M2.19: 0.8 s instead of 0.6 for the roof rat).</summary>
    [Export] public Godot.Collections.Dictionary WaterWarnScale { get; set; }

    /// <summary>× the seconds lost when the iron slips (M2.19: half for the garrotter).</summary>
    [Export] public Godot.Collections.Dictionary SlipLossScale { get; set; }

    /// <summary>The value of <paramref name="tradeId"/> in <paramref name="table"/>; a missing one is an error and gives <paramref name="neutral"/>.</summary>
    public float Of(Godot.Collections.Dictionary table, string tradeId, float neutral)
    {
        if (table != null && tradeId != null && table.TryGetValue(tradeId, out Variant value)) return value.AsSingle();
        GD.PushError($"{ResourcePath}: no value for the trade '{tradeId}'.");
        return neutral;
    }
}

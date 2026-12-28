using System.Collections.Generic;
using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Core;

/// <summary>
/// A difficulty profile as data (decision D-22, Technical Guide §22.8,
/// Architecture §13.5). The archetypes hold the base numbers, those of a guard
/// at <i>normal</i> difficulty at the end of the game; a profile multiplies them
/// with two sets of factors, one for the start of the game (<c>…Start</c>) and
/// one for the end (<c>…End</c>). The progression through the game, 0..1,
/// interpolates between the two (<see cref="DifficultyRules.Resolve"/>).
///
/// The factors are numbers of the match, not of an actor: they live in Core,
/// in <c>shared/core/difficulty/*.tres</c>, and Core knows nothing of the
/// actors. No number has a default here (G4): every value is in the files.
/// </summary>
[GlobalClass]
public partial class DifficultyDef : Resource
{
    /// <summary>The profile loaded at start-up until a menu chooses another (NTH-003).</summary>
    public const string NormalPath = "res://shared/core/difficulty/difficulty_normal.tres";

    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public DifficultyDef() => ResidentResources.Keep(this);

    [ExportGroup("Reaction")]
    /// <summary>× the warning before a sharp turn (D-06).</summary>
    [Export] public float ReactionTimeScaleStart { get; set; }
    [Export] public float ReactionTimeScaleEnd { get; set; }
    /// <summary>× the growth of suspicion from sight and presence (not the instant alarm of D-05).</summary>
    [Export] public float SuspicionGainScaleStart { get; set; }
    [Export] public float SuspicionGainScaleEnd { get; set; }
    /// <summary>× the speed of forgetting: higher forgets sooner.</summary>
    [Export] public float ForgetScaleStart { get; set; }
    [Export] public float ForgetScaleEnd { get; set; }

    [ExportGroup("Unrest")]
    /// <summary>× the grace before time starts to count (CR-025).</summary>
    [Export] public float AlertGraceScaleStart { get; set; }
    [Export] public float AlertGraceScaleEnd { get; set; }
    /// <summary>× the rate of time-driven unrest after the grace.</summary>
    [Export] public float AlertTimeRateScaleStart { get; set; }
    [Export] public float AlertTimeRateScaleEnd { get; set; }
    /// <summary>× the weight of investigations and glimpses.</summary>
    [Export] public float EventUnrestScaleStart { get; set; }
    [Export] public float EventUnrestScaleEnd { get; set; }
    /// <summary>× the fading of event unrest: higher calms sooner.</summary>
    [Export] public float EventFadeScaleStart { get; set; }
    [Export] public float EventFadeScaleEnd { get; set; }
    /// <summary>Highest unrest reachable through time alone, 0..3 (a value, not a factor).</summary>
    [Export] public float TimeUnrestCapStart { get; set; }
    [Export] public float TimeUnrestCapEnd { get; set; }
    /// <summary>Intensity of the effects of the alert levels on cone and sight.</summary>
    [Export] public float LevelEffectScaleStart { get; set; }
    [Export] public float LevelEffectScaleEnd { get; set; }

    [ExportGroup("Reconnaissance")]
    /// <summary>Hiding places visited after each round point when suspicious (an integer, ≥ 0).</summary>
    [Export] public int ExtraStopsPerPointStart { get; set; }
    [Export] public int ExtraStopsPerPointEnd { get; set; }
    /// <summary>× the radius of the extra stops.</summary>
    [Export] public float ExtraStopRadiusScaleStart { get; set; }
    [Export] public float ExtraStopRadiusScaleEnd { get; set; }
    /// <summary>× the hiding places checked by a search.</summary>
    [Export] public float SearchPointsScaleStart { get; set; }
    [Export] public float SearchPointsScaleEnd { get; set; }
    /// <summary>× the share of glances aimed at hiding places.</summary>
    [Export] public float HidingGlanceScaleStart { get; set; }
    [Export] public float HidingGlanceScaleEnd { get; set; }
    /// <summary>× the length of a lantern sweep.</summary>
    [Export] public float SweepScaleStart { get; set; }
    [Export] public float SweepScaleEnd { get; set; }

    [ExportGroup("Scripted moments")]
    /// <summary>× the written times of the scripted moments of a level (M2.5: the guards' arrival in the trap).</summary>
    [Export] public float ScriptedGraceScaleStart { get; set; }
    [Export] public float ScriptedGraceScaleEnd { get; set; }
    /// <summary>× the fixed seconds of a held work of the level (M2.5: forcing the dormer shutter).</summary>
    [Export] public float HeldWorkScaleStart { get; set; }
    [Export] public float HeldWorkScaleEnd { get; set; }

    [ExportGroup("The flight over the roofs")]
    /// <summary>× the seconds between two arrows of an archer (M2.14).</summary>
    [Export] public float ArrowReloadScaleStart { get; set; }
    [Export] public float ArrowReloadScaleEnd { get; set; }
    /// <summary>× the health an arrow takes (M2.14: at novice the third kills, not the second).</summary>
    [Export] public float ArrowDamageScaleStart { get; set; }
    [Export] public float ArrowDamageScaleEnd { get; set; }
    /// <summary>× the seconds before the pursuers set out (M2.14).</summary>
    [Export] public float PursuitDelayScaleStart { get; set; }
    [Export] public float PursuitDelayScaleEnd { get; set; }

    [ExportGroup("The abbey channel")]
    /// <summary>× the seconds before the watch comes down the shaft (M2.16: 90 s at novice, 45 at hard, instead of 60).</summary>
    [Export] public float DescentDelayScaleStart { get; set; }
    [Export] public float DescentDelayScaleEnd { get; set; }

    [ExportGroup("The sleeping house")]
    /// <summary>Noises a sleeper bears beyond those of her archetype before she first wakes (an integer, ≥ 0; M2.8: one more at novice).</summary>
    [Export] public int SleeperExtraNoisesStart { get; set; }
    [Export] public int SleeperExtraNoisesEnd { get; set; }

    /// <summary>The factors at the start of the game (progression 0).</summary>
    public DifficultyFactors Start => new(
        ReactionTimeScaleStart, SuspicionGainScaleStart, ForgetScaleStart,
        AlertGraceScaleStart, AlertTimeRateScaleStart, EventUnrestScaleStart, EventFadeScaleStart,
        TimeUnrestCapStart, LevelEffectScaleStart,
        ExtraStopsPerPointStart, ExtraStopRadiusScaleStart, SearchPointsScaleStart, HidingGlanceScaleStart, SweepScaleStart,
        ScriptedGraceScaleStart, HeldWorkScaleStart,
        ArrowReloadScaleStart, ArrowDamageScaleStart, PursuitDelayScaleStart, DescentDelayScaleStart,
        SleeperExtraNoisesStart);

    /// <summary>The factors at the end of the game (progression 1).</summary>
    public DifficultyFactors End => new(
        ReactionTimeScaleEnd, SuspicionGainScaleEnd, ForgetScaleEnd,
        AlertGraceScaleEnd, AlertTimeRateScaleEnd, EventUnrestScaleEnd, EventFadeScaleEnd,
        TimeUnrestCapEnd, LevelEffectScaleEnd,
        ExtraStopsPerPointEnd, ExtraStopRadiusScaleEnd, SearchPointsScaleEnd, HidingGlanceScaleEnd, SweepScaleEnd,
        ScriptedGraceScaleEnd, HeldWorkScaleEnd,
        ArrowReloadScaleEnd, ArrowDamageScaleEnd, PursuitDelayScaleEnd, DescentDelayScaleEnd,
        SleeperExtraNoisesEnd);

    /// <summary>The effective factors at <paramref name="progression"/> through the game.</summary>
    public DifficultyFactors Resolve(float progression) => DifficultyRules.Resolve(Start, End, progression);

    /// <summary>Adds to <paramref name="errors"/> everything wrong with this profile.</summary>
    public void Check(List<string> errors)
    {
        string owner = string.IsNullOrEmpty(ResourcePath) ? "difficulty" : ResourcePath;
        CheckSet(errors, owner, "Start", Start);
        CheckSet(errors, owner, "End", End);
    }

    /// <summary>Everything wrong with this profile; empty when it can be used.</summary>
    public List<string> Validate()
    {
        var errors = new List<string>();
        Check(errors);
        return errors;
    }

    private static void CheckSet(List<string> errors, string owner, string suffix, in DifficultyFactors f)
    {
        Positive(errors, owner, nameof(f.ReactionTimeScale) + suffix, f.ReactionTimeScale);
        Positive(errors, owner, nameof(f.SuspicionGainScale) + suffix, f.SuspicionGainScale);
        Positive(errors, owner, nameof(f.ForgetScale) + suffix, f.ForgetScale);
        Positive(errors, owner, nameof(f.AlertGraceScale) + suffix, f.AlertGraceScale);
        Positive(errors, owner, nameof(f.AlertTimeRateScale) + suffix, f.AlertTimeRateScale);
        Positive(errors, owner, nameof(f.EventUnrestScale) + suffix, f.EventUnrestScale);
        Positive(errors, owner, nameof(f.EventFadeScale) + suffix, f.EventFadeScale);
        if (!(f.TimeUnrestCap >= 0f && f.TimeUnrestCap <= 3f))
            errors.Add($"{owner}: {nameof(f.TimeUnrestCap)}{suffix} must be in [0, 3] (is {f.TimeUnrestCap})");
        Positive(errors, owner, nameof(f.LevelEffectScale) + suffix, f.LevelEffectScale);
        if (f.ExtraStopsPerPoint < 0)
            errors.Add($"{owner}: {nameof(f.ExtraStopsPerPoint)}{suffix} must be ≥ 0 (is {f.ExtraStopsPerPoint})");
        Positive(errors, owner, nameof(f.ExtraStopRadiusScale) + suffix, f.ExtraStopRadiusScale);
        Positive(errors, owner, nameof(f.SearchPointsScale) + suffix, f.SearchPointsScale);
        Positive(errors, owner, nameof(f.HidingGlanceScale) + suffix, f.HidingGlanceScale);
        Positive(errors, owner, nameof(f.SweepScale) + suffix, f.SweepScale);
        Positive(errors, owner, nameof(f.ScriptedGraceScale) + suffix, f.ScriptedGraceScale);
        Positive(errors, owner, nameof(f.HeldWorkScale) + suffix, f.HeldWorkScale);
        Positive(errors, owner, nameof(f.ArrowReloadScale) + suffix, f.ArrowReloadScale);
        Positive(errors, owner, nameof(f.ArrowDamageScale) + suffix, f.ArrowDamageScale);
        Positive(errors, owner, nameof(f.PursuitDelayScale) + suffix, f.PursuitDelayScale);
        Positive(errors, owner, nameof(f.DescentDelayScale) + suffix, f.DescentDelayScale);
        if (f.SleeperExtraNoises < 0)
            errors.Add($"{owner}: {nameof(f.SleeperExtraNoises)}{suffix} must be ≥ 0 (is {f.SleeperExtraNoises})");
    }

    private static void Positive(List<string> errors, string owner, string name, float value)
    {
        if (!(value > 0f)) errors.Add($"{owner}: {name} must be > 0 (is {value})");
    }
}

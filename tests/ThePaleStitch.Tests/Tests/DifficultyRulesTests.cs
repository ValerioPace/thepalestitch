using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// D-22: the difficulty profile interpolates linearly between the factors at
/// the start and at the end of the game (ORDINE M1.6 §4.3). The sets used here
/// are those of <c>difficulty_normal.tres</c> and <c>difficulty_hard.tres</c>.
/// </summary>
public class DifficultyRulesTests
{
    private static readonly DifficultyFactors NormalStart = new(1.3f, 0.85f, 1.25f, 1.5f, 0.67f, 0.8f, 1.5f, 2f, 0.6f, 1, 1f, 1f, 0.8f, 0.9f, 1f, 1f, 1f, 1f, 1f, 1f, 0);
    private static readonly DifficultyFactors NormalEnd = new(1f, 1f, 1f, 1f, 1f, 1f, 1f, 3f, 1f, 1, 1f, 1.33f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0);
    private static readonly DifficultyFactors HardStart = new(1f, 1f, 1f, 1f, 1f, 1f, 1f, 3f, 1f, 1, 1f, 1.33f, 1f, 1f, 1f, 0.8f, 1f, 1f, 1f, 0.75f, 0);
    private static readonly DifficultyFactors HardEnd = new(0.8f, 1.15f, 0.85f, 0.75f, 1.33f, 1.2f, 0.75f, 3f, 1.2f, 2, 1.5f, 1.67f, 1.4f, 1.25f, 1f, 0.8f, 1f, 1f, 1f, 0.75f, 0);

    [Fact]
    public void At_the_start_of_the_game_the_start_factors_hold_exactly() =>
        Assert.Equal(NormalStart, DifficultyRules.Resolve(NormalStart, NormalEnd, 0f));

    [Fact]
    public void At_the_end_of_the_game_the_end_factors_hold_exactly()
    {
        Assert.Equal(NormalEnd, DifficultyRules.Resolve(NormalStart, NormalEnd, 1f));
        Assert.Equal(HardEnd, DifficultyRules.Resolve(HardStart, HardEnd, 1f));
    }

    [Fact]
    public void Halfway_every_factor_is_the_mean()
    {
        DifficultyFactors half = DifficultyRules.Resolve(NormalStart, NormalEnd, 0.5f);
        Assert.Equal(1.15, half.ReactionTimeScale, 5);
        Assert.Equal(0.925, half.SuspicionGainScale, 5);
        Assert.Equal(1.125, half.ForgetScale, 5);
        Assert.Equal(1.25, half.AlertGraceScale, 5);
        Assert.Equal(0.835, half.AlertTimeRateScale, 5);
        Assert.Equal(0.9, half.EventUnrestScale, 5);
        Assert.Equal(1.25, half.EventFadeScale, 5);
        Assert.Equal(2.5, half.TimeUnrestCap, 5);
        Assert.Equal(0.8, half.LevelEffectScale, 5);
        Assert.Equal(1, half.ExtraStopsPerPoint);
        Assert.Equal(1.0, half.ExtraStopRadiusScale, 5);
        Assert.Equal(1.165, half.SearchPointsScale, 5);
        Assert.Equal(0.9, half.HidingGlanceScale, 5);
        Assert.Equal(0.95, half.SweepScale, 5);
        Assert.Equal(1.0, half.ScriptedGraceScale, 5);
        Assert.Equal(1.0, half.HeldWorkScale, 5);
        Assert.Equal(1.0, half.ArrowReloadScale, 5);
        Assert.Equal(1.0, half.ArrowDamageScale, 5);
        Assert.Equal(1.0, half.PursuitDelayScale, 5);
        Assert.Equal(1.0, half.DescentDelayScale, 5);
        Assert.Equal(0, half.SleeperExtraNoises);
    }

    [Fact]
    public void The_warning_of_the_prologue_at_normal_is_078_seconds() =>
        // D-06 base warning 0.6 s × ReactionTimeScale (ORDINE M1.6 §2, §4.3.1).
        Assert.Equal(0.78, 0.6f * DifficultyRules.Resolve(NormalStart, NormalEnd, 0f).ReactionTimeScale, 5);

    [Theory]
    [InlineData(0f, 1)]
    [InlineData(0.24f, 1)]   // lerp 1.24 → 1
    [InlineData(0.5f, 2)]    // lerp 1.5 → 2: halves round up
    [InlineData(0.76f, 2)]
    [InlineData(1f, 2)]
    public void Integer_fields_round_half_up(float progression, int expected) =>
        Assert.Equal(expected, DifficultyRules.Resolve(HardStart, HardEnd, progression).ExtraStopsPerPoint);

    [Theory]
    [InlineData(0, 1, 0.49f, 0)]
    [InlineData(0, 1, 0.5f, 1)]
    [InlineData(3, 0, 0.5f, 2)]   // 1.5 → 2 even going down
    public void LerpInt_is_floor_of_lerp_plus_a_half(int start, int end, float t, int expected) =>
        Assert.Equal(expected, DifficultyRules.LerpInt(start, end, t));

    [Theory]
    [InlineData(-0.5f, 0.0)]
    [InlineData(1.7f, 1.0)]
    [InlineData(float.NaN, 0.0)]
    [InlineData(0.3f, 0.3)]
    public void Progression_is_clamped_to_the_game(float progression, double expected) =>
        Assert.Equal(expected, DifficultyRules.Progression(progression), 5);

    [Fact]
    public void A_progression_outside_the_game_resolves_to_its_ends()
    {
        Assert.Equal(NormalStart, DifficultyRules.Resolve(NormalStart, NormalEnd, -1f));
        Assert.Equal(NormalEnd, DifficultyRules.Resolve(NormalStart, NormalEnd, 2f));
    }

    [Fact]
    public void The_scripted_moments_take_half_as_long_again_for_a_novice()
    {
        // M2.5 S2: ScriptedGraceScale 1.5 at novice, 1 at normal and hard; Start = End.
        var noviceStart = NormalStart with { ScriptedGraceScale = 1.5f };
        var noviceEnd = NormalEnd with { ScriptedGraceScale = 1.5f };
        Assert.Equal(1.5, DifficultyRules.Resolve(noviceStart, noviceEnd, 0f).ScriptedGraceScale, 5);
        Assert.Equal(1.5, DifficultyRules.Resolve(noviceStart, noviceEnd, 0.6f).ScriptedGraceScale, 5);
        Assert.Equal(30.0, 20f * DifficultyRules.Resolve(noviceStart, noviceEnd, 0f).ScriptedGraceScale, 4);
        Assert.Equal(20.0, 20f * DifficultyRules.Resolve(NormalStart, NormalEnd, 0f).ScriptedGraceScale, 4);
    }
}

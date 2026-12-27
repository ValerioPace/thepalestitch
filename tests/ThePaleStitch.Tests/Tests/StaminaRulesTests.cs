using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>The breath of M2.7 (CR-063, D-48; ORDINE M2.7 §4.2; Technical Guide §18.6), entry by entry.</summary>
public class StaminaRulesTests
{
    private const float Run = 14f, Walk = 5f, Rest = 14f, Jump = 8f, Recover = 30f;

    private static float RateOf(Effort effort) => StaminaRules.Rate(effort, Run, Walk, Rest);

    [Theory]
    [InlineData(0, 85f)]
    [InlineData(2, 95f)]    // cutpurse
    [InlineData(4, 105f)]   // roof rat
    [InlineData(5, 110f)]
    public void The_most_is_85_plus_5_per_sinew(int sinew, float expected) =>
        Assert.Equal(expected, StaminaRules.Max(85f, 5f, sinew));

    [Theory]
    [InlineData(true, false, true, Effort.Run)]
    [InlineData(false, true, true, Effort.Walk)]
    [InlineData(false, false, true, Effort.Rest)]    // creeping
    [InlineData(true, false, false, Effort.Rest)]    // Shift held, standing still
    [InlineData(false, true, false, Effort.Rest)]    // standing still
    public void The_effort_comes_from_stance_and_movement(bool running, bool walking, bool moving, Effort expected) =>
        Assert.Equal(expected, StaminaRules.EffortOf(running, walking, moving));

    [Fact]
    public void Running_costs_14_a_second() => Assert.Equal(-14f, RateOf(Effort.Run));

    [Fact]
    public void Walking_gives_back_5_a_second() => Assert.Equal(5f, RateOf(Effort.Walk));

    [Fact]
    public void Creeping_or_standing_gives_back_14_a_second() => Assert.Equal(14f, RateOf(Effort.Rest));

    [Fact]
    public void A_jump_costs_8_and_never_goes_below_zero()
    {
        Assert.Equal(87f, StaminaRules.Spend(95f, Jump));
        Assert.Equal(0f, StaminaRules.Spend(5f, Jump));
    }

    [Fact]
    public void The_breath_stays_within_zero_and_the_most()
    {
        Assert.Equal(95f, StaminaRules.Advance(94f, 95f, Rest, 1f));
        Assert.Equal(0f, StaminaRules.Advance(3f, 95f, -Run, 1f));
        Assert.Equal(81f, StaminaRules.Advance(95f, 95f, -Run, 1f));
    }

    [Fact]
    public void Running_from_full_lasts_about_seven_seconds()
    {
        // 144 Hz, cutpurse (95): 6.79 s of running empty the breath, 3.7 s (the longest run of the golden games) do not.
        float value = 95f;
        int steps = 0;
        while (value > 0f && steps < 10000)
        {
            value = StaminaRules.Advance(value, 95f, RateOf(Effort.Run), 1f / 144f);
            steps++;
        }
        Assert.InRange(steps / 144f, 6.7f, 6.9f);
        Assert.Equal(43.2, StaminaRules.Advance(95f, 95f, RateOf(Effort.Run), 3.7f), 3);
    }

    [Fact]
    public void At_zero_it_is_out_of_breath_until_30()
    {
        Assert.False(StaminaRules.Exhausted(false, 1f, Recover));
        Assert.True(StaminaRules.Exhausted(false, 0f, Recover));
        Assert.True(StaminaRules.Exhausted(true, 29.9f, Recover));
        Assert.False(StaminaRules.Exhausted(true, 30f, Recover));
        // Above 0 and below 30 without having hit zero: still breathing.
        Assert.False(StaminaRules.Exhausted(false, 15f, Recover));
    }

    [Fact]
    public void The_second_wind_comes_once_at_the_first_zero()
    {
        // D-54, the poisoner: 40 at the first zero, once per attempt.
        Assert.True(StaminaRules.TakesSecondWind(0f, 40f, used: false));
        Assert.False(StaminaRules.TakesSecondWind(0f, 40f, used: true));
        Assert.False(StaminaRules.TakesSecondWind(0.5f, 40f, used: false));
        // Every other trade has none.
        Assert.False(StaminaRules.TakesSecondWind(0f, 0f, used: false));
        // Back at 40 he is not out of breath and keeps running.
        Assert.False(StaminaRules.Exhausted(false, 40f, Recover));
    }

    [Theory]
    [InlineData(1f, 8f)]
    [InlineData(0.625f, 5f)]    // roof rat (D-59)
    public void The_trade_scales_the_cost_of_a_jump(float scale, float expected) =>
        Assert.Equal(expected, StaminaRules.JumpCost(Jump, scale));

    [Fact]
    public void The_trade_scales_the_rest_only_on_the_roofs()
    {
        const float roofRat = 1.285714f;
        Assert.Equal(18.0, StaminaRules.RestGain(Rest, roofRat, onRoofs: true), 3);
        Assert.Equal(Rest, StaminaRules.RestGain(Rest, roofRat, onRoofs: false));   // the street: exactly as before
        Assert.Equal(Rest, StaminaRules.RestGain(Rest, 1f, onRoofs: true));
    }

    [Fact]
    public void Out_of_breath_the_held_run_walks()
    {
        Assert.True(StaminaRules.CanRun(false));
        Assert.False(StaminaRules.CanRun(true));
    }

    [Fact]
    public void From_zero_walking_brings_the_run_back_in_6_seconds_and_resting_in_about_2()
    {
        Assert.Equal(30f, StaminaRules.Advance(0f, 95f, RateOf(Effort.Walk), 6f));
        Assert.InRange(Recover / Rest, 2.1f, 2.2f);
    }
}

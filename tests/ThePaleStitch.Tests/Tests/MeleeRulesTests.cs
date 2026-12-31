using System.Numerics;
using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>The arithmetic of the fight (M2.20, CR-070; ORDINE M2.20 §2).</summary>
public class MeleeRulesTests
{
    private static readonly Vector2 North = new(0f, -1f);

    [Theory]
    [InlineData(0.35f, false, 0.35f)]
    [InlineData(0.35f, true, 0.525f)]
    public void Out_of_breath_a_swing_is_half_as_slow_again(float seconds, bool winded, float expected) =>
        Assert.Equal(expected, MeleeRules.Seconds(seconds, winded, 1.5f), 4);

    [Theory]   // reach 1.6, arc 100: 50 degrees on each side
    [InlineData(0f, -1.5f, true)]
    [InlineData(0f, -1.7f, false)]
    [InlineData(1.13f, -1f, true)]    // 48.5 degrees
    [InlineData(1.2f, -0.95f, false)] // 51.6 degrees
    [InlineData(0f, 1f, false)]       // behind
    public void The_staff_sweeps_an_arc(float x, float z, bool expected) =>
        Assert.Equal(expected, MeleeRules.Sweeps(Vector2.Zero, North, new Vector2(x, z), 1.6f, 100f));

    [Fact]
    public void Who_stands_on_the_same_spot_is_swept()
    {
        Assert.True(MeleeRules.Sweeps(Vector2.One, North, Vector2.One, 1.6f, 100f));
        Assert.Equal(0f, MeleeRules.Degrees(North, Vector2.Zero));
    }

    [Theory]   // reach 1.8, half a width of 0.6
    [InlineData(0f, -1.5f, true)]
    [InlineData(0.55f, -1.5f, true)]
    [InlineData(-0.65f, -1.5f, false)]   // a step aside
    [InlineData(0.65f, -0.1f, false)]    // however near
    [InlineData(0f, -1.9f, false)]
    [InlineData(0f, 0.5f, false)]        // behind the blade
    public void A_blade_cuts_a_line_and_not_an_arc(float x, float z, bool expected) =>
        Assert.Equal(expected, MeleeRules.Cuts(Vector2.Zero, North * 3f, new Vector2(x, z), 1.8f, 0.6f));

    [Fact]
    public void A_step_goes_where_the_keys_say_or_back()
    {
        Assert.Equal(new Vector2(1f, 0f), MeleeRules.StepWay(new Vector2(0.5f, 0f), North));
        Assert.Equal(new Vector2(0f, 1f), MeleeRules.StepWay(Vector2.Zero, North));
        Assert.Equal(Vector2.Zero, MeleeRules.StepWay(Vector2.Zero, Vector2.Zero));
    }

    [Theory]
    [InlineData(1f, 3)]
    [InlineData(1.5f, 2)]   // the garrotter
    public void A_man_goes_down_in_three_blows_or_two(float weight, int expected)
    {
        int blows = 0;
        for (float taken = 0f; !MeleeRules.Felled(taken, 3f); taken += weight) blows++;
        Assert.Equal(expected, blows);
    }

    [Theory]   // D-63: he looks north, open beyond 100 degrees
    [InlineData(true, 0f, -1f, true)]     // in his face, but he has just missed
    [InlineData(false, 0f, -1f, false)]
    [InlineData(false, 1f, 0f, false)]    // 90 degrees: at his side
    [InlineData(false, 1f, 0.3f, true)]   // 107 degrees
    [InlineData(false, 0f, 1f, true)]     // behind
    public void A_man_is_open_after_a_miss_or_from_behind(bool missed, float x, float z, bool expected) =>
        Assert.Equal(expected, MeleeRules.Open(missed, North, new Vector2(x, z), 100f));

    [Theory]   // the garrotter: 1 and 1.5 over 3
    [InlineData(true, true, false, 2)]
    [InlineData(false, false, false, 3)]
    [InlineData(true, false, false, 3)]
    [InlineData(false, true, true, 3)]
    public void Two_well_placed_blows_are_enough_for_the_garrotter(bool first, bool second, bool third, int expected)
    {
        float taken = 0f;
        int blows = 0;
        foreach (bool open in new[] { first, second, third })
        {
            taken += MeleeRules.Weight(open, 1f, 1.5f);
            blows++;
            if (MeleeRules.Felled(taken, 3f)) break;
        }
        Assert.Equal(expected, blows);
    }

    [Theory]
    [InlineData(2f, 3.9f, 2f)]
    [InlineData(2f, 4f, 1f)]
    [InlineData(0.5f, 4f, 0f)]
    public void A_man_left_alone_gets_over_a_blow(float taken, float since, float expected) =>
        Assert.Equal(expected, MeleeRules.Shaken(taken, since, 4f));

    [Fact]
    public void The_staff_breaks_with_the_second_man()
    {
        Assert.False(MeleeRules.Breaks(1, 2));
        Assert.True(MeleeRules.Breaks(2, 2));
        Assert.False(MeleeRules.Breaks(5, 0));
    }

    [Fact]
    public void Two_attack_at_most()
    {
        Assert.True(MeleeRules.MayAttack(1, 2));
        Assert.False(MeleeRules.MayAttack(2, 2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void One_blow_in_three_is_charged(int roll)
    {
        int charged = 0;
        for (int blow = 0; blow < 3; blow++)
            if (MeleeRules.Charged(blow, 3, roll)) charged++;
        Assert.Equal(1, charged);
        Assert.False(MeleeRules.Charged(0, 0, 0));
    }
}

using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// M2.7 (CR-050): the pure rules of the roofs (<see cref="RoofRules"/>), the
/// drift of the tiles at an edge and the hold of a plank. Scene values of the
/// Design n. 6: drift 3 m/s over 1 s; planks sound (negative), rotten (0) and
/// giving (1.5 s).
/// </summary>
public class LevelKitRoofTests
{
    [Theory]
    [InlineData(0.0, 3f, 1f, 0f)]
    [InlineData(0.25, 3f, 1f, 0.75f)]
    [InlineData(0.5, 3f, 1f, 1.5f)]
    [InlineData(1.0, 3f, 1f, 3f)]
    [InlineData(4.0, 3f, 1f, 3f)]
    [InlineData(-1.0, 3f, 1f, 0f)]
    public void The_drift_grows_from_zero_to_the_top_speed_over_the_ramp(double seconds, float max, float ramp, float expected) =>
        Assert.Equal(expected, RoofRules.SlipSpeed(seconds, max, ramp), 4);

    [Theory]
    [InlineData(0.0, 3f, 0f, 3f)]
    [InlineData(0.0, 3f, -1f, 3f)]
    [InlineData(0.5, -3f, 1f, 0f)]
    [InlineData(0.5, 0f, 1f, 0f)]
    public void A_ramp_of_zero_is_the_top_speed_at_once_and_a_negative_top_is_none(double seconds, float max, float ramp, float expected) =>
        Assert.Equal(expected, RoofRules.SlipSpeed(seconds, max, ramp), 4);

    [Fact]
    public void Summed_in_the_physics_step_the_drift_is_full_after_the_ramp()
    {
        // 144 steps per second, the step's time added before the rule is asked.
        double t = 0.0;
        float first = 0f, speed = 0f;
        for (int step = 1; step <= 144; step++)
        {
            t += 1.0 / 144.0;
            speed = RoofRules.SlipSpeed(t, 3f, 1f);
            if (step == 1) first = speed;
        }
        Assert.True(first > 0f && first < 0.05f, $"first step {first}");
        Assert.Equal(3f, speed, 3);
    }

    [Fact]
    public void A_negative_hold_is_a_sound_plank()
    {
        Assert.False(RoofRules.CanBreak(-1f));
        Assert.False(RoofRules.Breaks(-1f, true, 1000.0));
    }

    [Fact]
    public void A_rotten_plank_gives_in_the_first_step_after_the_contact()
    {
        Assert.True(RoofRules.CanBreak(0f));
        Assert.False(RoofRules.Breaks(0f, false, 0.0));
        Assert.True(RoofRules.Breaks(0f, true, 1.0 / 144.0));
    }

    [Fact]
    public void A_plank_is_never_broken_before_it_is_touched()
    {
        Assert.False(RoofRules.Breaks(1.5f, false, 10.0));
    }

    [Fact]
    public void A_giving_plank_holds_for_its_seconds_from_the_first_contact()
    {
        // 144 steps per second: the plank of G4 -> G5 gives at 1.5 s, one step either way.
        double since = 0.0;
        int steps = 0;
        while (!RoofRules.Breaks(1.5f, true, since) && steps < 10000)
        {
            since += 1.0 / 144.0;
            steps++;
        }
        Assert.InRange(steps, 216, 217);
        Assert.False(RoofRules.Breaks(1.5f, true, 1.49));
        Assert.True(RoofRules.Breaks(1.5f, true, 1.5));
    }
}

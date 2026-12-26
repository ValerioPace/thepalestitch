using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// M2.7 (CR-050): the pure rules of the roofs (<see cref="RoofRules"/>), the
/// drift of the tiles at an edge and the hold of a plank. Scene values of the
/// Design n. 6: drift up to 3 m/s, pulled 1.5 to 5.5 m/s² (M2.14, step 1c); planks sound (negative), rotten (0) and
/// giving (1.5 s).
/// </summary>
public class LevelKitRoofTests
{
    [Theory]
    [InlineData(-0.3f, 1.5f)]    // the feet are in the band before the centre
    [InlineData(0f, 1.5f)]
    [InlineData(0.4f, 3.5f)]
    [InlineData(0.8f, 5.5f)]
    [InlineData(1.0f, 5.5f)]     // past the edge
    public void The_tiles_pull_harder_the_nearer_the_edge(float depth, float expected) =>
        Assert.Equal(expected, RoofRules.SlipAcceleration(depth, 0.8f, 1.5f, 5.5f), 4);

    [Fact]
    public void A_band_of_no_width_pulls_as_its_edge() =>
        Assert.Equal(5.5f, RoofRules.SlipAcceleration(0f, 0f, 1.5f, 5.5f), 4);

    [Theory]
    [InlineData(0f, 3f, 3f, 0.5f, 1.5f)]
    [InlineData(2.9f, 5.5f, 3f, 0.5f, 3f)]
    [InlineData(1f, -2f, 3f, 0.5f, 1f)]    // never backwards
    [InlineData(0f, 3f, -3f, 0.5f, 0f)]
    public void The_drift_gathers_the_pull_up_to_the_top_speed(float speed, float pull, float max, float dt, float expected) =>
        Assert.Equal(expected, RoofRules.SlipSpeed(speed, pull, max, dt), 4);

    /// <summary>The figures of step 1c, standing still at 60 steps a second: gentler at the inner side, harsher on the brink.</summary>
    [Theory]
    [InlineData(0.80f, 0.88)]
    [InlineData(0.55f, 0.59)]
    [InlineData(0.30f, 0.38)]
    public void Standing_still_the_edge_is_reached_in_the_ordered_time(float fromEdge, double expected)
    {
        const float width = 0.8f, dt = 1f / 60f;
        float depth = width - fromEdge, speed = 0f;
        int steps = 0;
        while (depth < width && steps < 600)
        {
            speed = RoofRules.SlipSpeed(speed, RoofRules.SlipAcceleration(depth, width, 1.5f, 5.5f), 3f, dt);
            depth += speed * dt;
            steps++;
        }
        Assert.True(System.Math.Abs(steps * dt - expected) <= 0.02, $"{steps * dt:0.000} s, expected {expected}");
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

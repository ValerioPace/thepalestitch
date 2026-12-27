using System;
using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>The rules of a held take and of the slide down the gutter (M2.15, CR-050).</summary>
public class LevelKitDescentTests
{
    [Theory]
    [InlineData(0.5f, 1f, 0.5f)]
    [InlineData(0.5f, 0f, 0f)]
    [InlineData(0.5f, -1f, 0f)]
    public void The_hold_is_the_scenes_times_the_trades(float seconds, float scale, float expected) =>
        Assert.True(Math.Abs(HoldRules.Seconds(seconds, scale) - expected) < 1e-6f);

    [Fact]
    public void It_is_taken_only_when_the_time_is_up()
    {
        Assert.False(HoldRules.Taken(0f, 0.5f));
        Assert.False(HoldRules.Taken(0.49f, 0.5f));
        Assert.True(HoldRules.Taken(0.5f, 0.5f));
        Assert.True(HoldRules.Taken(0f, 0f));
    }

    [Theory]
    [InlineData(0f, 0.5f, 0f)]
    [InlineData(0.25f, 0.5f, 0.5f)]
    [InlineData(2f, 0.5f, 1f)]
    [InlineData(0f, 0f, 1f)]
    public void The_share_goes_from_nothing_to_all(float held, float seconds, float expected) =>
        Assert.True(Math.Abs(HoldRules.Share(held, seconds) - expected) < 1e-6f);

    [Fact]
    public void Five_metres_at_the_speed_of_the_order_take_4_7_seconds()
    {
        Assert.True(Math.Abs(DescentRules.Seconds(5f, 1.07f, 1f) - 4.67f) < 0.01f);
        Assert.True(Math.Abs(DescentRules.Seconds(5f, 1.07f, 0.9f) - 4.2f) < 0.01f);
        Assert.True(DescentRules.Seconds(-1f, 1.07f, 1f) == 0f);
        bool refused = false;
        try { DescentRules.Seconds(5f, 0f, 1f); } catch (ArgumentOutOfRangeException) { refused = true; }
        Assert.True(refused, "a slide with no speed must be refused");
    }

    [Theory]
    [InlineData(0f, 0f, 0f)]
    [InlineData(0.2f, 0.5f, 0f)]
    [InlineData(0.4f, 1f, 0f)]
    [InlineData(2.4f, 1f, 0.5f)]
    [InlineData(4.4f, 1f, 1f)]
    [InlineData(9f, 1f, 1f)]
    public void First_over_the_edge_then_down_evenly(float clock, float mount, float down)
    {
        (float m, float d) = DescentRules.At(clock, 0.4f, 4f);
        Assert.True(Math.Abs(m - mount) < 1e-5f && Math.Abs(d - down) < 1e-5f, FormattableString.Invariant($"{m} {d}"));
    }

    [Fact]
    public void With_nothing_to_climb_and_nothing_to_slide_he_is_down()
    {
        (float mount, float down) = DescentRules.At(0.01f, 0f, 0f);
        Assert.True(mount == 1f && down == 1f);
    }
}

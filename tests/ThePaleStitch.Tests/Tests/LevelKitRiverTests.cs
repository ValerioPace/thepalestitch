using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>The river bank (ORDINE M2.21 §2, §3): how far along, who comes when, where one can give himself up.</summary>
public class LevelKitRiverTests
{
    /// <summary>10 m east, then 10 m south.</summary>
    private static readonly float[] Way = { 0f, 0f, 10f, 0f, 10f, 10f };

    [Theory]
    [InlineData(-3f, 0f, 0f)]      // before the start
    [InlineData(4f, 2f, 4f)]       // beside the first leg
    [InlineData(10f, 0f, 10f)]     // the bend
    [InlineData(12f, 6f, 16f)]     // beside the second
    [InlineData(10f, 40f, 20f)]    // past the end
    public void Metres_along_the_way(float x, float z, float expected) => Assert.Equal(expected, RiverRules.Along(Way, x, z), 4);

    [Theory]
    [InlineData(13.9f, 11.9f, false)]
    [InlineData(14f, 0f, true)]
    [InlineData(0f, 12f, true)]
    public void The_watch_comes_by_the_way_or_by_the_clock(float along, float seconds, bool expected) =>
        Assert.Equal(expected, RiverRules.WatchComes(along, seconds, 14f, 12f));

    [Fact]
    public void The_silent_come_first_and_never_after_the_watch()
    {
        Assert.False(RiverRules.SilentCome(5.9f, 6f, false));
        Assert.True(RiverRules.SilentCome(6f, 6f, false));
        Assert.True(RiverRules.SilentCome(0f, 6f, true));
    }

    [Theory]
    [InlineData(1.5f, true, false, true)]
    [InlineData(1.51f, true, false, false)]   // outside the light
    [InlineData(0.5f, false, false, false)]   // before the shout
    [InlineData(0.5f, true, true, false)]     // he has struck the watch
    public void He_may_yield_only_in_the_light_after_the_shout(float metres, bool shouted, bool struck, bool expected) =>
        Assert.Equal(expected, RiverRules.MayYield(metres, 1.5f, shouted, struck));

    [Fact]
    public void The_sergeant_insists_after_two_deaths()
    {
        Assert.False(RiverRules.SergeantInsists(1, 2));
        Assert.True(RiverRules.SergeantInsists(2, 2));
    }
}

using System.Numerics;
using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>What a rat notices and when it loses him (M2.16, revision 4 §3).</summary>
public class RatRulesTests
{
    [Theory]
    [InlineData(0f, 3.5f, true, true)]     // ahead, in the light
    [InlineData(0f, 3.5f, false, false)]   // ahead, in the dark
    [InlineData(0f, 4.5f, true, false)]    // too far
    [InlineData(3.5f, 0f, true, false)]    // to the side
    [InlineData(0f, -0.8f, false, true)]   // at a touch, behind it, in the dark
    public void It_sees_ahead_in_the_light_or_touches(float x, float ahead, bool lit, bool expected) =>
        Assert.Equal(expected, RatRules.Notices(new Vector2(0f, 1f), new Vector2(x, ahead), lit, 0.9f, 4f, 60f));

    [Theory]
    [InlineData(5f, 6f, 1f, true)]
    [InlineData(6.5f, 6f, 1f, false)]
    [InlineData(1f, 6f, 0f, false)]
    public void It_hears_within_the_circle_of_the_noise(float metres, float audible, float scale, bool expected) =>
        Assert.Equal(expected, RatRules.Hears(metres, audible, scale));

    [Theory]
    [InlineData(2, 2f, true)]
    [InlineData(1, 9f, false)]
    [InlineData(3, 1.9f, false)]
    public void Two_corners_and_two_seconds_of_silence_lose_it(int corners, float silence, bool expected) =>
        Assert.Equal(expected, RatRules.Lost(corners, silence, 2, 2f));

    [Fact]
    public void A_trail_counts_its_corners_and_not_its_sway()
    {
        Vector2 held = Vector2.Zero;
        int corners = 0;
        foreach (Vector2 step in new[] { new Vector2(1f, 0f), new(1f, 0.3f), new(1f, -0.3f), new(0f, 1f), new(0.2f, 1f), new(-1f, 0f) })
            if (RatRules.Turns(ref held, step, 50f)) corners++;
        Assert.Equal(2, corners);
    }

    [Theory]
    [InlineData(2, 1f)]
    [InlineData(3, 0.75f)]
    public void Three_upon_him_slow_him_down(int upon, float expected) => Assert.Equal(expected, RatRules.Pace(upon, 3, 0.75f));
}

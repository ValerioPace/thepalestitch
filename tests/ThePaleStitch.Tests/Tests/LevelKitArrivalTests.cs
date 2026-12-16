using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// M2.5: the timed arrival of the trap (<c>TimedArrival</c>, <see cref="ArrivalRules"/>).
/// Written time 20 s, warning 5 s before (S2); scale 1 at normal and hard, 1.5 at novice.
/// </summary>
public class LevelKitArrivalTests
{
    [Theory]
    [InlineData(20f, 1f, 20f)]
    [InlineData(20f, 1.5f, 30f)]
    [InlineData(0f, 1.5f, 0f)]
    [InlineData(20f, -1f, 0f)]
    public void The_arrival_is_the_written_time_times_the_scale(float seconds, float scale, float expected) =>
        Assert.Equal(expected, ArrivalRules.ArriveAt(seconds, scale), 4);

    [Theory]
    [InlineData(20f, 1f, 5f, 15f)]
    [InlineData(20f, 1.5f, 5f, 25f)]
    [InlineData(3f, 1f, 5f, 0f)]
    [InlineData(20f, 1f, -2f, 20f)]
    public void The_warning_comes_before_the_arrival_never_before_the_call(float seconds, float scale, float warnBefore, float expected) =>
        Assert.Equal(expected, ArrivalRules.WarnAt(seconds, scale, warnBefore), 4);

    [Fact]
    public void A_moment_falls_in_the_first_physics_step_at_or_past_it()
    {
        // 60 steps per second: count the steps until the arrival at 20 s.
        float elapsed = 0f;
        int steps = 0;
        while (!ArrivalRules.Due(elapsed, ArrivalRules.ArriveAt(20f, 1f)) && steps < 10000)
        {
            elapsed += 1f / 60f;
            steps++;
        }
        Assert.InRange(steps, 1199, 1201);
        Assert.True(ArrivalRules.Due(20f, 20f));
        Assert.False(ArrivalRules.Due(19.999f, 20f));
    }

    [Theory]
    [InlineData(0.0, 3f, 0f)]
    [InlineData(0.5, 3f, 1.5f)]
    [InlineData(1.0, 3f, 3f)]
    [InlineData(0.7, 0f, 0f)]
    [InlineData(1.5, 3f, 3f)]
    public void The_stagger_is_the_seeded_unit_times_the_most(double unit, float max, float expected) =>
        Assert.Equal(expected, ArrivalRules.Stagger(unit, max), 4);
}

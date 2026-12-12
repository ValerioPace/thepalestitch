using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// CR-034, ORDINE M1.7 §4.3 (S2, S3): the alert network. A shout of a companion
/// brings an actor at least to suspicious; the sight of a companion searching
/// raises him one step, never past suspicious; a companion's footsteps are
/// ignored, his shouts are not.
/// </summary>
public class GroupRulesTests
{
    private static AlertLevel LevelOf(float time, float events) =>
        AwarenessRules.Level(AwarenessRules.Unrest(time, events));

    // ------------------------------------------------------------ when to shout

    [Theory]
    [InlineData(AlertLevel.Calm, AlertLevel.Hunting)]
    [InlineData(AlertLevel.Restless, AlertLevel.Hunting)]
    [InlineData(AlertLevel.Suspicious, AlertLevel.Hunting)]
    public void Entering_the_hunt_is_a_shout(AlertLevel before, AlertLevel after) =>
        Assert.True(GroupRules.Shouts(before, after, false, false));

    [Theory]
    [InlineData(AlertLevel.Calm)]
    [InlineData(AlertLevel.Suspicious)]
    [InlineData(AlertLevel.Hunting)]
    public void Raising_the_alarm_is_a_shout(AlertLevel level) =>
        Assert.True(GroupRules.Shouts(level, level, false, true));

    [Fact]
    public void Staying_in_the_hunt_is_no_shout() =>
        Assert.False(GroupRules.Shouts(AlertLevel.Hunting, AlertLevel.Hunting, false, false));

    [Fact]
    public void Staying_in_the_alarm_is_no_shout() =>
        Assert.False(GroupRules.Shouts(AlertLevel.Hunting, AlertLevel.Hunting, true, true));

    [Theory]
    [InlineData(AlertLevel.Calm, AlertLevel.Restless)]
    [InlineData(AlertLevel.Restless, AlertLevel.Suspicious)]
    [InlineData(AlertLevel.Hunting, AlertLevel.Suspicious)]
    [InlineData(AlertLevel.Suspicious, AlertLevel.Calm)]
    public void Other_changes_of_level_are_silent(AlertLevel before, AlertLevel after) =>
        Assert.False(GroupRules.Shouts(before, after, false, false));

    // ------------------------------------------------------------ after a shout

    [Theory]
    [InlineData(AlertLevel.Calm, AlertLevel.Suspicious)]
    [InlineData(AlertLevel.Restless, AlertLevel.Suspicious)]
    [InlineData(AlertLevel.Suspicious, AlertLevel.Suspicious)]
    [InlineData(AlertLevel.Hunting, AlertLevel.Hunting)]
    public void A_shout_brings_at_least_to_suspicious(AlertLevel level, AlertLevel expected) =>
        Assert.Equal(expected, GroupRules.LevelAfterShout(level));

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0f, 1.4f)]
    [InlineData(1.2f, 0.3f)]
    [InlineData(2f, 0f)]
    public void The_unrest_after_a_shout_is_the_top_of_suspicious(float time, float events)
    {
        float after = GroupRules.EventsAfterShout(events, time);
        Assert.Equal(AlertLevel.Suspicious, LevelOf(time, after));
        Assert.Equal(AwarenessRules.TopOf(AlertLevel.Suspicious), AwarenessRules.Unrest(time, after));
        Assert.True(after >= events, "a shout never lowers the unrest");
    }

    [Theory]
    [InlineData(0f, 3.2f)]
    [InlineData(2f, 1.5f)]
    public void A_shout_leaves_a_hunter_hunting(float time, float events)
    {
        float after = GroupRules.EventsAfterShout(events, time);
        Assert.Equal(events, after);
        Assert.Equal(AlertLevel.Hunting, LevelOf(time, after));
    }

    // ------------------------------------------------------------ after the sight of a companion

    [Theory]
    [InlineData(AlertLevel.Calm, AlertLevel.Restless)]
    [InlineData(AlertLevel.Restless, AlertLevel.Suspicious)]
    [InlineData(AlertLevel.Suspicious, AlertLevel.Suspicious)]
    [InlineData(AlertLevel.Hunting, AlertLevel.Hunting)]
    public void The_sight_of_a_companion_is_one_step_up_to_suspicious(AlertLevel level, AlertLevel expected) =>
        Assert.Equal(expected, GroupRules.LevelAfterSight(level));

    [Theory]
    [InlineData(0f, 0f, AlertLevel.Restless)]
    [InlineData(0f, 0.6f, AlertLevel.Restless)]
    [InlineData(0.5f, 0.2f, AlertLevel.Restless)]
    [InlineData(1f, 0f, AlertLevel.Suspicious)]
    [InlineData(0.4f, 0.9f, AlertLevel.Suspicious)]
    public void The_unrest_after_the_sight_is_the_top_of_the_next_level(float time, float events, AlertLevel expected)
    {
        float after = GroupRules.EventsAfterSight(events, time);
        Assert.Equal(expected, LevelOf(time, after));
        Assert.Equal(AwarenessRules.TopOf(expected), AwarenessRules.Unrest(time, after));
        Assert.True(after >= events, "the sight never lowers the unrest");
    }

    [Theory]
    [InlineData(0f, 2.3f)]
    [InlineData(2f, 0f)]
    [InlineData(0f, 3.5f)]
    [InlineData(2f, 1.2f)]
    public void The_sight_never_goes_past_suspicious(float time, float events) =>
        Assert.Equal(events, GroupRules.EventsAfterSight(events, time));

    [Fact]
    public void Seeing_companions_again_and_again_stops_at_suspicious()
    {
        float events = 0f;
        for (int i = 0; i < 10; i++) events = GroupRules.EventsAfterSight(events, 0f);
        Assert.Equal(AlertLevel.Suspicious, LevelOf(0f, events));
    }

    // ------------------------------------------------------------ filter

    [Fact]
    public void A_companions_footstep_is_ignored() => Assert.True(GroupRules.Ignores(true, true));

    [Fact]
    public void A_strangers_footstep_is_heard() => Assert.False(GroupRules.Ignores(true, false));

    [Fact]
    public void A_companions_shout_is_heard() => Assert.False(GroupRules.Ignores(false, true));
}

using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>The jump of M2.7 (CR-050, Design n. 6 §3, Technical Guide §18.5): coyote time, buffer, push.</summary>
public class JumpRulesTests
{
    private const float Coyote = 0.12f;
    private const float Buffer = 0.12f;
    private const float Step = 1f / 144f;

    /// <summary>Steps a timer <paramref name="steps"/> times at 144 Hz without the event that resets it.</summary>
    private static float Air(int steps)
    {
        float t = JumpRules.SinceGround(JumpRules.Never, grounded: true, Step);
        for (int i = 0; i < steps; i++) t = JumpRules.SinceGround(t, grounded: false, Step);
        return t;
    }

    [Fact]
    public void On_the_ground_with_a_press_it_jumps() =>
        Assert.True(JumpRules.Takes(true, false, 0f, 0f, Coyote, Buffer));

    [Fact]
    public void Off_it_never_jumps() =>
        Assert.False(JumpRules.Takes(false, false, 0f, 0f, Coyote, Buffer));

    [Fact]
    public void With_the_input_locked_it_never_jumps() =>
        Assert.False(JumpRules.Takes(true, true, 0f, 0f, Coyote, Buffer));

    [Fact]
    public void Without_a_press_it_does_not_jump() =>
        Assert.False(JumpRules.Takes(true, false, 0f, JumpRules.Never, Coyote, Buffer));

    [Fact]
    public void The_ground_timer_is_zero_on_the_ground_and_grows_in_the_air()
    {
        Assert.Equal(0f, JumpRules.SinceGround(5f, grounded: true, Step));
        Assert.Equal(10.0 * Step, Air(10), 5);
        Assert.Equal(JumpRules.Never, JumpRules.SinceGround(JumpRules.Never, grounded: false, Step));
    }

    [Fact]
    public void The_press_timer_is_zero_at_the_press_and_grows_after()
    {
        Assert.Equal(0f, JumpRules.SincePress(JumpRules.Never, pressed: true, Step));
        Assert.Equal(2.0 * Step, JumpRules.SincePress(JumpRules.SincePress(0f, false, Step), false, Step), 5);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(17, true)]    // 0.118 s after the edge
    [InlineData(18, false)]   // 0.125 s: too late
    public void Coyote_time_lets_the_jump_start_just_after_the_edge(int stepsInAir, bool jumps) =>
        Assert.Equal(jumps, JumpRules.Takes(true, false, Air(stepsInAir), 0f, Coyote, Buffer));

    [Theory]
    [InlineData(0, true)]
    [InlineData(17, true)]    // pressed 0.118 s before touching ground
    [InlineData(18, false)]   // 0.125 s before: forgotten
    public void The_buffer_keeps_a_press_made_just_before_landing(int stepsBefore, bool jumps)
    {
        float press = JumpRules.SincePress(JumpRules.Never, pressed: true, Step);
        for (int i = 0; i < stepsBefore; i++) press = JumpRules.SincePress(press, pressed: false, Step);
        Assert.Equal(jumps, JumpRules.Takes(true, false, 0f, press, Coyote, Buffer));
    }

    [Fact]
    public void A_used_up_jump_gives_no_second_one()
    {
        // After a take-off the player sets both timers to Never: no coyote, no buffer.
        float ground = JumpRules.SinceGround(JumpRules.Never, grounded: false, Step);
        float press = JumpRules.SincePress(JumpRules.Never, pressed: false, Step);
        Assert.False(JumpRules.Takes(true, false, ground, press, Coyote, Buffer));
    }

    [Fact]
    public void The_push_replaces_the_vertical_speed_and_rises_point_nine_metres()
    {
        Assert.Equal(4.2f, JumpRules.TakeOff(4.2f));
        Assert.Equal(0.9, JumpRules.Apex(4.2f, 9.8f), 2);
    }
}

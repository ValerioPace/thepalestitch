using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>The sleep of the maid (ORDINE M2.8 §3): noises, silence, warning, touch and scream.</summary>
public class SleepRulesTests
{
    [Theory]
    [InlineData(0, false, 2)]   // normal and hard: the second noise
    [InlineData(1, false, 3)]   // novice: the third
    [InlineData(0, true, 1)]    // once she has got up, one is enough
    [InlineData(1, true, 1)]    // at novice too
    public void Noises_to_wake_her(int extra, bool hasWoken, int expected) =>
        Assert.Equal(expected, SleepRules.NoisesToWake(2, extra, hasWoken));

    [Theory]
    [InlineData(0, 2, SleepDepth.Sound)]
    [InlineData(1, 2, SleepDepth.Restless)]
    [InlineData(2, 2, SleepDepth.Awake)]
    [InlineData(2, 3, SleepDepth.Restless)]
    [InlineData(3, 3, SleepDepth.Awake)]
    [InlineData(1, 1, SleepDepth.Awake)]
    public void Depth_after_the_noises(int heard, int toWake, SleepDepth expected) =>
        Assert.Equal(expected, SleepRules.AfterNoises(heard, toWake));

    [Fact]
    public void She_settles_after_the_silence_and_not_before()
    {
        Assert.False(SleepRules.Settles(19.99f, 20f));
        Assert.True(SleepRules.Settles(20f, 20f));
    }

    [Fact]
    public void Two_noises_together_still_leave_the_time_of_the_sign()
    {
        Assert.False(SleepRules.MaySitUp(0.45f, 0.78f));   // two steps of a walk, warning of the prologue at normal
        Assert.True(SleepRules.MaySitUp(0.78f, 0.78f));
    }

    /// <summary>She lies from the pillow (0, 0) towards −z for 1.6 m.</summary>
    [Theory]
    [InlineData(0.5f, 0f, 0.5f)]       // beside the pillow
    [InlineData(0.5f, -1f, 0.5f)]      // beside the knees
    [InlineData(0f, 0.7f, 0.7f)]       // behind the head
    [InlineData(0f, -2.1f, 0.5f)]      // beyond the feet
    [InlineData(0f, -0.8f, 0f)]        // on her
    public void Distance_to_her_lying_body(float x, float z, float expected) =>
        Assert.Equal(expected, SleepRules.DistanceToBody(x, z, 0f, 0f, 0f, -1f, 1.6f), 4);

    [Fact]
    public void Only_someone_close_and_on_her_storey_touches_her()
    {
        Assert.True(SleepRules.Touches(0.79f, 0.8f, 0f, 1.5f));
        Assert.False(SleepRules.Touches(0.8f, 0.8f, 0f, 1.5f));
        Assert.False(SleepRules.Touches(0.1f, 0.8f, 3f, 1.5f));   // the bedchamber is right above her
    }

    [Theory]
    [InlineData(Verdict.Recognised, true)]
    [InlineData(Verdict.LitTorsoFar, true)]
    [InlineData(Verdict.LitLimb, false)]
    [InlineData(Verdict.Shape, false)]
    [InlineData(Verdict.Nothing, false)]
    public void Only_a_lit_torso_makes_her_scream(Verdict verdict, bool expected) =>
        Assert.Equal(expected, SleepRules.Screams(verdict));
}

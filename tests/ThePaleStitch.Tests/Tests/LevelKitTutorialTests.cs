using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>CR-014: the pure rules of the tutorial lines (ORDINE M1.8 §4.3).</summary>
public class LevelKitTutorialTests
{
    [Fact]
    public void NotShownBeforeTheDelay() =>
        Assert.False(TutorialRules.ShouldShow(false, false, true, 0.99f, 1f));

    [Fact]
    public void ShownAtTheDelayWhenOccupied() =>
        Assert.True(TutorialRules.ShouldShow(false, false, true, 1f, 1f));

    [Fact]
    public void NotShownWhenNobodyIsInside() =>
        Assert.False(TutorialRules.ShouldShow(false, false, false, 5f, 1f));

    [Fact]
    public void ShownOnlyOnce() =>
        Assert.False(TutorialRules.ShouldShow(true, false, true, 5f, 1f));

    [Fact]
    public void PausedDuringLockPickingThenShownAfterwards()
    {
        Assert.False(TutorialRules.ShouldShow(false, true, true, 5f, 1f));
        Assert.True(TutorialRules.ShouldShow(false, false, true, 5f, 1f));
    }

    [Fact]
    public void NegativeSecondsAreClamped()
    {
        Assert.Equal(0f, TutorialRules.SafeSeconds(-3f));
        Assert.Equal(8f, TutorialRules.SafeSeconds(8f));
    }

    [Fact]
    public void BodyCountNeverGoesBelowZero()
    {
        Assert.Equal(0, TutorialRules.Leave(0));
        Assert.Equal(1, TutorialRules.Leave(2));
    }
}

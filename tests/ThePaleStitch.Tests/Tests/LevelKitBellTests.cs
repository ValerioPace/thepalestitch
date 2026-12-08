using System;
using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

public class LevelKitBellTests
{
    // The formula PrologueLevel.UpdateBell used before it moved to the kit.
    private static float Legacy(float t) =>
        Math.Clamp(Math.Min(t * 4f, (1f - t) * 3f), 0f, 1f);

    [Fact]
    public void Starts_silent() =>
        Assert.Equal(0f, BellRules.Envelope(0f, 4f, 3f));

    [Fact]
    public void Ends_silent() =>
        Assert.Equal(0f, BellRules.Envelope(1f, 4f, 3f));

    [Fact]
    public void Peaks_at_full_cover() =>
        Assert.Equal(1f, BellRules.Envelope(0.5f, 4f, 3f));

    [Fact]
    public void Is_clamped_outside_the_toll()
    {
        Assert.Equal(0f, BellRules.Envelope(-0.5f, 4f, 3f));
        Assert.Equal(0f, BellRules.Envelope(1.5f, 4f, 3f));
    }

    [Fact]
    public void Swells_linearly_then_dies_away()
    {
        Assert.Equal(0.4, BellRules.Envelope(0.1f, 4f, 3f), 5);
        Assert.Equal(0.3, BellRules.Envelope(0.9f, 4f, 3f), 5);
    }

    [Fact]
    public void Matches_the_prologue_formula_on_a_grid()
    {
        for (int i = -10; i <= 110; i++)
        {
            float t = i / 100f;
            Assert.Equal(Legacy(t), BellRules.Envelope(t, 4f, 3f));
        }
    }
}

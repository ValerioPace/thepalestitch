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

    // M2.5: the bell rung without pause (the trap).

    [Fact]
    public void Hammer_swells_at_the_rate_of_a_toll_then_holds_full()
    {
        // Toll of 7 s, Rise 4: full cover after 7 / 4 = 1.75 s.
        Assert.Equal(0f, BellRules.HammerEnvelope(0f, 0f, 7f, 4f));
        Assert.Equal(0.5, BellRules.HammerEnvelope(0f, 0.875f, 7f, 4f), 5);
        Assert.Equal(1f, BellRules.HammerEnvelope(0f, 1.75f, 7f, 4f));
        Assert.Equal(1f, BellRules.HammerEnvelope(0f, 60f, 7f, 4f));
        Assert.Equal(1f, BellRules.HammerEnvelope(0f, 3600f, 7f, 4f));
    }

    [Fact]
    public void Hammer_starts_from_the_cover_of_a_toll_under_way_and_never_drops()
    {
        float previous = 0.6f;
        for (int i = 0; i <= 600; i++)
        {
            float cover = BellRules.HammerEnvelope(0.6f, i / 60f, 7f, 4f);
            Assert.True(cover >= previous - 1e-6f, $"step {i}: {cover} < {previous}");
            previous = cover;
        }
        Assert.Equal(0.6, BellRules.HammerEnvelope(0.6f, 0f, 7f, 4f), 5);
        Assert.Equal(1f, previous);
    }

    [Fact]
    public void Hammer_full_cover_is_the_toll_peak() =>
        // S2: full mask 1, the same peak as a periodic toll (footsteps lose StealthRules.MaxMaskCut).
        Assert.Equal(BellRules.Envelope(0.5f, 4f, 3f), BellRules.HammerEnvelope(0f, 10f, 7f, 4f));
}

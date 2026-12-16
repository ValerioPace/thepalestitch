using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// The arithmetic of the lock (CR-014, M1.8 step 5). The sequences are those of
/// the prologue before the kit: same operations, same order, same results.
/// </summary>
public class LevelKitLockTests
{
    [Fact]
    public void Progress_grows_by_dt_over_the_lockpick_seconds()
    {
        float expected = 0.25f + 0.1f / 4f;
        Assert.Equal(expected, LockRules.Advance(0.25f, 0.1f, 4f), 6);
    }

    [Fact]
    public void Progress_is_bitwise_the_old_expression()
    {
        // The prologue did: progress += dt / seconds; in floats. Same bits, frame after frame.
        float old = 0f, kit = 0f;
        float dt = 1f / 144f, seconds = 3.7f;
        for (int i = 0; i < 1000; i++)
        {
            old += dt / seconds;
            kit = LockRules.Advance(kit, dt, seconds);
            Assert.True(old == kit, $"frame {i}: {old} != {kit}");
        }
    }

    [Theory]
    [InlineData(0.999f, false)]
    [InlineData(1f, true)]
    [InlineData(1.01f, true)]
    public void The_lock_gives_at_full_progress(float progress, bool open) =>
        Assert.Equal(open, LockRules.IsOpen(progress));

    [Fact]
    public void The_first_held_tick_scrapes_at_once()
    {
        float timer = LockRules.FirstScrapeTimer;
        Assert.True(LockRules.ScrapeDue(ref timer, 1f / 144f, 0.6f));
        Assert.Equal(0.6, timer, 6);
    }

    [Fact]
    public void Scrapes_follow_the_old_beat()
    {
        // Same loop as the prologue before the kit, side by side with the rule.
        const float every = 0.6f;
        float dt = 1f / 144f;
        float old = 0f, kit = LockRules.FirstScrapeTimer;
        int oldCount = 0, kitCount = 0;
        for (int i = 0; i < 2000; i++)
        {
            bool oldDue = false;
            old -= dt;
            if (old <= 0f)
            {
                old = every;
                oldDue = true;
                oldCount++;
            }
            bool kitDue = LockRules.ScrapeDue(ref kit, dt, every);
            if (kitDue) kitCount++;
            Assert.True(oldDue == kitDue && old == kit, $"frame {i}");
        }
        Assert.Equal(oldCount, kitCount);
        // 2000 frames at 144 Hz: one scrape at once, then one every 87 frames
        // (0.6 s rounded up to whole frames): 1 + 1999 / 87 = 23.
        Assert.Equal(23, kitCount);
    }

    [Fact]
    public void No_scrape_until_the_timer_runs_out()
    {
        float timer = 0.6f;
        Assert.False(LockRules.ScrapeDue(ref timer, 0.5f, 0.6f));
        Assert.Equal(0.1, timer, 5);
        Assert.True(LockRules.ScrapeDue(ref timer, 0.2f, 0.6f));
        Assert.Equal(0.6, timer, 6);
    }

    [Theory]
    [InlineData(2.2f, 1f, 2.2f)]
    [InlineData(2.2f, 0.5f, 1.1f)]
    [InlineData(2.2f, 1.3f, 2.86f)]
    public void Scrape_radius_scales_with_the_noise_factor(float radius, float factor, float expected) =>
        Assert.Equal(expected, LockRules.ScrapeRadius(radius, factor), 4);

    // M2.5, revision 2: the dormer shutter is forced for a fixed time of the scene × the difficulty.

    [Theory]
    [InlineData(5f, 1f, 2.5f, 5f)]
    [InlineData(5f, 1.2f, 2.5f, 6f)]
    [InlineData(5f, 0.8f, 2.5f, 4f)]
    [InlineData(0f, 1.2f, 2.5f, 2.5f)]
    public void Work_seconds_are_fixed_when_set_else_the_pickers(float work, float scale, float pick, float expected) =>
        Assert.Equal(expected, LockRules.WorkSeconds(work, scale, pick), 4);

    [Fact]
    public void A_lock_without_fixed_seconds_advances_exactly_as_before()
    {
        // The merchant's lock: the same float operations bit for bit (reference games).
        float before = 0f, after = 0f;
        for (int i = 0; i < 300; i++)
        {
            before = LockRules.Advance(before, 1f / 60f, 2.75f);
            after = LockRules.Advance(after, 1f / 60f, LockRules.WorkSeconds(0f, 1.2f, 2.75f));
        }
        Assert.Equal(before, after);
    }
}

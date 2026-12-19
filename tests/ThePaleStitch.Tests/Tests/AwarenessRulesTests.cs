using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// CR-025, D-07, D-22: the alert levels (ORDINE M1.6 §4.4). The base values are
/// those of <c>watch_awareness.tres</c>; the factors those of the difficulty profiles.
/// </summary>
public class AwarenessRulesTests
{
    private const float Grace = 60f;
    private const float Rate = 0.0166667f;
    private const float Fade = 0.0083333f;

    /// <summary>Normal difficulty in the prologue: grace × 1.5, rate × 0.67, cap 2 (§4.3.1).</summary>
    private const float NormalGrace = Grace * 1.5f;
    private const float NormalRate = Rate * 0.67f;

    private static AlertLevel LevelAt(float t, float grace, float rate, float cap) =>
        AwarenessRules.Level(AwarenessRules.Unrest(AwarenessRules.TimeUnrest(t, grace, rate, cap), 0f));

    [Theory]
    [InlineData(-1f, AlertLevel.Calm)]
    [InlineData(0f, AlertLevel.Calm)]
    [InlineData(0.999f, AlertLevel.Calm)]
    [InlineData(1f, AlertLevel.Restless)]
    [InlineData(1.99f, AlertLevel.Restless)]
    [InlineData(2f, AlertLevel.Suspicious)]
    [InlineData(2.5f, AlertLevel.Suspicious)]
    [InlineData(3f, AlertLevel.Hunting)]
    [InlineData(7f, AlertLevel.Hunting)]
    [InlineData(float.NaN, AlertLevel.Calm)]
    public void The_level_is_the_whole_part_of_the_unrest(float unrest, AlertLevel expected) =>
        Assert.Equal(expected, AwarenessRules.Level(unrest));

    [Fact]
    public void The_unrest_stops_just_below_four_and_the_level_at_hunting()
    {
        Assert.Equal(System.MathF.BitDecrement(4f), AwarenessRules.MaxUnrest);
        Assert.Equal(AwarenessRules.MaxUnrest, AwarenessRules.Unrest(2.5f, 2.5f));
        Assert.True(AwarenessRules.Unrest(3f, 3f) < 4f);
        Assert.Equal(AlertLevel.Hunting, AwarenessRules.Level(AwarenessRules.Unrest(3f, 3f)));
        Assert.Equal(AlertLevel.Hunting, AwarenessRules.Level(4f));
    }

    [Theory]
    [InlineData(AlertLevel.Calm)]
    [InlineData(AlertLevel.Restless)]
    [InlineData(AlertLevel.Suspicious)]
    [InlineData(AlertLevel.Hunting)]
    public void The_top_of_a_level_is_the_float_just_below_the_next(AlertLevel level)
    {
        float top = AwarenessRules.TopOf(level);
        Assert.Equal(level, AwarenessRules.Level(top));
        Assert.Equal(System.MathF.BitDecrement((float)level + 1f), top);
    }

    [Fact]
    public void Time_does_not_count_during_the_grace()
    {
        Assert.Equal(0f, AwarenessRules.TimeUnrest(0f, Grace, Rate, 3f));
        Assert.Equal(0f, AwarenessRules.TimeUnrest(Grace, Grace, Rate, 3f));
        Assert.Equal(0.5f, AwarenessRules.TimeUnrest(Grace + 30f, Grace, Rate, 3f), 3);
    }

    [Fact]
    public void Time_stops_at_its_cap()
    {
        Assert.Equal(2f, AwarenessRules.TimeUnrest(10000f, Grace, Rate, 2f));
        Assert.Equal(1f, AwarenessRules.TimeUnrest(10000f, Grace, Rate, 1f));
        Assert.Equal(0f, AwarenessRules.TimeUnrest(10000f, Grace, Rate, 0f));
    }

    [Fact]
    public void Time_never_goes_down()
    {
        float before = 0f;
        for (float t = 0f; t < 600f; t += 1f / 144f)
        {
            float now = AwarenessRules.TimeUnrest(t, NormalGrace, NormalRate, 2f);
            Assert.True(now >= before);
            before = now;
        }
    }

    /// <summary>The order: in the prologue at normal, restless at 3 min, suspicious at 4 min 30 s, then still (cap 2).</summary>
    [Fact]
    public void In_the_prologue_at_normal_time_alone_stops_at_suspicious()
    {
        Assert.Equal(AlertLevel.Calm, LevelAt(90f, NormalGrace, NormalRate, 2f));
        Assert.Equal(AlertLevel.Calm, LevelAt(179f, NormalGrace, NormalRate, 2f));
        Assert.Equal(AlertLevel.Restless, LevelAt(180f, NormalGrace, NormalRate, 2f));
        Assert.Equal(AlertLevel.Restless, LevelAt(269f, NormalGrace, NormalRate, 2f));
        Assert.Equal(AlertLevel.Suspicious, LevelAt(270f, NormalGrace, NormalRate, 2f));
        Assert.Equal(AlertLevel.Suspicious, LevelAt(3600f, NormalGrace, NormalRate, 2f));
    }

    /// <summary>§10.4: at novice time stops at restless; at hard it reaches the hunt in 4 minutes.</summary>
    [Fact]
    public void Novice_stops_at_restless_and_hard_hunts_after_four_minutes()
    {
        Assert.Equal(AlertLevel.Restless, LevelAt(3600f, Grace * 2f, Rate * 0.5f, 1f));
        Assert.Equal(AlertLevel.Suspicious, LevelAt(239f, Grace, Rate, 3f));
        Assert.Equal(AlertLevel.Hunting, LevelAt(240.1f, Grace, Rate, 3f));
    }

    [Fact]
    public void Events_add_up_but_never_beyond_the_top_of_the_hunt()
    {
        float e = AwarenessRules.AddEvent(0f, 0.35f);
        e = AwarenessRules.AddEvent(e, 0.10f);
        Assert.Equal(0.45f, e, 5);
        Assert.Equal(AwarenessRules.MaxUnrest, AwarenessRules.AddEvent(3.9f, 0.35f));
        Assert.Equal(0.45f, AwarenessRules.AddEvent(e, -1f), 5);
    }

    [Fact]
    public void Events_fade_and_never_go_below_zero()
    {
        Assert.Equal(0.9f, AwarenessRules.FadeEvents(1f, 0.1f, 1f), 5);
        Assert.Equal(0f, AwarenessRules.FadeEvents(0.05f, 0.1f, 1f));
        Assert.Equal(0f, AwarenessRules.FadeEvents(0f, Fade, 1f / 144f));
    }

    [Fact]
    public void Events_fade_one_level_in_one_over_EventFade_seconds()
    {
        float e = 2f;
        int steps = (int)System.MathF.Round(144f / Fade);
        for (int i = 0; i < steps; i++) e = AwarenessRules.FadeEvents(e, Fade, 1f / 144f);
        Assert.Equal(1f, e, 2);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.3f)]
    [InlineData(0.7f)]
    [InlineData(1.1f)]
    [InlineData(1.37f)]
    [InlineData(1.9999f)]
    public void A_search_worthy_scare_brings_the_guard_at_least_to_suspicious(float time)
    {
        float e = AwarenessRules.AfterInvestigation(0.28f, time, 0.6f, 0.5f, 0.8f);
        Assert.Equal(AlertLevel.Suspicious, AwarenessRules.Level(AwarenessRules.Unrest(time, e)));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.3f)]
    [InlineData(1.37f)]
    [InlineData(2f)]
    public void A_hunt_worthy_scare_brings_the_guard_to_the_hunt_whatever_the_cap(float time)
    {
        float e = AwarenessRules.AfterInvestigation(0f, time, 0.85f, 0.5f, 0.8f);
        Assert.Equal(AlertLevel.Hunting, AwarenessRules.Level(AwarenessRules.Unrest(time, e)));
    }

    [Fact]
    public void A_scare_never_lowers_the_events_nor_does_a_mild_investigation_raise_them()
    {
        Assert.Equal(2.6f, AwarenessRules.AfterInvestigation(2.6f, 0.5f, 0.6f, 0.5f, 0.8f));
        Assert.Equal(0.28f, AwarenessRules.AfterInvestigation(0.28f, 0.5f, 0.45f, 0.5f, 0.8f));
        // Only what is missing to reach the top of suspicious: time 1.5 + events just below 1.5.
        float e = AwarenessRules.AfterInvestigation(0f, 1.5f, 0.6f, 0.5f, 0.8f);
        Assert.Equal(1.5f, e, 5);
        Assert.True(1.5f + e > 2.9999f);
        Assert.True(1.5f + e < 3f);
    }

    /// <summary>A search-worthy scare never reaches the hunt, whatever the time part below the hunt.</summary>
    [Fact]
    public void A_search_worthy_scare_never_reaches_the_hunt()
    {
        for (float time = 0f; time < 3f; time += 0.01f)
        {
            // No events before: the unrest is the time part alone, below the hunt.
            float e = AwarenessRules.AfterInvestigation(0f, time, 0.79f, 0.5f, 0.8f);
            Assert.True(AwarenessRules.Level(AwarenessRules.Unrest(time, e)) <= AlertLevel.Suspicious, $"time {time}");
        }
    }

    /// <summary>
    /// Decision of 5 December 2026: the scare holds its level for 1/EventFade,
    /// then the level goes down one step every 1/EventFade. In the prologue at
    /// normal the effective fade is 1/120 × 1.5 = 1/80: 80 s per step (± 0.5 s).
    /// </summary>
    [Theory]
    [InlineData(0.6f, AlertLevel.Suspicious)]
    [InlineData(0.85f, AlertLevel.Hunting)]
    public void After_a_scare_each_level_lasts_one_over_EventFade(float peak, AlertLevel scare)
    {
        const float dt = 1f / 144f;
        float fade = Fade * 1.5f;
        float e = AwarenessRules.AfterInvestigation(0.28f, 0f, peak, 0.5f, 0.8f);
        Assert.Equal(scare, AwarenessRules.Level(AwarenessRules.Unrest(0f, e)));

        AlertLevel expected = scare;
        int step = 0;
        for (int k = 0; k <= (int)scare; k++)
        {
            // Just before the end of the k-th period of 80 s: still the same level.
            for (; step < (int)((k + 1) * 80f / dt - 0.5f / dt); step++) e = AwarenessRules.FadeEvents(e, fade, dt);
            Assert.Equal(expected, AwarenessRules.Level(AwarenessRules.Unrest(0f, e)));
            // Just after: one step lower.
            for (; step < (int)((k + 1) * 80f / dt + 0.5f / dt); step++) e = AwarenessRules.FadeEvents(e, fade, dt);
            expected = expected == AlertLevel.Calm ? AlertLevel.Calm : expected - 1;
            Assert.Equal(expected, AwarenessRules.Level(AwarenessRules.Unrest(0f, e)));
        }
        Assert.Equal(AlertLevel.Calm, expected);
    }

    [Theory]
    [InlineData(AlertLevel.Calm, false, 0)]
    [InlineData(AlertLevel.Calm, true, 1)]
    [InlineData(AlertLevel.Restless, false, 1)]
    [InlineData(AlertLevel.Restless, true, 1)]
    [InlineData(AlertLevel.Suspicious, false, 2)]
    [InlineData(AlertLevel.Suspicious, true, 2)]
    [InlineData(AlertLevel.Hunting, false, 3)]
    [InlineData(AlertLevel.Hunting, true, 3)]
    public void The_glance_exponent_is_the_level_or_one_when_uneasy(AlertLevel level, bool uneasy, int expected) =>
        Assert.Equal(expected, AwarenessRules.GlanceExponent(level, uneasy));

    /// <summary>The examples of the order: hunting in the prologue at normal (0.6) and at the end at hard (1.2).</summary>
    [Theory]
    [InlineData(0.6f, 4.8f, 1.18f)]
    [InlineData(1.2f, 9.6f, 1.36f)]
    [InlineData(1.0f, 8f, 1.3f)]
    [InlineData(0.4f, 3.2f, 1.12f)]
    public void Hunting_effects_scale_with_LevelEffectScale(float scale, float degrees, float gain)
    {
        Assert.Equal(degrees, AwarenessRules.ViewHalfAngleBonus(8f, scale), 4);
        Assert.Equal(gain, AwarenessRules.VisionGainFactor(1.3f, scale), 4);
    }

    [Fact]
    public void Calm_and_restless_effects_leave_cone_and_sight_as_they_are()
    {
        Assert.Equal(0f, AwarenessRules.ViewHalfAngleBonus(0f, 1.2f));
        Assert.Equal(1f, AwarenessRules.VisionGainFactor(1f, 1.2f));
    }

    /// <summary>Contact uses the base gain (1.6, <c>watch_awareness.tres</c>): full suspicion in ~0.63 s, never slowed by the difficulty scale (0.85 at normal in the prologue).</summary>
    [Fact]
    public void Bump_reaches_full_suspicion_at_the_base_gain()
    {
        const float baseGain = 1.6f;
        const float dt = 1f / 60f;
        float suspicion = 0f;
        int ticks = 0;
        while (suspicion < 1f && ticks < 1000)
        {
            suspicion = AwarenessRules.BumpSuspicion(suspicion, baseGain, dt);
            ticks++;
        }
        Assert.Equal(1f, suspicion);
        Assert.InRange(ticks * dt, 0.62f, 0.65f);
        Assert.Equal(0.5f, AwarenessRules.BumpSuspicion(0.2f, baseGain, 0.1875f), 4);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.5f, 0f)]
    [InlineData(0.2f, 1.7f)]
    [InlineData(1.3f, 2f)]
    public void Rouse_brings_the_unrest_into_the_hunt(float events, float time)
    {
        // M2.5: a guard who comes in hunting is at the top of the hunt, as after a serious scare.
        float roused = AwarenessRules.Rouse(events, time, AlertLevel.Hunting);
        float unrest = AwarenessRules.Unrest(time, roused);
        Assert.Equal(AlertLevel.Hunting, AwarenessRules.Level(unrest));
        Assert.True(unrest <= AwarenessRules.MaxUnrest);
    }

    [Theory]
    [InlineData(3.5f, 0f, AlertLevel.Hunting)]
    [InlineData(3.9f, 0f, AlertLevel.Suspicious)]
    [InlineData(2.5f, 0.2f, AlertLevel.Restless)]
    public void Rouse_never_lowers_the_unrest(float events, float time, AlertLevel level)
    {
        float roused = AwarenessRules.Rouse(events, time, level);
        Assert.True(roused >= events, $"{roused} < {events}");
        Assert.True(AwarenessRules.Level(AwarenessRules.Unrest(time, roused)) >= level);
    }

    [Fact]
    public void A_roused_hunt_holds_for_a_whole_fade_then_drops_one_step()
    {
        // Normal in the prologue: the event fade × 1.5 (EventFadeScale), one level every 1/fade s.
        float fade = Fade * 1.5f;
        float events = AwarenessRules.Rouse(0f, 0f, AlertLevel.Hunting);
        float justBefore = AwarenessRules.FadeEvents(events, fade, 1f / fade - 0.5f);
        float after = AwarenessRules.FadeEvents(events, fade, 1f / fade + 0.5f);
        Assert.Equal(AlertLevel.Hunting, AwarenessRules.Level(AwarenessRules.Unrest(0f, justBefore)));
        Assert.Equal(AlertLevel.Suspicious, AwarenessRules.Level(AwarenessRules.Unrest(0f, after)));
    }
}

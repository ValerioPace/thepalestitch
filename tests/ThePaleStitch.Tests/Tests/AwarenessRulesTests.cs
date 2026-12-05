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
    public void The_unrest_never_exceeds_three() =>
        Assert.Equal(3f, AwarenessRules.Unrest(2.5f, 2.5f));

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
    public void Events_add_up_but_never_beyond_three()
    {
        float e = AwarenessRules.AddEvent(0f, 0.35f);
        e = AwarenessRules.AddEvent(e, 0.10f);
        Assert.Equal(0.45f, e, 5);
        Assert.Equal(3f, AwarenessRules.AddEvent(2.9f, 0.35f));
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
        Assert.Equal(2.6f, AwarenessRules.AfterInvestigation(2.6f, 0f, 0.6f, 0.5f, 0.8f));
        Assert.Equal(0.28f, AwarenessRules.AfterInvestigation(0.28f, 0.5f, 0.45f, 0.5f, 0.8f));
        // Only what is missing to reach suspicious: time 1.5 + events 0.5.
        Assert.Equal(0.5f, AwarenessRules.AfterInvestigation(0f, 1.5f, 0.6f, 0.5f, 0.8f), 5);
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
}

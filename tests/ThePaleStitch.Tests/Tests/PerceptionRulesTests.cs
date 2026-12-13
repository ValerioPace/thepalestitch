using System.Linq;
using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>CR-023 (parts of the body) and CR-024 (periphery, presence, glances); decisions D-05, D-06.</summary>
public class PerceptionRulesTests
{
    // ------------------------------------------------ vertical band (D-43, ORDINE M2.9 §4.1)

    [Theory]
    [InlineData(0f, true)]
    [InlineData(2f, true)]          // upper edge, included
    [InlineData(-2f, true)]         // lower edge, included
    [InlineData(2.001f, false)]
    [InlineData(-2.001f, false)]
    [InlineData(1.48f, true)]       // half-way up the ramp (1.5 m): his head is 1.48 m above the eyes
    [InlineData(2.98f, false)]      // the head of a man on the gallery (3 m): 3 + 1.6 − 1.62
    [InlineData(-1.52f, true)]      // the knee of a crouching man on the same floor
    public void The_band_holds_its_edges(float dy, bool inside) =>
        Assert.Equal(inside, PerceptionRules.InBand(dy, 2f, 2f));

    [Fact]
    public void A_raised_gaze_widens_only_the_upper_edge()
    {
        Assert.True(PerceptionRules.InBand(7.9f, 2f, 8f));
        Assert.False(PerceptionRules.InBand(-2.5f, 2f, 8f));
    }

    /// <summary>On one floor the band never cuts: eyes at 1.62 m, every body point standing or crouched within 1.52 m.</summary>
    [Fact]
    public void On_one_floor_every_body_point_is_in_the_band()
    {
        const float eyes = 1.62f;
        foreach (BodyPoint point in PerceptionRules.Body)
            foreach (bool crouched in new[] { false, true })
                Assert.True(PerceptionRules.InBand(PerceptionRules.PointHeight(point, crouched) - eyes, 2f, 2f), $"{point.Part} crouched={crouched}");
    }

    [Fact]
    public void Body_has_seven_points_and_only_head_and_chest_are_torso()
    {
        Assert.Equal(7, PerceptionRules.Body.Length);
        Assert.True(new[] { BodyPart.Head, BodyPart.Chest }
            .SequenceEqual(PerceptionRules.Body.Where(p => p.Torso).Select(p => p.Part)));
    }

    [Fact]
    public void Crouching_lowers_every_point()
    {
        foreach (BodyPoint point in PerceptionRules.Body)
            Assert.True(PerceptionRules.PointHeight(point, crouched: true) < PerceptionRules.PointHeight(point, crouched: false));
        Assert.Equal(1.312, PerceptionRules.PointHeight(PerceptionRules.Body[0], crouched: true), 3);
    }

    [Theory]
    [InlineData(0.8f, 1f, 1f, 0.8f)]
    [InlineData(0.8f, 0.79f, 0.75f, 0.474f)]  // torch at 2 m, cutpurse in the hangman's cloak, creeping
    [InlineData(1f, 1.2f, 1.15f, 1f)]         // clamped
    public void Salience_is_light_times_character_times_stance(float light, float character, float stance, float expected) =>
        Assert.Equal(expected, PerceptionRules.Salience(light, character, stance), 3);

    [Theory]
    [InlineData(5f, 0f, ViewZone.Focal)]
    [InlineData(19f, 30f, ViewZone.Focal)]       // the cone is long now: 20 m
    [InlineData(21f, 0f, ViewZone.Outside)]
    [InlineData(4f, 60f, ViewZone.Peripheral)]   // beside him
    [InlineData(4f, -95f, ViewZone.Peripheral)]  // a little behind his shoulder
    [InlineData(8f, 60f, ViewZone.Outside)]      // the periphery is short
    [InlineData(2f, 170f, ViewZone.Outside)]     // straight behind: only presence can tell
    public void Field_of_view_has_a_long_focal_cone_and_a_wide_short_periphery(float distance, float angle, ViewZone expected) =>
        Assert.Equal(expected, PerceptionRules.Zone(angle, distance, 38f, 20f, 100f, 6f));

    [Theory]
    [InlineData(0.5f, 0f, 6f, Verdict.Recognised)]    // D-05: lit torso in the cone, close: the face is known
    [InlineData(0.5f, 0f, 15f, Verdict.LitTorsoFar)]
    [InlineData(0.05f, 0.4f, 6f, Verdict.LitLimb)]    // D-05: a lit shoulder: strong suspicion, not certainty
    [InlineData(0.2f, 0.1f, 6f, Verdict.Shape)]
    [InlineData(0.05f, 0.05f, 6f, Verdict.Nothing)]
    public void Judge_applies_D05(float torso, float limb, float distance, Verdict expected) =>
        Assert.Equal(expected, PerceptionRules.Judge(torso, limb, distance));

    [Fact]
    public void Recognised_torso_is_an_instant_alarm()
    {
        Assert.Equal(1f, PerceptionRules.SuspicionAfterSight(0f, Verdict.Recognised, 0.5f, 0f, 1f, 1.6f, 1f / 60f));
    }

    [Fact]
    public void Lit_limb_jumps_to_strong_suspicion_but_never_to_the_alarm()
    {
        float s = PerceptionRules.SuspicionAfterSight(0f, Verdict.LitLimb, 0f, 0.9f, 1f, 1.6f, 1f / 60f);
        Assert.True(s >= PerceptionRules.StrongSuspicion);
        for (int i = 0; i < 6000; i++)
            s = PerceptionRules.SuspicionAfterSight(s, Verdict.LitLimb, 0f, 0.9f, 1f, 1.6f, 1f / 60f);
        Assert.Equal(PerceptionRules.WithoutTorsoCap, s, 4);
    }

    [Fact]
    public void Lit_limb_never_lowers_a_higher_suspicion()
    {
        float s = PerceptionRules.SuspicionAfterSight(0.95f, Verdict.LitLimb, 0f, 0.4f, 1f, 1.6f, 1f / 60f);
        Assert.Equal(0.95, s, 4);
    }

    [Fact]
    public void Far_lit_torso_can_reach_the_alarm_by_accumulation()
    {
        float s = 0f;
        int frames = 0;
        while (s < 1f && frames < 6000)
        {
            s = PerceptionRules.SuspicionAfterSight(s, Verdict.LitTorsoFar, 0.5f, 0f, 0.4f, 1.6f, 1f / 60f);
            frames++;
        }
        Assert.Equal(1f, s);
        Assert.InRange(frames / 60f, 2f, 4f);  // 0.5 × 0.4 × 1.6 = 0.32 per second → about 3 s
    }

    [Fact]
    public void Dark_limbs_alone_never_reach_the_alarm()
    {
        float s = 0f;
        for (int i = 0; i < 60000; i++)
            s = PerceptionRules.SuspicionAfterSight(s, Verdict.Shape, 0.02f, 0.29f, 1f, 1.6f, 1f / 60f);
        Assert.Equal(PerceptionRules.WithoutTorsoCap, s, 4);
    }

    [Fact]
    public void A_still_figure_barely_above_the_dark_is_almost_never_made_out()
    {
        float dim = PerceptionRules.SuspicionAfterSight(0f, Verdict.Shape, 0.11f, 0f, 1f, 1.6f, 1f);
        float moonlit = PerceptionRules.SuspicionAfterSight(0f, Verdict.Shape, 0.25f, 0f, 1f, 1.6f, 1f);
        float moving = PerceptionRules.SuspicionAfterSight(0f, Verdict.Shape, 0.25f, 0f, 1f, 1.6f, 1f, moving: true);
        Assert.InRange(dim, 0f, 0.03f);         // 0.11 × 0.14 × 1.6
        Assert.InRange(moonlit, 0.25f, 0.35f);  // 0.25 × 0.77 × 1.6
        Assert.Equal(2 * moonlit, moving, 4);
    }

    [Theory]
    [InlineData(0.08f, 0f)]
    [InlineData(0.19f, 0.5f)]
    [InlineData(0.30f, 1f)]
    public void Shape_contrast_goes_from_the_dark_threshold_to_the_light_threshold(float salience, float expected) =>
        Assert.Equal(expected, PerceptionRules.ShapeContrast(salience), 3);

    [Theory]
    [InlineData(false, 2.5f)]
    [InlineData(true, 1.0f)]
    public void Presence_radius_depends_on_posture(bool crouched, float expected) =>
        Assert.Equal(expected, PerceptionRules.PresenceRadius(crouched), 4);

    [Fact]
    public void Presence_raises_suspicion_close_by_and_nothing_beyond_the_radius()
    {
        Assert.Equal(0f, PerceptionRules.SuspicionFromPresence(0f, 3f, 2.5f, 0.8f, 1f));
        float s = 0f;
        for (int i = 0; i < 6000; i++)
            s = PerceptionRules.SuspicionFromPresence(s, 1.5f, 2.5f, 0.8f, 1f / 60f);
        Assert.Equal(PerceptionRules.WithoutTorsoCap, s, 4);
    }

    [Fact]
    public void Glances_average_the_D06_mean_and_halve_when_uneasy()
    {
        var rng = new System.Random(1234);
        double calm = 0, uneasy = 0;
        const int n = 20000;
        for (int i = 0; i < n; i++)
        {
            calm += PerceptionRules.NextGlanceDelay(rng.NextDouble(), 10f, 0);
            uneasy += PerceptionRules.NextGlanceDelay(rng.NextDouble(), 10f, 1);
        }
        Assert.InRange(calm / n, 8.0, 10.5);   // exponential mean 10 s, clamped to 2.5–25 s
        Assert.InRange(uneasy / n, 4.5, 6.0);
    }

    [Fact]
    public void Glances_are_never_closer_than_the_minimum_gap_nor_further_than_two_and_a_half_means()
    {
        Assert.Equal(PerceptionRules.MinGlanceGap, PerceptionRules.NextGlanceDelay(0.0, 10f, 1), 4);
        Assert.Equal(25f, PerceptionRules.NextGlanceDelay(0.9999, 10f, 0), 4);
    }

    /// <summary>A9: from calm the delays are those of the former rule, bit for bit (calm mean, or half of it when uneasy).</summary>
    [Fact]
    public void Calm_glances_are_identical_to_the_rule_before_the_alert_levels()
    {
        var rng = new System.Random(77);
        for (int i = 0; i < 5000; i++)
        {
            double u = rng.NextDouble();
            Assert.Equal(FormerDelay(u, 10f, uneasy: false), PerceptionRules.NextGlanceDelay(u, 10f, AwarenessRules.GlanceExponent(AlertLevel.Calm, false)));
            Assert.Equal(FormerDelay(u, 10f, uneasy: true), PerceptionRules.NextGlanceDelay(u, 10f, AwarenessRules.GlanceExponent(AlertLevel.Calm, true)));
        }
    }

    /// <summary>A9, D-06: each level halves the mean once more; the 2.5 s minimum gap stays.</summary>
    [Theory]
    [InlineData(0, 10.0)]
    [InlineData(1, 5.0)]
    [InlineData(2, 2.5)]
    [InlineData(3, 1.25)]
    public void Every_alert_level_halves_the_glance_mean(int halvings, double mean)
    {
        // u = 1 − e^−1 gives exactly one mean, when it is not clamped.
        double u = 1.0 - System.Math.Exp(-1.0);
        float expected = (float)System.Math.Clamp(mean, PerceptionRules.MinGlanceGap, System.Math.Max(PerceptionRules.MinGlanceGap, mean * PerceptionRules.MaxGlanceGapOfMean));
        Assert.Equal(expected, PerceptionRules.NextGlanceDelay(u, 10f, halvings), 3);
        Assert.Equal(PerceptionRules.MinGlanceGap, PerceptionRules.NextGlanceDelay(0.0, 10f, halvings), 4);
    }

    [Fact]
    public void Hunting_glances_come_between_the_minimum_gap_and_two_and_a_half_means()
    {
        var rng = new System.Random(5);
        for (int i = 0; i < 2000; i++)
            Assert.InRange(PerceptionRules.NextGlanceDelay(rng.NextDouble(), 10f, 3), PerceptionRules.MinGlanceGap, 3.125f);
    }

    /// <summary>The rule of D-06 before M1.6, kept here as the reference of A9.</summary>
    private static float FormerDelay(double uniform, float calmMean, bool uneasy)
    {
        float mean = uneasy ? calmMean * 0.5f : calmMean;
        double u = System.Math.Clamp(uniform, 0.0, 0.999999);
        float delay = (float)(-mean * System.Math.Log(1.0 - u));
        return System.Math.Clamp(delay, PerceptionRules.MinGlanceGap, System.MathF.Max(PerceptionRules.MinGlanceGap, mean * PerceptionRules.MaxGlanceGapOfMean));
    }
}

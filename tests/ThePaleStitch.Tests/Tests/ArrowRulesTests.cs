using System;
using System.Numerics;
using ThePaleStitch.Rules;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>The arrows, the health and the pursuit of M2.14 (CR-064, CR-063; Design n. 6 §4, §4 bis, §5), as pure arithmetic.</summary>
public class ArrowRulesTests
{
    private static readonly Vector3 G = new(0f, -9.8f, 0f);

    private static void Near(Vector3 expected, Vector3 actual, float within = 0.001f) =>
        Assert.True(Vector3.Distance(expected, actual) <= within, $"{actual} is not {expected}");

    [Theory]
    [InlineData(0.6f)]
    [InlineData(0.8f)]
    [InlineData(1.0f)]
    [InlineData(1.2f)]
    public void The_arrow_arrives_on_the_target_after_the_flight(float flight)
    {
        var from = new Vector3(11f, 1.5f, 1.5f);
        var target = new Vector3(8f, 6.2f, -8f);
        Vector3 v = ArrowRules.Launch(from, target, G, flight);
        Near(from, ArrowRules.At(from, v, G, 0f));
        Near(target, ArrowRules.At(from, v, G, flight));
    }

    [Fact]
    public void The_example_of_the_design_leaves_at_17_metres_a_second()
    {
        // Design n. 6 §4: T = 1 s, 14 m away and 5.5 m lower: 17 m/s, 37 degrees up.
        Vector3 v = ArrowRules.Launch(Vector3.Zero, new Vector3(14f, 5.5f, 0f), G, 1f);
        Assert.True(MathF.Abs(v.Length() - 17f) < 1f, $"{v.Length()} m/s");
        float angle = MathF.Atan2(v.Y, v.X) * 180f / MathF.PI;
        Assert.True(MathF.Abs(angle - 37f) < 1f, $"{angle} degrees");
    }

    [Fact]
    public void The_velocity_is_the_slope_of_the_flight()
    {
        Vector3 v = ArrowRules.Launch(Vector3.Zero, new Vector3(10f, 4f, -3f), G, 1f);
        const float t = 0.4f, h = 0.001f;
        Vector3 slope = (ArrowRules.At(Vector3.Zero, v, G, t + h) - ArrowRules.At(Vector3.Zero, v, G, t - h)) / (2f * h);
        Near(slope, ArrowRules.VelocityAt(v, G, t), 0.02f);
    }

    [Fact]
    public void A_flight_of_no_time_is_an_error()
    {
        bool threw = false;
        try { ArrowRules.Launch(Vector3.Zero, Vector3.One, G, 0f); }
        catch (ArgumentOutOfRangeException) { threw = true; }
        Assert.True(threw, "no exception");
    }

    [Fact]
    public void The_lead_is_where_he_will_be_and_a_jump_does_not_lift_it()
    {
        Near(new Vector3(-4.6f, 5f, 2f), ArrowRules.Lead(new Vector3(1f, 5f, 2f), new Vector3(-5.6f, 4.2f, 0f), 1f));
        Near(new Vector3(1f, 5f, 2f), ArrowRules.Lead(new Vector3(1f, 5f, 2f), Vector3.Zero, 1f));
    }

    [Fact]
    public void The_hand_errs_within_its_radius_and_all_round()
    {
        var random = new Random(7);
        var target = new Vector3(3f, 6f, -5f);
        float worst = 0f;
        bool left = false, right = false;
        for (int i = 0; i < 2000; i++)
        {
            Vector3 p = ArrowRules.Scatter(target, 0.15f, random.NextSingle(), random.NextSingle());
            worst = MathF.Max(worst, Vector3.Distance(p, target));
            Assert.Equal(target.Y, p.Y);
            if (p.X < target.X - 0.05f) left = true;
            if (p.X > target.X + 0.05f) right = true;
        }
        Assert.True(worst <= 0.1501f && worst > 0.13f, $"worst {worst}");
        Assert.True(left && right, "the error goes one way only");
    }

    [Fact]
    public void The_distance_from_a_body_is_the_shortest_between_the_two_segments()
    {
        Vector3 feet = Vector3.Zero, head = new(0f, 1.7f, 0f);
        // Straight past the chest, 0.4 m to the side.
        float d = ArrowRules.Distance(new Vector3(-1f, 1.2f, 0.4f), new Vector3(1f, 1.2f, 0.4f), feet, head, out float share);
        Assert.Equal(0.4, d, 4);
        Assert.Equal(0.5, share, 4);
        // Over the head.
        Assert.Equal(0.3, ArrowRules.Distance(new Vector3(-1f, 2f, 0f), new Vector3(1f, 2f, 0f), feet, head, out _), 4);
        // Not there yet: the end of the step is the nearest point.
        Assert.Equal(1.0, ArrowRules.Distance(new Vector3(-3f, 1f, 0f), new Vector3(-1f, 1f, 0f), feet, head, out share), 4);
        Assert.Equal(1.0, share, 4);
        // Down along the body.
        Assert.Equal(0.2, ArrowRules.Distance(new Vector3(0.2f, 3f, 0f), new Vector3(0.2f, 0.5f, 0f), feet, head, out _), 4);
        // An arrow that does not move, and one under the feet.
        Assert.Equal(0.5, ArrowRules.Distance(new Vector3(0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f), feet, head, out _), 4);
        Assert.Equal(0.6, ArrowRules.Distance(new Vector3(-1f, -0.6f, 0f), new Vector3(1f, -0.6f, 0f), feet, head, out _), 4);
    }

    [Fact]
    public void A_straight_run_is_hit_and_a_turn_is_not()
    {
        // The rule of the client comes out of the formula: the aim is ahead of who keeps going.
        var at = new Vector3(0f, 6f, 0f);
        var run = new Vector3(-5.6f, 0f, 0f);
        Vector3 aim = ArrowRules.Lead(at, run, 1f);
        Vector3 straight = at + run, turned = at + run * 0.25f + new Vector3(0f, 0f, -5.6f) * 0.75f;
        Assert.True(Vector3.Distance(aim, straight) <= 0.45f - 0.15f, "straight is missed");
        Assert.True(Vector3.Distance(aim, turned) > 0.45f + 0.15f, "a turn is hit");
    }

    [Theory]
    [InlineData(2.4f, float.PositiveInfinity, false)]   // the first arrow never before 3 s
    [InlineData(2.51f, float.PositiveInfinity, true)]   // drawn half a second before
    [InlineData(10f, 2.4f, false)]                      // still reloading
    [InlineData(10f, 2.51f, true)]
    public void The_bow_is_drawn_half_a_second_before_the_arrow_is_due(float clock, float since, bool expected) =>
        Assert.Equal(expected, ArrowRules.MayDraw(clock, since, 3f, 3f, 0.5f));

    [Fact]
    public void The_fixed_set_gives_a_free_arrow_then_the_oldest_stuck_never_one_in_flight()
    {
        Assert.Equal(1, ArrowRules.Next(new long[] { ArrowRules.Flying, ArrowRules.Free, 3 }));
        Assert.Equal(2, ArrowRules.Next(new long[] { 9, ArrowRules.Flying, 4, 7 }));
        Assert.Equal(-1, ArrowRules.Next(new long[] { ArrowRules.Flying, ArrowRules.Flying }));
        Assert.Equal(-1, ArrowRules.Next(Array.Empty<long>()));
    }

    // ------------------------------------------------ health

    [Fact]
    public void Two_arrows_kill_at_normal_and_three_at_novice()
    {
        float normal = HealthRules.Wound(100f, 60f);
        Assert.Equal(40f, normal);
        Assert.False(HealthRules.Dead(normal));
        Assert.True(HealthRules.Dead(HealthRules.Wound(normal, 60f)));

        float novice = HealthRules.Wound(HealthRules.Wound(100f, 40f), 40f);
        Assert.False(HealthRules.Dead(novice));
        Assert.True(HealthRules.Dead(HealthRules.Wound(novice, 40f)));
    }

    [Fact]
    public void A_wound_never_heals_nor_goes_below_zero()
    {
        Assert.Equal(0f, HealthRules.Wound(10f, 60f));
        Assert.Equal(10f, HealthRules.Wound(10f, -5f));
    }

    [Fact]
    public void The_garrotter_staggers_for_half_the_time()
    {
        Assert.Equal(0.5f, HealthRules.Stagger(0.5f, 1f));
        Assert.Equal(0.25f, HealthRules.Stagger(0.5f, 0.5f));
        Assert.Equal(0f, HealthRules.Recover(0.01f, 0.1f));
        Assert.Equal(0.4f, HealthRules.Share(40f, 100f));
        Assert.Equal(0f, HealthRules.Share(40f, 0f));
    }

    // ------------------------------------------------ pursuit

    [Fact]
    public void Pursuers_slow_down_after_a_second_out_of_sight_and_run_as_soon_as_they_see()
    {
        float unseen = 0f;
        for (int i = 0; i < 59; i++) unseen = PursuitRules.Unseen(unseen, false, 1f / 60f);
        Assert.False(PursuitRules.Lost(unseen, 1f));
        for (int i = 0; i < 2; i++) unseen = PursuitRules.Unseen(unseen, false, 1f / 60f);
        Assert.True(PursuitRules.Lost(unseen, 1f));
        Assert.Equal(2f, PursuitRules.Speed(true, 4f, 2f));
        unseen = PursuitRules.Unseen(unseen, true, 1f / 60f);
        Assert.False(PursuitRules.Lost(unseen, 1f));
        Assert.Equal(4f, PursuitRules.Speed(false, 4f, 2f));
    }

    [Fact]
    public void The_written_path_is_walked_leg_by_leg_and_ends()
    {
        float[] marks = { 0f, 4f, 10f };
        Assert.Equal((0, 0.5f), PursuitRules.Locate(marks, 2f));
        Assert.Equal((1, 0f), PursuitRules.Locate(marks, 4f));
        Assert.Equal((1, 0.5f), PursuitRules.Locate(marks, 7f));
        Assert.Equal((1, 1f), PursuitRules.Locate(marks, 10f));
        Assert.Equal((0, 0f), PursuitRules.Locate(new float[] { 0f }, 3f));
        Assert.Equal(10f, PursuitRules.Advance(9.99f, 4f, 0.1f, 10f));
        // A negative start (who waits behind) comes in along the first leg.
        Assert.Equal((0, 0f), PursuitRules.Locate(marks, -1.5f));
    }

    [Fact]
    public void A_lead_in_seconds_is_metres_already_run_or_seconds_to_wait()   // M2.15, the checkpoint at the drain
    {
        // On him 1 m before 41 m, at 4 m/s, in 8 s: 32 m to run, 8 already done.
        Assert.Equal((8f, 0f), PursuitRules.Lead(41f, 1f, 4f, 8f));
        // A short path: 20 m take 5 s, so they wait 3.
        Assert.Equal((0f, 3f), PursuitRules.Lead(21f, 1f, 4f, 8f));
        Assert.Equal((0f, 8f), PursuitRules.Lead(0.5f, 1f, 4f, 8f));
    }

    [Fact]
    public void Along_a_lane_whoever_goes_back_has_a_negative_pace()   // M2.15
    {
        Assert.Equal(5.6f, ArrowRules.AlongWay(5.6f, 2f));
        Assert.Equal(5.6f, ArrowRules.AlongWay(5.6f, 0f));
        Assert.Equal(-3.2f, ArrowRules.AlongWay(3.2f, -0.1f));
    }

    /// <summary>Men who follow traces (M2.25): at a run to the trace, 3 s there, then the search, back at the end.</summary>
    [Fact]
    public void Men_run_to_the_last_trace_listen_and_then_search()
    {
        const float dt = 1f / 60f;
        var now = new PursuitRules.Trail(2f, 0f, 1, false, false);
        float trace = 6f, listened = 0f, searched = 0f;
        bool turned = false;
        for (float t = 0f; t < 12f; t += dt)
        {
            now = PursuitRules.Follow(now.Travelled, trace, now.Listened, 3f, 4f, 2f, now.Way, 10f, dt);
            if (now.Listening) listened += dt;
            if (now.Searching) { searched += dt; trace = now.Travelled; }
            if (t < 0.9f) Assert.False(now.Listening || now.Searching, $"still running at {t:0.00}");
            turned |= now.Way < 0;
            Assert.InRange(now.Travelled, 0f, 10f);
        }
        Assert.InRange(listened, 2.95f, 3.1f);
        Assert.True(searched > 7f && turned, $"searched {searched:0.0} s, turned {turned}");
        // Behind them: they turn round and run.
        PursuitRules.Trail back = PursuitRules.Follow(5f, 1f, 3f, 3f, 4f, 2f, 1, 10f, dt);
        Assert.True(back.Travelled < 5f && back.Way == -1 && back.Listened == 0f);
    }
}

using System;
using System.Linq;
using System.Numerics;
using ThePaleStitch.Rules;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// CR-026, D-22: which hiding places the guard checks and in what order
/// (ORDINE M1.6 §4.5). The points are those of the prologue
/// (<c>levels/prologue/thepalestitch_prologue.tscn</c>, X and Z), so that the
/// cases below are the ones the player meets.
/// </summary>
public class ReconRulesTests
{
    // PatrolRound: Point1..Point4.
    private static readonly Vector2[] Round =
    {
        new(-4f, 1.6f), new(14.5f, 1.6f), new(14.5f, -1.4f), new(-4f, -1.4f),
    };

    // SearchPoints, in the order of the scene.
    private const int AlleyMouth = 0, AlleyDeep = 1, CartWest = 2, CartEast = 3, CratesWest = 4, CratesEast = 5,
        BarrelsWest = 6, BarrelsEast = 7, YardGate = 8, YardWest = 9, YardEast = 10;
    private static readonly Vector2[] Places =
    {
        new(-8.5f, -3.6f), new(-8.5f, -9f), new(-12.9f, 2.4f), new(-9.1f, 2.4f), new(0.1f, -2.2f), new(2.9f, -2.2f),
        new(11.8f, 2.6f), new(14.6f, 2.6f), new(22f, -4.6f), new(18.6f, -6.4f), new(25.4f, -6.4f),
    };

    private static int[] Within(Vector2 around, float radius)
    {
        var into = new int[Places.Length];
        int n = ReconRules.NearestWithin(Places, around, radius, into);
        return into.AsSpan(0, n).ToArray();
    }

    private static void SameSequence(int[] expected, int[] actual)
    {
        Assert.True(expected.Length == actual.Length, $"expected {string.Join(",", expected)}, got {string.Join(",", actual)}");
        for (int i = 0; i < expected.Length; i++) Assert.Equal(expected[i], actual[i]);
    }

    // -------------------------------------------------------------- counts

    [Theory]
    [InlineData(3, 0.67f, 2)]   // novice, prologue
    [InlineData(3, 1.0f, 3)]    // base
    [InlineData(3, 1.33f, 4)]   // normal, end of the game
    [InlineData(3, 1.67f, 5)]   // hard, end of the game
    [InlineData(2, 0.75f, 2)]   // 1.5 → 2: halves round up
    [InlineData(3, 0.8f, 2)]    // 2.4 → 2
    [InlineData(3, 0f, 0)]
    [InlineData(3, -1f, 0)]     // never below zero
    public void Search_points_scale_and_round_half_up(int count, float scale, int expected) =>
        Assert.Equal(expected, ReconRules.ScaleCount(count, scale));

    [Theory]
    [InlineData(0, 5, 0)]   // novice in the prologue: no extra stops
    [InlineData(1, 2, 1)]
    [InlineData(2, 2, 2)]
    [InlineData(2, 1, 1)]   // never more than the places within reach
    [InlineData(1, 0, 0)]
    public void Extra_stops_are_bounded_by_the_places_within_reach(int perPoint, int candidates, int expected) =>
        Assert.Equal(expected, ReconRules.ExtraStops(perPoint, candidates));

    // ----------------------------------------------------- nearest within radius

    [Fact]
    public void At_the_base_radius_the_corners_of_the_round_reach_the_documented_places()
    {
        SameSequence(new[] { CartEast, CratesWest }, Within(Round[0], 6f));
        SameSequence(new[] { BarrelsEast, BarrelsWest }, Within(Round[1], 6f));
        SameSequence(new[] { BarrelsEast, BarrelsWest }, Within(Round[2], 6f));
        SameSequence(new[] { CratesWest, AlleyMouth }, Within(Round[3], 6f));
    }

    [Fact]
    public void The_radius_follows_the_difficulty()
    {
        // Novice in the prologue: 6 m × 0.75 = 4.5 m.
        SameSequence(new[] { CratesWest }, Within(Round[3], 4.5f));
        // Hard at the end of the game: 6 m × 1.5 = 9 m, the deep alley comes within reach.
        SameSequence(new[] { CratesWest, AlleyMouth, CartEast, CratesEast, AlleyDeep }, Within(Round[3], 9f));
    }

    [Fact]
    public void The_radius_is_inclusive_and_ties_keep_the_order_of_the_places()
    {
        Vector2[] places = { new(3f, 0f), new(0f, 2f), new(-2f, 0f), new(0f, -3f), new(4f, 0f) };
        var into = new int[places.Length];
        int n = ReconRules.NearestWithin(places, Vector2.Zero, 3f, into);
        SameSequence(new[] { 1, 2, 0, 3 }, into.AsSpan(0, n).ToArray());
    }

    [Fact]
    public void No_place_within_reach_gives_none()
    {
        var into = new int[Places.Length];
        Assert.Equal(0, ReconRules.NearestWithin(Places, new Vector2(100f, 100f), 6f, into));
        Assert.Equal(0, ReconRules.NearestWithin(ReadOnlySpan<Vector2>.Empty, Vector2.Zero, 6f, into));
    }

    [Fact]
    public void Nearest_takes_the_first_on_a_tie_and_none_from_nothing()
    {
        Vector2[] points = { new(2f, 0f), new(-2f, 0f), new(0f, 1f) };
        Assert.Equal(2, ReconRules.Nearest(points, Vector2.Zero));
        Assert.Equal(0, ReconRules.Nearest(points.AsSpan(0, 2), Vector2.Zero));
        Assert.Equal(-1, ReconRules.Nearest(ReadOnlySpan<Vector2>.Empty, Vector2.Zero));
        // From the bottom of the alley the nearest round point is Point4.
        Assert.Equal(3, ReconRules.Nearest(Round, Places[AlleyDeep]));
    }

    // ------------------------------------------------------------- rotation

    [Fact]
    public void One_stop_among_two_alternates()
    {
        int start = 0;
        var seen = new int[4];
        for (int visit = 0; visit < 4; visit++)
        {
            seen[visit] = ReconRules.RotatedStop(start, 0, 2);
            start = ReconRules.NextStart(start, 1, 2);
        }
        SameSequence(new[] { 0, 1, 0, 1 }, seen);
    }

    [Fact]
    public void Two_stops_among_three_rotate()
    {
        int start = 0;
        var seen = new int[6];
        for (int visit = 0; visit < 3; visit++)
        {
            seen[2 * visit] = ReconRules.RotatedStop(start, 0, 3);
            seen[2 * visit + 1] = ReconRules.RotatedStop(start, 1, 3);
            start = ReconRules.NextStart(start, 2, 3);
        }
        SameSequence(new[] { 0, 1, 2, 0, 1, 2 }, seen);
    }

    [Fact]
    public void Every_visit_begins_with_a_place_the_previous_one_left_out()
    {
        for (int candidates = 1; candidates <= 8; candidates++)
        for (int perPoint = 1; perPoint <= 3; perPoint++)
        {
            int stops = ReconRules.ExtraStops(perPoint, candidates);
            int start = 0;
            var previous = new bool[candidates];
            for (int visit = 0; visit < 10; visit++)
            {
                var now = new bool[candidates];
                for (int k = 0; k < stops; k++) now[ReconRules.RotatedStop(start, k, candidates)] = true;
                if (visit > 0 && stops < candidates)
                    Assert.True(!previous[ReconRules.RotatedStop(start, 0, candidates)],
                        $"{candidates} places, {perPoint} per point, visit {visit}");
                previous = now;
                start = ReconRules.NextStart(start, stops, candidates);
            }
        }
    }

    [Fact]
    public void An_interrupted_visit_resumes_from_the_first_place_not_swept()
    {
        // Two stops among three, only the first swept before an investigation.
        int start = ReconRules.NextStart(0, 1, 3);
        Assert.Equal(1, ReconRules.RotatedStop(start, 0, 3));
        Assert.Equal(-1, ReconRules.RotatedStop(0, 0, 0));
        Assert.Equal(0, ReconRules.NextStart(2, 1, 0));
    }

    // --------------------------------------------------------------- the hunt

    [Fact]
    public void The_hunt_visits_every_place_once_beginning_with_the_nearest()
    {
        var order = new int[Places.Length];
        var used = new bool[Places.Length];
        foreach (Vector2 from in Round)
        {
            int n = ReconRules.HuntCycle(Places, from, order, used);
            Assert.Equal(Places.Length, n);
            Assert.Equal(ReconRules.Nearest(Places, from), order[0]);
            var seen = new bool[Places.Length];
            foreach (int i in order) seen[i] = true;
            foreach (bool s in seen) Assert.True(s, "a hiding place is left out of the hunt");
            // CR-026: the alley, mouth and bottom, is in every cycle.
            Assert.True(Array.IndexOf(order, AlleyMouth) >= 0 && Array.IndexOf(order, AlleyDeep) >= 0, "the alley is left out");
        }
    }

    [Fact]
    public void The_hunt_goes_on_to_the_nearest_place_not_yet_visited()
    {
        var order = new int[Places.Length];
        var used = new bool[Places.Length];
        ReconRules.HuntCycle(Places, Round[1], order, used);
        SameSequence(new[] { BarrelsEast, BarrelsWest, CratesEast, CratesWest, AlleyMouth, AlleyDeep, CartEast, CartWest, YardWest, YardGate, YardEast }, order);
    }

    [Fact]
    public void A_hunt_without_places_is_empty()
    {
        Assert.Equal(0, ReconRules.HuntCycle(ReadOnlySpan<Vector2>.Empty, Vector2.Zero, Span<int>.Empty, Span<bool>.Empty));
    }

    // ------------------------------------------------ storeys (ORDINE M2.9, S2)

    [Theory]
    [InlineData(0f, true)]
    [InlineData(1.5f, true)]        // edges included
    [InlineData(-1.5f, true)]
    [InlineData(1.501f, false)]
    [InlineData(-1.501f, false)]
    [InlineData(3f, false)]         // the gallery of the house, one storey up (D-24)
    [InlineData(-3f, false)]
    public void Same_storey_within_the_tolerance(float dy, bool same) =>
        Assert.Equal(same, ReconRules.SameStorey(dy, 1.5f));

    // M2.5, revision 3: ties of the hunt broken by the guard's generator.

    private static readonly Vector2[] HuntPlaces = { new(0f, 0f), new(1f, 0f), new(0f, 1.2f), new(5f, 5f), new(-4f, 0f) };

    [Fact]
    public void Random_hunt_visits_every_place_once()
    {
        var order = new int[HuntPlaces.Length];
        var used = new bool[HuntPlaces.Length];
        for (int seed = 0; seed < 20; seed++)
        {
            ReconRules.HuntCycle(HuntPlaces, new Vector2(0.4f, 0.4f), order, used, 1.5f, new System.Random(seed));
            Assert.Equal("0,1,2,3,4", string.Join(",", order.OrderBy(i => i)));
        }
    }

    [Fact]
    public void Random_hunt_is_the_same_for_the_same_seed_and_differs_across_seeds()
    {
        var order = new int[HuntPlaces.Length];
        var used = new bool[HuntPlaces.Length];
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int seed = 0; seed < 30; seed++)
        {
            ReconRules.HuntCycle(HuntPlaces, new Vector2(0.4f, 0.4f), order, used, 1.5f, new System.Random(seed));
            string a = string.Join(",", order);
            ReconRules.HuntCycle(HuntPlaces, new Vector2(0.4f, 0.4f), order, used, 1.5f, new System.Random(seed));
            Assert.Equal(a, string.Join(",", order));
            seen.Add(a);
        }
        Assert.True(seen.Count >= 3, $"{seen.Count} distinct cycles");
    }

    [Fact]
    public void Random_hunt_never_picks_beyond_the_tie()
    {
        // The far place (5, 5) is never first: it is well beyond 1.5 m of the nearest.
        var order = new int[HuntPlaces.Length];
        var used = new bool[HuntPlaces.Length];
        for (int seed = 0; seed < 50; seed++)
        {
            ReconRules.HuntCycle(HuntPlaces, new Vector2(0.4f, 0.4f), order, used, 1.5f, new System.Random(seed));
            Assert.True(order[0] != 3, $"seed {seed}: {order[0]}");
            Assert.True(order[0] != 4, $"seed {seed}: {order[0]}");
        }
    }

    [Fact]
    public void Without_a_tie_the_fixed_cycle_is_kept()
    {
        var fixedOrder = new int[HuntPlaces.Length];
        var randomOrder = new int[HuntPlaces.Length];
        var used = new bool[HuntPlaces.Length];
        ReconRules.HuntCycle(HuntPlaces, new Vector2(0.4f, 0.4f), fixedOrder, used);
        ReconRules.HuntCycle(HuntPlaces, new Vector2(0.4f, 0.4f), randomOrder, used, 0f, new System.Random(7));
        Assert.Equal(string.Join(",", fixedOrder), string.Join(",", randomOrder));
    }

    /// <summary>M2.24: the listed order is kept, and only neighbours within the tie may swap; the first place never moves.</summary>
    [Fact]
    public void A_search_with_an_order_keeps_it()
    {
        var order = new int[HuntPlaces.Length];
        Assert.Equal(HuntPlaces.Length, ReconRules.ListedCycle(HuntPlaces, order, 0f, new System.Random(1)));
        Assert.Equal("0,1,2,3,4", string.Join(",", order));
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int seed = 0; seed < 50; seed++)
        {
            ReconRules.ListedCycle(HuntPlaces, order, 2f, new System.Random(seed));
            seen.Add(string.Join(",", order));
        }
        Assert.Equal(2, seen.Count);
        Assert.True(seen.Contains("0,1,2,3,4") && seen.Contains("0,2,1,3,4"));
    }
}

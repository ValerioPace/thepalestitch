using System;
using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>CR-014: the pure rules behind <c>PatrolRoute</c> and <c>SearchPointSet</c> (ORDINE M1.8 §4.1).</summary>
public class LevelKitPointSetTests
{
    [Fact]
    public void An_empty_set_is_reported()
    {
        Assert.True(PointSetRules.Validate(0) == PointSetIssue.Empty);
        Assert.True(PointSetRules.Validate(-1) == PointSetIssue.Empty);
        Assert.True(PointSetRules.Validate(1) == PointSetIssue.None);
        Assert.True(PointSetRules.Validate(11) == PointSetIssue.None);
    }

    [Fact]
    public void Markers_are_taken_in_tree_order_and_other_children_skipped()
    {
        bool[] children = { true, false, true, true, false };
        var into = new int[children.Length];
        int n = PointSetRules.MarkerIndices(children, into);
        Assert.True(n == 3);
        Assert.True(into[0] == 0 && into[1] == 2 && into[2] == 3);
    }

    [Fact]
    public void Markers_beyond_the_capacity_are_ignored()
    {
        bool[] children = { true, true, true };
        var into = new int[2];
        Assert.True(PointSetRules.MarkerIndices(children, into) == 2);
        Assert.True(PointSetRules.MarkerIndices(Array.Empty<bool>(), into) == 0);
    }

    [Fact]
    public void A_loop_closes_the_round_and_an_open_route_ends()
    {
        // The four points of the prologue round.
        Assert.True(PointSetRules.SegmentCount(4, true) == 4);
        Assert.True(PointSetRules.SegmentCount(4, false) == 3);
        Assert.True(PointSetRules.NextIndex(0, 4, true) == 1);
        Assert.True(PointSetRules.NextIndex(3, 4, true) == 0);
        Assert.True(PointSetRules.NextIndex(3, 4, false) == -1);
    }

    [Fact]
    public void Degenerate_sets_do_not_repeat_or_overrun()
    {
        Assert.True(PointSetRules.SegmentCount(0, true) == 0);
        Assert.True(PointSetRules.SegmentCount(1, true) == 0);
        Assert.True(PointSetRules.SegmentCount(2, true) == 1);
        Assert.True(PointSetRules.NextIndex(0, 1, true) == -1);
        Assert.True(PointSetRules.NextIndex(-1, 4, true) == -1);
        Assert.True(PointSetRules.NextIndex(4, 4, true) == -1);
    }
}

namespace ThePaleStitch.LevelKit;

/// <summary>What is wrong with a set of points, if anything.</summary>
public enum PointSetIssue
{
    None,
    Empty,
}

/// <summary>
/// Pure rules for the point sets of a level (patrol routes, hiding places):
/// no Godot, so they run in the unit tests. The scene components only gather
/// the points; the questions about them are answered here.
/// </summary>
public static class PointSetRules
{
    /// <summary>A set with no point is a level-design mistake the guard cannot recover from.</summary>
    public static PointSetIssue Validate(int pointCount) =>
        pointCount <= 0 ? PointSetIssue.Empty : PointSetIssue.None;

    /// <summary>
    /// Number of line segments that join the points in order. A loop adds the
    /// closing segment, except for fewer than three points where it would only
    /// repeat the one that is there.
    /// </summary>
    public static int SegmentCount(int pointCount, bool loop)
    {
        if (pointCount < 2) return 0;
        return loop && pointCount > 2 ? pointCount : pointCount - 1;
    }

    /// <summary>
    /// Index of the point after <paramref name="index"/>, or -1 at the end of an
    /// open route (or for an index out of range).
    /// </summary>
    public static int NextIndex(int index, int pointCount, bool loop)
    {
        if (index < 0 || index >= pointCount) return -1;
        if (index + 1 < pointCount) return index + 1;
        return loop && pointCount > 1 ? 0 : -1;
    }

    /// <summary>
    /// Writes into <paramref name="into"/> the indices of the children that are
    /// markers, in tree order; returns how many were written. Children beyond
    /// the capacity of <paramref name="into"/> are ignored.
    /// </summary>
    public static int MarkerIndices(System.ReadOnlySpan<bool> isMarker, System.Span<int> into)
    {
        int n = 0;
        for (int i = 0; i < isMarker.Length && n < into.Length; i++)
        {
            if (isMarker[i]) into[n++] = i;
        }
        return n;
    }
}

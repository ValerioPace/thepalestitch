using System;
using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A path written in the scene, measured on the flat once and then read by the
/// metres walked along it (M2.14): no navigation, no allocation per step.
/// </summary>
public sealed class WrittenRoute
{
    private readonly Vector3[] _points;
    private readonly float[] _marks;

    /// <summary>The path through <paramref name="points"/>; with <paramref name="closed"/> it comes back to the first.</summary>
    public WrittenRoute(Vector3[] points, bool closed = false)
    {
        _points = points;
        if (closed && points.Length > 1)
        {
            _points = new Vector3[points.Length + 1];
            Array.Copy(points, _points, points.Length);
            _points[^1] = points[0];
        }
        _marks = new float[_points.Length];
        for (int i = 1; i < _points.Length; i++)
            _marks[i] = _marks[i - 1] + new Vector2(_points[i].X - _points[i - 1].X, _points[i].Z - _points[i - 1].Z).Length();
    }

    /// <summary>Metres from the first point to the last.</summary>
    public float Length => _marks.Length > 0 ? _marks[^1] : 0f;

    /// <summary>The point <paramref name="travelled"/> metres along, and the direction walked there, on the flat (zero on a path of one point).</summary>
    public Vector3 At(float travelled, out Vector3 heading)
    {
        heading = Vector3.Zero;
        if (_points.Length == 0) return Vector3.Zero;
        if (_points.Length == 1) return _points[0];
        (int leg, float share) = PursuitRules.Locate(_marks, travelled);
        Vector3 to = _points[leg + 1] - _points[leg];
        heading = new Vector3(to.X, 0f, to.Z).Normalized();
        return _points[leg] + to * share;
    }
}

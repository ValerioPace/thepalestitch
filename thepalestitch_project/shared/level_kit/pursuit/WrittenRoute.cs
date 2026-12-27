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

    /// <summary>
    /// Metres along at which the path passes nearest to a point, on the flat, and how far <paramref name="side"/>
    /// of it the point is: positive on the right of whoever goes along (M2.15).
    /// </summary>
    public float Nearest(Vector3 point, out float side)
    {
        float best = float.PositiveInfinity, along = 0f;
        side = 0f;
        for (int i = 1; i < _points.Length; i++)
        {
            var a = new Vector2(_points[i - 1].X, _points[i - 1].Z);
            Vector2 leg = new Vector2(_points[i].X, _points[i].Z) - a, to = new Vector2(point.X, point.Z) - a;
            float length = leg.Length();
            if (length <= 0f) continue;
            Vector2 way = leg / length;
            float t = Mathf.Clamp(to.Dot(way), 0f, length);
            float far = (to - way * t).LengthSquared();
            if (far >= best) continue;
            best = far;
            along = _marks[i - 1] + t;
            side = way.X * to.Y - way.Y * to.X;
        }
        return along;
    }

    /// <summary>The point <paramref name="travelled"/> metres along, <paramref name="side"/> metres to the right of the path (M2.15).</summary>
    public Vector3 Beside(float travelled, float side)
    {
        Vector3 at = At(travelled, out Vector3 heading);
        return at + new Vector3(-heading.Z, 0f, heading.X) * side;
    }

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

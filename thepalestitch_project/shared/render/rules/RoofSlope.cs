using System;
using System.Collections.Generic;

namespace ThePaleStitch.Render;

/// <summary>Side of a roof a strip of tiles falls towards (north is −Z, west is −X).</summary>
public enum RoofSide { North, South, West, East }

/// <summary>
/// One strip of tiles as it is drawn (M2.17, CR-068): it falls from the flat
/// roof at height <see cref="Top"/> towards the outer edge. Along the edge it
/// goes from <see cref="Lo"/> to <see cref="Hi"/> (X for north and south, Z for
/// west and east); at an end marked as a hip it meets the strip of the next
/// side on the 45° line, otherwise it stops square.
/// </summary>
public readonly record struct RoofStrip(RoofSide Side, float Lo, float Hi, float Edge, float Top, bool HipLo, bool HipHi)
{
    /// <summary>True for north and south: the strip runs along X.</summary>
    public bool AlongX => Side is RoofSide.North or RoofSide.South;

    /// <summary>+1 when the outside is towards +X or +Z, −1 otherwise.</summary>
    public float Outward => Side is RoofSide.South or RoofSide.East ? 1f : -1f;

    /// <summary>Position along the edge of a point of the roof.</summary>
    public float Along(float x, float z) => AlongX ? x : z;

    /// <summary>Distance of a point from the outer edge, metres: positive on the roof, negative over the void.</summary>
    public float FromEdge(float x, float z) => (Edge - (AlongX ? z : x)) * Outward;

    /// <summary>Whether the strip covers a point at that place along it and distance from the edge.</summary>
    public bool Covers(float along, float fromEdge) =>
        fromEdge < RoofSlope.Width
        && along >= Lo + (HipLo ? fromEdge : 0f)
        && along <= Hi - (HipHi ? fromEdge : 0f);
}

/// <summary>
/// The shape of the drawn slope at the edge of the roofs (order M2.17 §2 and
/// §5, revised by the client): the ground of the game stays flat, the tiles are
/// drawn falling over the <see cref="Width"/> of the band that makes the player
/// slip, gently at first and steeply by the edge, as every roof rat knows. The same rules build the mesh (<see cref="RoofMesher"/>) and
/// lower the drawn body (<c>SlopeFooting</c>), so feet and tiles cannot
/// disagree. Pure .NET, tested by <c>RoofDressingTests</c>.
/// </summary>
public static class RoofSlope
{
    /// <summary>Width of the strip, metres: the band of <c>SlipEdge</c> (Guide §26.20).</summary>
    public const float Width = 0.8f;

    /// <summary>Distance from the edge where the slope breaks, metres.</summary>
    public const float Break = 0.4f;

    /// <summary>Pitch of the inner half of the strip and of the half by the edge, degrees.</summary>
    public const float GentleDegrees = 15f, SteepDegrees = 40f;

    /// <summary>Metres of fall per metre, inner and outer half.</summary>
    public static readonly float Gentle = MathF.Tan(GentleDegrees * MathF.PI / 180f), Steep = MathF.Tan(SteepDegrees * MathF.PI / 180f);

    /// <summary>Fall of the tiles from the flat roof to the edge, metres (0.44).</summary>
    public static readonly float Fall = (Width - Break) * Gentle + Break * Steep;

    /// <summary>Mean height of the tiles over the slope line, metres: where the soles rest.</summary>
    public const float TileRest = 0.025f;

    /// <summary>How far outside the edge the body still rests on the rim (radius of its capsule), metres.</summary>
    public const float RimReach = 0.35f;

    /// <summary>Over this much more, horizontally or in height, the lowering fades to nothing, metres.</summary>
    public const float Fade = 0.8f;

    /// <summary>Height over the flat roof still counted as standing, metres.</summary>
    public const float Standing = 0.05f;

    /// <summary>Numbers a strip takes in a flat list.</summary>
    public const int Stride = 7;

    /// <summary>Height of the slope line under the flat roof at a distance from the edge, metres (0 on the flat, <see cref="Fall"/> at the edge and beyond).</summary>
    public static float Drop(float fromEdge) => Line(MathF.Max(0f, fromEdge));

    /// <summary>The same line continued beyond the edge, for the overhang of the last course.</summary>
    public static float Line(float fromEdge) => fromEdge >= Width ? 0f
        : fromEdge >= Break ? (Width - fromEdge) * Gentle
        : (Width - Break) * Gentle + (Break - fromEdge) * Steep;

    /// <summary>Pitch at a distance from the edge, radians, eased over 10 cm around the break.</summary>
    public static float Pitch(float fromEdge)
    {
        float steep = Math.Clamp((Break + 0.05f - fromEdge) / 0.1f, 0f, 1f);
        return (GentleDegrees + (SteepDegrees - GentleDegrees) * steep) * MathF.PI / 180f;
    }

    /// <summary>
    /// How much lower than the flat roof the tiles are drawn under a point, and
    /// the strip it is on (−1 on the flat or away from every roof).
    /// </summary>
    public static float DropAt(IReadOnlyList<RoofStrip> strips, float x, float z, float top, out int strip)
    {
        for (int i = 0; i < strips.Count; i++)
        {
            RoofStrip s = strips[i];
            if (MathF.Abs(s.Top - top) > 0.2f) continue;
            float fromEdge = s.FromEdge(x, z);
            if (fromEdge < -RimReach || !s.Covers(s.Along(x, z), fromEdge)) continue;
            strip = i;
            return Drop(fromEdge);
        }
        strip = -1;
        return 0f;
    }

    /// <summary>
    /// How much to lower the drawn body whose feet are at (x, y, z) in the game.
    /// Standing on the tiles: down to their mean surface. In the air the
    /// lowering is a continuous function of height and distance, zero from
    /// <see cref="Fade"/> metres up: the body meets the tiles as it lands, with
    /// no step.
    /// </summary>
    public static float Sink(IReadOnlyList<RoofStrip> strips, float x, float y, float z)
    {
        float most = 0f;
        for (int i = 0; i < strips.Count; i++)
        {
            RoofStrip s = strips[i];
            float height = y - s.Top;
            if (height > Fade + Standing || height < -Fade - Standing) continue;
            float fromEdge = s.FromEdge(x, z);
            if (fromEdge < -RimReach - Fade || !s.Covers(s.Along(x, z), fromEdge)) continue;
            float up = 1f - Math.Clamp((MathF.Abs(height) - Standing) / Fade, 0f, 1f);
            float over = 1f - Math.Clamp((-fromEdge - RimReach) / Fade, 0f, 1f);
            most = MathF.Max(most, MathF.Max(0f, Drop(fromEdge) - TileRest) * up * over);
        }
        return most;
    }

    /// <summary>A strip as numbers, for a property of a scene.</summary>
    public static float[] Pack(IReadOnlyList<RoofStrip> strips)
    {
        var data = new float[strips.Count * Stride];
        for (int i = 0; i < strips.Count; i++)
        {
            RoofStrip s = strips[i];
            int k = i * Stride;
            data[k] = (int)s.Side;
            data[k + 1] = s.Lo;
            data[k + 2] = s.Hi;
            data[k + 3] = s.Edge;
            data[k + 4] = s.Top;
            data[k + 5] = s.HipLo ? 1f : 0f;
            data[k + 6] = s.HipHi ? 1f : 0f;
        }
        return data;
    }

    /// <summary>The strips written by <see cref="Pack"/>.</summary>
    public static RoofStrip[] Unpack(float[] data)
    {
        var strips = new RoofStrip[(data?.Length ?? 0) / Stride];
        for (int i = 0; i < strips.Length; i++)
        {
            int k = i * Stride;
            strips[i] = new RoofStrip((RoofSide)(int)data[k], data[k + 1], data[k + 2], data[k + 3], data[k + 4], data[k + 5] > 0.5f, data[k + 6] > 0.5f);
        }
        return strips;
    }
}

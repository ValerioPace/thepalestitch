using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using ThePaleStitch.Render;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// M2.17 (CR-068): the dressing of the roofs. The slope falls ever
/// more steeply over the 0.8 m of the band, with no hole at the corners and nothing over the flat
/// part; the cover fills its collider and sticks out 5 cm at most (A4); the
/// feet stay within 5 cm of the drawn tiles and never jump (A5); the same seed
/// gives the same mesh (G8).
/// </summary>
public class RoofDressingTests
{
    /// <summary>A roof like the inn's landing: tiles on three sides and on part of the fourth.</summary>
    private static readonly RoofMesher.Roof House = new(new RoofMesher.Rect(5, -11, 15, -3), 5f);

    private static readonly RoofMesher.Rect[] Bands =
    {
        new(5, -11, 12, -10.2f), new(12.8f, -11, 15, -10.2f),   // north, broken for a plank
        new(5, -3.8f, 15, -3),                                  // south
        new(5, -9, 5.8f, -4.8f),                                // west, short: no hip
        new(14.2f, -10.2f, 15, -3.8f),                          // east, whole: two hips
    };

    /// <summary>The landing of the west side, where a plank rests.</summary>
    private static readonly RoofMesher.Rect[] Walkways = { new(5, -10.2f, 5.9f, -9f) };

    private static List<RoofStrip> Strips => RoofMesher.Strips(House, Bands);

    /// <summary>Highest point of the mesh over (x, z), looking straight down.</summary>
    private static float HeightAt(RoofMesher.MeshData mesh, float x, float z)
    {
        float top = float.MinValue;
        for (int i = 0; i < mesh.Vertices.Count; i += 3)
        {
            Vector3 a = mesh.Vertices[i], b = mesh.Vertices[i + 1], c = mesh.Vertices[i + 2];
            if (x < MathF.Min(a.X, MathF.Min(b.X, c.X)) || x > MathF.Max(a.X, MathF.Max(b.X, c.X))) continue;
            if (z < MathF.Min(a.Z, MathF.Min(b.Z, c.Z)) || z > MathF.Max(a.Z, MathF.Max(b.Z, c.Z))) continue;
            float d = (b.Z - c.Z) * (a.X - c.X) + (c.X - b.X) * (a.Z - c.Z);
            if (MathF.Abs(d) < 1e-9f) continue;
            float u = ((b.Z - c.Z) * (x - c.X) + (c.X - b.X) * (z - c.Z)) / d;
            float v = ((c.Z - a.Z) * (x - c.X) + (a.X - c.X) * (z - c.Z)) / d;
            if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
            top = MathF.Max(top, u * a.Y + v * b.Y + (1 - u - v) * c.Y);
        }
        return top;
    }

    /// <summary>Points of the plan, off the joints.</summary>
    private static IEnumerable<(float X, float Z)> Plan()
    {
        for (float x = House.Plan.X0 + 0.013f; x < House.Plan.X1; x += 0.0873f)
            for (float z = House.Plan.Z0 + 0.017f; z < House.Plan.Z1; z += 0.0911f)
                yield return (x, z);
    }

    [Fact]
    public void Strips_share_a_corner_only_where_two_bands_meet()
    {
        var strips = Strips;
        RoofStrip west = strips.Single(s => s.Side == RoofSide.West), east = strips.Single(s => s.Side == RoofSide.East);
        Assert.True(!west.HipLo && !west.HipHi && west.Lo == -9f && west.Hi == -4.8f, $"west {west}");
        Assert.True(east.HipLo && east.HipHi && east.Lo == -11f && east.Hi == -3f, $"east {east}");
        RoofStrip south = strips.Single(s => s.Side == RoofSide.South);
        Assert.True(!south.HipLo && south.HipHi, $"south {south}");
        Assert.Equal(1, strips.Count(s => s.Side == RoofSide.North && s.HipHi));
    }

    [Fact]
    public void A_band_off_the_edge_or_of_another_width_is_refused()
    {
        foreach (var bad in new[] { new RoofMesher.Rect(6, -10, 12, -9.2f), new RoofMesher.Rect(5, -11, 15, -10f) })
        {
            bool refused = false;
            try { RoofMesher.Strips(House, new[] { bad }); }
            catch (ArgumentException) { refused = true; }
            Assert.True(refused, $"{bad} was accepted");
        }
    }

    [Theory]
    [InlineData(RoofMesher.Style.House)]
    [InlineData(RoofMesher.Style.Farm)]
    public void The_tiles_fall_and_the_flat_part_is_never_covered(RoofMesher.Style style)
    {
        RoofMesher.MeshData mesh = RoofMesher.Building(House, Bands, Walkways, style, RoofMesher.DefaultSeed);
        var strips = Strips;
        var wrong = new List<string>();
        foreach (var (x, z) in Plan())
        {
            float height = HeightAt(mesh, x, z);
            float drop = RoofSlope.DropAt(strips, x, z, House.Top, out int strip);
            float line = House.Top - drop;
            // On a strip: from the slope line to the ridge tiles of a hip. On the flat: the plane of the game, 4 cm of lead and walkway at most.
            bool ok = strip >= 0 ? height > line - 0.002f && height < line + 0.075f : height > House.Top - 0.002f && height < House.Top + 0.041f;
            bool banded = Bands.Any(b => b.Contains(x, z));
            if (banded != strip >= 0) wrong.Add(FormattableString.Invariant($"({x:0.00}; {z:0.00}) slips {banded}, drawn as slope {strip >= 0}"));
            if (!ok) wrong.Add(FormattableString.Invariant($"({x:0.00}; {z:0.00}) height {height:0.000}, slope line {line:0.000}"));
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} points: {string.Join(", ", wrong.Take(6))}");
    }

    [Fact]
    public void The_slope_is_gentle_at_first_and_steep_by_the_edge()
    {
        Assert.Equal(0f, RoofSlope.Drop(0.8f));
        Assert.True(MathF.Abs(RoofSlope.Drop(0.4f) - 0.107f) < 0.001f, $"{RoofSlope.Drop(0.4f)} m at the break");
        Assert.True(MathF.Abs(RoofSlope.Drop(0f) - 0.443f) < 0.001f, $"{RoofSlope.Drop(0f)} m at the edge");
        Assert.Equal(RoofSlope.Fall, RoofSlope.DropAt(Strips, 10f, -11f, 5f, out _));
    }

    [Fact]
    public void Feet_stay_within_5_cm_of_the_drawn_tiles()
    {
        RoofMesher.MeshData mesh = RoofMesher.Building(House, Bands, Walkways, RoofMesher.Style.House, RoofMesher.DefaultSeed);
        var strips = Strips;
        (float Gap, float X, float Z) worst = default;
        foreach (var (x, z) in Plan())
        {
            float gap = House.Top - RoofSlope.Sink(strips, x, House.Top, z) - HeightAt(mesh, x, z);
            if (MathF.Abs(gap) > MathF.Abs(worst.Gap)) worst = (gap, x, z);
        }
        Assert.True(MathF.Abs(worst.Gap) <= 0.05f, FormattableString.Invariant($"{worst.Gap:0.000} m at ({worst.X:0.00}; {worst.Z:0.00})"));
    }

    [Fact]
    public void The_lowering_fades_in_the_air_without_steps()
    {
        var strips = Strips;
        float before = RoofSlope.Sink(strips, 10f, 5f, -3.1f), height = 5f;
        Assert.True(before > 0.25f, $"{before} m by the edge");
        for (float y = 5f; y < 6.5f; y += 0.01f)
        {
            float now = RoofSlope.Sink(strips, 10f, y, -3.1f);
            Assert.True(now <= before + 1e-5f && before - now < 0.01f, $"{before} → {now} at {y}");
            // The body never goes down while the player goes up.
            Assert.True(y - now >= height - before - 1e-5f, $"the body falls at {y}");
            (before, height) = (now, y);
        }
        Assert.Equal(0f, before);
        // Walking off the edge, and in the middle of the roof.
        for (float z = -3.8f; z < 0f; z += 0.01f)
            Assert.True(MathF.Abs(RoofSlope.Sink(strips, 10f, 5f, z) - RoofSlope.Sink(strips, 10f, 5f, z + 0.01f)) < 0.01f, $"a step at {z}");
        Assert.Equal(0f, RoofSlope.Sink(strips, 10f, 5f, -7f));
        Assert.Equal(0f, RoofSlope.Sink(strips, 10f, 0f, -3.1f));
    }

    [Fact]
    public void Strips_survive_the_scene_property()
    {
        Assert.True(Strips.SequenceEqual(RoofSlope.Unpack(RoofSlope.Pack(Strips))), "Pack and Unpack differ");
        Assert.Empty(RoofSlope.Unpack(null));
    }

    [Theory]
    [InlineData(0.9f, 1.6f, 0.9f)]
    [InlineData(1.4f, 2f, 1.4f)]
    [InlineData(3f, 1.5f, 0.8f)]
    public void A_cover_is_as_large_as_its_collider(float x, float y, float z)
    {
        var size = new Vector3(x, y, z);
        foreach (var mesh in new[] { RoofMesher.StoneCover(size, 3), RoofMesher.TileCover(size, 3) })
        {
            var (min, max) = mesh.Bounds();
            Assert.True(MathF.Abs(max.Y - y / 2) < 1e-4f && MathF.Abs(min.Y + y / 2) < 1e-4f, $"height {min.Y}…{max.Y}");
            foreach (float reach in new[] { max.X - x / 2, -min.X - x / 2, max.Z - z / 2, -min.Z - z / 2 })
                Assert.True(reach > -1e-4f && reach <= RoofMesher.CapOverhang + 1e-4f, $"{reach} m out of the collider");
        }
    }

    [Theory]
    [InlineData(0.8f, 1.516f)]
    [InlineData(2.236f, 1.2f)]
    [InlineData(7f, 1f)]
    public void Boards_stay_in_the_plank_and_keep_its_tint(float x, float z)
    {
        var size = new Vector3(x, 0.1f, z);
        foreach (RoofMesher.BoardState state in Enum.GetValues<RoofMesher.BoardState>())
        {
            RoofMesher.MeshData mesh = RoofMesher.Boards(size, state, 5);
            var (min, max) = mesh.Bounds();
            Assert.True(Vector3.Max(max - size / 2, Vector3.Zero).Length() < 1e-4f && Vector3.Min(min + size / 2, Vector3.Zero).Length() < 1e-4f, $"{min}…{max} out of {size}");
            Assert.True(MathF.Min(max.X - min.X - x, max.Z - min.Z - z) > -0.07f, "much shorter than the plank");
            Assert.True(mesh.Colors.All(c => c.X == c.Y && c.Y == c.Z), "the boards change the tint of the plank");
        }
    }

    [Fact]
    public void The_same_seed_gives_the_same_mesh()
    {
        var a = RoofMesher.Building(House, Bands, Walkways, RoofMesher.Style.House, 7);
        var b = RoofMesher.Building(House, Bands, Walkways, RoofMesher.Style.House, 7);
        var c = RoofMesher.Building(House, Bands, Walkways, RoofMesher.Style.House, 8);
        Assert.True(a.Vertices.SequenceEqual(b.Vertices) && a.Colors.SequenceEqual(b.Colors), "the same seed differs");
        Assert.True(!a.Vertices.SequenceEqual(c.Vertices), "two seeds are equal");
    }

    [Fact]
    public void Triangles_are_clockwise_seen_from_outside()
    {
        RoofMesher.MeshData mesh = RoofMesher.Building(House, Bands, Walkways, RoofMesher.Style.House, 7);
        int bad = 0;
        for (int i = 0; i < mesh.Vertices.Count; i += 3)
        {
            Vector3 n = Vector3.Cross(mesh.Vertices[i + 1] - mesh.Vertices[i], mesh.Vertices[i + 2] - mesh.Vertices[i]);
            if (Vector3.Dot(n, mesh.Normals[i]) > 0f) bad++;
        }
        Assert.Equal(0, bad);
    }
}

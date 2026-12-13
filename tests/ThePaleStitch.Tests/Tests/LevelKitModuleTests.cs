using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// M2.4, step 3 (D-24, ORDINE §4.3, A7): the rules of the modular kit and the
/// module files. Every definition <c>shared/level_kit/modules/&lt;name&gt;.tres</c>
/// has a collider scene <c>&lt;name&gt;.tscn</c> whose bounds are its measures,
/// with the opening where the definition says.
/// </summary>
public class LevelKitModuleTests
{
    private static readonly string Dir = Path.Combine(Repo.Project, "shared", "level_kit", "modules");
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ------------------------------------------------ rules

    [Fact]
    public void A_ramp_climbs_one_storey_at_a_walkable_slope()
    {
        Assert.True(Math.Abs(ModuleRules.RampRise - ModuleRules.Storey) < 1e-4, $"rise {ModuleRules.RampRise}");
        Assert.True(ModuleRules.RampDegrees > 39f && ModuleRules.RampDegrees < 41f, $"{ModuleRules.RampDegrees:0.0}°");
        Assert.True(ModuleRules.RampDegrees < ModuleRules.MaxWalkableDegrees, "steeper than the player walks");
    }

    [Fact]
    public void A_slab_tops_a_storey_and_walls_fill_it()
    {
        Assert.Equal(ModuleRules.Storey, ModuleRules.WallHeight);
        Assert.Equal(ModuleRules.Plan, ModuleRules.WallLength);
        Assert.Equal(ModuleRules.Plan, ModuleRules.SlabSize);
        Assert.True(ModuleRules.OnSubGrid(ModuleRules.WallThickness) && ModuleRules.OnSubGrid(ModuleRules.SlabThickness));
    }

    [Fact]
    public void Door_and_window_fit_in_a_wall()
    {
        Assert.True(ModuleRules.OpeningFits(ModuleRules.DoorWidth, ModuleRules.DoorHeight, 0f));
        Assert.True(ModuleRules.OpeningFits(ModuleRules.WindowWidth, ModuleRules.WindowHeight, ModuleRules.WindowSill));
        Assert.False(ModuleRules.OpeningFits(2f, 2f, 0f));
        Assert.False(ModuleRules.OpeningFits(1f, 2.5f, 1f));
    }

    [Theory]
    [InlineData(22f, 0f, -12.5f, true)]
    [InlineData(21.25f, 0f, -12f, false)]
    [InlineData(22f, 2.75f, -12f, false)]
    [InlineData(22f, 3f, -14f, true)]
    public void Origins_lie_on_the_sub_grid(float x, float y, float z, bool expected) =>
        Assert.Equal(expected, ModuleRules.OnGrid(x, y, z));

    [Theory]
    [InlineData(0f, true)]
    [InlineData(90f, true)]
    [InlineData(-180f, true)]
    [InlineData(45f, false)]
    public void Modules_turn_by_right_angles(float yaw, bool expected) =>
        Assert.Equal(expected, ModuleRules.RightAngle(yaw));

    [Fact]
    public void A_box_is_inside_its_envelope_or_not()
    {
        var envMin = (17f, 0f, -16f);
        var envMax = (27f, 7f, -8f);
        Assert.True(ModuleRules.Inside((17f, 0f, -16f), (19f, 3f, -15.5f), envMin, envMax));
        Assert.False(ModuleRules.Inside((26f, 0f, -9f), (28f, 3f, -8f), envMin, envMax));
        Assert.False(ModuleRules.Inside((20f, 6.5f, -12f), (22f, 7.5f, -10f), envMin, envMax));
    }

    [Fact]
    public void Above_the_top_only_where_the_moon_shadow_falls_on_the_block()
    {
        // Moon of the prologue: in plan towards (-0.5, 0.866), 1.11 m down per metre.
        float H(float x, float z) => ModuleRules.MaxHeightUnderLight(x, z, 17f, 27f, -16f, -8f, 7f, -0.5f, 0.866f, 1.11f);
        Assert.True(Math.Abs(H(17f, -12f) - 7f) < 1e-3, "on the west edge nothing above the top");
        Assert.True(Math.Abs(H(22f, -8f) - 7f) < 1e-3, "on the south edge nothing above the top");
        // 1 m from the west edge, far from the south: the light leaves through the west edge after 2 m.
        Assert.True(Math.Abs(H(18f, -16f) - (7f + 1.11f * 2f)) < 1e-3, $"{H(18f, -16f)}");
    }

    // ------------------------------------------------ files

    [Theory]
    [InlineData("wall")]
    [InlineData("corner")]
    [InlineData("wall_door")]
    [InlineData("wall_window")]
    [InlineData("floor")]
    [InlineData("stair_ramp")]
    [InlineData("roof_pitch")]
    public void Every_module_has_a_definition_and_a_collider_scene(string name)
    {
        Assert.True(File.Exists(Path.Combine(Dir, name + ".tres")), name + ".tres");
        Assert.True(File.Exists(Path.Combine(Dir, name + ".tscn")), name + ".tscn");
    }

    [Theory]
    [InlineData("wall")]
    [InlineData("corner")]
    [InlineData("wall_door")]
    [InlineData("wall_window")]
    [InlineData("floor")]
    [InlineData("stair_ramp")]
    [InlineData("roof_pitch")]
    public void The_colliders_have_the_measures_of_the_definition(string name)
    {
        var def = ReadDef(name);
        var parts = ReadParts(name);
        Assert.True(parts.Count > 0, name + ": no collider");
        var (min, max) = Bounds(parts);
        var size = (max.X - min.X, max.Y - min.Y, max.Z - min.Z);
        Assert.True(Near(size.Item1, def.Size.X) && Near(size.Item2, def.Size.Y) && Near(size.Item3, def.Size.Z),
            $"{name}: colliders {size}, definition {def.Size}");

        // Measures of §4.3 by kind.
        var expected = def.Kind switch
        {
            ModuleKind.Wall or ModuleKind.WallDoor or ModuleKind.WallWindow => (ModuleRules.WallLength, ModuleRules.WallHeight, ModuleRules.WallThickness),
            ModuleKind.Corner => (ModuleRules.WallThickness, ModuleRules.WallHeight, ModuleRules.WallThickness),
            ModuleKind.Floor => (ModuleRules.SlabSize, ModuleRules.SlabThickness, ModuleRules.SlabSize),
            ModuleKind.StairRamp => (ModuleRules.RampWidth, ModuleRules.RampRise, ModuleRules.RampRun),
            ModuleKind.RoofPitch => (ModuleRules.RoofRun, ModuleRules.RoofRise, ModuleRules.RoofRun),
            _ => throw new InvalidOperationException(name),
        };
        Assert.True(Near(def.Size.X, expected.Item1) && Near(def.Size.Y, expected.Item2) && Near(def.Size.Z, expected.Item3),
            $"{name}: definition {def.Size}, §4.3 says {expected}");
    }

    [Theory]
    [InlineData("wall_door", ModuleRules.DoorWidth, ModuleRules.DoorHeight, 0f)]
    [InlineData("wall_window", ModuleRules.WindowWidth, ModuleRules.WindowHeight, ModuleRules.WindowSill)]
    public void The_opening_is_free_where_the_definition_says(string name, float width, float height, float sill)
    {
        var def = ReadDef(name);
        Assert.True(Near(def.Opening.X, width) && Near(def.Opening.Y, height) && Near(def.OpeningSill, sill), $"{name}: {def.Opening} at {def.OpeningSill}");
        // No collider crosses the opening box (centred in x, from sill to sill + height).
        float x0 = -width / 2 + 0.01f, x1 = width / 2 - 0.01f, y0 = sill + 0.01f, y1 = sill + height - 0.01f;
        foreach (var p in ReadParts(name))
        {
            bool cross = p.Max.X > x0 && p.Min.X < x1 && p.Max.Y > y0 && p.Min.Y < y1;
            Assert.False(cross, $"{name}: {p.Name} fills the opening");
        }
        // And the wall around it is full: the posts and the lintel reach the opening.
        var (min, max) = Bounds(ReadParts(name));
        Assert.True(Near(max.Y, ModuleRules.WallHeight) && Near(min.Y, 0f));
    }

    [Theory]
    [InlineData("wall")]
    [InlineData("wall_door")]
    [InlineData("wall_window")]
    [InlineData("corner")]
    public void Walls_stand_on_their_grid_line_and_grow_towards_plus_z(string name)
    {
        var (min, max) = Bounds(ReadParts(name));
        Assert.True(Near(min.Z, 0f) && Near(max.Z, ModuleRules.WallThickness) && Near(min.Y, 0f), $"{name}: {min} – {max}");
    }

    [Fact]
    public void The_floor_slab_has_its_top_at_the_origin()
    {
        var (_, max) = Bounds(ReadParts("floor"));
        Assert.True(Near(max.Y, 0f), $"top at {max.Y}");
    }

    [Fact]
    public void The_ramp_rises_from_its_foot_to_its_top_edge()
    {
        var (min, max) = Bounds(ReadParts("stair_ramp"));
        Assert.True(Near(min.Y, 0f) && Near(max.Y, ModuleRules.RampRise) && Near(min.Z, 0f) && Near(max.Z, ModuleRules.RampRun),
            $"{min} – {max}");
    }

    // ------------------------------------------------ parsing

    internal sealed record Def(ModuleKind Kind, (float X, float Y, float Z) Size, (float X, float Y) Opening, float OpeningSill);

    internal sealed record Part(string Name, (float X, float Y, float Z) Min, (float X, float Y, float Z) Max);

    private static bool Near(float a, float b) => Math.Abs(a - b) <= 0.005f;

    private static float F(string s) => float.Parse(s.Trim(), Inv);

    internal static Def ReadDef(string name)
    {
        string text = File.ReadAllText(Path.Combine(Dir, name + ".tres"));
        var kind = (ModuleKind)int.Parse(Regex.Match(text, @"^Kind = (\d+)", RegexOptions.Multiline).Groups[1].Value, Inv);
        var size = Regex.Match(text, @"^Size = Vector3\(([^,]+),([^,]+),([^)]+)\)", RegexOptions.Multiline);
        var opening = Regex.Match(text, @"^Opening = Vector2\(([^,]+),([^)]+)\)", RegexOptions.Multiline);
        var sill = Regex.Match(text, @"^OpeningSill = ([\d.\-]+)", RegexOptions.Multiline);
        return new Def(kind, (F(size.Groups[1].Value), F(size.Groups[2].Value), F(size.Groups[3].Value)),
            opening.Success ? (F(opening.Groups[1].Value), F(opening.Groups[2].Value)) : (0f, 0f),
            sill.Success ? F(sill.Groups[1].Value) : 0f);
    }

    /// <summary>Axis-aligned bounds of every collision shape of a module scene, in the module's frame.</summary>
    internal static List<Part> ReadParts(string name)
    {
        string text = File.ReadAllText(Path.Combine(Dir, name + ".tscn"));
        var shapes = new Dictionary<string, List<(float X, float Y, float Z)>>();
        foreach (Match m in Regex.Matches(text, @"\[sub_resource type=""(\w+)"" id=""(\w+)""\]\s*\n(?:(?!\[).*\n)*"))
        {
            string type = m.Groups[1].Value, id = m.Groups[2].Value, body = m.Value;
            if (type == "BoxShape3D")
            {
                var s = Regex.Match(body, @"size = Vector3\(([^,]+),([^,]+),([^)]+)\)");
                float x = F(s.Groups[1].Value) / 2, y = F(s.Groups[2].Value) / 2, z = F(s.Groups[3].Value) / 2;
                shapes[id] = new() { (-x, -y, -z), (x, y, z) };
            }
            else if (type == "ConvexPolygonShape3D")
            {
                var nums = Regex.Match(body, @"points = PackedVector3Array\(([^)]*)\)").Groups[1].Value
                    .Split(',').Select(F).ToArray();
                var pts = new List<(float, float, float)>();
                for (int i = 0; i + 2 < nums.Length; i += 3) pts.Add((nums[i], nums[i + 1], nums[i + 2]));
                shapes[id] = pts;
            }
        }
        var parts = new List<Part>();
        foreach (Match m in Regex.Matches(text, @"\[node name=""(\w+)"" type=""CollisionShape3D""[^\]]*\]\s*\n(?:(?!\[).*\n?)*"))
        {
            string body = m.Value;
            var t = Regex.Match(body, @"transform = Transform3D\(([^)]*)\)");
            float ox = 0, oy = 0, oz = 0;
            if (t.Success)
            {
                var v = t.Groups[1].Value.Split(',').Select(F).ToArray();
                ox = v[9]; oy = v[10]; oz = v[11];
            }
            string id = Regex.Match(body, @"shape = SubResource\(""(\w+)""\)").Groups[1].Value;
            var pts = shapes[id];
            parts.Add(new Part(m.Groups[1].Value,
                (pts.Min(p => p.X) + ox, pts.Min(p => p.Y) + oy, pts.Min(p => p.Z) + oz),
                (pts.Max(p => p.X) + ox, pts.Max(p => p.Y) + oy, pts.Max(p => p.Z) + oz)));
        }
        return parts;
    }

    private static ((float X, float Y, float Z), (float X, float Y, float Z)) Bounds(List<Part> parts) =>
        ((parts.Min(p => p.Min.X), parts.Min(p => p.Min.Y), parts.Min(p => p.Min.Z)),
         (parts.Max(p => p.Max.X), parts.Max(p => p.Max.Y), parts.Max(p => p.Max.Z)));
}

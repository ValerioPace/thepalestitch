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
/// M2.4, A7: the merchant's house in the prologue's game scene is built on the
/// grid of D-24 and stays inside the block of before (x 17..27, y 0..7,
/// z -16..-8, ORDINE §4.5). Every module instance has its origin on the 0.5 m
/// sub-grid and turns by right angles; the bounds of its colliders, and those
/// of every other body of the house, lie inside the envelope.
/// </summary>
public class MerchantHouseGridTests
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly (float X, float Y, float Z) EnvMin = (17f, 0f, -16f), EnvMax = (27f, 7f, -8f);

    private sealed record Placed(string Path, string Module, float[] T);

    private static string Scene => File.ReadAllText(Path.Combine(Repo.Project, "levels", "prologue", "thepalestitch_prologue.tscn"));

    private static float[] Floats(string csv) => csv.Split(',').Select(v => float.Parse(v.Trim(), Inv)).ToArray();

    private static float[] HouseOrigin()
    {
        var m = Regex.Match(Scene, @"\[node name=""MerchantHouse"" type=""Node3D"" parent=""World""\]\s*\ntransform = Transform3D\(([^)]*)\)");
        Assert.True(m.Success, "World/MerchantHouse is not a Node3D with a transform");
        return Floats(m.Groups[1].Value);
    }

    private static List<Placed> Modules()
    {
        string text = Scene;
        var ext = Regex.Matches(text, @"\[ext_resource type=""PackedScene"" path=""res://shared/level_kit/modules/(\w+)\.tscn"" id=""(\w+)""\]")
            .ToDictionary(m => m.Groups[2].Value, m => m.Groups[1].Value);
        var list = new List<Placed>();
        foreach (Match m in Regex.Matches(text, @"\[node name=""(\w+)"" parent=""(World/MerchantHouse/\w+)"" instance=ExtResource\(""(\w+)""\)\]\s*\ntransform = Transform3D\(([^)]*)\)"))
            list.Add(new Placed($"{m.Groups[2].Value}/{m.Groups[1].Value}", ext[m.Groups[3].Value], Floats(m.Groups[4].Value)));
        return list;
    }

    [Fact]
    public void The_house_is_made_of_modules_in_four_groups()
    {
        var mods = Modules();
        Assert.True(mods.Count > 100, $"{mods.Count} modules");
        foreach (string group in new[] { "Ground", "First", "Attic", "Roof" })
            Assert.True(mods.Any(p => p.Path.StartsWith($"World/MerchantHouse/{group}/")), $"no module in {group}");
    }

    [Fact]
    public void Every_module_is_on_the_grid_and_turns_by_right_angles()
    {
        float[] o = HouseOrigin();
        var bad = new List<string>();
        foreach (var p in Modules())
        {
            float x = o[9] + p.T[9], y = o[10] + p.T[10], z = o[11] + p.T[11];
            float yaw = (float)(Math.Atan2(p.T[2], p.T[0]) * 180.0 / Math.PI);
            if (!ModuleRules.OnGrid(x, y, z)) bad.Add($"{p.Path} at ({x}, {y}, {z})");
            if (!ModuleRules.RightAngle(yaw) || Math.Abs(p.T[4] - 1f) > 1e-3) bad.Add($"{p.Path} turned {yaw:0.#}°");
        }
        Assert.True(bad.Count == 0, string.Join("; ", bad));
    }

    [Fact]
    public void Every_module_stays_inside_the_block_of_before()
    {
        float[] o = HouseOrigin();
        var bad = new List<string>();
        foreach (var p in Modules())
        foreach (var part in LevelKitModuleTests.ReadParts(p.Module))
        {
            // Corners of the part, rotated by the module's basis (rows in the .tscn) and moved.
            var xs = new[] { part.Min.X, part.Max.X };
            var ys = new[] { part.Min.Y, part.Max.Y };
            var zs = new[] { part.Min.Z, part.Max.Z };
            float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;
            foreach (float a in xs) foreach (float b in ys) foreach (float c in zs)
            {
                float wx = o[9] + p.T[9] + p.T[0] * a + p.T[1] * b + p.T[2] * c;
                float wy = o[10] + p.T[10] + p.T[3] * a + p.T[4] * b + p.T[5] * c;
                float wz = o[11] + p.T[11] + p.T[6] * a + p.T[7] * b + p.T[8] * c;
                minX = Math.Min(minX, wx); minY = Math.Min(minY, wy); minZ = Math.Min(minZ, wz);
                maxX = Math.Max(maxX, wx); maxY = Math.Max(maxY, wy); maxZ = Math.Max(maxZ, wz);
            }
            if (!ModuleRules.Inside((minX, minY, minZ), (maxX, maxY, maxZ), EnvMin, EnvMax))
                bad.Add($"{p.Path}/{part.Name} ({minX:0.##}..{maxX:0.##}, {minY:0.##}..{maxY:0.##}, {minZ:0.##}..{maxZ:0.##})");
        }
        Assert.True(bad.Count == 0, string.Join("; ", bad));
    }

    [Fact]
    public void The_furniture_stays_inside_the_block_of_before()
    {
        string text = Scene;
        float[] o = HouseOrigin();
        var sizes = Regex.Matches(text, @"\[sub_resource type=""BoxShape3D"" id=""(\w+)""\]\s*\nsize = Vector3\(([^)]*)\)")
            .ToDictionary(m => m.Groups[1].Value, m => Floats(m.Groups[2].Value));
        var bad = new List<string>();
        int n = 0;
        foreach (Match m in Regex.Matches(text, @"\[node name=""(\w+)"" type=""StaticBody3D"" parent=""(World/MerchantHouse/[\w/]+)""\]\s*\ntransform = Transform3D\(([^)]*)\)(?:(?!\[node).*\n)*\[node name=""Shape"" type=""CollisionShape3D""[^\]]*\]\s*\nshape = SubResource\(""(\w+)""\)"))
        {
            n++;
            float[] t = Floats(m.Groups[3].Value), s = sizes[m.Groups[4].Value];
            float cx = o[9] + t[9], cy = o[10] + t[10], cz = o[11] + t[11];
            if (!ModuleRules.Inside((cx - s[0] / 2, cy - s[1] / 2, cz - s[2] / 2), (cx + s[0] / 2, cy + s[1] / 2, cz + s[2] / 2), EnvMin, EnvMax))
                bad.Add($"{m.Groups[2].Value}/{m.Groups[1].Value}");
        }
        Assert.True(n > 10, $"{n} bodies of furniture found");
        Assert.True(bad.Count == 0, string.Join("; ", bad));
    }
}

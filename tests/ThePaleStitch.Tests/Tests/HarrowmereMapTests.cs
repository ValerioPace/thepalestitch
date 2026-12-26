using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// One map of Harrowmere (M2.7, A7, Design n. 7): from the roofs the player
/// recognises the street, so the houses, the walls, the street furniture, the
/// torches and the moon of <c>rooftops.tscn</c> are those of
/// <c>thepalestitch_prologue.tscn</c>, with the same names, transforms and
/// sizes; the same holds for their meshes and flames in the two visual scenes.
/// The merchant's house, modules in the street, is one block on the roofs with
/// the envelope the modules never leave (<see cref="MerchantHouseGridTests"/>).
/// The scenes are read as text, as <see cref="SceneSeparationTests"/> does; a
/// copy of the street with a house moved must be told apart.
/// </summary>
public class HarrowmereMapTests
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Envelope of the merchant's house, world coordinates (the block of before M2.4, <see cref="MerchantHouseGridTests"/>).</summary>
    private static readonly (float X, float Y, float Z) EnvMin = (17f, 0f, -16f), EnvMax = (27f, 7f, -8f);

    /// <summary>Properties of a torch that make its light: they must be the same in the two scenes.</summary>
    private static readonly string[] TorchProps = { "transform", "light_color", "light_energy", "omni_range", "shadow_enabled", "script", "Depth" };

    /// <summary>Properties of the moon that make its light.</summary>
    private static readonly string[] MoonProps = { "transform", "light_color", "light_energy", "shadow_enabled", "directional_shadow_max_distance" };

    private static string Prologue => Repo.Read("thepalestitch_project", "levels", "prologue", "thepalestitch_prologue.tscn");
    private static string Roofs => Repo.Read("thepalestitch_project", "levels", "prologue", "rooftops.tscn");
    private static string PrologueVisual => Repo.Read("thepalestitch_project", "levels", "prologue", "prologue_visual.tscn");
    private static string RoofsVisual => Repo.Read("thepalestitch_project", "levels", "prologue", "rooftops_visual.tscn");

    // ------------------------------------------------ reading a .tscn

    /// <summary>One <c>[node]</c> block: path, type (or "" for an instance), groups and property lines.</summary>
    private sealed record Node(string Path, string Type, string Groups, Dictionary<string, string> Props);

    /// <summary>A parsed scene: its nodes by path and the properties of its sub-resources by id.</summary>
    private sealed record Scene(Dictionary<string, Node> Nodes, Dictionary<string, Dictionary<string, string>> Subs, Dictionary<string, string> Ext);

    private static readonly Regex Attribute = new("(\\w+)=(\"[^\"]*\"|\\[[^\\]]*\\]|[^\\s\\]]+)");

    private static Scene Parse(string tscn)
    {
        var nodes = new Dictionary<string, Node>();
        var subs = new Dictionary<string, Dictionary<string, string>>();
        var ext = new Dictionary<string, string>();
        foreach (string block in Regex.Split(tscn.Replace("\r\n", "\n"), @"\n(?=\[)"))
        {
            string[] lines = block.Split('\n');
            var head = Attribute.Matches(lines[0]).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.Trim('"'));
            var props = lines.Skip(1).Select(l => l.Split(" = ", 2)).Where(p => p.Length == 2)
                .GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.First()[1]);
            if (lines[0].StartsWith("[sub_resource ", StringComparison.Ordinal)) subs[head["id"]] = props;
            else if (lines[0].StartsWith("[ext_resource ", StringComparison.Ordinal)) ext[head["id"]] = head.GetValueOrDefault("path", "");
            else if (lines[0].StartsWith("[node ", StringComparison.Ordinal))
            {
                string name = head["name"];
                head.TryGetValue("parent", out string parent);
                string path = parent == null ? "" : parent == "." ? name : $"{parent}/{name}";
                nodes[path] = new Node(path, head.GetValueOrDefault("type", ""), head.GetValueOrDefault("groups", ""), props);
            }
        }
        return new Scene(nodes, subs, ext);
    }

    private static string Prop(Node node, string key) => node.Props.GetValueOrDefault(key, "(default)");

    /// <summary>The value of a property that points at a sub-resource (<c>SubResource("id")</c>): that resource's <paramref name="key"/>.</summary>
    private static string SubProp(Scene scene, Node node, string resourceKey, string key)
    {
        if (!node.Props.TryGetValue(resourceKey, out string value)) return "(none)";
        Match id = Regex.Match(value, "SubResource\\(\"([^\"]+)\"\\)");
        if (!id.Success || !scene.Subs.TryGetValue(id.Groups[1].Value, out var props)) return $"(not a sub-resource: {value})";
        return props.GetValueOrDefault(key, "(default)");
    }

    /// <summary>An ext_resource property (a script) as its path, so the two scenes' ids may differ.</summary>
    private static string ExtPath(Scene scene, string value)
    {
        Match id = Regex.Match(value, "ExtResource\\(\"([^\"]+)\"\\)");
        return id.Success && scene.Ext.TryGetValue(id.Groups[1].Value, out string path) ? path : value;
    }

    private static IEnumerable<Node> ChildrenOf(Scene scene, string parent) =>
        scene.Nodes.Values.Where(n => n.Path.StartsWith(parent + "/", StringComparison.Ordinal) && !n.Path[(parent.Length + 1)..].Contains('/'));

    // ------------------------------------------------ the comparisons

    /// <summary>
    /// Every static body directly under <c>World</c> of the street (houses,
    /// walls, furniture; not the door, a leaf of the house) is under
    /// <c>World</c> of the roofs with the same transform, and its <c>Shape</c>
    /// has the same transform and box size.
    /// </summary>
    private static List<string> CityDifferences(string streetText, string roofsText)
    {
        Scene street = Parse(streetText), roofs = Parse(roofsText);
        var diffs = new List<string>();
        var bodies = ChildrenOf(street, "World").Where(n => n.Type == "StaticBody3D" && n.Path != "World/Door").ToList();
        if (bodies.Count == 0) diffs.Add("no static body under World in the street");
        foreach (Node body in bodies)
        {
            if (!roofs.Nodes.TryGetValue(body.Path, out Node twin)) { diffs.Add($"{body.Path}: missing on the roofs"); continue; }
            if (twin.Type != body.Type) diffs.Add($"{body.Path}: {body.Type} in the street, {twin.Type} on the roofs");
            if (Prop(twin, "transform") != Prop(body, "transform")) diffs.Add($"{body.Path}: transform {Prop(body, "transform")} vs {Prop(twin, "transform")}");
            string shape = body.Path + "/Shape";
            if (!street.Nodes.TryGetValue(shape, out Node s) || !roofs.Nodes.TryGetValue(shape, out Node t)) { diffs.Add($"{shape}: missing"); continue; }
            if (Prop(s, "transform") != Prop(t, "transform")) diffs.Add($"{shape}: transform {Prop(s, "transform")} vs {Prop(t, "transform")}");
            string a = SubProp(street, s, "shape", "size"), b = SubProp(roofs, t, "shape", "size");
            if (a != b) diffs.Add($"{shape}: size {a} vs {b}");
        }
        return diffs;
    }

    /// <summary>The three torches and the moon: the same light, in the same place.</summary>
    private static List<string> LightDifferences(string streetText, string roofsText)
    {
        Scene street = Parse(streetText), roofs = Parse(roofsText);
        var diffs = new List<string>();
        var torches = ChildrenOf(street, "Torches").ToList();
        if (torches.Count != 3) diffs.Add($"{torches.Count} torches in the street, 3 expected");
        foreach (Node torch in torches.Append(street.Nodes.GetValueOrDefault("Moon")).Where(n => n != null))
        {
            if (!roofs.Nodes.TryGetValue(torch.Path, out Node twin)) { diffs.Add($"{torch.Path}: missing on the roofs"); continue; }
            if (twin.Type != torch.Type) diffs.Add($"{torch.Path}: {torch.Type} vs {twin.Type}");
            if (twin.Groups != torch.Groups) diffs.Add($"{torch.Path}: groups {torch.Groups} vs {twin.Groups}");
            foreach (string key in torch.Path == "Moon" ? MoonProps : TorchProps)
            {
                string a = key == "script" ? ExtPath(street, Prop(torch, key)) : Prop(torch, key);
                string b = key == "script" ? ExtPath(roofs, Prop(twin, key)) : Prop(twin, key);
                if (a != b) diffs.Add($"{torch.Path}: {key} {a} vs {b}");
            }
        }
        return diffs;
    }

    /// <summary>
    /// The visual scenes: every mesh directly under <c>World</c> of the street
    /// (not the merchant's house, modules in the street, nor the door) and the
    /// flames under <c>Torches</c> have their twin on the roofs with the same
    /// transform and size.
    /// </summary>
    private static List<string> VisualDifferences(string streetText, string roofsText)
    {
        Scene street = Parse(streetText), roofs = Parse(roofsText);
        var diffs = new List<string>();
        var meshes = ChildrenOf(street, "World").Where(n => n.Type == "MeshInstance3D" && n.Path != "World/Door").ToList();
        if (meshes.Count == 0) diffs.Add("no mesh under World in the street's visual scene");
        foreach (Node mesh in meshes)
        {
            if (!roofs.Nodes.TryGetValue(mesh.Path, out Node twin)) { diffs.Add($"{mesh.Path}: missing on the roofs"); continue; }
            if (Prop(twin, "transform") != Prop(mesh, "transform")) diffs.Add($"{mesh.Path}: transform {Prop(mesh, "transform")} vs {Prop(twin, "transform")}");
            string a = SubProp(street, mesh, "mesh", "size"), b = SubProp(roofs, twin, "mesh", "size");
            if (a != b) diffs.Add($"{mesh.Path}: size {a} vs {b}");
        }
        foreach (Node flame in ChildrenOf(street, "Torches"))
        {
            if (!roofs.Nodes.TryGetValue(flame.Path, out Node twin)) { diffs.Add($"{flame.Path}: missing on the roofs"); continue; }
            foreach (string key in new[] { "transform", "size" })
                if (Prop(twin, key) != Prop(flame, key)) diffs.Add($"{flame.Path}: {key} {Prop(flame, key)} vs {Prop(twin, key)}");
        }
        return diffs;
    }

    /// <summary>The numbers between the brackets of <c>Vector3(…)</c> or <c>Transform3D(…)</c> (not the 3 of the type's name).</summary>
    private static float[] Numbers(string value) =>
        Regex.Matches(value[(value.IndexOf('(') + 1)..], @"-?\d+(\.\d+)?(e-?\d+)?").Select(m => float.Parse(m.Value, Inv)).ToArray();

    /// <summary>The world box of a static body with an unrotated box <c>Shape</c>: min and max.</summary>
    private static ((float X, float Y, float Z) Min, (float X, float Y, float Z) Max) BoxOf(Scene scene, string path)
    {
        float[] body = Numbers(Prop(scene.Nodes[path], "transform"));
        Node shape = scene.Nodes[path + "/Shape"];
        float[] local = shape.Props.ContainsKey("transform") ? Numbers(shape.Props["transform"]) : new float[] { 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0 };
        float[] size = Numbers(SubProp(scene, shape, "shape", "size"));
        float cx = body[9] + local[9], cy = body[10] + local[10], cz = body[11] + local[11];
        return ((cx - size[0] / 2, cy - size[1] / 2, cz - size[2] / 2), (cx + size[0] / 2, cy + size[1] / 2, cz + size[2] / 2));
    }

    // ------------------------------------------------ tests

    [Fact]
    public void The_houses_and_walls_of_the_street_are_those_of_the_roofs() =>
        Assert.Empty(CityDifferences(Prologue, Roofs));

    [Fact]
    public void The_torches_and_the_moon_are_those_of_the_street() =>
        Assert.Empty(LightDifferences(Prologue, Roofs));

    [Fact]
    public void The_visual_scenes_show_the_same_city() =>
        Assert.Empty(VisualDifferences(PrologueVisual, RoofsVisual));

    [Fact]
    public void The_merchants_house_is_one_block_with_the_envelope_of_its_modules()
    {
        Scene street = Parse(Prologue), roofs = Parse(Roofs);
        Node house = roofs.Nodes["World/MerchantHouse"];
        Assert.Equal("StaticBody3D", house.Type);
        Assert.Equal(Prop(street.Nodes["World/MerchantHouse"], "transform"), Prop(house, "transform"));
        var (min, max) = BoxOf(roofs, "World/MerchantHouse");
        Assert.True(Math.Abs(min.X - EnvMin.X) < 1e-4 && Math.Abs(min.Y - EnvMin.Y) < 1e-4 && Math.Abs(min.Z - EnvMin.Z) < 1e-4
            && Math.Abs(max.X - EnvMax.X) < 1e-4 && Math.Abs(max.Y - EnvMax.Y) < 1e-4 && Math.Abs(max.Z - EnvMax.Z) < 1e-4,
            FormattableString.Invariant($"merchant's block {min} … {max}, envelope {EnvMin} … {EnvMax}"));
    }

    [Fact]
    public void A_house_moved_on_one_side_only_is_told_apart()
    {
        const string where = "[node name=\"HouseMid\" type=\"StaticBody3D\" parent=\"World\"]\ntransform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, -2, 3, -7)";
        Assert.Contains(where, Roofs.Replace("\r\n", "\n"));
        string moved = Roofs.Replace("\r\n", "\n").Replace(where, where.Replace("-2, 3, -7)", "-2, 3, -6.5)"));
        List<string> diffs = CityDifferences(Prologue, moved);
        Assert.True(diffs.Count == 1 && diffs[0].StartsWith("World/HouseMid: transform", StringComparison.Ordinal),
            $"a moved house gives: {string.Join("; ", diffs)}");
    }

    [Fact]
    public void A_house_resized_or_missing_and_a_torch_moved_are_told_apart()
    {
        string roofs = Roofs.Replace("\r\n", "\n");
        string resized = Regex.Replace(roofs, "(\\[sub_resource type=\"BoxShape3D\" id=\"houseeast_shape\"\\]\nsize = )Vector3\\(10, 5, 8\\)", "$1Vector3(10, 5.5, 8)");
        Assert.True(resized != roofs, "the size of HouseEast was not found in rooftops.tscn");
        Assert.True(CityDifferences(Prologue, resized).Any(d => d.StartsWith("World/HouseEast/Shape: size", StringComparison.Ordinal)), "a resized house is not told apart");

        string missing = roofs.Replace("[node name=\"Cart\" type=\"StaticBody3D\" parent=\"World\"]", "[node name=\"Waggon\" type=\"StaticBody3D\" parent=\"World\"]");
        Assert.True(CityDifferences(Prologue, missing).Contains("World/Cart: missing on the roofs"), "a missing cart is not told apart");

        const string torch = "[node name=\"TorchGate\" type=\"OmniLight3D\" parent=\"Torches\" groups=[\"stealth_light\"]]\ntransform = ";
        Assert.Contains(torch, roofs);
        string moved = roofs.Replace(torch, torch + "Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0)\nold_transform = ");
        Assert.True(LightDifferences(Prologue, moved).Any(d => d.StartsWith("Torches/TorchGate: transform", StringComparison.Ordinal)), "a moved torch is not told apart");
    }
}

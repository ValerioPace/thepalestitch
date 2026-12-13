using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using ThePaleStitch.Render;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// M2.1, step 3 (A3, D-24, revision 4): the generated visual modules. Every
/// mesh fills exactly the box of its <c>ModuleDef</c> and of its collider
/// scene (read from <c>shared/level_kit/modules/</c>, read only), stays within
/// the triangle budget, and the same seed gives the same mesh. The generated
/// files in <c>shared/render/modules/</c> follow the visual-scene convention
/// (one node, named like the body). The saved meshes are compared with a new
/// build by the scenario <c>kitgen_meshes_match_definitions</c>.
/// </summary>
public class ModuleMeshTests
{
    private static readonly string Out = Path.Combine(Repo.Project, "shared", "render", "modules");

    public static readonly string[] Modules = { "wall", "corner", "wall_door", "wall_window", "floor", "stair_ramp", "roof_pitch" };

    private static ModuleMesher.Definition Def(string name)
    {
        var d = LevelKitModuleTests.ReadDef(name);
        return new ModuleMesher.Definition(d.Kind, new Vector3(d.Size.X, d.Size.Y, d.Size.Z),
            new Vector2(d.Opening.X, d.Opening.Y), d.OpeningSill);
    }

    private static bool Near(float a, float b) => MathF.Abs(a - b) < 1e-4f;

    private static bool Near(Vector3 a, Vector3 b) => Near(a.X, b.X) && Near(a.Y, b.Y) && Near(a.Z, b.Z);

    [Theory]
    [InlineData("wall")]
    [InlineData("corner")]
    [InlineData("wall_door")]
    [InlineData("wall_window")]
    [InlineData("floor")]
    [InlineData("stair_ramp")]
    [InlineData("roof_pitch")]
    public void The_mesh_fills_the_box_of_the_definition_and_of_the_colliders(string name)
    {
        var def = Def(name);
        var parts = LevelKitModuleTests.ReadParts(name);
        var colliderMin = new Vector3(parts.Min(p => p.Min.X), parts.Min(p => p.Min.Y), parts.Min(p => p.Min.Z));
        var colliderMax = new Vector3(parts.Max(p => p.Max.X), parts.Max(p => p.Max.Y), parts.Max(p => p.Max.Z));
        var envelope = ModuleMesher.Envelope(def);
        Assert.True(Near(envelope.Min, colliderMin) && Near(envelope.Max, colliderMax),
            $"{name}: envelope {envelope.Min}–{envelope.Max}, colliders {colliderMin}–{colliderMax}");
        Assert.True(Near(envelope.Max - envelope.Min, def.Size), $"{name}: envelope is not the definition's size {def.Size}");
        for (int seed = 1; seed <= 50; seed++)
        {
            var (min, max) = ModuleMesher.Build(def, seed).Bounds();
            Assert.True(Near(min, envelope.Min) && Near(max, envelope.Max), $"{name} seed {seed}: mesh {min}–{max}, box {envelope.Min}–{envelope.Max}");
        }
    }

    [Theory]
    [InlineData("wall")]
    [InlineData("corner")]
    [InlineData("wall_door")]
    [InlineData("wall_window")]
    [InlineData("floor")]
    [InlineData("stair_ramp")]
    [InlineData("roof_pitch")]
    public void The_mesh_stays_within_budget_for_every_seed(string name)
    {
        var def = Def(name);
        int worst = Enumerable.Range(1, 500).Max(seed => ModuleMesher.Build(def, seed).Triangles);
        Assert.True(worst <= ModuleMesher.MaxTriangles, $"{name}: {worst} triangles");
        Assert.True(worst > 0, name + ": empty");
    }

    [Theory]
    [InlineData("wall")]
    [InlineData("wall_window")]
    [InlineData("roof_pitch")]
    public void The_same_seed_gives_the_same_mesh_and_another_seed_another(string name)
    {
        var def = Def(name);
        var a = ModuleMesher.Build(def, 7);
        var b = ModuleMesher.Build(def, 7);
        var c = ModuleMesher.Build(def, 8);
        Assert.True(a.Vertices.SequenceEqual(b.Vertices) && a.Normals.SequenceEqual(b.Normals), name + ": same seed, different mesh");
        Assert.False(a.Vertices.SequenceEqual(c.Vertices), name + ": the seed changes nothing");
    }

    [Fact]
    public void Faces_are_wound_for_godot_and_normals_are_unit()
    {
        foreach (string name in Modules)
        {
            var mesh = ModuleMesher.Build(Def(name), 1);
            for (int i = 0; i < mesh.Vertices.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(mesh.Vertices[i + 1] - mesh.Vertices[i], mesh.Vertices[i + 2] - mesh.Vertices[i]);
                Assert.True(Vector3.Dot(n, mesh.Normals[i]) < 0f, $"{name}: triangle {i / 3} is not clockwise");
                Assert.True(MathF.Abs(mesh.Normals[i].Length() - 1f) < 1e-4f, $"{name}: normal of triangle {i / 3}");
            }
        }
    }

    [Theory]
    [InlineData("wall", "Wall")]
    [InlineData("corner", "Corner")]
    [InlineData("wall_door", "WallDoor")]
    [InlineData("wall_window", "WallWindow")]
    [InlineData("floor", "Floor")]
    [InlineData("stair_ramp", "StairRamp")]
    [InlineData("roof_pitch", "RoofPitch")]
    public void Every_module_has_its_meshes_and_a_visual_scene_named_like_its_body(string name, string body)
    {
        for (int k = 0; k < 2; k++)
            Assert.True(File.Exists(Path.Combine(Out, $"{name}_v{k}.tres")), $"{name}_v{k}.tres");
        string visual = File.ReadAllText(Path.Combine(Out, name + "_visual.tscn"));
        string collider = File.ReadAllText(Path.Combine(Repo.Project, "shared", "level_kit", "modules", name + ".tscn"));
        Assert.True(collider.Contains($"[node name=\"{body}\" type=\"StaticBody3D\"]"), $"{name}: collider body is not {body}");
        Assert.True(visual.Contains($"[node name=\"{body}\" type=\"MeshInstance3D\"]"), $"{name}: visual node is not {body}");
        Assert.Equal(1, Regex.Matches(visual, @"^\[node ", RegexOptions.Multiline).Count);
        // A visual scene has no body, collider or light (ADR-021).
        Assert.False(Regex.IsMatch(visual, "CollisionShape3D|StaticBody3D|Area3D|Light3D"), name + ": the visual scene has game nodes");
        Assert.True(visual.Contains($"res://shared/render/modules/{name}_v0.tres"), name + ": the visual scene does not use variant 0");
    }

    [Fact]
    public void The_generator_writes_only_in_the_render_folder()
    {
        string kitgen = File.ReadAllText(Path.Combine(Repo.Project, "dev", "kitgen", "KitGen.cs"));
        string meshes = File.ReadAllText(Path.Combine(Repo.Project, "shared", "render", "ModuleMeshes.cs"));
        Assert.True(meshes.Contains("Folder = \"res://shared/render/modules\""), "output folder");
        Assert.False(Regex.IsMatch(kitgen, @"ResourceSaver\.Save\([^)]*DefinitionFolder"), "the generator writes in shared/level_kit/modules");
        Assert.False(kitgen.Contains("ModeFlags.Write") && Regex.IsMatch(kitgen, @"Open\([^)]*DefinitionFolder"), "the generator writes in shared/level_kit/modules");
    }
}

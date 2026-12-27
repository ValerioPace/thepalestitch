using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// Game scene and visual scene of a level are kept apart (M1.8, CR-014, S1).
///
/// Every level has a game scene (bodies, colliders, gameplay lights, areas,
/// markers, components) and a <c>*_visual.tscn</c> instanced in it as
/// <c>Visual</c> (meshes, CSG looks, environment, particles, decals). The
/// navigation mesh, the light sensor and the noise propagation read colliders
/// only, so the visual scene can change without changing the game.
///
/// Only nodes declared with a <c>type</c> are checked: nodes of instanced
/// scenes (player, guard, HUD) do not count; their visual scenes come with M3
/// (CR-043).
/// </summary>
public class SceneSeparationTests
{
    /// <summary>Node types that draw the level: not allowed in a game scene.</summary>
    private static readonly string[] VisualTypes = { "MeshInstance3D", "WorldEnvironment", "GPUParticles3D", "Decal" };

    /// <summary>Node types that take part in physics or mark gameplay places: not allowed in a visual scene.</summary>
    private static readonly string[] GameTypes =
    {
        "CollisionObject3D", "StaticBody3D", "AnimatableBody3D", "RigidBody3D", "CharacterBody3D",
        "VehicleBody3D", "PhysicalBone3D", "PhysicsBody3D", "Area3D",
        "CollisionShape3D", "CollisionPolygon3D", "Marker3D",
    };

    private const string LightGroup = "stealth_light";

    /// <summary>One <c>[node]</c> block of a .tscn: header attributes and property lines.</summary>
    private sealed record SceneNode(string Name, string Type, string Parent, string Groups, Dictionary<string, string> Props)
    {
        public string Path => Parent == null ? Name : Parent == "." ? Name : $"{Parent}/{Name}";
    }

    private static readonly Regex Attribute = new("(\\w+)=(\"[^\"]*\"|\\[[^\\]]*\\]|[^\\s\\]]+)");

    private static IEnumerable<string> LevelScenes() =>
        Directory.EnumerateFiles(Path.Combine(Repo.Project, "levels"), "*.tscn", SearchOption.AllDirectories);

    private static bool IsVisual(string file) => Path.GetFileName(file).EndsWith("_visual.tscn", StringComparison.Ordinal);

    private static string Rel(string file) => Path.GetRelativePath(Repo.Project, file).Replace('\\', '/');

    /// <summary>The nodes of a .tscn declared with an explicit type.</summary>
    private static List<SceneNode> TypedNodes(string tscn)
    {
        var nodes = new List<SceneNode>();
        string[] blocks = Regex.Split(tscn.Replace("\r\n", "\n"), @"\n(?=\[)");
        foreach (string block in blocks)
        {
            string[] lines = block.Split('\n');
            if (!lines[0].StartsWith("[node ", StringComparison.Ordinal)) continue;
            var attributes = Attribute.Matches(lines[0])
                .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.Trim('"'));
            if (!attributes.TryGetValue("type", out string type)) continue;
            attributes.TryGetValue("parent", out string parent);
            attributes.TryGetValue("groups", out string groups);
            var props = lines.Skip(1)
                .Select(l => l.Split(" = ", 2))
                .Where(p => p.Length == 2)
                .ToDictionary(p => p[0], p => p[1]);
            nodes.Add(new SceneNode(attributes["name"], type, parent, groups ?? "", props));
        }
        return nodes;
    }

    private static bool IsCsg(SceneNode node) => node.Type.StartsWith("CSG", StringComparison.Ordinal);

    [Fact]
    public void Levels_have_both_kinds_of_scene()
    {
        Assert.True(LevelScenes().Any(f => !IsVisual(f)), "No game scene found under levels/.");
        Assert.True(LevelScenes().Any(IsVisual), "No *_visual.tscn found under levels/.");
    }

    [Fact]
    public void Game_scenes_draw_nothing()
    {
        var offenders = LevelScenes().Where(f => !IsVisual(f))
            .SelectMany(f => TypedNodes(File.ReadAllText(f))
                .Where(n => VisualTypes.Contains(n.Type) || IsCsg(n))
                .Select(n => $"{Rel(f)}: {n.Path} ({n.Type}) belongs in the visual scene"));
        Assert.Empty(offenders);
    }

    [Fact]
    public void Visual_scenes_have_no_gameplay()
    {
        var offenders = LevelScenes().Where(IsVisual)
            .SelectMany(f => TypedNodes(File.ReadAllText(f))
                .Where(n => GameTypes.Contains(n.Type)
                    || n.Groups.Contains($"\"{LightGroup}\"")
                    || (IsCsg(n) && n.Props.TryGetValue("use_collision", out string c) && c == "true"))
                .Select(n => $"{Rel(f)}: {n.Path} ({n.Type}) belongs in the game scene"));
        Assert.Empty(offenders);
    }

    [Fact]
    public void Prologue_instances_its_visual_scene_as_Visual()
    {
        string level = Repo.Read("thepalestitch_project", "levels", "prologue", "thepalestitch_prologue.tscn");
        Match resource = Regex.Match(level,
            "\\[ext_resource type=\"PackedScene\"[^\\]]*path=\"res://levels/prologue/prologue_visual.tscn\" id=\"([^\"]+)\"\\]");
        Assert.True(resource.Success, "prologue_visual.tscn is not referenced by the prologue.");
        Assert.Contains($"[node name=\"Visual\" parent=\".\" instance=ExtResource(\"{resource.Groups[1].Value}\")]", level);
    }

    // ------------------------------------------------ actors (M2.9, C-3, ADR-021, S3)

    private static string Actors => Path.Combine(Repo.Project, "shared", "actors");

    /// <summary>The visual scenes of the actors: the bodies of <c>shared/actors/bodies/</c> and the player's mannequin (S1).</summary>
    private static IEnumerable<string> ActorVisualScenes() =>
        Directory.EnumerateFiles(Path.Combine(Actors, "bodies"), "*_visual.tscn")
            .Append(Path.Combine(Repo.Project, "shared", "player", "Mannequin.tscn"));

    [Theory]
    [InlineData("Watchman.tscn", "watchman_visual.tscn")]
    [InlineData("Maid.tscn", "maid_visual.tscn")]
    public void An_actor_draws_nothing_but_the_flame_he_carries(string scene, string visual)
    {
        string file = Path.Combine(Actors, scene);
        List<SceneNode> nodes = TypedNodes(File.ReadAllText(file));
        // S3: a mesh may hang from a gameplay light (the glass moves with the lantern) until M3.
        var lights = nodes.Where(n => n.Groups.Contains($"\"{LightGroup}\"")).Select(n => n.Path).ToHashSet();
        var offenders = nodes
            .Where(n => (VisualTypes.Contains(n.Type) || IsCsg(n)) && !(n.Parent != null && lights.Contains(n.Parent)))
            .Select(n => $"{Rel(file)}: {n.Path} ({n.Type}) belongs in shared/actors/bodies/{visual}");
        Assert.Empty(offenders);
    }

    [Fact]
    public void Actor_visual_scenes_have_no_gameplay()
    {
        Assert.True(ActorVisualScenes().Any(f => Path.GetFileName(f) == "watchman_visual.tscn" && File.Exists(f)), "No shared/actors/bodies/watchman_visual.tscn.");
        var offenders = ActorVisualScenes()
            .SelectMany(f => TypedNodes(File.ReadAllText(f))
                .Where(n => GameTypes.Contains(n.Type)
                    || n.Type.EndsWith("Light3D", StringComparison.Ordinal)
                    || n.Groups.Contains($"\"{LightGroup}\""))
                .Select(n => $"{Rel(f)}: {n.Path} ({n.Type}) belongs in the game scene of the actor"));
        Assert.Empty(offenders);
    }

    [Theory]
    [InlineData("shared/actors/Watchman.tscn", "res://shared/actors/bodies/watchman_visual.tscn")]
    [InlineData("shared/actors/Maid.tscn", "res://shared/actors/bodies/maid_visual.tscn")]
    [InlineData("shared/player/Player.tscn", "res://shared/player/Mannequin.tscn")]
    public void Actors_instance_their_visual_scene_as_Visual(string scene, string visual)
    {
        string text = File.ReadAllText(Path.Combine(Repo.Project, scene));
        Match resource = Regex.Match(text, $"\\[ext_resource type=\"PackedScene\"[^\\]]*path=\"{Regex.Escape(visual)}\" id=\"([^\"]+)\"\\]");
        Assert.True(resource.Success, $"{scene} does not reference {visual}.");
        Assert.Contains($"[node name=\"Visual\" parent=\".\" instance=ExtResource(\"{resource.Groups[1].Value}\")]", text);
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// Architecture rules (CR-029, decision D-18, guardrails G4–G5). The game is a
/// single C# project, so its module boundaries are checked here, by reading
/// sources and scenes, at every verify. The rules are the ones of
/// docs/tech/ARCHITECTURE.md §13:
///
///   shared/   reusable across scenes; knows no screen, no level, no dev tool
///   frontend/ the screens of the game shell (boot, intro, menu, character)
///   levels/   one folder per level; uses shared/, never frontend/ or another level
///   dev/      verification tools; may use everything
///   shared/rules  pure .NET: no Godot at all
/// </summary>
public class ArchitectureTests
{
    private static readonly string Project = Repo.Project;

    /// <summary>Namespace that each folder must declare.</summary>
    private static readonly (string Folder, string Namespace)[] Modules =
    {
        ("shared/actors", "ThePaleStitch.Actors"),
        ("shared/senses", "ThePaleStitch.Senses"),
        ("shared/player", "ThePaleStitch.Player"),
        ("shared/character", "ThePaleStitch.Character"),
        ("shared/core", "ThePaleStitch.Core"),
        ("shared/rules", "ThePaleStitch.Rules"),
        ("shared/level_kit", "ThePaleStitch.LevelKit"),
        ("shared/ui", "ThePaleStitch.UI"),
        ("shared/render", "ThePaleStitch.Render"),
        ("shared/audio", "ThePaleStitch.Audio"),
        ("frontend", "ThePaleStitch.Frontend"),
        ("dev", "ThePaleStitch.Dev"),
    };

    private static readonly string[] Roots = { "shared", "frontend", "levels", "dev" };

    private static IEnumerable<string> Files(string pattern) =>
        Directory.EnumerateFiles(Project, pattern, SearchOption.AllDirectories)
            .Where(f => !Rel(f).StartsWith(".godot/"));

    private static string Rel(string path) => Path.GetRelativePath(Project, path).Replace('\\', '/');

    private static string ExpectedNamespace(string rel)
    {
        if (rel.StartsWith("levels/"))
        {
            string level = rel.Split('/')[1];
            return "ThePaleStitch.Levels." + string.Concat(level.Split('_').Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
        }
        foreach (var (folder, ns) in Modules)
            if (rel.StartsWith(folder + "/")) return ns;
        return null;
    }

    private static string Namespace(string code) =>
        Regex.Match(code, @"^namespace\s+([\w.]+)\s*;", RegexOptions.Multiline).Groups[1].Value;

    [Fact]
    public void Every_script_lives_in_a_known_module()
    {
        var stray = Files("*.cs").Select(Rel).Where(r => !Roots.Any(root => r.StartsWith(root + "/"))).ToList();
        Assert.True(stray.Count == 0, "scripts outside shared/, frontend/, levels/, dev/: " + string.Join(", ", stray));
    }

    [Fact]
    public void Every_script_declares_the_namespace_of_its_folder()
    {
        var wrong = new List<string>();
        foreach (string file in Files("*.cs"))
        {
            string rel = Rel(file);
            string expected = ExpectedNamespace(rel);
            string actual = Namespace(File.ReadAllText(file));
            if (expected != null && actual != expected) wrong.Add($"{rel}: {actual} (expected {expected})");
        }
        Assert.True(wrong.Count == 0, string.Join("; ", wrong));
    }

    [Fact]
    public void Rules_are_pure_dotnet()
    {
        var impure = Files("*.cs").Where(f => Rel(f).StartsWith("shared/rules/"))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"\busing\s+Godot\b|\bGodot\."))
            .Select(Rel).ToList();
        Assert.True(impure.Count == 0, "Godot used in rules: " + string.Join(", ", impure));
    }

    /// <summary>
    /// ADR-022 (M1.7): every scene change goes through <c>SceneRouter.ChangeScene</c>, which
    /// drains the finalizer queue first. Calling the engine's loaders anywhere else reopens the
    /// race between the garbage collector and the resource cache.
    /// </summary>
    [Fact]
    public void Scene_changes_go_through_the_router_only()
    {
        var violations = new List<string>();
        foreach (string file in Files("*.cs").Where(f => Rel(f) != "shared/core/SceneRouter.cs"))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                string code = lines[i];
                int comment = code.IndexOf("//", StringComparison.Ordinal);
                if (comment >= 0) code = code[..comment];
                if (Regex.IsMatch(code, @"\bChangeSceneTo(File|Packed)\b")) violations.Add($"{Rel(file)}:{i + 1}");
            }
        }
        Assert.True(violations.Count == 0, "use SceneRouter.ChangeScene instead of ChangeSceneToFile/ChangeSceneToPacked: " + string.Join(", ", violations));
    }

    [Fact]
    public void Shared_code_knows_no_screen_no_level_and_no_dev_tool()
    {
        var violations = new List<string>();
        foreach (string file in Files("*.cs").Where(f => Rel(f).StartsWith("shared/")))
        {
            string code = File.ReadAllText(file);
            foreach (string forbidden in new[] { "ThePaleStitch.Frontend", "ThePaleStitch.Levels", "ThePaleStitch.Dev", "res://frontend/", "res://levels/", "res://dev/" })
                if (code.Contains(forbidden)) violations.Add($"{Rel(file)} → {forbidden}");
        }
        Assert.True(violations.Count == 0, string.Join("; ", violations));
    }

    [Fact]
    public void Shared_scenes_and_resources_reference_only_shared_files()
    {
        var violations = new List<string>();
        foreach (string file in Files("*.tscn").Concat(Files("*.tres")).Where(f => Rel(f).StartsWith("shared/")))
        {
            string text = File.ReadAllText(file);
            foreach (Match m in Regex.Matches(text, @"res://([\w./-]+)"))
                if (!m.Groups[1].Value.StartsWith("shared/")) violations.Add($"{Rel(file)} → {m.Value}");
        }
        Assert.True(violations.Count == 0, string.Join("; ", violations));
    }

    [Fact]
    public void Levels_use_shared_code_but_not_the_frontend_nor_other_levels()
    {
        var violations = new List<string>();
        foreach (string file in Files("*.cs").Concat(Files("*.tscn")).Where(f => Rel(f).StartsWith("levels/")))
        {
            string rel = Rel(file);
            string own = rel.Split('/')[1];
            string text = File.ReadAllText(file);
            if (text.Contains("ThePaleStitch.Frontend") || text.Contains("res://frontend/") || text.Contains("ThePaleStitch.Dev") || text.Contains("res://dev/"))
                violations.Add($"{rel} → frontend or dev");
            foreach (Match m in Regex.Matches(text, @"res://levels/(\w+)/"))
                if (m.Groups[1].Value != own) violations.Add($"{rel} → {m.Value}");
        }
        Assert.True(violations.Count == 0, string.Join("; ", violations));
    }

    /// <summary>Boundaries inside shared/ (CR-010, M1.5): the folder must not use the namespace.</summary>
    [Theory]
    // Actors perceive IPerceivable, never the player (Architecture §13.6).
    [InlineData("shared/actors/", "ThePaleStitch.Player")]
    // The senses are measured on any body, not on the player.
    [InlineData("shared/senses/", "ThePaleStitch.Player")]
    // The level kit talks to ISurfaceWalker: the Player <-> LevelKit cycle is gone.
    [InlineData("shared/level_kit/", "ThePaleStitch.Player")]
    [InlineData("shared/level_kit/", "ThePaleStitch.Actors")]
    // Core holds the numbers of the match (difficulty, D-22) but knows no actor:
    // the actors read Core, never the other way round.
    [InlineData("shared/core/", "ThePaleStitch.Actors")]
    // The checkpoint memory holds strings and integers only (M2.6, ADR-024):
    // Core knows neither the level kit nor the player.
    [InlineData("shared/core/", "ThePaleStitch.LevelKit")]
    [InlineData("shared/core/", "ThePaleStitch.Player")]
    // The HUD listens to GameEvents only.
    [InlineData("shared/ui/", "ThePaleStitch.Player")]
    [InlineData("shared/ui/", "ThePaleStitch.Actors")]
    [InlineData("shared/ui/", "ThePaleStitch.LevelKit")]
    [InlineData("shared/ui/", "ThePaleStitch.Senses")]
    // R5 (Design n. 2): the game never depends on the rendering.
    [InlineData("shared/actors/", "ThePaleStitch.Render")]
    [InlineData("shared/senses/", "ThePaleStitch.Render")]
    [InlineData("shared/rules/", "ThePaleStitch.Render")]
    [InlineData("shared/player/", "ThePaleStitch.Render")]
    [InlineData("shared/level_kit/", "ThePaleStitch.Render")]
    // The sound listens to events and the noise bus; it knows no actor, player or HUD (M2.10).
    [InlineData("shared/audio/", "ThePaleStitch.Actors")]
    [InlineData("shared/audio/", "ThePaleStitch.Player")]
    [InlineData("shared/audio/", "ThePaleStitch.UI")]
    public void Shared_modules_keep_their_boundaries(string folder, string forbidden)
    {
        var bad = Files("*.cs").Where(f => Rel(f).StartsWith(folder))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), $@"\b{Regex.Escape(forbidden)}\b"))
            .Select(Rel).ToList();
        Assert.True(bad.Count == 0, $"{folder} uses {forbidden}: " + string.Join(", ", bad));
    }

    /// <summary>
    /// A10, D-07b: the HUD neither shows nor listens to the alert level, the
    /// difficulty or the progression. The guard's level is read from his conduct
    /// and the sign above his head, never from the interface.
    /// </summary>
    [Theory]
    [InlineData("AlertLevel")]
    [InlineData("AlertLevelChanged")]
    [InlineData("DifficultyDef")]
    [InlineData("DifficultyFactors")]
    [InlineData("Difficulty")]
    [InlineData("Progression")]
    public void The_hud_knows_no_alert_level_difficulty_or_progression(string word)
    {
        var bad = Files("*.cs").Concat(Files("*.tscn")).Where(f => Rel(f).StartsWith("shared/ui/"))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), $@"\b{Regex.Escape(word)}\b"))
            .Select(Rel).ToList();
        Assert.True(bad.Count == 0, $"shared/ui/ uses {word}: " + string.Join(", ", bad));
    }

    [Fact]
    public void Actor_parts_take_their_numbers_from_the_archetype()
    {
        // Components and brains have no numeric [Export] of their own (G4, D-17):
        // the numbers of a kind of actor are in shared/actors/archetypes/*.tres.
        var bad = new List<string>();
        foreach (string file in Files("*.cs").Where(f => Rel(f).StartsWith("shared/actors/") && !Rel(f).StartsWith("shared/actors/archetypes/")))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\[Export\][^\n]*\b(float|int|double)\b[^\n]*"))
                bad.Add($"{Rel(file)}: {m.Value.Trim()}");
        Assert.True(bad.Count == 0, string.Join("; ", bad));
    }

    [Fact]
    public void Sources_are_indented_with_spaces()
    {
        // The Godot script editor rewrites a whole file with tabs when it saves:
        // the diff then hides the real change. Rule: 4 spaces (.editorconfig).
        var tabbed = Files("*.cs").Where(f => File.ReadAllLines(f).Any(l => l.StartsWith("\t")))
            .Select(Rel).ToList();
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Repo.Root, "tests"), "*.cs", SearchOption.AllDirectories)
                     .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")))
            if (File.ReadAllLines(file).Any(l => l.StartsWith("\t"))) tabbed.Add(Path.GetRelativePath(Repo.Root, file));
        Assert.True(tabbed.Count == 0, "tab indentation in: " + string.Join(", ", tabbed));
    }

    [Fact]
    public void The_frontend_does_not_depend_on_dev_tools()
    {
        var bad = Files("*.cs").Concat(Files("*.tscn")).Where(f => Rel(f).StartsWith("frontend/"))
            .Where(f => File.ReadAllText(f).Contains("ThePaleStitch.Dev") || File.ReadAllText(f).Contains("res://dev/"))
            .Select(Rel).ToList();
        Assert.True(bad.Count == 0, string.Join(", ", bad));
    }

    /// <summary>
    /// The sound is presentation only (M2.10, A3): the game does not depend on it.
    /// Outside shared/audio/, levels/ (which place the board) and dev/ (scenarios)
    /// no script names ThePaleStitch.Audio, and no scene or resource outside
    /// levels/ and dev/ refers to a file of shared/audio/.
    /// </summary>
    [Fact]
    public void The_game_does_not_depend_on_the_sound()
    {
        static bool Allowed(string rel) => rel.StartsWith("shared/audio/") || rel.StartsWith("levels/") || rel.StartsWith("dev/");
        var bad = Files("*.cs").Where(f => !Allowed(Rel(f)))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"\bThePaleStitch\.Audio\b"))
            .Select(Rel).ToList();
        bad.AddRange(Files("*.tscn").Concat(Files("*.tres")).Where(f => !Allowed(Rel(f)))
            .Where(f => File.ReadAllText(f).Contains("res://shared/audio/"))
            .Select(Rel));
        Assert.True(bad.Count == 0, "the game uses the sound: " + string.Join(", ", bad));
    }

    /// <summary>
    /// No placed player anywhere, in the game or in dev/ (M2.25). It changes its volumes at
    /// every physics step, and when frames are very short the engine frees the old ones while
    /// the audio thread still reads them: the program dies. The board counts the distance itself.
    /// </summary>
    [Fact]
    public void Nobody_uses_a_placed_audio_player()
    {
        var bad = Files("*.cs").Concat(Files("*.tscn")).Concat(Files("*.tres"))
            .Where(f => File.ReadLines(f).Any(l => !l.TrimStart().StartsWith("///") && Regex.IsMatch(l, @"\bAudioStreamPlayer[23]D\b")))
            .Select(Rel).ToList();
        Assert.True(bad.Count == 0, string.Join(", ", bad));
    }

    /// <summary>
    /// The sound only listens (M2.10, A3): shared/audio/ emits no noise, raises no
    /// event of GameEvents, writes no ambient mask, joins no group and does not
    /// advance in the physics step.
    /// </summary>
    [Theory]
    [InlineData(@"\b_PhysicsProcess\b", "a physics step")]
    [InlineData(@"\bNoiseBus\.Emit\s*\(", "a noise")]
    [InlineData(@"\bNoiseBus\.(AmbientMask\s*=[^=]|Reset\s*\()", "a write to the noise bus")]
    [InlineData(@"\bGameEvents\.(Player|Suspicion|AlertLevel|Alarm|Left)\s*\(", "a game event")]
    [InlineData(@"\bAddToGroup\s*\(", "a group")]
    [InlineData(@"\b(StaticBody3D|RigidBody3D|CharacterBody3D|Area3D)\b", "a physics body")]
    public void The_sound_only_listens(string pattern, string what)
    {
        var bad = Files("*.cs").Where(f => Rel(f).StartsWith("shared/audio/"))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), pattern))
            .Select(Rel).ToList();
        Assert.True(bad.Count == 0, $"shared/audio/ makes {what}: " + string.Join(", ", bad));
    }
}

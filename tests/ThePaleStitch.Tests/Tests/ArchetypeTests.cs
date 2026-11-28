using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// The archetypes are data (CR-031, D-17, guardrail G4): their numbers live in
/// the .tres files and nowhere else. These tests are the official table of the
/// watchman's numbers documented in the Technical Guide §22: changing one is a
/// gameplay change, and the golden runs must be regenerated with it (D-21).
/// </summary>
public class ArchetypeTests
{
    private static string Folder => Path.Combine(Repo.Project, "shared", "actors", "archetypes");

    private static Dictionary<string, string> Resource(string file) =>
        GodotFiles.Section(File.ReadAllText(Path.Combine(Folder, file)), "resource")
            .ToDictionary(kv => kv.Key.Trim(), kv => kv.Value.Trim());

    private static double Number(Dictionary<string, string> values, string key)
    {
        Assert.True(values.ContainsKey(key), $"missing {key}");
        return double.Parse(values[key], CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData("ViewRange", 20.0)]
    [InlineData("ViewHalfAngleDegrees", 38.0)]
    [InlineData("RecognizeRange", 10.0)]
    [InlineData("PeripheralRange", 6.0)]
    [InlineData("PeripheralHalfAngleDegrees", 90.0)]
    [InlineData("MovementCatchesEye", 0.6)]
    [InlineData("BumpDistance", 1.3)]
    public void Watch_senses_are_the_documented_ones(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("watch_senses.tres"), key));

    [Theory]
    [InlineData("VisionGain", 1.6)]
    [InlineData("PresenceGain", 0.8)]
    [InlineData("PeripheralSuspicion", 0.3)]
    [InlineData("Forget", 0.22)]
    [InlineData("UneasyAt", 0.25)]
    [InlineData("InvestigateAt", 0.4)]
    public void Watch_awareness_is_the_documented_one(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("watch_awareness.tres"), key));

    [Theory]
    [InlineData("ReactionTime", 0.6)]
    [InlineData("SnapTurnSpeed", 9.0)]
    [InlineData("LookHold", 1.5)]
    [InlineData("HearingHoldScale", 0.5)]
    [InlineData("GlanceMean", 10.0)]
    [InlineData("GlanceHold", 1.2)]
    public void Watch_gaze_is_the_documented_one(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("watch_gaze.tres"), key));

    [Theory]
    [InlineData("PatrolSpeed", 1.5)]
    [InlineData("InvestigateSpeed", 2.4)]
    [InlineData("WaitAtPoint", 1.5)]
    [InlineData("LookAroundTime", 3.5)]
    [InlineData("SearchAt", 0.5)]
    [InlineData("SearchRadius", 12.0)]
    [InlineData("SearchPointsMax", 3.0)]
    [InlineData("SearchSweep", 2.0)]
    [InlineData("SearchForgetRate", 0.3)]
    [InlineData("TurnSmoothing", 6.0)]
    [InlineData("RetargetDistance", 0.0)]
    [InlineData("LanternRaise", 0.35)]
    [InlineData("LanternSmoothing", 14.0)]
    public void Watchman_conduct_is_the_documented_one(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("watchman.tres"), key));

    [Fact]
    public void The_watchman_gathers_the_watch_profiles()
    {
        string text = File.ReadAllText(Path.Combine(Folder, "watchman.tres"));
        foreach (string profile in new[] { "watch_senses.tres", "watch_awareness.tres", "watch_gaze.tres" })
            Assert.True(text.Contains($"res://shared/actors/archetypes/{profile}"), $"watchman.tres does not use {profile}");
    }

    [Fact]
    public void The_watchman_scene_uses_the_watchman_archetype()
    {
        string scene = File.ReadAllText(Path.Combine(Repo.Project, "shared", "actors", "Watchman.tscn"));
        Assert.True(scene.Contains("res://shared/actors/archetypes/watchman.tres"), "Watchman.tscn has no archetype");
        Assert.True(GodotFiles.Node(scene, "Watchman").ContainsKey("Archetype"), "the root has no Archetype");
    }

    [Fact]
    public void Archetype_resources_hold_no_numbers_in_code()
    {
        // A number in the C# of a resource would be a second source (G4): the
        // editor drops values equal to the script default when it saves.
        var defaults = new List<string>();
        foreach (string file in Directory.EnumerateFiles(Folder, "*.cs"))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\[Export\][^\n]*\{ get; set; \}\s*=\s*[^;]+;"))
                defaults.Add($"{Path.GetFileName(file)}: {m.Value.Trim()}");
        Assert.True(defaults.Count == 0, string.Join("; ", defaults));
    }
}

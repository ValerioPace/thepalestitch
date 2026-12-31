using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// The difficulty profiles are data (D-22, guardrail G4): their factors live in
/// shared/core/difficulty/*.tres and nowhere else. These tests are the official
/// table of ORDINE M1.6 §4.3.1, documented in the Technical Guide §22.8:
/// changing a factor is a gameplay change, and the golden runs must be
/// regenerated with it (D-21).
/// </summary>
public class DifficultyTests
{
    private static string Folder => Path.Combine(Repo.Project, "shared", "core", "difficulty");

    /// <summary>The fourteen factors of §4.3.1, in the order of the table, the scripted moments of M2.5, the roofs of M2.14, the channel of M2.16 and the sleeper of M2.8.</summary>
    private static readonly string[] Factors =
    {
        "ReactionTimeScale", "SuspicionGainScale", "ForgetScale",
        "AlertGraceScale", "AlertTimeRateScale", "EventUnrestScale", "EventFadeScale", "TimeUnrestCap", "LevelEffectScale",
        "ExtraStopsPerPoint", "ExtraStopRadiusScale", "SearchPointsScale", "HidingGlanceScale", "SweepScale",
        "ScriptedGraceScale", "HeldWorkScale",
        "ArrowReloadScale", "ArrowDamageScale", "PursuitDelayScale",
        "DescentDelayScale",
        "SleeperExtraNoises",
    };

    private static Dictionary<string, string> Resource(string file) =>
        GodotFiles.Section(File.ReadAllText(Path.Combine(Folder, file)), "resource")
            .ToDictionary(kv => kv.Key.Trim(), kv => kv.Value.Trim());

    private static double Number(Dictionary<string, string> values, string key, double expected)
    {
        // The editor drops an integer equal to its default (0) when it saves.
        if (!values.ContainsKey(key) && expected == 0.0) return 0.0;
        Assert.True(values.ContainsKey(key), $"missing {key}");
        return double.Parse(values[key], CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData("ReactionTimeScale", 1.6, 1.2)]
    [InlineData("SuspicionGainScale", 0.7, 0.9)]
    [InlineData("ForgetScale", 1.5, 1.15)]
    [InlineData("AlertGraceScale", 2.0, 1.25)]
    [InlineData("AlertTimeRateScale", 0.5, 0.8)]
    [InlineData("EventUnrestScale", 0.6, 0.85)]
    [InlineData("EventFadeScale", 2.0, 1.25)]
    [InlineData("TimeUnrestCap", 1.0, 2.0)]
    [InlineData("LevelEffectScale", 0.4, 0.8)]
    [InlineData("ExtraStopsPerPoint", 0.0, 1.0)]
    [InlineData("ExtraStopRadiusScale", 0.75, 1.0)]
    [InlineData("SearchPointsScale", 0.67, 1.0)]
    [InlineData("HidingGlanceScale", 0.6, 0.9)]
    [InlineData("SweepScale", 0.8, 1.0)]
    [InlineData("ScriptedGraceScale", 1.5, 1.5)]
    [InlineData("HeldWorkScale", 1.2, 1.2)]
    [InlineData("ArrowReloadScale", 1.4, 1.4)]
    [InlineData("ArrowDamageScale", 0.666667, 0.666667)]
    [InlineData("PursuitDelayScale", 1.333333, 1.333333)]
    [InlineData("DescentDelayScale", 1.5, 1.5)]
    [InlineData("SleeperExtraNoises", 1.0, 1.0)]
    public void Novice_is_the_documented_one(string factor, double start, double end) =>
        AssertFactor("difficulty_novice.tres", factor, start, end);

    [Theory]
    [InlineData("ReactionTimeScale", 1.3, 1.0)]
    [InlineData("SuspicionGainScale", 0.85, 1.0)]
    [InlineData("ForgetScale", 1.25, 1.0)]
    [InlineData("AlertGraceScale", 1.5, 1.0)]
    [InlineData("AlertTimeRateScale", 0.67, 1.0)]
    [InlineData("EventUnrestScale", 0.8, 1.0)]
    [InlineData("EventFadeScale", 1.5, 1.0)]
    [InlineData("TimeUnrestCap", 2.0, 3.0)]
    [InlineData("LevelEffectScale", 0.6, 1.0)]
    [InlineData("ExtraStopsPerPoint", 1.0, 1.0)]
    [InlineData("ExtraStopRadiusScale", 1.0, 1.0)]
    [InlineData("SearchPointsScale", 1.0, 1.33)]
    [InlineData("HidingGlanceScale", 0.8, 1.0)]
    [InlineData("SweepScale", 0.9, 1.0)]
    [InlineData("ScriptedGraceScale", 1.0, 1.0)]
    [InlineData("HeldWorkScale", 1.0, 1.0)]
    [InlineData("ArrowReloadScale", 1.0, 1.0)]
    [InlineData("ArrowDamageScale", 1.0, 1.0)]
    [InlineData("PursuitDelayScale", 1.0, 1.0)]
    [InlineData("DescentDelayScale", 1.0, 1.0)]
    [InlineData("SleeperExtraNoises", 0.0, 0.0)]
    public void Normal_is_the_documented_one(string factor, double start, double end) =>
        AssertFactor("difficulty_normal.tres", factor, start, end);

    [Theory]
    [InlineData("ReactionTimeScale", 1.0, 0.8)]
    [InlineData("SuspicionGainScale", 1.0, 1.15)]
    [InlineData("ForgetScale", 1.0, 0.85)]
    [InlineData("AlertGraceScale", 1.0, 0.75)]
    [InlineData("AlertTimeRateScale", 1.0, 1.33)]
    [InlineData("EventUnrestScale", 1.0, 1.2)]
    [InlineData("EventFadeScale", 1.0, 0.75)]
    [InlineData("TimeUnrestCap", 3.0, 3.0)]
    [InlineData("LevelEffectScale", 1.0, 1.2)]
    [InlineData("ExtraStopsPerPoint", 1.0, 2.0)]
    [InlineData("ExtraStopRadiusScale", 1.0, 1.5)]
    [InlineData("SearchPointsScale", 1.33, 1.67)]
    [InlineData("HidingGlanceScale", 1.0, 1.4)]
    [InlineData("SweepScale", 1.0, 1.25)]
    [InlineData("ScriptedGraceScale", 1.0, 1.0)]
    [InlineData("HeldWorkScale", 0.8, 0.8)]
    [InlineData("ArrowReloadScale", 1.0, 1.0)]
    [InlineData("ArrowDamageScale", 1.0, 1.0)]
    [InlineData("PursuitDelayScale", 1.0, 1.0)]
    [InlineData("DescentDelayScale", 0.75, 0.75)]
    [InlineData("SleeperExtraNoises", 0.0, 0.0)]
    public void Hard_is_the_documented_one(string factor, double start, double end) =>
        AssertFactor("difficulty_hard.tres", factor, start, end);

    private static void AssertFactor(string file, string factor, double start, double end)
    {
        Dictionary<string, string> values = Resource(file);
        Assert.Equal(start, Number(values, factor + "Start", start));
        Assert.Equal(end, Number(values, factor + "End", end));
    }

    [Fact]
    public void At_normal_the_end_of_the_game_is_the_base_of_the_archetypes()
    {
        // ORDINE M1.6 §4.3.1: the base values are normal at the end of the game.
        Dictionary<string, string> normal = Resource("difficulty_normal.tres");
        foreach (string factor in Factors.Where(f => f is not ("TimeUnrestCap" or "ExtraStopsPerPoint" or "SearchPointsScale" or "SleeperExtraNoises")))
            Assert.True(Number(normal, factor + "End", 1.0) == 1.0, $"{factor}End is not 1 at normal");
    }

    [Fact]
    public void The_definition_has_a_start_and_an_end_for_every_factor_and_no_more()
    {
        string code = File.ReadAllText(Path.Combine(Folder, "DifficultyDef.cs"));
        var exported = Regex.Matches(code, @"\[Export\]\s+public\s+\w+\s+(\w+)\s*\{").Select(m => m.Groups[1].Value).ToHashSet();
        var expected = Factors.SelectMany(f => new[] { f + "Start", f + "End" }).ToHashSet();
        Assert.True(exported.SetEquals(expected),
            "missing: " + string.Join(", ", expected.Except(exported)) + "; extra: " + string.Join(", ", exported.Except(expected)));
    }

    [Fact]
    public void Every_profile_writes_every_factor()
    {
        foreach (string file in new[] { "difficulty_novice.tres", "difficulty_normal.tres", "difficulty_hard.tres" })
        {
            Dictionary<string, string> values = Resource(file);
            var expected = Factors.SelectMany(f => new[] { f + "Start", f + "End" }).ToHashSet();
            // An integer 0 may be dropped by the editor; every float must be written.
            var missing = expected.Where(k => !values.ContainsKey(k) && !k.StartsWith("ExtraStopsPerPoint") && !k.StartsWith("SleeperExtraNoises")).ToList();
            var extra = values.Keys.Where(k => k != "script" && !expected.Contains(k)).ToList();
            Assert.True(missing.Count == 0, $"{file}: missing " + string.Join(", ", missing));
            Assert.True(extra.Count == 0, $"{file}: unexpected " + string.Join(", ", extra));
        }
    }

    [Fact]
    public void Difficulty_resources_hold_no_numbers_in_code()
    {
        // As for the archetypes (G4): a default in the C# would be a second source.
        string code = File.ReadAllText(Path.Combine(Folder, "DifficultyDef.cs"));
        var defaults = Regex.Matches(code, @"\[Export\][^\n]*\{ get; set; \}\s*=\s*[^;]+;").Select(m => m.Value.Trim()).ToList();
        Assert.True(defaults.Count == 0, string.Join("; ", defaults));
    }

    [Fact]
    public void Game_state_starts_at_normal()
    {
        string code = File.ReadAllText(Path.Combine(Repo.Project, "shared", "core", "GameState.cs"));
        Assert.Contains("SetDifficulty(GD.Load<DifficultyDef>(DifficultyDef.NormalPath))", code);
        Assert.Contains("\"res://shared/core/difficulty/difficulty_normal.tres\"", File.ReadAllText(Path.Combine(Folder, "DifficultyDef.cs")));
        Assert.True(File.Exists(Path.Combine(Folder, "difficulty_normal.tres")), "difficulty_normal.tres missing");
    }
}

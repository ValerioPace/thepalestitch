using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// The numbers of the player's jump and breath are data (G4, M2.7): they live
/// in shared/player/jump.tres and stamina.tres, referenced by Player.tscn, and
/// they are the table of ORDINE M2.7 §4.2. Changing one is a gameplay change.
/// </summary>
public class PlayerDataTests
{
    private static string Folder => Path.Combine(Repo.Project, "shared", "player");

    private static Dictionary<string, string> Resource(string file) =>
        GodotFiles.Section(File.ReadAllText(Path.Combine(Folder, file)), "resource")
            .ToDictionary(kv => kv.Key.Trim(), kv => kv.Value.Trim());

    private static double Number(string file, string key)
    {
        var values = Resource(file);
        Assert.True(values.ContainsKey(key), $"{file}: missing {key}");
        return double.Parse(values[key], CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData("Push", 4.2)]
    [InlineData("CoyoteSeconds", 0.12)]
    [InlineData("BufferSeconds", 0.12)]
    [InlineData("LandingNoise", 6.0)]
    public void The_jump_is_the_ordered_one(string key, double expected) =>
        Assert.Equal(expected, Number("jump.tres", key), 4);

    [Theory]
    [InlineData("BaseMax", 85.0)]
    [InlineData("MaxPerSinew", 5.0)]
    [InlineData("RunCostPerSecond", 14.0)]
    [InlineData("JumpCost", 8.0)]
    [InlineData("WalkGainPerSecond", 5.0)]
    [InlineData("RestGainPerSecond", 14.0)]
    [InlineData("RecoverAt", 30.0)]
    public void The_breath_is_the_ordered_one(string key, double expected) =>
        Assert.Equal(expected, Number("stamina.tres", key), 4);

    /// <summary>The table of revision 2 of ORDINE M2.7 (D-54), with the roof rat's breath of M2.18 (D-59; 5 a jump: decision of the PM after the bench): slip, plank hold, landing noise, second wind, breath of a jump, breath a second at rest on the roofs.</summary>
    [Theory]
    [InlineData("roofrat", 0.75, 1.0, 0.6, 0.0, 5.0, 18.0)]
    [InlineData("cutpurse", 1.0, 1.2, 0.85, 0.0, 8.0, 14.0)]
    [InlineData("garrotter", 1.0, 1.0, 1.0, 0.0, 8.0, 14.0)]
    [InlineData("poisoner", 1.0, 1.0, 1.0, 40.0, 8.0, 14.0)]
    public void Each_trade_feels_the_roofs_as_ordered(string trade, double slip, double hold, double landing, double secondWind, double jump, double rest)
    {
        string text = File.ReadAllText(Path.Combine(Folder, "trade_traits.tres"));
        Assert.Equal(slip, TableValue(text, "SlipScale", trade), 4);
        Assert.Equal(hold, TableValue(text, "PlankHoldScale", trade), 4);
        Assert.Equal(landing, TableValue(text, "LandingNoiseScale", trade), 4);
        Assert.Equal(secondWind, TableValue(text, "SecondWind", trade), 4);
        Assert.Equal(jump, Number("stamina.tres", "JumpCost") * TableValue(text, "JumpCostScale", trade), 4);
        Assert.Equal(rest, Number("stamina.tres", "RestGainPerSecond") * TableValue(text, "RoofRestScale", trade), 3);
    }

    [Fact]
    public void Every_trade_of_the_catalog_is_in_every_table()
    {
        string catalog = File.ReadAllText(Path.Combine(Repo.Project, "shared", "character", "CharacterCatalog.cs"));
        var trades = Regex.Matches(catalog, @"new\(""(\w+)"",\s+new\[\]").Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(4, trades.Count);
        string text = File.ReadAllText(Path.Combine(Folder, "trade_traits.tres"));
        foreach (string table in new[] { "SlipScale", "PlankHoldScale", "LandingNoiseScale", "SecondWind", "StaggerScale", "JumpCostScale", "RoofRestScale" })
            foreach (string trade in trades)
                TableValue(text, table, trade);
    }

    /// <summary>The value of <paramref name="trade"/> in the dictionary <paramref name="table"/> of a .tres.</summary>
    private static double TableValue(string tres, string table, string trade)
    {
        Match block = Regex.Match(tres, $@"(?m)^{table} = \{{([^}}]*)\}}");
        Assert.True(block.Success, $"trade_traits.tres: no table {table}");
        Match entry = Regex.Match(block.Groups[1].Value, $@"""{trade}"":\s*([-\d.]+)");
        Assert.True(entry.Success, $"trade_traits.tres: {table} has no {trade}");
        return double.Parse(entry.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData("jump.tres")]
    [InlineData("stamina.tres")]
    [InlineData("trade_traits.tres")]
    public void The_player_scene_uses_the_data(string file)
    {
        string scene = File.ReadAllText(Path.Combine(Folder, "Player.tscn"));
        Assert.Contains($"path=\"res://shared/player/{file}\"", scene);
    }

    [Fact]
    public void The_data_classes_have_no_defaults_and_stay_resident()
    {
        foreach (string file in new[] { "JumpDef.cs", "StaminaDef.cs", "TradeTraitsDef.cs" })
        {
            string code = File.ReadAllText(Path.Combine(Folder, file));
            Assert.True(!Regex.IsMatch(code, @"\[Export\][^\n]*=\s*[-\d]"), $"{file} has a default number (G4)");
            Assert.Contains("ResidentResources.Keep(this)", code);
        }
    }

    [Fact]
    public void The_jump_is_off_by_default()
    {
        string code = File.ReadAllText(Path.Combine(Folder, "PlayerController.cs"));
        Assert.Contains("public bool JumpEnabled { get; set; }", code);
        string scene = File.ReadAllText(Path.Combine(Folder, "Player.tscn"));
        Assert.False(scene.Contains("JumpEnabled"), "Player.tscn turns the jump on: only the level may");
    }
}

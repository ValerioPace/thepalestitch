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

    /// <summary>The table of revision 2 of ORDINE M2.7 (D-54), with the roof rat's breath of M2.18 (D-59; 5 a jump: decision of the PM after the bench), and his slip of M2.25 (0.62: with the faster tiles he keeps the advantage he had at 0.75): slip, plank hold, landing noise, second wind, breath of a jump, breath a second at rest on the roofs.</summary>
    [Theory]
    [InlineData("roofrat", 0.62, 1.0, 0.6, 0.0, 5.0, 18.0)]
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
        foreach (string table in new[] { "SlipScale", "PlankHoldScale", "LandingNoiseScale", "SecondWind", "StaggerScale", "JumpCostScale", "RoofRestScale", "GreaseHoldScale", "DescentTimeScale", "DrainWorkScale", "StaffRecoverScale", "StepCostScale", "ManBlowWeight", "OpenBlowWeight", "BiteScale" })
            foreach (string trade in trades)
                TableValue(text, table, trade);
    }

    [Theory]   // ORDINE M2.15 §4: 0.5 s for the grease, 4.7 s for the gutter, 3 s for the drain
    [InlineData("cutpurse", 0.0, 4.65, 3.0)]
    [InlineData("poisoner", 0.5, 4.2, 3.0)]
    [InlineData("garrotter", 0.5, 4.65, 2.0)]
    [InlineData("roofrat", 0.5, 4.65, 3.0)]
    public void The_last_stretch_has_a_moment_for_every_trade_but_the_roof_rat(string trade, double grease, double descent, double drain)
    {
        string text = File.ReadAllText(Path.Combine(Folder, "trade_traits.tres"));
        Assert.Equal(grease, 0.5 * TableValue(text, "GreaseHoldScale", trade), 3);
        Assert.Equal(descent, 4.98 / 1.07 * TableValue(text, "DescentTimeScale", trade), 1);
        Assert.Equal(drain, 3.0 * TableValue(text, "DrainWorkScale", trade), 3);
    }

    [Theory]   // ORDINE M2.20 §2, D-63: seconds open after a blow, breath of a step, well placed blows a man (three plain ones for all), a bite
    [InlineData("cutpurse", 0.3375, 8.0, 3, 12.0)]
    [InlineData("garrotter", 0.45, 8.0, 2, 12.0)]
    [InlineData("poisoner", 0.45, 8.0, 3, 8.4)]
    [InlineData("roofrat", 0.45, 4.0, 3, 12.0)]
    public void Each_trade_has_a_moment_in_the_fight(string trade, double open, double step, int blows, double bite)
    {
        string text = File.ReadAllText(Path.Combine(Folder, "trade_traits.tres"));
        Assert.Equal(open, Number("staff.tres", "RecoverSeconds") * TableValue(text, "StaffRecoverScale", trade), 4);
        Assert.Equal(step, Number("staff.tres", "StepCost") * TableValue(text, "StepCostScale", trade), 4);
        Assert.Equal(blows, (int)System.Math.Ceiling(3.0 / TableValue(text, "OpenBlowWeight", trade)));
        Assert.Equal(1.0, TableValue(text, "ManBlowWeight", trade), 4);
        Assert.Equal(bite, Number("../level_kit/rats/rat.tres", "BiteDamage") * TableValue(text, "BiteScale", trade), 4);
    }

    [Theory]   // ORDINE M2.20 §2: what the order fixes and the bench did not move
    [InlineData("staff.tres", "StrikeSeconds", 0.35)]
    [InlineData("staff.tres", "RecoverSeconds", 0.45)]
    [InlineData("staff.tres", "Reach", 1.6)]
    [InlineData("staff.tres", "ArcDegrees", 100.0)]
    [InlineData("staff.tres", "StrikeCost", 10.0)]
    [InlineData("staff.tres", "WindedScale", 1.5)]
    [InlineData("staff.tres", "StepMetres", 1.8)]
    [InlineData("staff.tres", "StepSeconds", 0.25)]
    [InlineData("staff.tres", "SwingNoise", 6.0)]
    [InlineData("staff.tres", "HitNoise", 8.0)]
    [InlineData("staff.tres", "MenPerStaff", 2.0)]
    [InlineData("../level_kit/rats/rat.tres", "RunSpeed", 3.8)]
    [InlineData("../level_kit/rats/rat.tres", "LeashMetres", 14.0)]
    [InlineData("../level_kit/rats/rat.tres", "WarnSeconds", 0.4)]
    [InlineData("../level_kit/rats/rat.tres", "LeapMetres", 1.5)]
    [InlineData("../level_kit/rats/rat.tres", "BiteDamage", 12.0)]
    [InlineData("../level_kit/rats/rat.tres", "PauseSeconds", 1.0)]
    [InlineData("../level_kit/melee/ring.tres", "MostAttackers", 2.0)]
    [InlineData("../level_kit/melee/swordsman.tres", "WalkSpeed", 2.6)]
    [InlineData("../level_kit/melee/swordsman.tres", "RunSpeed", 4.6)]
    [InlineData("../level_kit/melee/swordsman.tres", "Blows", 3.0)]
    [InlineData("../level_kit/melee/swordsman.tres", "ShakeSeconds", 4.0)]
    [InlineData("../level_kit/melee/swordsman.tres", "QuickWarn", 0.5)]
    [InlineData("../level_kit/melee/swordsman.tres", "QuickDamage", 60.0)]
    [InlineData("../level_kit/melee/swordsman.tres", "ChargedDamage", 100.0)]
    [InlineData("../level_kit/melee/swordsman.tres", "ChargedEvery", 3.0)]
    public void The_fight_is_the_ordered_one(string file, string key, double expected) => Assert.Equal(expected, Number(file, key), 4);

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
    [InlineData("staff.tres")]
    public void The_player_scene_uses_the_data(string file)
    {
        string scene = File.ReadAllText(Path.Combine(Folder, "Player.tscn"));
        Assert.Contains($"path=\"res://shared/player/{file}\"", scene);
    }

    [Fact]
    public void The_data_classes_have_no_defaults_and_stay_resident()
    {
        foreach (string file in new[] { "JumpDef.cs", "StaminaDef.cs", "TradeTraitsDef.cs", "StaffDef.cs" })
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

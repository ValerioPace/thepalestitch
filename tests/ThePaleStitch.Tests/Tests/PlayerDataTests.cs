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

    [Theory]
    [InlineData("jump.tres")]
    [InlineData("stamina.tres")]
    public void The_player_scene_uses_the_data(string file)
    {
        string scene = File.ReadAllText(Path.Combine(Folder, "Player.tscn"));
        Assert.Contains($"path=\"res://shared/player/{file}\"", scene);
    }

    [Fact]
    public void The_data_classes_have_no_defaults_and_stay_resident()
    {
        foreach (string file in new[] { "JumpDef.cs", "StaminaDef.cs" })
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

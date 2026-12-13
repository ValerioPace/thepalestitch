using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// M2.4, A3 (rilievo C-1, ADR-023): the cycle of an attempt lives only in
/// <c>LevelAttempt</c>. The level scripts that use it neither pick the seed nor
/// reset the noise bus, bake the navigation, listen to the alarm or restart the
/// scene; and in their scenes the <c>Attempt</c> node is the first child of the
/// root, so its _EnterTree runs before any actor's.
/// </summary>
public class LevelAttemptContractTests
{
    private static readonly string[] Users =
    {
        "levels/prologue/PrologueLevel.cs",
        "dev/GroupYard.cs",
    };

    private static readonly string[] Scenes =
    {
        "levels/prologue/thepalestitch_prologue.tscn",
        "dev/scenes/GroupYard.tscn",
    };

    [Theory]
    [InlineData("RunSeed.Begin")]
    [InlineData("NoiseBus.Reset")]
    [InlineData("BakeNavigationMesh")]
    [InlineData("Restart(")]
    [InlineData("AlarmRaised")]
    public void Level_scripts_leave_the_attempt_to_LevelAttempt(string call)
    {
        var bad = Users.Where(f => File.ReadAllText(Path.Combine(Repo.Project, f)).Contains(call)).ToList();
        Assert.True(bad.Count == 0, $"{call} in: " + string.Join(", ", bad));
    }

    [Fact]
    public void Only_LevelAttempt_begins_a_seed_in_the_kit_and_the_levels()
    {
        var bad = Directory.EnumerateFiles(Path.Combine(Repo.Project, "shared", "level_kit"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(Repo.Project, "levels"), "*.cs", SearchOption.AllDirectories))
            .Where(f => Path.GetFileName(f) != "LevelAttempt.cs" && File.ReadAllText(f).Contains("RunSeed.Begin"))
            .Select(f => Path.GetRelativePath(Repo.Project, f)).ToList();
        Assert.True(bad.Count == 0, "RunSeed.Begin outside LevelAttempt: " + string.Join(", ", bad));
    }

    [Fact]
    public void The_attempt_is_the_first_child_of_the_root()
    {
        foreach (string scene in Scenes)
        {
            string text = File.ReadAllText(Path.Combine(Repo.Project, scene));
            var children = Regex.Matches(text, @"^\[node name=""(\w+)""[^\]]*parent=""\.""", RegexOptions.Multiline);
            Assert.True(children.Count > 0 && children[0].Groups[1].Value == "Attempt", $"{scene}: first child is {(children.Count > 0 ? children[0].Groups[1].Value : "none")}");
            Assert.True(text.Contains("path=\"res://shared/level_kit/LevelAttempt.cs\""), $"{scene}: no LevelAttempt script");
        }
    }
}

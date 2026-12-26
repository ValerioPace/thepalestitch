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

    // M2.7: Fail, RestartFade and LeaveTo.

    private static string Attempt => File.ReadAllText(Path.Combine(Repo.Project, "shared", "level_kit", "LevelAttempt.cs"));

    /// <summary>The body of the member that starts with <paramref name="signature"/>, up to the next member's doc comment.</summary>
    private static string Body(string source, string signature)
    {
        int start = source.IndexOf(signature, System.StringComparison.Ordinal);
        Assert.True(start >= 0, $"no '{signature}' in LevelAttempt.cs");
        int end = source.IndexOf("/// <summary>", start, System.StringComparison.Ordinal);
        return end < 0 ? source.Substring(start) : source.Substring(start, end - start);
    }

    [Fact]
    public void A_fail_ends_the_attempt_as_an_alarm_does_with_no_actor()
    {
        string source = Attempt;
        Assert.Contains("public void Fail() => Lose(null);", source);
        Assert.Contains("private void OnAlarm(Node actor) => Lose(actor);", source);
        string lose = Body(source, "private void Lose(Node actor)");
        Assert.Contains("if (Over) return;", lose);
        Assert.Contains("Caught?.Invoke(actor);", lose);
        Assert.Contains("Restart(RestartFade)", lose);
    }

    [Fact]
    public void The_restart_fade_defaults_to_the_fade_of_the_router()
    {
        var router = Regex.Match(File.ReadAllText(Path.Combine(Repo.Project, "shared", "core", "SceneRouter.cs")),
            @"public void Restart\(float fadeSeconds = ([0-9.]+)f\)");
        var attempt = Regex.Match(Attempt, @"\[Export\] public float RestartFade = ([0-9.]+)f;");
        Assert.True(router.Success && attempt.Success, "Restart(float fadeSeconds = ...) or RestartFade not found");
        Assert.Equal(router.Groups[1].Value, attempt.Groups[1].Value);
    }

    [Fact]
    public void Leaving_for_another_scene_keeps_the_save_and_goes_through_the_router()
    {
        string leave = Body(Attempt, "public bool LeaveTo(string scenePath, string sectionId, float fadeSeconds)");
        Assert.False(leave.Contains("SaveStore"), "LeaveTo must not touch the save: the next scene overwrites it");
        Assert.Contains("Over = true;", leave);
        Assert.Contains("RequestedSection = ", leave);
        Assert.Contains("GoTo(scenePath, fadeSeconds)", leave);
        Assert.Contains("SaveStore.LevelFinished", Body(Attempt, "public void End()"));
    }
}

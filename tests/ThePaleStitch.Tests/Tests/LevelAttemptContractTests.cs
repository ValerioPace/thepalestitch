using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.LevelKit;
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
        "levels/prologue/RooftopsLevel.cs",
        "levels/prologue/RiversideLevel.cs",
        "levels/prologue/CellLevel.cs",
        "dev/GroupYard.cs",
    };

    private static readonly string[] Scenes =
    {
        "levels/prologue/thepalestitch_prologue.tscn",
        "levels/prologue/rooftops.tscn",
        "levels/prologue/riverside.tscn",
        "levels/prologue/cell.tscn",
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

    // M2.7, revision 1.2: a request left by LeaveTo holds for its scene only.

    private const string Prologue = "res://levels/prologue/thepalestitch_prologue.tscn";
    private const string Roofs = "res://levels/prologue/rooftops.tscn";
    private const string Yard = "res://dev/scenes/GroupYard.tscn";

    [Fact]
    public void A_request_for_the_scene_that_loads_is_its_start()
    {
        Assert.Equal("roofs", SectionRules.StartSection("roofs", Roofs, Roofs, null));
        // The request wins over a checkpoint the new scene might hold.
        Assert.Equal("roofs", SectionRules.StartSection("roofs", Roofs, Roofs, "other"));
    }

    [Fact]
    public void A_request_with_no_scene_holds_for_any_scene_as_before()
    {
        // Scenarios and benches set RequestedSection alone.
        Assert.Equal("house", SectionRules.StartSection("house", null, Prologue, null));
        Assert.Equal("house", SectionRules.StartSection("house", "", Prologue, "trap"));
    }

    [Fact]
    public void With_no_request_the_held_checkpoint_or_the_start()
    {
        Assert.Equal("trap", SectionRules.StartSection(null, null, Prologue, "trap"));
        Assert.Equal("trap", SectionRules.StartSection("", Roofs, Prologue, "trap"));
        Assert.Equal("", SectionRules.StartSection(null, null, Prologue, null));
    }

    [Fact]
    public void Leaving_for_the_roofs_then_going_home_starts_another_level_from_its_start()
    {
        // LeaveTo asked for "roofs" of the roofs; during the fade the player went
        // to the menu, which forgets the prologue's checkpoint (SceneChanging).
        // The next level loaded is the prologue, or a yard: neither takes "roofs"
        // (no "no section" error), both start from the beginning.
        Assert.Equal("", SectionRules.StartSection("roofs", Roofs, Prologue, null));
        Assert.Equal("", SectionRules.StartSection("roofs", Roofs, Yard, null));
    }

    [Fact]
    public void The_attempt_asks_the_rule_and_clears_the_request_whatever_it_decides()
    {
        string source = Attempt;
        string enter = Body(source, "public override void _EnterTree()");
        Assert.Contains("SectionRules.StartSection(RequestedSection, RequestedScene, scene, Checkpoints.For(scene))", enter);
        Assert.Contains("RequestedSection = null;", enter);
        // Setting the section alone forgets the scene: the scenarios keep today's meaning.
        string setter = Body(source, "public static string RequestedSection");
        Assert.Contains("RequestedScene = null;", setter);
        string leave = Body(source, "public bool LeaveTo(string scenePath, string sectionId, float fadeSeconds)");
        Assert.True(leave.IndexOf("RequestedSection = ", System.StringComparison.Ordinal) < leave.IndexOf("RequestedScene = scenePath;", System.StringComparison.Ordinal),
            "LeaveTo must set the scene after the section (the section's setter clears the scene)");
    }
}

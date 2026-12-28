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
    [InlineData("VerticalBand", 2.0)]
    [InlineData("HearingScale", 1.0)]
    public void Watch_senses_are_the_documented_ones(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("watch_senses.tres"), key));

    [Theory]
    [InlineData("VisionGain", 1.6)]
    [InlineData("PresenceGain", 0.8)]
    [InlineData("PeripheralSuspicion", 0.3)]
    [InlineData("Forget", 0.22)]
    [InlineData("UneasyAt", 0.25)]
    [InlineData("InvestigateAt", 0.4)]
    // Alert levels, CR-025 (ORDINE M1.6 §4.4): base values, normal at the end of the game.
    [InlineData("AlertGrace", 60.0)]
    [InlineData("AlertTimeRate", 0.0166667)]
    [InlineData("InvestigateUnrest", 0.35)]
    [InlineData("GlimpseUnrest", 0.1)]
    [InlineData("HuntAt", 0.8)]
    [InlineData("EventFade", 0.0083333)]
    public void Watch_awareness_is_the_documented_one(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("watch_awareness.tres"), key));

    /// <summary>The effects of the levels above calm (ORDINE M1.6 §4.4). A 0 may be missing: the editor drops it when it saves.</summary>
    [Theory]
    [InlineData("watch_alert_restless.tres", 1.5, 1.0, 0.0, 1.0)]
    [InlineData("watch_alert_suspicious.tres", 1.5, 1.0, 4.0, 1.15)]
    [InlineData("watch_alert_hunting.tres", 1.0, 1.2, 8.0, 1.3)]
    public void Watch_alert_levels_are_the_documented_ones(string file, double wait, double speed, double bonus, double gain)
    {
        var values = Resource(file);
        Assert.Equal(wait, Number(values, "WaitScale"));
        Assert.Equal(speed, Number(values, "SpeedScale"));
        Assert.Equal(bonus, values.ContainsKey("ViewHalfAngleBonusDegrees") ? Number(values, "ViewHalfAngleBonusDegrees") : 0.0);
        Assert.Equal(gain, Number(values, "VisionGainScale"));
    }

    [Fact]
    public void The_watch_awareness_gathers_the_three_alert_levels()
    {
        string text = File.ReadAllText(Path.Combine(Folder, "watch_awareness.tres"));
        var values = Resource("watch_awareness.tres");
        foreach (var (field, file) in new[] { ("Restless", "watch_alert_restless.tres"), ("Suspicious", "watch_alert_suspicious.tres"), ("Hunting", "watch_alert_hunting.tres") })
        {
            Match ext = Regex.Match(text, $@"\[ext_resource[^\]]*path=""res://shared/actors/archetypes/{Regex.Escape(file)}""[^\]]*id=""([^""]+)""");
            Assert.True(ext.Success, $"watch_awareness.tres does not use {file}");
            Assert.True(values.TryGetValue(field, out string value), $"watch_awareness.tres has no {field}");
            Assert.Equal($"ExtResource(\"{ext.Groups[1].Value}\")", value);
        }
    }

    [Theory]
    [InlineData("ReactionTime", 0.6)]
    [InlineData("SnapTurnSpeed", 9.0)]
    [InlineData("LookHold", 1.5)]
    [InlineData("HearingHoldScale", 0.5)]
    [InlineData("GlanceMean", 10.0)]
    [InlineData("GlanceHold", 1.2)]
    [InlineData("HidingGlanceShare", 0.5)]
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
    [InlineData("ExtraStopRadius", 6.0)]
    [InlineData("StoreyTolerance", 1.5)]
    [InlineData("TurnSmoothing", 6.0)]
    [InlineData("RetargetDistance", 0.5)]
    [InlineData("LanternRaise", 0.35)]
    [InlineData("LanternSmoothing", 14.0)]
    public void Watchman_conduct_is_the_documented_one(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("watchman.tres"), key));

    /// <summary>The duty of an archetype (ORDINE M1.7, S1): 1 = Patrol, 2 = Post; 0 is not a duty and fails the validation.</summary>
    [Fact]
    public void The_watchman_walks_his_round() =>
        Assert.Equal(1.0, Number(Resource("watchman.tres"), "Duty"));

    [Fact]
    public void The_watchman_carries_his_lantern() =>
        Assert.Equal("true", Resource("watchman.tres")["CarriesLantern"]);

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

    // ------------------------------------------------ the sentry (ORDINE M1.7 §4.2, S1)

    /// <summary>Focal cone 24 m and 60° (longer and narrower than the watchman's), periphery ±70° and 5 m.</summary>
    [Theory]
    [InlineData("ViewRange", 24.0)]
    [InlineData("ViewHalfAngleDegrees", 30.0)]
    [InlineData("RecognizeRange", 10.0)]
    [InlineData("PeripheralRange", 5.0)]
    [InlineData("PeripheralHalfAngleDegrees", 70.0)]
    [InlineData("MovementCatchesEye", 0.6)]
    [InlineData("BumpDistance", 1.3)]
    [InlineData("VerticalBand", 2.0)]
    [InlineData("HearingScale", 1.0)]
    public void Sentry_senses_are_the_documented_ones(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("sentry_senses.tres"), key));

    /// <summary>A glance every 7 s on average when calm, 70 % of them at a hiding place.</summary>
    [Theory]
    [InlineData("ReactionTime", 0.6)]
    [InlineData("SnapTurnSpeed", 9.0)]
    [InlineData("LookHold", 1.5)]
    [InlineData("HearingHoldScale", 0.5)]
    [InlineData("GlanceMean", 7.0)]
    [InlineData("GlanceHold", 1.2)]
    [InlineData("HidingGlanceShare", 0.7)]
    public void Sentry_gaze_is_the_documented_one(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("sentry_gaze.tres"), key));

    /// <summary>The watchman's conduct, but at a post (Duty 2), searching within 8 m and without a lantern.</summary>
    [Theory]
    [InlineData("Duty", 2.0)]
    [InlineData("PatrolSpeed", 1.5)]
    [InlineData("InvestigateSpeed", 2.4)]
    [InlineData("WaitAtPoint", 1.5)]
    [InlineData("LookAroundTime", 3.5)]
    [InlineData("SearchAt", 0.5)]
    [InlineData("SearchRadius", 8.0)]
    [InlineData("SearchPointsMax", 3.0)]
    [InlineData("SearchSweep", 2.0)]
    [InlineData("SearchForgetRate", 0.3)]
    [InlineData("ExtraStopRadius", 6.0)]
    [InlineData("StoreyTolerance", 1.5)]
    [InlineData("TurnSmoothing", 6.0)]
    [InlineData("RetargetDistance", 0.5)]
    [InlineData("LanternSmoothing", 14.0)]
    public void Sentry_conduct_is_the_documented_one(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("sentry.tres"), key));

    /// <summary>No lantern, so no raise. A false or a 0 may be missing: the editor drops them when it saves.</summary>
    [Fact]
    public void The_sentry_carries_no_lantern()
    {
        var values = Resource("sentry.tres");
        Assert.Equal("false", values.TryGetValue("CarriesLantern", out string carries) ? carries : "false");
        Assert.Equal(0.0, values.ContainsKey("LanternRaise") ? Number(values, "LanternRaise") : 0.0);
    }

    [Fact]
    public void The_sentry_gathers_its_profiles_and_the_watch_awareness()
    {
        string text = File.ReadAllText(Path.Combine(Folder, "sentry.tres"));
        foreach (string profile in new[] { "sentry_senses.tres", "watch_awareness.tres", "sentry_gaze.tres" })
            Assert.True(text.Contains($"res://shared/actors/archetypes/{profile}"), $"sentry.tres does not use {profile}");
    }

    /// <summary>"Only with data" (ORDINE M1.7, A7): no brain or actor of its own, so no sentry class anywhere in the actors.</summary>
    [Fact]
    public void The_sentry_has_no_class_of_its_own()
    {
        string actors = Path.Combine(Repo.Project, "shared", "actors");
        var classes = new List<string>();
        foreach (string file in Directory.EnumerateFiles(actors, "*.cs", SearchOption.AllDirectories))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\bclass\s+(\w*Sentry\w*)"))
                classes.Add($"{Path.GetFileName(file)}: {m.Groups[1].Value}");
        Assert.True(classes.Count == 0, string.Join("; ", classes));
    }

    // ------------------------------------------------ the alert network (ORDINE M1.7 §4.3, S2)

    /// <summary>Both are of the watch (Faction 1; 0 is not a faction and fails the validation) and shout to 14 m.</summary>
    [Theory]
    [InlineData("watchman.tres")]
    [InlineData("sentry.tres")]
    public void The_watch_shouts_to_its_companions(string file)
    {
        var values = Resource(file);
        Assert.Equal(1.0, Number(values, "Faction"));
        Assert.Equal(14.0, Number(values, "ShoutRadius"));
    }

    // ------------------------------------------------ the maid who sleeps (ORDINE M2.8 §2, §3)

    /// <summary>The eyes of the watchman, ears a fifth sharper: the table of the bed (§2) stands on 1.2.</summary>
    [Theory]
    [InlineData("ViewRange", 20.0)]
    [InlineData("ViewHalfAngleDegrees", 38.0)]
    [InlineData("RecognizeRange", 10.0)]
    [InlineData("PeripheralRange", 6.0)]
    [InlineData("PeripheralHalfAngleDegrees", 90.0)]
    [InlineData("MovementCatchesEye", 0.6)]
    [InlineData("BumpDistance", 1.3)]
    [InlineData("VerticalBand", 2.0)]
    [InlineData("HearingScale", 1.2)]
    public void Sleeper_senses_are_the_documented_ones(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("sleeper_senses.tres"), key));

    [Theory]
    [InlineData("NoisesToWake", 2.0)]
    [InlineData("SettleSeconds", 20.0)]
    [InlineData("SitUpSeconds", 2.0)]
    [InlineData("TouchRadius", 0.8)]
    [InlineData("BodyLength", 1.6)]
    [InlineData("EyesLying", 0.5)]
    [InlineData("EyesSitting", 0.9)]
    [InlineData("EyesStanding", 1.5)]
    [InlineData("ArriveWithin", 1.2)]
    public void Sleeper_sleep_is_the_documented_one(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("sleeper_sleep.tres"), key));

    [Theory]
    [InlineData("InvestigateSpeed", 1.6)]
    [InlineData("LookAroundTime", 4.0)]
    [InlineData("StoreyTolerance", 1.5)]
    [InlineData("TurnSmoothing", 6.0)]
    [InlineData("RetargetDistance", 0.5)]
    public void Sleeper_conduct_is_the_documented_one(string key, double expected) =>
        Assert.Equal(expected, Number(Resource("sleeper.tres"), key));

    /// <summary>Her numbers are her own: a change to the watch does not change her, nor the reverse.</summary>
    [Fact]
    public void The_sleeper_shares_no_profile_with_the_watch()
    {
        string text = File.ReadAllText(Path.Combine(Folder, "sleeper.tres"));
        foreach (string profile in new[] { "sleeper_senses.tres", "sleeper_gaze.tres", "sleeper_sleep.tres" })
            Assert.True(text.Contains($"res://shared/actors/archetypes/{profile}"), $"sleeper.tres does not use {profile}");
        Assert.False(text.Contains("/watch"), "sleeper.tres uses a profile of the watch");
        Assert.False(text.Contains("/sentry"), "sleeper.tres uses a profile of the sentry");
        Assert.False(Resource("sleeper.tres").ContainsKey("Awareness"), "a sleeper has no awareness profile");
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

    /// <summary>
    /// The band of the senses and the storey tolerance (ORDINE M2.9, D-43, S2)
    /// must be positive: the validation of the archetype refuses a 0, which is
    /// what a resource without the field would hold.
    /// </summary>
    [Theory]
    [InlineData("SenseProfile.cs", "VerticalBand")]
    [InlineData("SenseProfile.cs", "HearingScale")]
    [InlineData("ArchetypeDef.cs", "StoreyTolerance")]
    public void The_validation_requires_the_storey_numbers(string file, string field)
    {
        string code = File.ReadAllText(Path.Combine(Folder, file));
        Assert.Contains($"Archetypes.Positive(errors, owner, nameof({field}), {field});", code);
    }
}

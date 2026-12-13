using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Render;
using ThePaleStitch.Rules;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// M2.1, step 2 (D-23, D-42, R1, ADR-025): the function of the hatch
/// thresholds, the trial between the two candidates of revision 3, and the
/// rule "one source for the numbers": the shaders receive the thresholds and
/// the sensor's weights from the game code, they do not copy them.
/// </summary>
public class HatchRulesTests
{
    private static readonly string Render = Path.Combine(Repo.Project, "shared", "render");

    [Fact]
    public void The_thresholds_are_the_guards_thresholds()
    {
        Assert.Equal(PerceptionRules.MinSalience, HatchRules.DarkBelow);
        Assert.Equal(PerceptionRules.LitAt, HatchRules.LitAt);
        Assert.True(HatchRules.DarkBelow < HatchRules.LitAt);
    }

    [Theory]
    [InlineData(0f, HatchRules.Dense)]
    [InlineData(0.04f, HatchRules.Dense)]
    [InlineData(0.0799f, HatchRules.Dense)]
    [InlineData(0.08f, HatchRules.Medium)]
    [InlineData(0.2999f, HatchRules.Medium)]
    [InlineData(0.30f, HatchRules.None)]
    [InlineData(1f, HatchRules.None)]
    public void Each_light_has_its_band(float light, int level) => Assert.Equal(level, HatchRules.Level(light));

    [Fact]
    public void Less_light_never_means_fewer_strokes()
    {
        int previous = HatchRules.Level(0f);
        for (float light = 0f; light <= 1f; light += 0.005f)
        {
            int level = HatchRules.Level(light);
            Assert.True(level <= previous, $"level rises at {light:0.000}");
            previous = level;
        }
    }

    [Fact]
    public void The_lamp_curve_is_the_sensors()
    {
        // Prologue torch: energy 2.2, range 7, LightSensor.LocalLightWeight 0.5.
        Assert.Equal(1.1f, HatchRules.LampContribution(2.2f, 0.5f, 0f, 7f), 4);
        Assert.Equal(1.1f * 0.25f, HatchRules.LampContribution(2.2f, 0.5f, 3.5f, 7f), 4);
        Assert.Equal(0.0, HatchRules.LampContribution(2.2f, 0.5f, 7f, 7f), 6);
        Assert.Equal(0.0, HatchRules.LampContribution(2.2f, 0.5f, 9f, 7f), 6);
    }

    [Fact]
    public void Candidate_a_disagrees_with_the_sensor_where_two_penumbras_overlap()
    {
        // Two prologue torches 8 m apart, a point midway: each alone is a penumbra,
        // together they are light. The sensor sums (LightSensor.Measure).
        float each = HatchRules.LampContribution(2.2f, 0.5f, 4f, 7f);
        float[] both = { each, each };
        Assert.Equal(HatchRules.Medium, HatchRules.Level(0.04f + each));
        Assert.Equal(HatchRules.None, HatchRules.Level(HatchRules.Summed(0.04f, both)));
        Assert.True(HatchRules.Level(HatchRules.Summed(0.04f, both)) != HatchRules.PerLightLevel(0.04f, both), "candidate (a) agrees");
    }

    [Fact]
    public void Candidate_b_agrees_with_the_sensor_by_construction()
    {
        var random = new Random(2026);
        for (int i = 0; i < 1000; i++)
        {
            float[] lights = Enumerable.Range(0, random.Next(0, 4)).Select(_ => (float)random.NextDouble() * 0.3f).ToArray();
            float sensor = Math.Clamp(0.04f + lights.Sum(), 0f, 1f);
            Assert.Equal(HatchRules.Level(sensor), HatchRules.Level(HatchRules.Summed(0.04f, lights)));
        }
    }

    [Fact]
    public void The_code_survives_an_eight_bit_buffer()
    {
        for (int entry = 0; entry < HatchRules.PaletteSize; entry++)
            foreach (bool character in new[] { false, true })
            {
                float blue = HatchRules.EncodeCode(entry, character);
                float stored = MathF.Round(blue * 255f) / 255f;
                Assert.Equal((entry, character), HatchRules.DecodeCode(stored));
            }
    }

    [Fact]
    public void The_palette_has_one_colour_per_entry_and_names_graybox_colours()
    {
        Assert.Equal(HatchRules.PaletteSize, EngravingPalette.Hex.Length);
        Assert.Equal(HatchRules.PaletteSize, EngravingPalette.Names.Length);
        Assert.True(EngravingPalette.Hex.All(h => Regex.IsMatch(h, "^[0-9a-f]{6}$")), "hex colours");
        Assert.True(EngravingPalette.Nearest(0.32f, 0.3f, 0.28f) < 4, "graybox stone is a stone");
        Assert.True(EngravingPalette.Nearest(0.36f, 0.27f, 0.18f) is >= 4 and < 8, "graybox wood is a wood");
        Assert.True(EngravingPalette.Nearest(1f, 0.7f, 0.3f) < EngravingPalette.FirstSelfLit, "no graybox colour becomes a flame");
    }

    [Fact]
    public void The_shaders_receive_the_numbers_from_the_game_code()
    {
        string look = File.ReadAllText(Path.Combine(Render, "EngravingLook.cs"));
        foreach (string source in new[] { "HatchRules.DarkBelow", "HatchRules.LitAt", "sensor.AmbientFloor", "sensor.LocalLightWeight", "sensor.SkyLightWeight", "LightSensor.LightGroup" })
            Assert.True(look.Contains(source), "EngravingLook does not read " + source);
        foreach (string uniform in new[] { "\"dark_below\"", "\"lit_at\"", "\"ambient_floor\"", "\"sky_light\"", "\"lamp_params\"" })
            Assert.True(look.Contains(uniform), "EngravingLook does not set " + uniform);
        // The world shader sums the lamps on the sensor's curve, (1 - d/r)^2.
        string hatch = File.ReadAllText(Path.Combine(Render, "hatch.gdshader"));
        Assert.True(hatch.Contains("float t = 1.0 - d / range;"), "sensor curve");
        Assert.True(hatch.Contains("DIFFUSE_LIGHT += "), "summed light");
    }

    [Fact]
    public void Render_rules_are_pure_dotnet()
    {
        var impure = Directory.EnumerateFiles(Path.Combine(Render, "rules"), "*.cs")
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"\busing\s+Godot\b|\bGodot\."))
            .Select(Path.GetFileName).ToList();
        Assert.True(impure.Count == 0, "Godot in shared/render/rules: " + string.Join(", ", impure));
    }
}

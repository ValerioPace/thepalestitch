using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>The sluice picked by hand, the rope and the dam (M2.19, CR-065, D-62; ORDINE M2.19 §2–§4).</summary>
public class LevelKitDamTests
{
    [Theory]   // a groove at 90: 18 degrees wide, 50 of warning
    [InlineData(90f, 1f)]
    [InlineData(99f, 1f)]
    [InlineData(81f, 1f)]
    [InlineData(115f, 0f)]
    [InlineData(20f, 0f)]
    [InlineData(107f, 0.4f)]   // half way through the warning
    public void The_iron_grips_nearer_the_groove(float angle, float expected) =>
        Assert.Equal(expected, GrooveRules.Grip(angle, 90f, 18f, 50f), 3);

    [Fact]
    public void Near_is_never_in()
    {
        Assert.False(GrooveRules.Seated(GrooveRules.Grip(99.1f, 90f, 18f, 50f)));
        Assert.True(GrooveRules.Seated(GrooveRules.Grip(101f, 90f, 24f, 50f)));   // the cutpurse
    }

    [Fact]
    public void A_groove_is_never_where_the_last_one_was()
    {
        for (float previous = 12f; previous <= 168f; previous += 6f)
            for (float roll = 0f; roll < 1f; roll += 0.05f)
            {
                float at = GrooveRules.Place(roll, previous, 12f, 40f);
                Assert.True(at is >= 12f and <= 168f, $"{at}");
                Assert.True(System.MathF.Abs(at - previous) >= 39.99f, $"{previous} -> {at}");
            }
        Assert.Equal(12f, GrooveRules.Place(0f, -1f, 12f, 40f), 3);
    }

    [Fact]
    public void A_touch_is_slow_and_the_grip_drags()
    {
        Assert.Equal(28f, GrooveRules.TurnSpeed(0f, 28f, 95f, 0.6f, 0f, 0.45f), 3);
        Assert.Equal(95f, GrooveRules.TurnSpeed(1f, 28f, 95f, 0.6f, 0f, 0.45f), 3);
        Assert.True(GrooveRules.TurnSpeed(1f, 28f, 95f, 0.6f, 1f, 0.45f) < 60f);
    }

    [Fact]
    public void A_push_grows_and_springs_back()
    {
        float share = 0f;
        for (int i = 0; i < 71; i++) share = GrooveRules.Push(share, true, 1.2f, 1f, 1f / 60f);
        Assert.True(share is > 0.97f and < 1f, $"{share}");
        Assert.Equal(share - 0.5f, GrooveRules.Push(share, false, 1.2f, 1f, 0.5f), 4);
        Assert.Equal(0f, GrooveRules.Push(0.1f, false, 1.2f, 1f, 0.5f), 4);
    }

    [Fact]
    public void The_water_warns_and_knocks_the_iron_aside()
    {
        Assert.Equal(5f, GrooveRules.Wait(0.5f, 4f, 6f), 3);
        Assert.False(GrooveRules.Groans(0.61f, 0.6f));
        Assert.True(GrooveRules.Groans(0.59f, 0.6f));
        Assert.Equal(66f, GrooveRules.Kicked(90f, 0.2f, 24f), 3);
        Assert.Equal(114f, GrooveRules.Kicked(90f, 0.8f, 24f), 3);
        Assert.Equal(34f, GrooveRules.Kicked(10f, 0.2f, 24f), 3);   // the other way: there is no more circle
    }

    /// <summary>Plays holds and pauses on the rope; the lengths out, −1 if it was lost.</summary>
    private static int Play(params (float Hold, float Wait)[] pulls)
    {
        const float dt = 1f / 60f;
        float strain = 0f;
        int done = 0;
        foreach (var (hold, wait) in pulls)
        {
            float held = 0f;
            while (held < hold)
            {
                strain = TensionRules.Strain(strain, true, 0.9f, dt);
                held += dt;
                if (TensionRules.Lost(strain, 1.4f)) return -1;
            }
            if (TensionRules.LetGo(held, 1f) == PullEnd.Eased) done++;
            for (float t = 0f; t < wait; t += dt) strain = TensionRules.Strain(strain, false, 0.9f, dt);
        }
        return done;
    }

    [Fact]
    public void The_rope_is_eased_a_little_at_a_time()
    {
        Assert.Equal(3, Play((1.1f, 1.4f), (1.1f, 1.4f), (1.1f, 1.4f)));
        Assert.Equal(-1, Play((1.5f, 1f)));                   // held too long
        Assert.Equal(-1, Play((1.1f, 0.3f), (1.1f, 1f)));     // taken again while the boards groan
        Assert.Equal(1, Play((0.7f, 1.4f), (1.1f, 1.4f)));    // too short: the rope has not run
    }

    [Theory]   // open, of two, cut, holding on
    [InlineData(0, false, false, 1000f)]
    [InlineData(0, true, true, 1000f)]
    [InlineData(1, false, false, 50f)]
    [InlineData(1, false, true, 25f)]
    [InlineData(1, true, false, 80f)]
    [InlineData(1, true, true, 80f)]
    [InlineData(2, false, false, 0f)]
    [InlineData(2, true, false, 25f)]
    public void What_the_water_does(int open, bool cut, bool holds, float expected) =>
        Assert.Equal(expected, DamRules.Damage(open, 2, cut, holds, 1000f, 50f, 25f, 80f, 25f), 3);

    [Fact]
    public void The_water_goes_down_with_every_drain()
    {
        Assert.Equal(1f, DamRules.Level(0, 2, 0.12f), 3);
        Assert.Equal(0.56f, DamRules.Level(1, 2, 0.12f), 3);
        Assert.Equal(0.12f, DamRules.Level(2, 2, 0.12f), 3);
    }

    [Theory]   // the numbers the order gives
    [InlineData("groove.tres", "Grooves", 3)]
    [InlineData("groove.tres", "ExactDegrees", 18)]
    [InlineData("groove.tres", "WarningDegrees", 50)]
    [InlineData("groove.tres", "PushSeconds", 1.2)]
    [InlineData("groove.tres", "SlipAfter", 0.4)]
    [InlineData("groove.tres", "SlipSeconds", 0.6)]
    [InlineData("groove.tres", "SlipNoise", 4)]
    [InlineData("groove.tres", "PressureLeast", 4)]
    [InlineData("groove.tres", "PressureMost", 6)]
    [InlineData("groove.tres", "PressureWarning", 0.6)]
    [InlineData("groove.tres", "KickNoise", 6)]
    [InlineData("tension.tres", "Pulls", 3)]
    [InlineData("tension.tres", "PullSeconds", 1)]
    [InlineData("tension.tres", "LostAt", 1.4)]
    [InlineData("dam.tres", "PartEased", 50)]
    [InlineData("dam.tres", "PartEasedHeld", 25)]
    [InlineData("dam.tres", "PartCut", 80)]
    [InlineData("dam.tres", "AllCut", 25)]
    public void The_dam_is_the_ordered_one(string file, string key, double expected)
    {
        Dictionary<string, string> values = GodotFiles.Section(File.ReadAllText(Path.Combine(Repo.Project, "shared", "level_kit", "dam", file)), "resource")
            .ToDictionary(kv => kv.Key.Trim(), kv => kv.Value.Trim());
        Assert.Equal(expected, double.Parse(values[key], CultureInfo.InvariantCulture), 4);
    }
}

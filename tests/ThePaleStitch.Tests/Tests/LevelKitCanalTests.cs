using System;
using ThePaleStitch.Audio;
using ThePaleStitch.LevelKit;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>The rules of the dangers of the abbey channel (M2.16, CR-065).</summary>
public class LevelKitCanalTests
{
    private static void Near(float expected, float value) =>
        Assert.True(Math.Abs(expected - value) < 1e-4f, FormattableString.Invariant($"expected {expected}, is {value}"));

    [Theory]
    [InlineData(true, 1.6f, false)]
    [InlineData(false, 3.2f, true)]
    [InlineData(false, 5.6f, true)]
    [InlineData(false, 0f, false)]
    public void The_thread_rings_for_whoever_crosses_it_upright(bool crept, float speed, bool rings) =>
        Assert.Equal(rings, CanalRules.Rings(crept, speed));

    [Theory]
    [InlineData(0f, false)]
    [InlineData(2.99f, false)]
    [InlineData(3f, true)]
    [InlineData(4.99f, true)]
    [InlineData(5f, false)]
    public void The_surge_comes_after_three_seconds_and_lasts_two(float clock, bool surges) =>
        Assert.Equal(surges, CanalRules.Surges(clock, 3f, 2f));

    [Fact]
    public void The_water_climbs_through_the_rumble_and_falls_after_the_surge()
    {
        Near(0f, CanalRules.Height(0f, 3f, 2f, 1.5f, 0.4f));
        Near(0.2f, CanalRules.Height(1.5f, 3f, 2f, 1.5f, 0.4f));
        Near(1f, CanalRules.Height(3f, 3f, 2f, 1.5f, 0.4f));
        Near(1f, CanalRules.Height(4.9f, 3f, 2f, 1.5f, 0.4f));
        Near(0.5f, CanalRules.Height(5.75f, 3f, 2f, 1.5f, 0.4f));
        Near(0f, CanalRules.Height(9f, 3f, 2f, 1.5f, 0.4f));
        Near(0f, CanalRules.Height(5f, 3f, 2f, 0f, 0.4f));
    }

    [Theory]
    [InlineData(25f, 14f)]
    [InlineData(30f, 14f)]
    [InlineData(33f, 28f)]
    [InlineData(14f, 0f)]
    [InlineData(2f, 0f)]
    public void The_surge_carries_back_to_the_node_before(float along, float to) =>
        Near(to, CanalRules.CarriedTo(new[] { 0f, 14f, 28f, 40f }, along, 4f));

    [Fact]
    public void Nobody_is_carried_forward()
    {
        Near(1f, CanalRules.CarriedTo(new[] { 3f, 14f }, 1f, 4f));
        Near(0f, CanalRules.CarriedTo(Array.Empty<float>(), 9f, 4f));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(2.4f, 0f)]
    [InlineData(2.7f, 0.5f)]
    [InlineData(3f, 1f)]
    [InlineData(7f, 1f)]
    public void Out_of_the_pit_in_three_seconds_the_climb_last(float clock, float climbed) =>
        Near(climbed, CanalRules.Climbed(clock, 3f, 0.6f));

    [Fact]
    public void Without_a_climb_he_is_out_when_the_time_is_up()
    {
        Near(0f, CanalRules.Climbed(2.9f, 3f, 0f));
        Near(1f, CanalRules.Climbed(3f, 3f, 0f));
    }

    [Theory]
    [InlineData(0f, 0f, false)]
    [InlineData(9.9f, 0f, false)]
    [InlineData(10.5f, 0.5f, false)]
    [InlineData(11f, 1f, true)]
    [InlineData(13.9f, 1f, true)]
    [InlineData(14f, 0f, false)]
    [InlineData(25.5f, 1f, true)]
    public void The_lantern_comes_every_fourteen_seconds_announced(float clock, float glow, bool shines)
    {
        float is_ = CanalRules.Glow(clock, 14f, 3f, 1f);
        Near(glow, is_);
        Assert.Equal(shines, CanalRules.Shines(is_));
    }

    [Fact]
    public void Three_seconds_in_fourteen_the_lantern_shines()
    {
        int lit = 0;
        for (int i = 0; i < 1400; i++) if (CanalRules.Shines(CanalRules.Glow(i * 0.01f, 14f, 3f, 1f))) lit++;
        Assert.True(Math.Abs(lit - 300) <= 1, $"{lit}");
        Near(0f, CanalRules.Glow(5f, 0f, 3f, 1f));
    }

    [Fact]
    public void The_flood_swells_before_it_breaks()
    {
        // Heard from the first moment, loudest when the surge comes (3 s of 5).
        short[] pcm = SoundSynth.Generate(SoundGenerator.Torrent, new SynthParams(5f, 110f, 0f, 0.6f, 0.6f, 0f));
        double Loud(double from, double to)
        {
            int a = (int)(from * SoundSynth.MixRate), b = (int)(to * SoundSynth.MixRate);
            double sum = 0;
            for (int i = a; i < b; i++) sum += (double)pcm[i] * pcm[i];
            return Math.Sqrt(sum / (b - a)) / 32768.0;
        }
        double first = Loud(0.1, 0.6), rising = Loud(2.0, 2.5), breaking = Loud(3.0, 3.5);
        Assert.True(first > 0.01 && rising > 1.5 * first && breaking > rising, FormattableString.Invariant($"{first:0.000} {rising:0.000} {breaking:0.000}"));
    }
}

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
    public void The_water_climbs_everywhere_and_the_front_comes_later_farther_down()
    {
        Near(0f, CanalRules.Height(0f, 0f, 3f, 2f, 1.5f, 0.4f));
        Near(0.2f, CanalRules.Height(1.5f, 1.5f, 3f, 2f, 1.5f, 0.4f));
        Near(1f, CanalRules.Height(3f, 3f, 3f, 2f, 1.5f, 0.4f));
        Near(0.4f, CanalRules.Height(2f, 4f, 3f, 2f, 1.5f, 0.4f));   // the front is still to come here
        Near(1f, CanalRules.Height(3f, 5f, 3f, 2f, 1.5f, 0.4f));
        Near(0.5f, CanalRules.Height(5.75f, 6f, 3f, 2f, 1.5f, 0.4f));
        Near(0f, CanalRules.Height(9f, 9f, 3f, 2f, 1.5f, 0.4f));
        Near(0f, CanalRules.Height(5f, 5f, 3f, 2f, 0f, 0.4f));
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

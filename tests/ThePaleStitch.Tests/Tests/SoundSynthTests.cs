using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Audio;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// The synthesised sounds (M2.10, S1, criterion A7): every sound of the bank is
/// generated from code, the same bytes at every call, under −1 dBFS, as long
/// as declared; every key of the bank plays on a bus of the layout at no more
/// than 0 dB. The bank and the layout are read as text, like the archetypes.
/// </summary>
public class SoundSynthTests
{
    private sealed record Entry(string Key, SoundGenerator Generator, SynthParams Params, int Variants, string Bus, double VolumeDb);

    private static string BankText => File.ReadAllText(Path.Combine(Repo.Project, "shared", "audio", "sound_bank.tres"));

    private static double Number(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out string v) ? double.Parse(v, CultureInfo.InvariantCulture) : 0.0;

    /// <summary>The sounds of the bank, in the order of its Sounds array.</summary>
    private static List<Entry> Bank() => Read(BankText);

    private static List<Entry> Read(string text)
    {
        var entries = new Dictionary<string, Entry>();
        foreach (string block in Regex.Split(text, @"\n(?=\[)"))
        {
            Match header = Regex.Match(block, "^\\[sub_resource type=\"Resource\" id=\"([^\"]+)\"\\]");
            if (!header.Success) continue;
            var values = block.Split('\n').Skip(1).Where(l => l.Contains(" = "))
                .ToDictionary(l => l[..l.IndexOf(" = ")], l => l[(l.IndexOf(" = ") + 3)..].Trim());
            string key = values["Key"].Trim('"');
            var p = new SynthParams((float)Number(values, "Seconds"), (float)Number(values, "Pitch"), (float)Number(values, "PitchEnd"),
                (float)Number(values, "Tone"), (float)Number(values, "Grain"), (float)Number(values, "Body"));
            entries[header.Groups[1].Value] = new Entry(key, (SoundGenerator)(int)Number(values, "Generator"), p,
                (int)Number(values, "Variants"), values.TryGetValue("Bus", out string bus) ? bus.Trim('"') : "", Number(values, "VolumeDb"));
        }
        Match list = Regex.Match(text, @"^Sounds = .*\(\[(.*)\]\)$", RegexOptions.Multiline);
        Assert.True(list.Success, "the bank has no Sounds array");
        return Regex.Matches(list.Groups[1].Value, "SubResource\\(\"([^\"]+)\"\\)").Select(m => entries[m.Groups[1].Value]).ToList();
    }

    /// <summary>Names of the buses of default_bus_layout.tres, Master included.</summary>
    private static HashSet<string> Buses()
    {
        string layout = File.ReadAllText(Path.Combine(Repo.Project, "default_bus_layout.tres"));
        var names = new HashSet<string> { "Master" };
        foreach (Match m in Regex.Matches(layout, "^bus/\\d+/name = &\"([^\"]+)\"", RegexOptions.Multiline)) names.Add(m.Groups[1].Value);
        return names;
    }

    [Fact]
    public void The_layout_has_the_five_buses_of_S2_all_sent_to_master()
    {
        string layout = File.ReadAllText(Path.Combine(Repo.Project, "default_bus_layout.tres"));
        Assert.True(Buses().SetEquals(new[] { "Master", "Effects", "Ambience", "Voice", "Music" }), string.Join(", ", Buses()));
        var expected = new Dictionary<string, double> { ["Effects"] = -6, ["Ambience"] = -8, ["Voice"] = -4, ["Music"] = -10 };
        foreach (Match m in Regex.Matches(layout, "^bus/(\\d+)/name = &\"([^\"]+)\"", RegexOptions.Multiline))
        {
            string index = m.Groups[1].Value, name = m.Groups[2].Value;
            Assert.Contains($"bus/{index}/send = &\"Master\"", layout);
            Assert.Contains($"bus/{index}/volume_db = {expected[name].ToString("0.0", CultureInfo.InvariantCulture)}", layout);
        }
    }

    [Fact]
    public void The_bank_has_the_keys_of_S3()
    {
        var keys = Bank().Select(e => e.Key).ToList();
        string[] surfaces = { "cobble", "straw", "gravel", "wood", "mud", "creakingwood", "wallwood", "tiles" };
        string[] others = { "bell_toll", "lock_scrape", "lock_open", "door_open", "guard_shout", "alarm_sting", "maid_breath", "maid_turns", "maid_candle", "maid_scream", "trap_door", "trap_boot" };
        var expected = surfaces.Select(s => "step_" + s).Concat(others).ToList();
        Assert.True(keys.Count == keys.Distinct().Count(), "a key twice: " + string.Join(", ", keys));
        Assert.True(new HashSet<string>(keys).SetEquals(expected), string.Join(", ", keys));
    }

    [Fact]
    public void Every_key_plays_on_a_bus_of_the_layout_at_no_more_than_0_dB()
    {
        HashSet<string> buses = Buses();
        foreach (Entry e in Bank())
        {
            Assert.True(buses.Contains(e.Bus), $"{e.Key}: bus '{e.Bus}' is not in the layout");
            Assert.True(e.VolumeDb <= 0.0, $"{e.Key}: {e.VolumeDb} dB");
        }
    }

    [Fact]
    public void Footsteps_are_0_dB_at_a_reference_radius_of_9_m()
    {
        Assert.Contains("ReferenceRadius = 9.0", BankText);
        foreach (Entry e in Bank().Where(e => e.Key.StartsWith("step_")))
        {
            Assert.Equal(0.0, e.VolumeDb);
            Assert.Equal(4, e.Variants);
        }
    }

    [Fact]
    public void Every_sound_of_the_bank_is_the_same_at_every_call()
    {
        foreach (Entry e in Bank())
            for (int v = 0; v < e.Variants; v++)
            {
                byte[] first = SoundSynth.ToBytes(SoundSynth.Generate(e.Generator, e.Params, v));
                byte[] second = SoundSynth.ToBytes(SoundSynth.Generate(e.Generator, e.Params, v));
                Assert.True(first.AsSpan().SequenceEqual(second), $"{e.Key} variant {v} differs between two calls");
            }
    }

    [Fact]
    public void Every_sound_of_the_bank_peaks_under_minus_1_dBFS_and_is_not_silent()
    {
        foreach (Entry e in Bank())
            for (int v = 0; v < e.Variants; v++)
            {
                double peak = SoundSynth.PeakDbfs(SoundSynth.Generate(e.Generator, e.Params, v));
                Assert.True(peak <= -1.0, $"{e.Key} variant {v}: peak {peak:0.00} dBFS");
                Assert.True(peak > -6.0, $"{e.Key} variant {v}: peak {peak:0.00} dBFS, too quiet");
            }
    }

    [Fact]
    public void Every_sound_of_the_bank_lasts_as_declared()
    {
        foreach (Entry e in Bank())
        {
            int expected = (int)Math.Round(e.Params.Seconds * SoundSynth.MixRate);
            Assert.Equal(expected, SoundSynth.Generate(e.Generator, e.Params).Length);
        }
    }

    /// <summary>The sounds of the roofs and of the market (M2.25, CR-069), by the rules of the other bank.</summary>
    [Fact]
    public void The_bank_of_the_roofs_is_whole()
    {
        var bank = Read(File.ReadAllText(Path.Combine(Repo.Project, "levels", "prologue", "rooftops_sounds.tres")));
        string[] keys =
        {
            "step_cobble", "step_lead", "step_tiles", "step_wood", "step_creakingwood", "landing", "tile_loose", "plank_creak", "plank_break",
            "bow_draw", "arrow_loose", "arrow_pass", "arrow_stick", "wound", "fall_cry", "guard_shout", "gutter", "lock_scrape", "lock_open",
        };
        Assert.True(new HashSet<string>(keys).SetEquals(bank.Select(e => e.Key)) && bank.Count == keys.Length, string.Join(", ", bank.Select(e => e.Key)));
        HashSet<string> buses = Buses();
        foreach (Entry e in bank)
        {
            Assert.True(buses.Contains(e.Bus) && e.VolumeDb <= 0.0, $"{e.Key}: bus '{e.Bus}', {e.VolumeDb} dB");
            for (int v = 0; v < e.Variants; v++)
            {
                short[] pcm = SoundSynth.Generate(e.Generator, e.Params, v);
                double peak = SoundSynth.PeakDbfs(pcm);
                Assert.True(peak <= -1.0 && peak > -6.0, $"{e.Key} variant {v}: peak {peak:0.00} dBFS");
                Assert.True(pcm.AsSpan().SequenceEqual(SoundSynth.Generate(e.Generator, e.Params, v)), $"{e.Key} variant {v} differs between two calls");
            }
        }
    }

    [Theory]
    [InlineData(6f, -1.9382)]     // at the unit size: only the fade towards the end, 1 - 6/30
    [InlineData(12f, -10.4576)]   // twice as far: 6 dB less, and the fade
    [InlineData(30f, double.NegativeInfinity)]
    public void A_sound_far_away_is_softer(float metres, double db)
    {
        double got = SoundSynth.DistanceDb(metres, 6f, 30f);
        Assert.True(double.IsNegativeInfinity(db) ? double.IsNegativeInfinity(got) : Math.Abs(got - db) < 0.01, $"{got:0.000} dB");
    }

    [Fact]
    public void Variants_of_a_footstep_differ()
    {
        Entry cobble = Bank().Single(e => e.Key == "step_cobble");
        var sounds = Enumerable.Range(0, cobble.Variants).Select(v => SoundSynth.ToBytes(SoundSynth.Generate(cobble.Generator, cobble.Params, v))).ToList();
        for (int a = 0; a < sounds.Count; a++)
            for (int b = a + 1; b < sounds.Count; b++)
                Assert.False(sounds[a].AsSpan().SequenceEqual(sounds[b]), $"variants {a} and {b} are the same");
    }

    [Fact]
    public void Only_the_bell_loops_and_its_loop_closes_on_silence()
    {
        foreach (SoundGenerator g in Enum.GetValues<SoundGenerator>())
            Assert.Equal(g == SoundGenerator.Bell, SoundSynth.Loops(g));
        Entry bell = Bank().Single(e => e.Key == "bell_toll");
        short[] pcm = SoundSynth.Generate(bell.Generator, bell.Params);
        Assert.True(Math.Abs((int)pcm[^1]) < 64 && Math.Abs((int)pcm[0]) < 64, $"loop ends {pcm[0]} … {pcm[^1]}");
    }

    [Fact]
    public void A_sound_without_length_is_refused()
    {
        bool thrown = false;
        try { SoundSynth.Generate(SoundGenerator.Click, new SynthParams(0f, 1000f, 0f, 0.5f, 0f, 0f)); }
        catch (ArgumentOutOfRangeException) { thrown = true; }
        Assert.True(thrown, "no exception for Seconds = 0");
    }
}

using System;

namespace ThePaleStitch.Audio;

/// <summary>The generators of <see cref="SoundSynth"/>, one per kind of sound (M2.10, S1).</summary>
public enum SoundGenerator
{
    /// <summary>A footfall: a short burst of filtered noise, with a thump and some grit.</summary>
    Footstep,
    /// <summary>A footfall on worn boards: a footstep with a creak whose pitch slides.</summary>
    CreakingStep,
    /// <summary>One stroke of a bell: inharmonic partials with a long decay, made to loop.</summary>
    Bell,
    /// <summary>A lock being picked: narrow-band noise with a tremolo.</summary>
    Scrape,
    /// <summary>A latch giving way: two short transients.</summary>
    Click,
    /// <summary>A door swinging on dry hinges: a stick-slip creak whose pitch slides.</summary>
    DoorCreak,
    /// <summary>A wordless shout: a sawtooth with a glissando through two vowel formants.</summary>
    Shout,
    /// <summary>The alarm sting: a dark drone of detuned saws.</summary>
    AlarmChord,
    /// <summary>Water let go in a tunnel: a low roar that swells, breaks at two thirds and runs out (M2.16).</summary>
    Torrent,
    /// <summary>A small bell struck twice, once: it does not loop (M2.16, the thread).</summary>
    Chime,
    // Numbers are written in the banks: 8 and 9 belong to M2.16.
    /// <summary>One breath of someone fast asleep: in through the nose with a rasp, a pause, a heavy sigh out (M2.22).</summary>
    Breath = 20,
    /// <summary>Something that cuts the air: a band of noise that swells, slides and is gone (M2.25).</summary>
    Whoosh = 21,
    /// <summary>Hard pieces that knock against each other and roll away: a tile that comes loose, a board that snaps (M2.25).</summary>
    Clatter = 22,
}

/// <summary>
/// The numbers of one generated sound. They live in the sound bank, never in
/// the code (G4): the generator only gives them a shape.
/// </summary>
/// <param name="Seconds">Length of the sound; for a looping sound, the length of one loop.</param>
/// <param name="Pitch">Main frequency in Hz (thump, partial, resonance, voice); where it slides, the start.</param>
/// <param name="PitchEnd">Where a sliding pitch ends, in Hz; 0 = it does not slide.</param>
/// <param name="Tone">Brightness 0..1: how much of the high band passes the filter.</param>
/// <param name="Grain">Roughness 0..1: grit of a step, tremolo of a scrape, judder of a creak.</param>
/// <param name="Body">Weight 0..1: thump under a step, hum under a bell.</param>
public readonly record struct SynthParams(float Seconds, float Pitch, float PitchEnd, float Tone, float Grain, float Body);

/// <summary>
/// The sound synthesiser of The Pale Stitch (M2.10, S1): every sound the
/// prologue makes is computed here, as 16-bit mono PCM at <see cref="MixRate"/>.
/// No audio file and no outside program (G11). Plain .NET, without Godot: the
/// unit tests compile it and check every sound of the bank.
///
/// The noise comes from a <see cref="Random"/> with a constant seed derived from
/// the generator and the variant: the same call gives the same bytes at every
/// start, and no random number of the match is drawn (G8). The sounds are
/// presentation only: nothing of the game reads them.
/// </summary>
public static class SoundSynth
{
    /// <summary>Samples per second of every generated sound.</summary>
    public const int MixRate = 22050;

    /// <summary>Peak of every sound: −1.4 dBFS, under the −1 dBFS ceiling.</summary>
    public const float Peak = 0.85f;

    private const int BaseSeed = 1_720_513;
    private const float TwoPi = MathF.PI * 2f;

    /// <summary>Number of samples of a sound of <paramref name="seconds"/>.</summary>
    public static int Samples(float seconds) => Math.Max(1, (int)MathF.Round(seconds * MixRate));

    /// <summary>True for the generators whose sound is played in a loop (the bell).</summary>
    public static bool Loops(SoundGenerator generator) => generator == SoundGenerator.Bell;

    /// <summary>
    /// How much softer a sound made <paramref name="metres"/> away is, dB: the inverse
    /// distance from <paramref name="unitSize"/> on, down to nothing at <paramref name="maxDistance"/>
    /// (the curve of the engine's placed player, M2.25). −∞ from there on.
    /// </summary>
    public static float DistanceDb(float metres, float unitSize, float maxDistance)
    {
        if (metres >= maxDistance) return float.NegativeInfinity;
        float near = Math.Min(1f, unitSize / Math.Max(metres, 1e-3f));
        return 20f * MathF.Log10(near * (1f - metres / maxDistance));
    }

    /// <summary>
    /// The PCM samples of <paramref name="generator"/> with <paramref name="p"/>.
    /// <paramref name="variant"/> (0, 1, 2…) changes the noise and nudges the
    /// pitch, so that four steps in a row are not the same step.
    /// </summary>
    public static short[] Generate(SoundGenerator generator, in SynthParams p, int variant = 0)
    {
        if (p.Seconds <= 0f) throw new ArgumentOutOfRangeException(nameof(p), "Seconds must be positive");
        var random = new Random(BaseSeed + (int)generator * 104_729 + variant * 7_919);
        float[] buffer = new float[Samples(p.Seconds)];
        // A small, fixed detune per variant (±3 %): the same for every start.
        float nudge = 1f + 0.03f * (((variant * 5) % 3) - 1);
        switch (generator)
        {
            case SoundGenerator.Footstep: Footstep(buffer, p, random, nudge); break;
            case SoundGenerator.CreakingStep: CreakingStep(buffer, p, random, nudge); break;
            case SoundGenerator.Bell: Bell(buffer, p); break;
            case SoundGenerator.Scrape: Scrape(buffer, p, random); break;
            case SoundGenerator.Click: Click(buffer, p, random); break;
            case SoundGenerator.DoorCreak: DoorCreak(buffer, p, random); break;
            case SoundGenerator.Shout: Shout(buffer, p, random); break;
            case SoundGenerator.AlarmChord: AlarmChord(buffer, p); break;
            case SoundGenerator.Torrent: Torrent(buffer, p, random); break;
            case SoundGenerator.Chime: Chime(buffer, p); break;
            case SoundGenerator.Breath: Breath(buffer, p, random); break;
            case SoundGenerator.Whoosh: Whoosh(buffer, p, random); break;
            case SoundGenerator.Clatter: Clatter(buffer, p, random); break;
            default: throw new ArgumentOutOfRangeException(nameof(generator));
        }
        return ToPcm(buffer);
    }

    /// <summary>The PCM samples as little-endian bytes, the layout of a 16-bit WAV stream.</summary>
    public static byte[] ToBytes(short[] pcm)
    {
        byte[] bytes = new byte[pcm.Length * 2];
        for (int i = 0; i < pcm.Length; i++)
        {
            bytes[2 * i] = (byte)(pcm[i] & 0xFF);
            bytes[2 * i + 1] = (byte)((pcm[i] >> 8) & 0xFF);
        }
        return bytes;
    }

    /// <summary>Peak of <paramref name="pcm"/> in dBFS (−∞ for silence).</summary>
    public static double PeakDbfs(short[] pcm)
    {
        int peak = 0;
        foreach (short s in pcm) peak = Math.Max(peak, Math.Abs((int)s));
        return peak == 0 ? double.NegativeInfinity : 20.0 * Math.Log10(peak / 32768.0);
    }

    // ---- Generators ----------------------------------------------------------

    private static void Footstep(float[] b, in SynthParams p, Random random, float nudge)
    {
        int n = b.Length;
        float cutoff = 300f + 5500f * Clamp01(p.Tone);
        var low = new OnePole(cutoff);
        float grain = Clamp01(p.Grain);
        float thump = Clamp01(p.Body);
        float pitch = Math.Max(20f, p.Pitch) * nudge;
        float phase = 0f;
        float sparkle = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            // A heel and then the sole: two bumps of noise, the second weaker.
            float env = Attack(i, 0.004f) * (MathF.Exp(-7f * t) + 0.45f * Bump(t, 0.35f, 0.12f));
            float noise = Noise(random);
            // Grit: sparse sharp grains over the noise (gravel, straw).
            if (random.NextDouble() < grain * 0.08) sparkle = Noise(random) * 2.5f;
            sparkle *= 0.82f;
            float hiss = low.Next(noise * (1f - 0.6f * grain) + sparkle * grain);
            phase += TwoPi * pitch * (1f - 0.3f * t) / MixRate;
            float body = thump * MathF.Sin(phase) * MathF.Exp(-14f * t);
            b[i] = env * hiss + body * Attack(i, 0.002f);
        }
    }

    private static void CreakingStep(float[] b, in SynthParams p, Random random, float nudge)
    {
        // The step first, on dull boards...
        Footstep(b, p with { Pitch = 90f, Tone = 0.35f * Clamp01(p.Tone) + 0.1f }, random, nudge);
        int n = b.Length;
        // ...then the plank answers: a creak that starts a little after the heel.
        float[] creak = new float[n];
        int start = n / 6;
        float from = Math.Max(40f, p.Pitch) * nudge;
        float to = p.PitchEnd > 0f ? p.PitchEnd * nudge : from;
        StickSlip(creak, start, n, from, to, Clamp01(p.Grain), random, 900f, 2400f);
        for (int i = 0; i < n; i++) b[i] += 0.9f * creak[i];
    }

    private static void Bell(float[] b, in SynthParams p)
    {
        // Ratios of a church bell (hum, prime, minor third, fifth, nominal and
        // upper partials), each with its own decay: the high ones die first.
        ReadOnlySpan<float> ratio = stackalloc float[] { 0.5f, 1f, 1.183f, 1.506f, 2.0f, 2.514f, 2.662f, 3.011f, 4.166f };
        ReadOnlySpan<float> level = stackalloc float[] { 0.55f, 0.8f, 0.5f, 0.3f, 0.45f, 0.25f, 0.2f, 0.15f, 0.08f };
        ReadOnlySpan<float> decay = stackalloc float[] { 0.9f, 0.55f, 0.45f, 0.35f, 0.3f, 0.22f, 0.2f, 0.15f, 0.1f };
        int n = b.Length;
        float hum = Clamp01(p.Body);
        float bright = Clamp01(p.Tone);
        for (int k = 0; k < ratio.Length; k++)
        {
            float f = p.Pitch * ratio[k];
            if (f >= MixRate * 0.45f) continue;
            float amp = level[k] * (k == 0 ? hum : 1f) * (k >= 5 ? bright : 1f);
            // Decay as a fraction of the loop: every partial is near silence at the end,
            // so the loop restarts as the next stroke without a click.
            float rate = 6.5f / Math.Max(0.05f, decay[k]);
            // A rotating phasor and a per-sample decay factor: no sine or
            // exponential per sample (the bell is the longest sound of the bank).
            double w = 2.0 * Math.PI * f / MixRate;
            double cosW = Math.Cos(w), sinW = Math.Sin(w);
            double re = 1.0, im = 0.0;
            double env = amp, fade = Math.Exp(-rate / n);
            int attack = (int)(0.003f * MixRate);
            for (int i = 0; i < n; i++)
            {
                double v = env * im;
                b[i] += (float)(i < attack ? v * i / attack : v);
                double nextRe = re * cosW - im * sinW;
                im = re * sinW + im * cosW;
                re = nextRe;
                env *= fade;
            }
        }
        // A short fade at the very end closes the loop exactly.
        int tail = Math.Min(n, MixRate / 50);
        for (int i = 0; i < tail; i++) b[n - 1 - i] *= (float)i / tail;
    }

    private static void Scrape(float[] b, in SynthParams p, Random random)
    {
        int n = b.Length;
        var band = Biquad.BandPass(Math.Max(100f, p.Pitch), 2f + 10f * Clamp01(p.Tone));
        var band2 = Biquad.BandPass(Math.Max(100f, p.Pitch) * 1.9f, 6f);
        float tremolo = 6f + 30f * Clamp01(p.Grain);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float noise = Noise(random);
            float env = Attack(i, 0.01f) * Bump(t, 0.4f, 0.35f);
            float trem = 0.55f + 0.45f * MathF.Sin(TwoPi * tremolo * i / MixRate);
            b[i] = env * trem * (band.Next(noise) + 0.4f * band2.Next(noise));
        }
    }

    private static void Click(float[] b, in SynthParams p, Random random)
    {
        int n = b.Length;
        float pitch = Math.Max(200f, p.Pitch);
        var band = Biquad.BandPass(pitch, 4f + 8f * Clamp01(p.Tone));
        // The bolt slides (first, softer) and the latch drops (second, sharp).
        int second = (int)(n * 0.45f);
        for (int i = 0; i < n; i++)
        {
            float a = i < second ? MathF.Exp(-60f * i / MixRate) * 0.5f : MathF.Exp(-90f * (i - second) / (float)MixRate);
            float ring = MathF.Sin(TwoPi * pitch * 0.5f * i / MixRate) * Clamp01(p.Body);
            b[i] = a * (band.Next(Noise(random)) * 2f + ring);
        }
    }

    private static void DoorCreak(float[] b, in SynthParams p, Random random)
    {
        int n = b.Length;
        float to = p.PitchEnd > 0f ? p.PitchEnd : p.Pitch;
        StickSlip(b, 0, n, Math.Max(30f, p.Pitch), Math.Max(30f, to), Clamp01(p.Grain), random, 700f, 1800f + 1500f * Clamp01(p.Tone));
        // A soft knock of the leaf at the end of its swing.
        int knock = (int)(n * 0.88f);
        for (int i = knock; i < n; i++)
            b[i] += 0.6f * Clamp01(p.Body) * MathF.Sin(TwoPi * 85f * (i - knock) / MixRate) * MathF.Exp(-30f * (i - knock) / (float)MixRate);
    }

    private static void Shout(float[] b, in SynthParams p, Random random)
    {
        int n = b.Length;
        float to = p.PitchEnd > 0f ? p.PitchEnd : p.Pitch;
        // Two formants of an open vowel, wordless: no language (S1).
        var f1 = Biquad.BandPass(700f, 5f);
        var f2 = Biquad.BandPass(1150f + 600f * Clamp01(p.Tone), 7f);
        var f3 = Biquad.BandPass(2600f, 9f);
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            // The pitch climbs fast, holds, and falls at the end (a cry, a call).
            float glide = t < 0.25f ? Smooth(t / 0.25f) : t > 0.75f ? 1f - 0.35f * Smooth((t - 0.75f) / 0.25f) : 1f;
            float vibrato = 1f + 0.015f * MathF.Sin(TwoPi * 5.5f * i / MixRate);
            float f = (p.Pitch + (to - p.Pitch) * glide) * vibrato;
            phase += f / MixRate;
            if (phase >= 1f) phase -= 1f;
            float saw = 2f * phase - 1f;
            float breath = Noise(random) * 0.15f * (0.3f + Clamp01(p.Grain));
            float src = saw + breath;
            float env = Smooth(Math.Min(1f, i / (0.06f * MixRate))) * (t > 0.8f ? 1f - Smooth((t - 0.8f) / 0.2f) : 1f);
            b[i] = env * (f1.Next(src) + 0.7f * f2.Next(src) + 0.25f * f3.Next(src));
        }
    }

    private static void AlarmChord(float[] b, in SynthParams p)
    {
        int n = b.Length;
        float root = Math.Max(30f, p.Pitch);
        float hum = Clamp01(p.Body);
        // Root, minor third, fifth and the octave below, two detuned saws per
        // note (the beating makes it uneasy): a dark minor chord. The eight
        // oscillators are plain locals, the longest loop of the bank but one.
        float s0 = root / MixRate, s1 = s0 * 1.006f;
        float s2 = s0 * 1.189f, s3 = s2 * 1.006f;
        float s4 = s0 * 1.498f, s5 = s4 * 1.006f;
        float s6 = s0 * 0.5f, s7 = s6 * 1.006f;
        float p0 = 0f, p1 = 0.13f, p2 = 0.27f, p3 = 0.41f, p4 = 0.55f, p5 = 0.69f, p6 = 0.83f, p7 = 0.97f;
        var low = new OnePole(200f + 1800f * Clamp01(p.Tone));
        int rise = Math.Max(1, (int)(0.08f * n)), hold = (int)(0.35f * n), end = (int)(0.9f * n);
        float fade = MathF.Exp(-3.2f / (0.65f * n));
        float env = 1f;
        for (int i = 0; i < n; i++)
        {
            p0 += s0; if (p0 >= 1f) p0 -= 1f;
            p1 += s1; if (p1 >= 1f) p1 -= 1f;
            p2 += s2; if (p2 >= 1f) p2 -= 1f;
            p3 += s3; if (p3 >= 1f) p3 -= 1f;
            p4 += s4; if (p4 >= 1f) p4 -= 1f;
            p5 += s5; if (p5 >= 1f) p5 -= 1f;
            p6 += s6; if (p6 >= 1f) p6 -= 1f;
            p7 += s7; if (p7 >= 1f) p7 -= 1f;
            float sum = (p0 + p1 - 1f) * 2f + 0.6f * (p2 + p3 - 1f) * 2f + 0.7f * (p4 + p5 - 1f) * 2f + 0.8f * hum * (p6 + p7 - 1f) * 2f;
            if (i > hold) env *= fade;
            float shape = i < rise ? Smooth((float)i / rise) : 1f;
            if (i > end) shape *= 1f - Smooth((float)(i - end) / (n - end));
            b[i] = env * shape * low.Next(sum);
        }
    }

    private static void Torrent(float[] b, in SynthParams p, Random random)
    {
        int n = b.Length;
        // Two bands of noise: the roar below from the start, the hiss above only as it breaks.
        var roar = new OnePole(Math.Max(40f, p.Pitch));
        var under = new OnePole(Math.Max(40f, p.Pitch));
        var hiss = new OnePole(600f + 3000f * Clamp01(p.Tone));
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float swell = t < 0.6f ? 0.15f + 0.6f * t / 0.6f : t < 0.65f ? 0.75f + 5f * (t - 0.6f) : 1f - Smooth((t - 0.65f) / 0.35f);
            float breaks = t < 0.55f ? 0f : t < 0.65f ? Smooth((t - 0.55f) / 0.1f) : 1f - Smooth((t - 0.65f) / 0.35f);
            float noise = Noise(random);
            float slow = 1f + 0.25f * Clamp01(p.Grain) * MathF.Sin(TwoPi * 3.1f * i / MixRate);
            b[i] = swell * slow * 6f * under.Next(roar.Next(noise)) + 0.5f * breaks * hiss.Next(noise);
        }
    }

    private static void Chime(float[] b, in SynthParams p)
    {
        int n = b.Length;
        ReadOnlySpan<float> ratio = stackalloc float[] { 1f, 2.76f, 5.4f };
        int second = (int)(0.22f * n);
        for (int i = 0; i < n; i++)
        {
            float sum = 0f;
            for (int k = 0; k < ratio.Length; k++)
            {
                float f = p.Pitch * ratio[k], fall = (4f + 5f * k) / n;
                sum += MathF.Sin(TwoPi * f * i / MixRate) * MathF.Exp(-fall * i) / (k + 1f);
                if (i >= second) sum += 0.7f * MathF.Sin(TwoPi * f * 1.01f * (i - second) / MixRate) * MathF.Exp(-fall * (i - second)) / (k + 1f);
            }
            b[i] = sum * Attack(i, 0.002f) * (1f - Smooth(Math.Max(0f, (i - 0.9f * n) / (0.1f * n))));
        }
    }

    private static void Breath(float[] b, in SynthParams p, Random random)
    {
        int n = b.Length;
        float pitch = Math.Max(120f, p.Pitch), sigh = p.PitchEnd > 0f ? p.PitchEnd : pitch * 0.6f;
        var nose = Biquad.BandPass(pitch, 1.6f);
        var throat = Biquad.BandPass(pitch * 2.3f, 2.5f);
        var mouth = Biquad.BandPass(sigh, 1.1f);
        var chest = new OnePole(260f);
        float rasp = Clamp01(p.Grain), weight = Clamp01(p.Body), air = Clamp01(p.Tone);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float noise = Noise(random);
            // In: it grows and catches at the end. Out: it falls at once and dies away. Silence before the next.
            float into = t < 0.38f ? Smooth(t / 0.3f > 1f ? 1f : t / 0.3f) * (t > 0.33f ? 1f - Smooth((t - 0.33f) / 0.05f) : 1f) : 0f;
            float outOf = t > 0.46f && t < 0.86f ? Smooth(Math.Min(1f, (t - 0.46f) / 0.05f)) * (1f - Smooth((t - 0.46f) / 0.4f)) : 0f;
            float flutter = 1f - rasp * 0.5f * (1f + MathF.Sin(TwoPi * (24f + 6f * t) * i / MixRate));
            b[i] = into * flutter * (nose.Next(noise) + air * throat.Next(noise)) * 0.8f + outOf * (1.3f * mouth.Next(noise) + weight * 3f * chest.Next(noise));
        }
    }

    private static void Whoosh(float[] b, in SynthParams p, Random random)
    {
        int n = b.Length;
        float from = Math.Max(100f, p.Pitch), to = p.PitchEnd > 0f ? p.PitchEnd : from;
        float q = 1f + 5f * Clamp01(p.Tone);
        var band = Biquad.BandPass(from, q);
        var low = new OnePole(180f);
        const int Slice = 64;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            // The pitch slides in small slices, keeping the memory of the filter.
            if (i % Slice == 0) band.Retune(from + (to - from) * Smooth(t), q);
            float noise = Noise(random);
            float flutter = 1f - 0.5f * Clamp01(p.Grain) * (1f + MathF.Sin(TwoPi * 38f * i / MixRate));
            float env = Bump(t, 0.42f, 0.2f) * Attack(i, 0.004f) * Attack(n - 1 - i, 0.01f);
            b[i] = env * (flutter * band.Next(noise) + Clamp01(p.Body) * 2f * low.Next(noise));
        }
    }

    private static void Clatter(float[] b, in SynthParams p, Random random)
    {
        int n = b.Length;
        float pitch = Math.Max(60f, p.Pitch), end = p.PitchEnd > 0f ? p.PitchEnd : pitch;
        float at = 0f, gap = 0.16f - 0.1f * Clamp01(p.Grain);
        // The first knock is the loudest; the others come closer and die away.
        for (float loud = 1f; at < 0.85f && loud > 0.05f; loud *= 0.8f)
        {
            int start = (int)(at * n);
            float f = (pitch + (end - pitch) * at) * (0.85f + 0.3f * (float)random.NextDouble());
            var ring = Biquad.BandPass(f * 2.7f, 6f);
            for (int i = start; i < n; i++)
            {
                float s = (float)(i - start) / MixRate;
                if (s > 0.12f) break;
                float knock = MathF.Sin(TwoPi * f * s) * MathF.Exp(-s * 55f) * Clamp01(p.Body);
                b[i] += loud * Attack(i - start, 0.001f) * (knock + Clamp01(p.Tone) * 2f * ring.Next(Noise(random)) * MathF.Exp(-s * 70f));
            }
            at += gap * (0.6f + 0.8f * (float)random.NextDouble());
            gap *= 0.93f;
        }
        for (int i = 0; i < n; i++) b[i] *= Attack(n - 1 - i, 0.01f);
    }

    // ---- Shared pieces -------------------------------------------------------

    /// <summary>A stick-slip creak: a train of pulses whose rate slides, through a wooden band.</summary>
    private static void StickSlip(float[] b, int start, int end, float from, float to, float judder, Random random, float lowHz, float highHz)
    {
        var band = Biquad.BandPass(lowHz, 3f);
        var band2 = Biquad.BandPass(highHz, 5f);
        int length = Math.Max(1, end - start);
        float phase = 0f;
        float jitter = 0f;
        for (int i = start; i < end; i++)
        {
            float t = (float)(i - start) / length;
            if (random.NextDouble() < 0.01) jitter = (float)(random.NextDouble() - 0.5) * judder * 0.6f;
            float f = (from + (to - from) * t) * (1f + jitter);
            phase += f / MixRate;
            float pulse = 0f;
            if (phase >= 1f) { phase -= 1f; pulse = 1f; }
            float env = Bump(t, 0.3f, 0.5f) * Smooth(Math.Min(1f, t / 0.05f));
            float src = pulse * 3f + Noise(random) * 0.05f;
            b[i] += env * (band.Next(src) + 0.6f * band2.Next(src));
        }
    }

    private static short[] ToPcm(float[] buffer)
    {
        float peak = 0f;
        foreach (float s in buffer) peak = Math.Max(peak, MathF.Abs(s));
        float gain = peak > 1e-9f ? Peak / peak : 0f;
        var pcm = new short[buffer.Length];
        for (int i = 0; i < buffer.Length; i++)
            pcm[i] = (short)MathF.Round(Math.Clamp(buffer[i] * gain, -1f, 1f) * 32767f);
        return pcm;
    }

    private static float Noise(Random random) => (float)(random.NextDouble() * 2.0 - 1.0);

    private static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);

    private static float Smooth(float x) => x * x * (3f - 2f * x);

    /// <summary>Linear rise over the first <paramref name="seconds"/>: no click at the start.</summary>
    private static float Attack(int i, float seconds) => Math.Min(1f, i / (seconds * MixRate));

    /// <summary>A smooth bump centred on <paramref name="at"/>, of half-width <paramref name="width"/> (fractions of the sound).</summary>
    private static float Bump(float t, float at, float width)
    {
        float x = (t - at) / width;
        return MathF.Exp(-x * x);
    }

    /// <summary>A one-pole low-pass filter.</summary>
    private struct OnePole
    {
        private readonly float _a;
        private float _y;

        public OnePole(float cutoffHz)
        {
            _a = 1f - MathF.Exp(-TwoPi * Math.Min(cutoffHz, MixRate * 0.45f) / MixRate);
            _y = 0f;
        }

        public float Next(float x) => _y += _a * (x - _y);
    }

    /// <summary>A two-pole band-pass filter (RBJ cookbook, constant peak gain).</summary>
    private struct Biquad
    {
        private float _b0, _b2, _a1, _a2;
        private float _x1, _x2, _y1, _y2;

        public static Biquad BandPass(float hz, float q)
        {
            float w = TwoPi * Math.Min(hz, MixRate * 0.45f) / MixRate;
            float alpha = MathF.Sin(w) / (2f * Math.Max(0.1f, q));
            float a0 = 1f + alpha;
            return new Biquad { _b0 = alpha / a0, _b2 = -alpha / a0, _a1 = -2f * MathF.Cos(w) / a0, _a2 = (1f - alpha) / a0 };
        }

        /// <summary>Moves the band and keeps the memory: a filter that slides.</summary>
        public void Retune(float hz, float q)
        {
            Biquad to = BandPass(hz, q);
            _b0 = to._b0;
            _b2 = to._b2;
            _a1 = to._a1;
            _a2 = to._a2;
        }

        public float Next(float x)
        {
            float y = _b0 * x + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
            _x2 = _x1; _x1 = x;
            _y2 = _y1; _y1 = y;
            return y;
        }
    }
}

using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Audio;

/// <summary>
/// One sound of the <see cref="SoundBank"/> (M2.10): its key, the generator of
/// <see cref="SoundSynth"/> with its numbers, the bus it plays on, its volume
/// and, for a sound placed in the world, how it fades with distance. Data only:
/// every number is in <c>sound_bank.tres</c>, none has a default here (G4).
/// To change how loud a sound is, change <see cref="VolumeDb"/> in the Inspector.
/// </summary>
[GlobalClass]
public partial class SoundDef : Resource
{
    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public SoundDef() => ResidentResources.Keep(this);

    /// <summary>Name the sound board asks for (S3: <c>step_cobble</c>, <c>bell_toll</c>…).</summary>
    [Export] public string Key { get; set; }

    [ExportGroup("Synthesis")]
    [Export] public SoundGenerator Generator { get; set; }
    /// <summary>Length in seconds (one loop for the bell).</summary>
    [Export] public float Seconds { get; set; }
    /// <summary>Main frequency in Hz; where it slides, the start.</summary>
    [Export] public float Pitch { get; set; }
    /// <summary>Where a sliding pitch ends, in Hz; 0 = it does not slide.</summary>
    [Export] public float PitchEnd { get; set; }
    [Export(PropertyHint.Range, "0,1")] public float Tone { get; set; }
    [Export(PropertyHint.Range, "0,1")] public float Grain { get; set; }
    [Export(PropertyHint.Range, "0,1")] public float Body { get; set; }
    /// <summary>How many versions are generated (footsteps: 4, played in turn); at least 1.</summary>
    [Export] public int Variants { get; set; }

    [ExportGroup("Playback")]
    /// <summary>Audio bus, one of <c>default_bus_layout.tres</c> (S2).</summary>
    [Export] public string Bus { get; set; }
    /// <summary>Volume in dB, at most 0 (S2).</summary>
    [Export] public float VolumeDb { get; set; }
    /// <summary>True: as loud as it is far from the camera to where the noise was made.</summary>
    [Export] public bool Positional { get; set; }
    /// <summary>For a positional sound, the distance in metres of the reference volume.</summary>
    [Export] public float UnitSize { get; set; }
    /// <summary>For a positional sound, beyond this distance in metres it is not heard.</summary>
    [Export] public float MaxDistance { get; set; }

    /// <summary>The numbers of the generator.</summary>
    public SynthParams Params => new(Seconds, Pitch, PitchEnd, Tone, Grain, Body);

    /// <summary>Adds to <paramref name="errors"/> what is wrong with this sound.</summary>
    public void Check(string owner, List<string> errors)
    {
        string name = $"{owner} {Key}";
        if (string.IsNullOrEmpty(Key)) errors.Add($"{owner}: a sound without Key");
        if (Seconds <= 0f) errors.Add($"{name}: Seconds must be positive");
        if (Pitch <= 0f) errors.Add($"{name}: Pitch must be positive");
        if (PitchEnd < 0f) errors.Add($"{name}: PitchEnd must not be negative");
        if (Tone < 0f || Tone > 1f || Grain < 0f || Grain > 1f || Body < 0f || Body > 1f) errors.Add($"{name}: Tone, Grain and Body must be in 0..1");
        if (Variants < 1) errors.Add($"{name}: Variants must be at least 1");
        if (string.IsNullOrEmpty(Bus)) errors.Add($"{name}: Bus missing");
        if (VolumeDb > 0f) errors.Add($"{name}: VolumeDb must be at most 0 dB");
        if (Positional && (UnitSize <= 0f || MaxDistance <= UnitSize)) errors.Add($"{name}: a positional sound needs 0 < UnitSize < MaxDistance");
    }
}

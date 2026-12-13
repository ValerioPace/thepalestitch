using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Audio;

/// <summary>
/// The sounds of a level as data (M2.10, S1–S3): one <see cref="SoundDef"/> per
/// key, plus the radius of a footstep heard at full volume. The sound board of
/// the level synthesises them when it loads. A global resource (ADR-022): kept
/// loaded for the whole run, read and never changed.
///
/// The sound is presentation only: the bank holds no number of the game, and
/// the game reads nothing of it.
/// </summary>
[GlobalClass]
public partial class SoundBank : Resource
{
    /// <summary>The bank of the prologue and of the yard.</summary>
    public const string DefaultPath = "res://shared/audio/sound_bank.tres";

    /// <summary>Prefix of the footstep keys: <c>step_</c> plus the surface in lower case (S3).</summary>
    public const string StepPrefix = "step_";

    /// <summary>Kept loaded for the whole run, see <see cref="ResidentResources"/> (ADR-022).</summary>
    public SoundBank() => ResidentResources.Keep(this);

    /// <summary>
    /// Radius in metres of the footstep heard at the volume of its sound (S2: 9 m,
    /// a run on cobbles). A step of radius r plays at 20·log10(r / ReferenceRadius) dB.
    /// </summary>
    [Export] public float ReferenceRadius { get; set; }

    [Export] public Godot.Collections.Array<SoundDef> Sounds { get; set; } = new();

    /// <summary>The sound called <paramref name="key"/>, or null.</summary>
    public SoundDef Find(string key)
    {
        foreach (SoundDef sound in Sounds)
            if (sound != null && sound.Key == key) return sound;
        return null;
    }

    /// <summary>What is wrong with the bank; empty when it is valid.</summary>
    public List<string> Validate()
    {
        var errors = new List<string>();
        const string owner = "SoundBank";
        if (ReferenceRadius <= 0f) errors.Add($"{owner}: ReferenceRadius must be positive");
        var seen = new HashSet<string>();
        foreach (SoundDef sound in Sounds)
        {
            if (sound == null) { errors.Add($"{owner}: an empty entry"); continue; }
            sound.Check(owner, errors);
            if (!string.IsNullOrEmpty(sound.Key) && !seen.Add(sound.Key)) errors.Add($"{owner}: key {sound.Key} twice");
            if (!string.IsNullOrEmpty(sound.Bus) && AudioServer.GetBusIndex(sound.Bus) < 0) errors.Add($"{owner} {sound.Key}: bus {sound.Bus} is not in the layout");
        }
        return errors;
    }
}

using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Makes a light breathe like a flame. Attach to an OmniLight3D.
///
/// The flicker is gameplay, not decoration: the light sensor reads it. So it
/// is driven by the seed of the attempt (D-10) and advanced in the physics
/// step, never by the frame rate: the same seed gives the same flames on any
/// machine (FIX-016).
/// </summary>
public partial class TorchFlicker : OmniLight3D
{
    /// <summary>How deep the flame dips, as a fraction of its energy.</summary>
    [Export(PropertyHint.Range, "0,1")] public float Depth = 0.25f;
    [Export] public float Speed = 9f;

    private float _baseEnergy;
    private float _time;
    private FastNoiseLite _noise;

    public override void _Ready()
    {
        _baseEnergy = LightEnergy;
        System.Random rng = RunSeed.For(GetPath());
        _noise = new FastNoiseLite { Seed = rng.Next(10000), Frequency = 0.35f };
        _time = (float)(rng.NextDouble() * 100.0);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta * Speed;
        float n = _noise.GetNoise1D(_time); // -1..1
        LightEnergy = _baseEnergy * (1f - Depth * 0.5f + n * Depth * 0.5f);
    }
}

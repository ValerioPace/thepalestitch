using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Whoever can work a lock (the player). The level kit sees only this, never
/// the concrete character: the same pattern as <see cref="ISurfaceWalker"/>.
/// Values are read at every tick, as the prologue did before the kit.
/// </summary>
public interface ILockpicker
{
    /// <summary>Seconds of held work that open a lock from nothing (trade, CR-030).</summary>
    float LockpickSeconds { get; }

    /// <summary>Factor on the noise this character makes (garb and trade).</summary>
    float NoiseMultiplier { get; }

    /// <summary>Where the scrape of the picks is heard from.</summary>
    Vector3 GlobalPosition { get; }

    /// <summary>The body reported as the source of the noise (<c>NoiseBus.Emit</c>).</summary>
    Node3D NoiseSource { get; }
}

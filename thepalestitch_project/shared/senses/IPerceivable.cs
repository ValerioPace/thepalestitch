using Godot;

namespace ThePaleStitch.Senses;

/// <summary>What kind of thing a sense has caught (Architecture §13.6).</summary>
public enum PerceivableKind
{
    /// <summary>Someone who should not be here: the player.</summary>
    Intruder,
}

/// <summary>
/// Anything an actor can perceive (CR-010, Architecture §13.6, guardrail G7):
/// points with a body part each, how much each stands out, whether it moves.
/// The senses know this contract, never the player's class: a corpse, an open
/// door or an ally in alarm will implement it too, and with the skeletons of M3
/// the points will follow the bones without the senses noticing.
/// </summary>
public interface IPerceivable : IBodyPoints
{
    PerceivableKind Kind { get; }

    /// <summary>Where it stands (feet).</summary>
    Vector3 GlobalPosition { get; }

    /// <summary>The physics body, left out of the occlusion rays aimed at it.</summary>
    Rid GetRid();

    /// <summary>True if point <paramref name="index"/> is head or chest: recognised when lit (D-05).</summary>
    bool IsTorso(int index);

    /// <summary>How bright point <paramref name="index"/> looks to an observer, 0..1.</summary>
    float PointSalience(int index);

    /// <summary>Horizontal speed, m/s: movement catches the eye.</summary>
    float GroundSpeed { get; }

    /// <summary>Crouched: points lower, felt presence smaller.</summary>
    bool Crouched { get; }
}

/// <summary>Where the perceivable things are found.</summary>
public static class Perceivables
{
    /// <summary>Scene group of every <see cref="IPerceivable"/> node.</summary>
    public const string Group = "perceivable";
}

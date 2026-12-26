using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// What an archer sees of his man, and what an arrow does to him (M2.14,
/// CR-064). The kit never knows the concrete character (G5), as with
/// <see cref="IRoofWalker"/>.
/// </summary>
public interface IArrowTarget
{
    /// <summary>Under the feet, world position.</summary>
    Vector3 Feet { get; }
    /// <summary>The top of the head, world position: with <see cref="Feet"/>, the body an arrow meets.</summary>
    Vector3 Crown { get; }
    /// <summary>The chest: where the archers aim.</summary>
    Vector3 Chest { get; }
    /// <summary>His velocity, m/s.</summary>
    Vector3 Motion { get; }
    /// <summary>Whether he is in the air of a jump: no arrow leaves for a man who cannot turn.</summary>
    bool InAir { get; }
    /// <summary>Whether his chest is out of the light: the archer cannot follow him and aims where he last saw him.</summary>
    bool InShadow { get; }
    /// <summary>An arrow struck: health lost, points, and the seconds of stagger before the trade's factor.</summary>
    void Wound(float damage, float staggerSeconds);
}

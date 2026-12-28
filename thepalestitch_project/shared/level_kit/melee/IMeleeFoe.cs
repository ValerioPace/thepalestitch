using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Whoever the staff can strike (M2.20, CR-070): the same contract for a rat
/// and for a man. The staff never knows which one it is, except to count the
/// men it has felled (<see cref="IsMan"/>).
/// </summary>
public interface IMeleeFoe
{
    /// <summary>Under his feet, world position.</summary>
    Vector3 Place { get; }
    /// <summary>Whether he can be struck: false once he is down, or not there yet.</summary>
    bool Standing { get; }
    /// <summary>A man, not an animal: the staff lasts so many of them.</summary>
    bool IsMan { get; }
    /// <summary>
    /// A blow lands. <paramref name="manWeight"/> is how many blows it counts
    /// for on a man (the garrotter's counts for more). True if it put him down.
    /// </summary>
    bool Struck(Vector3 from, float manWeight);
}

/// <summary>
/// Whom the rats and the swords are after (M2.20). The kit never knows the
/// concrete character (G5), as with <see cref="IArrowTarget"/>.
/// </summary>
public interface IMeleeTarget
{
    /// <summary>Under his feet, world position.</summary>
    Vector3 Feet { get; }
    /// <summary>His velocity, m/s: a rat leaps where he is going.</summary>
    Vector3 Motion { get; }
    /// <summary>False once he is dead: they leave him alone.</summary>
    bool Alive { get; }
    /// <summary>× what a rat's bite takes, from the trade (D-54: the poisoner's blood is no meal).</summary>
    float BiteScale { get; }
    /// <summary>Health lost, points, and the seconds of stagger before the trade's factor.</summary>
    void Wound(float damage, float staggerSeconds);
}

/// <summary>Who can take a staff in hand (M2.20).</summary>
public interface IStaffBearer
{
    /// <summary>The staff is in his hands: from now on he can strike the foes of <paramref name="ring"/>.</summary>
    void TakeStaff(MeleeRing ring);
}

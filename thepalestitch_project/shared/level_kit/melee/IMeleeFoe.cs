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
    /// <summary>Whether a blow from there would find him open (D-63); a rat never is, one blow is enough for it.</summary>
    bool OpenTo(Vector3 from);
    /// <summary>
    /// A blow of the staff lands, struck from <paramref name="from"/>. Who is
    /// struck knows whether it was well placed. True if it put him down.
    /// </summary>
    bool Struck(Vector3 from, StaffBlow blow);
    /// <summary>The blow took the one beside him: an animal draws back (M2.16, revision 4).</summary>
    void Flinch(Vector3 from);
    /// <summary>Whether he is after the target now.</summary>
    bool Roused { get; }
}

/// <summary>What a blow of the staff counts for on a man, from the trade (D-63): any blow, and one on a man who is open.
/// <paramref name="Chosen"/>: he was open already when the swing began, which is when whoever strikes sees it.</summary>
public readonly record struct StaffBlow(float Plain, float WellPlaced, bool Chosen = false);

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
    /// <summary>He has a staff in his hands.</summary>
    bool Armed { get; }
    /// <summary>They are upon him: only this share of his pace is left, 1 = all of it.</summary>
    void Hamper(float paceShare) { }
}

/// <summary>Who can take a staff in hand (M2.20).</summary>
public interface IStaffBearer
{
    /// <summary>The staff is in his hands: from now on he can strike the foes of <paramref name="ring"/>.</summary>
    void TakeStaff(MeleeRing ring);
}

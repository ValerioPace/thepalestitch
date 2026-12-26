namespace ThePaleStitch.Rules;

/// <summary>
/// Pure arithmetic of the jump (M2.7, CR-050; Design n. 6 §3; Technical Guide §18.5).
/// Two invisible helps make it fair: the jump still counts a short while after
/// the feet have left an edge (the "coyote" time) and when the key is pressed a
/// short while before touching ground (the buffer). Both are two timers the
/// player advances in its physics step; this class only says how they move and
/// when they give a jump. No Godot types, no state; covered by unit tests.
/// </summary>
public static class JumpRules
{
    /// <summary>A timer that has not started, or has been used up: never within any tolerance.</summary>
    public const float Never = float.PositiveInfinity;

    /// <summary>Seconds since the feet last touched ground: zero on the ground, growing in the air.</summary>
    public static float SinceGround(float previous, bool grounded, float dt) =>
        grounded ? 0f : previous + dt;

    /// <summary>Seconds since the jump key was pressed: zero in the step of the press, then growing.</summary>
    public static float SincePress(float previous, bool pressed, float dt) =>
        pressed ? 0f : previous + dt;

    /// <summary>
    /// Whether the jump starts in this step: it must be enabled by the level,
    /// the legs must be free (<paramref name="inputLocked"/> false), the ground
    /// must be at most <paramref name="coyoteSeconds"/> behind and the press at
    /// most <paramref name="bufferSeconds"/> behind. The caller then sets both
    /// timers to <see cref="Never"/>, so one press gives one jump.
    /// </summary>
    public static bool Takes(bool enabled, bool inputLocked, float sinceGround, float sincePress,
        float coyoteSeconds, float bufferSeconds) =>
        enabled && !inputLocked && sinceGround <= coyoteSeconds && sincePress <= bufferSeconds;

    /// <summary>
    /// Vertical speed right after the take-off, m/s: the push replaces whatever
    /// the body had, so a jump from the coyote time is as high as one from the ground.
    /// </summary>
    public static float TakeOff(float push) => push;

    /// <summary>Height of the jump above the take-off, metres: <c>v² / 2g</c> (4.2 m/s → 0.9 m).</summary>
    public static float Apex(float push, float gravity) => push * push / (2f * gravity);
}

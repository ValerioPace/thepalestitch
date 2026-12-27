using System;
using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Core;

/// <summary>
/// Typed events of the game (CR-010, Architecture §13.2): who changes something
/// tells it here, whoever shows or reacts listens. The HUD knows nothing of the
/// player or the guards, only these events; the level learns of an alarm from
/// any actor without knowing its class.
///
/// The events are static, so they outlive scenes: every listener subscribes in
/// <c>_EnterTree</c> and unsubscribes in <c>_ExitTree</c>. They carry values,
/// never decisions: nothing of the gameplay depends on who listens (G2).
/// </summary>
public static class GameEvents
{
    /// <summary>What the play screen shows about the player, once per physics step.</summary>
    /// <param name="Visibility">0..1, the eye.</param>
    /// <param name="Noise">0..1, the noise bar.</param>
    /// <param name="StanceKey">Translation key of the stance.</param>
    /// <param name="SurfaceKey">Translation key of the ground underfoot.</param>
    /// <param name="PromptKey">Translation key of the action in reach, or empty.</param>
    public readonly record struct PlayerStatus(float Visibility, float Noise, string StanceKey, string SurfaceKey, string PromptKey);

    public static event Action<PlayerStatus> PlayerChanged;

    /// <summary>
    /// The player's breath changed (M2.7, CR-063, D-48): value and most, in
    /// points. Raised only when one of the two changes, not every step; the HUD
    /// shows the thinning thread while the value is below the most.
    /// </summary>
    public static event Action<float, float> StaminaChanged;

    /// <summary>
    /// The player was wounded (M2.14, CR-063): health left and most, in points.
    /// At zero he is dead: the level ends the attempt, the HUD tears the thread.
    /// </summary>
    public static event Action<float, float> HealthChanged;

    /// <summary>The player took a staff in hand, or has it no more: broken (M2.20, CR-070).</summary>
    public static event Action<bool> StaffChanged;

    /// <summary>An actor's suspicion changed (0..1).</summary>
    public static event Action<Node, float> SuspicionChanged;

    /// <summary>
    /// An actor's alert level changed one or more steps (CR-025, D-07). For the
    /// level, the tools and future allies; the HUD does not listen (D-07b).
    /// </summary>
    public static event Action<Node, AlertLevel> AlertLevelChanged;

    /// <summary>An actor raised the alarm.</summary>
    public static event Action<Node> AlarmRaised;

    /// <summary>An actor left the scene (dead, freed): forget it.</summary>
    public static event Action<Node> ActorLeft;

    public static void Player(in PlayerStatus status) => PlayerChanged?.Invoke(status);
    public static void Stamina(float value, float max) => StaminaChanged?.Invoke(value, max);
    public static void Health(float value, float max) => HealthChanged?.Invoke(value, max);
    public static void Staff(bool held) => StaffChanged?.Invoke(held);
    public static void Suspicion(Node actor, float value) => SuspicionChanged?.Invoke(actor, value);
    public static void AlertLevel(Node actor, AlertLevel level) => AlertLevelChanged?.Invoke(actor, level);
    public static void Alarm(Node actor) => AlarmRaised?.Invoke(actor);
    public static void Left(Node actor) => ActorLeft?.Invoke(actor);
}

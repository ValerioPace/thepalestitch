using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A lock to pick (CR-014): an <see cref="Interactable"/> that, once used by
/// an <see cref="ILockpicker"/>, advances while the interact action is held,
/// scrapes a <see cref="NoiseKind.Tool"/> noise at a steady beat, gives up on
/// the move-back action and opens at full progress.
///
/// It knows no camera and no HUD: the level listens to the C# events and
/// drives the first-person view, the prompt and the progress bar. Progress
/// is kept across attempts (letting go and coming back resumes the work).
///
/// It advances in <c>_PhysicsProcess</c> (FIX-007): progress, scrapes and
/// the give-up check run once per physics step, so the time a lock takes and
/// the noises it makes do not depend on the frame rate, and the listeners of
/// <see cref="NoiseBus"/> cast their rays inside the physics step. A level
/// that masks the scrapes with an <see cref="AmbientNoiseSource"/> gives that
/// source a lower <c>process_physics_priority</c> than the lock (Guide §23).
/// </summary>
[GlobalClass]
public partial class LockInteraction : Interactable
{
    /// <summary>Open-air radius of one scrape before the character's noise factor, metres.</summary>
    [Export] public float NoiseRadius = 2.2f;

    /// <summary>Seconds between two scrapes while the picks are working.</summary>
    [Export] public float NoiseEvery = 0.6f;

    /// <summary>
    /// Fixed seconds of held work to open, before <see cref="WorkScale"/> (M2.5,
    /// the dormer shutter); 0 = the picker's own <c>LockpickSeconds</c> (a lock).
    /// </summary>
    [Export] public float WorkSeconds;

    /// <summary>× <see cref="WorkSeconds"/>, set by the level from the difficulty (<c>HeldWorkScale</c>); unused when <see cref="WorkSeconds"/> is 0.</summary>
    public float WorkScale { get; set; } = 1f;

    /// <summary>Raised when an attempt starts (the level enters first person).</summary>
    public event Action Started;

    /// <summary>Raised after every tick of held work, with the new progress (0..1, may pass 1).</summary>
    public event Action<float> Progress;

    /// <summary>Raised when the picker gives up with the move-back action.</summary>
    public event Action Cancelled;

    /// <summary>Raised once, when the lock gives. The lock is then disabled.</summary>
    public event Action Opened;

    /// <summary>True while an attempt is in progress.</summary>
    public bool Picking { get; private set; }

    /// <summary>True once the lock has given.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Work done so far, 0 = untouched, 1 = open. Kept across attempts.</summary>
    public float Fraction { get; private set; }

    private ILockpicker _picker;
    private float _scrapeTimer;
    private bool _stopped;

    public override void _EnterTree() => Interacted += OnInteracted;

    public override void _ExitTree() => Interacted -= OnInteracted;

    private void OnInteracted(Node3D who)
    {
        if (who is ILockpicker picker) Begin(picker);
    }

    /// <summary>
    /// Starts an attempt by <paramref name="picker"/>. Ignored while one is in
    /// progress, once open, or after <see cref="Stop"/>.
    /// </summary>
    public void Begin(ILockpicker picker)
    {
        if (Picking || IsOpen || _stopped || picker == null) return;
        _picker = picker;
        Picking = true;
        _scrapeTimer = LockRules.FirstScrapeTimer;
        Started?.Invoke();
    }

    /// <summary>
    /// He is torn away from the work (M2.16: the flood): as when he steps back,
    /// what is done stays and <see cref="Cancelled"/> is raised.
    /// </summary>
    public void TearAway()
    {
        if (!Picking) return;
        Picking = false;
        Cancelled?.Invoke();
    }

    /// <summary>
    /// Ends any attempt without raising events and refuses new ones: the match
    /// is over (the alarm). The level restores the view itself.
    /// </summary>
    public void Stop()
    {
        Picking = false;
        _stopped = true;
    }

    /// <summary>
    /// One physics step of held work. <c>IsActionJustPressed</c> called inside
    /// the physics step compares against the physics tick counter, so a press
    /// made between two steps is seen by the next step, once.
    /// </summary>
    public override void _PhysicsProcess(double delta)
    {
        if (!Picking) return;
        float dt = (float)delta;

        if (Input.IsActionJustPressed(InputActions.MoveBack))
        {
            Picking = false;
            Cancelled?.Invoke();
            return;
        }

        if (!Input.IsActionPressed(InputActions.Interact)) return;

        Fraction = LockRules.Advance(Fraction, dt, LockRules.WorkSeconds(WorkSeconds, WorkScale, _picker.LockpickSeconds));
        Progress?.Invoke(Fraction);

        if (LockRules.ScrapeDue(ref _scrapeTimer, dt, NoiseEvery))
            NoiseBus.Emit(_picker.GlobalPosition, LockRules.ScrapeRadius(NoiseRadius, _picker.NoiseMultiplier), NoiseKind.Tool, _picker.NoiseSource);

        if (LockRules.IsOpen(Fraction)) Open();
    }

    private void Open()
    {
        IsOpen = true;
        Picking = false;
        Enabled = false;
        Opened?.Invoke();
    }
}

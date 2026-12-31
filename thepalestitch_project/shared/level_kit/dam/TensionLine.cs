using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The taut rope that holds a dam (M2.19, CR-065, D-62; Design n. 9 §5): to be
/// eased, not cut. Held, the action lets it run; let go once a length has run,
/// it bites again. The boards bear it for a while and groan until they have
/// settled: held too long, or taken again too soon, the rope is lost.
///
/// It knows no water: what follows is for <see cref="Dam"/>. It knows no camera
/// and no HUD either, and advances in the physics step (G8).
/// </summary>
[GlobalClass]
public partial class TensionLine : HandWork
{
    /// <summary>The numbers: <c>tension.tres</c>.</summary>
    [Export] public TensionDef Def { get; set; }

    /// <summary>The length has run: now is the time to let go.</summary>
    public event Action Ran;
    /// <summary>He has let go in time: how many lengths are out.</summary>
    public event Action<int> Eased;
    /// <summary>The rope no longer holds, once: all eased (false) or lost (true).</summary>
    public event Action<bool> Gone;

    private float _held;
    private bool _fresh;

    public bool IsGone { get; private set; }
    /// <summary>Lengths let out so far.</summary>
    public int Done { get; private set; }
    /// <summary>Whether it runs now, and share of the present length that has run.</summary>
    public bool Running { get; private set; }
    public float Share { get; private set; }
    /// <summary>Strain on the boards, 0 = settled, 1 = lost.</summary>
    public float Strain => Def == null ? 0f : Mathf.Clamp(_strain / Def.LostAt, 0f, 1f);
    /// <summary>The boards have not settled yet.</summary>
    public bool Groaning => TensionRules.Groans(_strain);
    private float _strain;

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        if (Def == null) GD.PushError($"TensionLine {Name}: Def (tension.tres) is needed.");
    }

    protected override bool HasNumbers => Def != null && !IsGone;

    protected override void Taken()
    {
        _fresh = false;
        _held = Share = 0f;
    }

    protected override void Rested()
    {
        Running = false;
        _held = Share = 0f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (Working && !Running && Input.IsActionJustPressed(InputActions.MoveBack))
            Leave();
        bool down = Working && Input.IsActionPressed(InputActions.Interact);
        if (!down) _fresh = true;
        bool was = Running;
        Running = down && _fresh;
        _strain = TensionRules.Strain(_strain, Running, Def.EaseRate, dt);

        if (Running)
        {
            bool ran = _held >= Def.PullSeconds;
            _held += dt;
            Share = TensionRules.Share(_held, Def.PullSeconds);
            if (!ran && _held >= Def.PullSeconds) Ran?.Invoke();
            if (TensionRules.Lost(_strain, Def.LostAt)) End(lost: true);
            return;
        }
        if (was)
        {
            PullEnd end = TensionRules.LetGo(_held, Def.PullSeconds);
            _held = Share = 0f;
            if (end == PullEnd.Eased)
            {
                Done++;
                Eased?.Invoke(Done);
                if (Done >= Def.Pulls)
                {
                    End(lost: false);
                    return;
                }
            }
        }
        // Left alone the boards settle, then there is nothing to do.
        if (!Working && !Groaning) SetPhysicsProcess(false);
    }

    private void End(bool lost)
    {
        IsGone = true;
        Enabled = false;
        if (lost) NoiseBus.Emit(Picker.GlobalPosition, Def.LostNoise * Picker.NoiseMultiplier, NoiseKind.Impact, Picker.NoiseSource);
        // First out of the hands, then the water: the level is back in the open when it comes.
        Leave();
        SetPhysicsProcess(false);
        Gone?.Invoke(lost);
    }
}

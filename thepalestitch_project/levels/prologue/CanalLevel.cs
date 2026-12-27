using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;
using ThePaleStitch.UI;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// The abbey channel, moment H of the prologue in graybox (M2.16, CR-065,
/// Design n. 9): from the shaft under the drain of the market (H0) down the
/// water to the makeshift dam (H4). Like <see cref="RooftopsLevel"/> it holds no
/// mechanics of its own: it wires kit components configured in the scene.
/// <list type="bullet">
/// <item>the drain of the market comes here with <see cref="LevelAttempt.LeaveTo"/>
/// (<see cref="ScenePath"/>, <see cref="SectionCanal"/>); with no section asked
/// for, the channel declares <c>canal</c> itself;</item>
/// <item>the sections <c>basin</c> (H2) and <c>sluice</c> (H4) start with a
/// <see cref="Checkpoint"/>; at load the player goes to the marker;</item>
/// <item>nobody jumps down here (D-47);</item>
/// <item>the dam gives to a plain lock of the kit until M2.19
/// (<see cref="LockInteraction"/>). Open, it raises <see cref="Finished"/> once:
/// the provisional end of the graybox. The attempt ends
/// (<see cref="LevelAttempt.End"/> deletes the save), the banner shows and the
/// game goes home after <see cref="EndSeconds"/>, as the drain did before M2.16.</item>
/// </list>
/// </summary>
public partial class CanalLevel : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    [Export] public NodePath HudPath;
    [Export] public NodePath AttemptPath;
    /// <summary>The provisional lock of the dam, at the end of the channel.</summary>
    [Export] public NodePath DamPath;
    /// <summary>Seconds the end banner stays before the menu.</summary>
    [Export] public double EndSeconds = 7.0;
    /// <summary>Seconds of each half of the fade to the menu after the end banner.</summary>
    [Export] public float EndFade = 1.2f;

    /// <summary>The scene of the channel, for the level that leads here (the drain of the market).</summary>
    public const string ScenePath = "res://levels/prologue/canal.tscn";
    /// <summary>The first section, at the foot of the shaft (H0).</summary>
    public const string SectionCanal = "canal";
    /// <summary>The section of the infirmary's fork (H2), before the basin.</summary>
    public const string SectionBasin = "basin";
    /// <summary>The section of the dam (H4).</summary>
    public const string SectionSluice = "sluice";

    private const string ObjectiveWater = "PROLOGUE_OBJ_CANAL";
    private const string ObjectiveDam = "PROLOGUE_OBJ_DAM";
    private const string HintDam = "HINT_DAM";
    private const string EndTitle = "PROLOGUE_DAM_END_TITLE";
    private const string EndBody = "PROLOGUE_DAM_END_BODY";

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private LevelAttempt _attempt;
    private LockInteraction _dam;
    private bool _loading;

    /// <summary>Raised once, in the physics step the dam gives.</summary>
    public event Action Finished;

    /// <summary>True once <see cref="Finished"/> has been raised.</summary>
    public bool Escaped { get; private set; }

    public override void _EnterTree() => GameEvents.HealthChanged += OnHealthChanged;

    public override void _Ready()
    {
        _attempt = GetNode<LevelAttempt>(AttemptPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _rig = GetNodeOrNull<CameraRig>(RigPath);
        _hud = GetNodeOrNull<Hud>(HudPath);
        _dam = GetNode<LockInteraction>(DamPath);
        _attempt.Caught += OnCaught;
        _attempt.SectionStarted += OnSectionStarted;
        _dam.Started += OnDamStarted;
        _dam.Progress += OnWork;
        _dam.Cancelled += OnDamLeft;
        _dam.Opened += OnDamOpened;
        _player.JumpEnabled = false;

        // LevelAttempt connected to the root's ready in its _EnterTree, before
        // this: at our turn it has already started the section it was asked for.
        _loading = true;
        Connect(Node.SignalName.Ready, Callable.From(OnLevelReady), (uint)ConnectFlags.OneShot);
    }

    public override void _ExitTree()
    {
        GameEvents.HealthChanged -= OnHealthChanged;
        if (_attempt != null)
        {
            _attempt.Caught -= OnCaught;
            _attempt.SectionStarted -= OnSectionStarted;
        }
        if (_dam != null)
        {
            _dam.Started -= OnDamStarted;
            _dam.Progress -= OnWork;
            _dam.Cancelled -= OnDamLeft;
            _dam.Opened -= OnDamOpened;
        }
    }

    /// <summary>Every node is ready: with no section asked for, the channel starts its own.</summary>
    private void OnLevelReady()
    {
        if (_attempt.Section.Length == 0) _attempt.EnterSection(SectionCanal);
        _loading = false;
    }

    /// <summary>A section starts: at load the player goes to its marker, the camera with him.</summary>
    private void OnSectionStarted(string id)
    {
        if (_loading && _attempt.FindSection(id) is { } marker)
        {
            _player.GlobalPosition = marker.GlobalPosition + Vector3.Up * 0.05f;
            _player.Velocity = Vector3.Zero;
            _player.ResetPhysicsInterpolation();
            if (_rig != null) _rig.GlobalPosition = marker.GlobalPosition;
        }
        _hud?.SetObjective(id == SectionSluice ? ObjectiveDam : ObjectiveWater);
    }

    // ------------------------------------------------ the dam

    private void OnWork(float fraction) => _hud?.SetProgress(fraction);

    private void OnDamStarted()
    {
        _player.InputLocked = true;
        _hud?.SetContextHint(HintDam);
        _hud?.SetProgress(_dam.Fraction);
    }

    /// <summary>He lets go: the work done stays.</summary>
    private void OnDamLeft()
    {
        _player.InputLocked = false;
        _hud?.SetContextHint("");
        _hud?.SetProgress(-1f);
    }

    /// <summary>The dam gives, in the physics step: the provisional end of the graybox (until M2.19).</summary>
    private void OnDamOpened()
    {
        if (_attempt.Over) return;
        Escaped = true;
        Finished?.Invoke();
        _attempt.End();
        Still();
        if (_hud == null) return;
        _hud.SetProgress(-1f);
        _hud.SetContextHint("");
        _hud.ShowBanner(EndTitle, EndBody);
        After(EndSeconds, () => SceneRouter.Instance?.GoHome(EndFade));
    }

    // ------------------------------------------------ the end of an attempt

    /// <summary>With no health left the attempt is lost.</summary>
    private void OnHealthChanged(float value, float max)
    {
        if (HealthRules.Dead(value)) _attempt?.Fail();
    }

    /// <summary>The attempt is lost: <see cref="LevelAttempt"/> restarts the channel from the section held.</summary>
    private void OnCaught(Node actor)
    {
        _dam.Stop();
        Still();
    }

    /// <summary>Nothing moves any more: the attempt is over.</summary>
    private void Still()
    {
        if (_rig is { FirstPerson: true }) _rig.ExitFirstPerson();
        _player.InputLocked = true;
    }

    /// <summary>Runs <paramref name="action"/> later, unless the level is gone by then (FIX-014).</summary>
    private void After(double seconds, Action action)
    {
        var timer = new Timer { WaitTime = seconds, OneShot = true, ProcessMode = ProcessModeEnum.Always };
        timer.Timeout += action;
        AddChild(timer);
        timer.Start();
    }
}

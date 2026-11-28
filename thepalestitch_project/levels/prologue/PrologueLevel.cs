using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;
using ThePaleStitch.UI;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// Prologue, graybox slice: the street, the watchman, the wool merchant's door.
/// Teaches light, sound and the first-person cut, then stops at the lock.
/// What happens behind the door is described in docs/design.
/// </summary>
public partial class PrologueLevel : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    [Export] public NodePath HudPath;
    [Export] public NodePath DoorPath;
    [Export] public NodePath NavRegionPath;

    [ExportGroup("Abbey bell")]
    /// <summary>Seconds between two tollings. While it tolls, footsteps carry less.</summary>
    [Export] public float BellEvery = 32f;
    [Export] public float BellSeconds = 7f;

    [ExportGroup("Lock")]
    [Export] public float LockNoiseRadius = 2.2f;
    [Export] public float LockNoiseEvery = 0.6f;

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private Interactable _door;

    private float _clock;
    private float _bellTimer;
    private float _bellLeft;
    private int _hintIndex;
    private bool _picking;
    private float _pickProgress;
    private float _pickNoise;
    private bool _over;

    // Tutorial lines, shown once each when the player has walked this far east.
    private static readonly (float X, string Key)[] Hints =
    {
        (-100f, "HINT_MOVE"),
        (-16f, "HINT_LIGHT"),
        (-13f, "HINT_SURFACE"),
        (-8f, "HINT_WATCH"),
        (-2f, "HINT_LOOK"),
        (15f, "HINT_DOOR"),
    };

    /// <summary>A new seed for every attempt (D-10), before the guards are ready.</summary>
    public override void _EnterTree()
    {
        RunSeed.Begin();
        GameEvents.AlarmRaised += OnAlarm;
    }

    /// <summary>True once the merchant's lock has given (playability bench).</summary>
    public bool DoorOpened { get; private set; }

    /// <summary>True while the abbey bell is tolling.</summary>
    public bool BellRinging => _bellLeft > 0f;

    /// <summary>Seconds until the next toll starts (0 while it rings).</summary>
    public float SecondsToBell => _bellLeft > 0f ? 0f : Mathf.Max(0f, _bellTimer);

    public override void _Ready()
    {
        NoiseBus.Reset();
        _bellTimer = BellEvery * 0.5f;

        _player = GetNode<PlayerController>(PlayerPath);
        _rig = GetNode<CameraRig>(RigPath);
        _hud = GetNode<Hud>(HudPath);
        _door = GetNode<Interactable>(DoorPath);

        // The navigation mesh is baked from the level's static bodies at load:
        // move a wall in the editor and the watch walks round it, no manual bake.
        if (GetNodeOrNull<NavigationRegion3D>(NavRegionPath) is { } region)
            region.BakeNavigationMesh(false);

        _door.Interacted += OnDoorUsed;
        _rig.ViewChanged += OnViewChanged;

        _hud.SetObjective("PROLOGUE_OBJ_REACH");
    }

    public override void _ExitTree()
    {
        GameEvents.AlarmRaised -= OnAlarm;
        NoiseBus.Reset();
    }

    public override void _Process(double delta)
    {
        if (_over) return;
        float dt = (float)delta;
        _clock += dt;

        UpdateHints();
        UpdateBell(dt);
        if (_picking) UpdateLock(dt);
    }

    private void UpdateHints()
    {
        if (_picking || _hintIndex >= Hints.Length || _clock < 1.0f) return;
        if (_player.GlobalPosition.X < Hints[_hintIndex].X) return;
        _hud.Notify(Hints[_hintIndex].Key, 8f);
        _hintIndex++;
    }

    private void UpdateBell(float dt)
    {
        if (_bellLeft > 0f)
        {
            _bellLeft -= dt;
            // Swell in, hold, die away.
            float t = 1f - _bellLeft / BellSeconds;
            NoiseBus.AmbientMask = Mathf.Clamp(Mathf.Min(t * 4f, (1f - t) * 3f), 0f, 1f);
            if (_bellLeft <= 0f)
            {
                NoiseBus.AmbientMask = 0f;
                _hud.SetBell(false);
            }
            return;
        }

        _bellTimer -= dt;
        if (_bellTimer > 0f) return;
        _bellTimer = BellEvery;
        _bellLeft = BellSeconds;
        _hud.SetBell(true);
    }

    private void OnDoorUsed(Node3D who)
    {
        if (_picking || _over) return;
        _picking = true;
        _pickNoise = 0f;
        _rig.EnterFirstPerson(_door.LookTarget, scripted: true);
        _hud.SetObjective("PROLOGUE_OBJ_PICK");
        _hud.SetContextHint("HINT_LOCKPICK");
        _hud.SetProgress(_pickProgress);
    }

    private void UpdateLock(float dt)
    {
        if (Input.IsActionJustPressed(InputActions.MoveBack))
        {
            _picking = false;
            _rig.ExitFirstPerson();
            _hud.SetProgress(-1f);
            _hud.SetContextHint("");
            _hud.SetObjective("PROLOGUE_OBJ_REACH");
            return;
        }

        if (!Input.IsActionPressed(InputActions.Interact)) return;

        _pickProgress += dt / _player.Profile.LockpickSeconds;
        _hud.SetProgress(_pickProgress);

        _pickNoise -= dt;
        if (_pickNoise <= 0f)
        {
            _pickNoise = LockNoiseEvery;
            NoiseBus.Emit(_player.GlobalPosition, LockNoiseRadius * _player.Profile.NoiseMultiplier, NoiseKind.Tool, _player);
        }

        if (_pickProgress >= 1f) Finish();
    }

    private void Finish()
    {
        DoorOpened = true;
        _over = true;
        _picking = false;
        _door.Enabled = false;
        NoiseBus.AmbientMask = 0f;
        _hud.SetProgress(-1f);
        _hud.SetContextHint("");
        _hud.ShowBanner("PROLOGUE_END_TITLE", "PROLOGUE_END_BODY");
        After(7.0, () => SceneRouter.Instance.GoHome(1.2f));
    }

    /// <summary>Any actor of the scene raised the alarm (GameEvents).</summary>
    private void OnAlarm(Node actor)
    {
        if (_over) return;
        _over = true;
        _picking = false;
        if (_rig.FirstPerson) _rig.ExitFirstPerson();
        _player.InputLocked = true;
        NoiseBus.AmbientMask = 0f;
        _hud.SetProgress(-1f);
        _hud.SetContextHint("");
        _hud.ShowBanner("CAUGHT_TITLE", "CAUGHT_BODY");
        After(4.0, () => SceneRouter.Instance.Restart());
    }

    private void OnViewChanged(bool firstPerson) => _hud.SetFirstPerson(firstPerson);

    /// <summary>
    /// Run <paramref name="action"/> after <paramref name="seconds"/>, unless the
    /// level is gone by then (FIX-014). The timer is a child of the level, so it
    /// dies with it: leaving to the menu during the "caught" banner must not
    /// reload the level four seconds later.
    /// </summary>
    private void After(double seconds, Action action)
    {
        var timer = new Timer { WaitTime = seconds, OneShot = true, ProcessMode = ProcessModeEnum.Always };
        timer.Timeout += action;
        AddChild(timer);
        timer.Start();
    }
}

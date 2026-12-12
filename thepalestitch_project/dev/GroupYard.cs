using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;
using ThePaleStitch.UI;

namespace ThePaleStitch.Dev;

/// <summary>
/// The group test yard (M1.7, CR-034): a walled graybox with two crossing rounds,
/// a gate with a sentry post and two dark hiding places. It does for the
/// scenarios what a level does for the game, and nothing more: a seed per
/// attempt, the navigation mesh baked at load, the alarm ends the attempt.
/// It knows no level (Architecture §13): it lives in dev/ and uses shared/ only.
/// </summary>
public partial class GroupYard : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    [Export] public NodePath HudPath;
    [Export] public NodePath NavRegionPath;

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;

    /// <summary>True once an actor of the yard has raised the alarm: the attempt is over.</summary>
    public bool Over { get; private set; }

    /// <summary>A new seed for every attempt (D-10), before the guards are ready.</summary>
    public override void _EnterTree()
    {
        RunSeed.Begin();
        GameEvents.AlarmRaised += OnAlarm;
    }

    public override void _Ready()
    {
        NoiseBus.Reset();
        _player = GetNodeOrNull<PlayerController>(PlayerPath);
        _rig = GetNodeOrNull<CameraRig>(RigPath);
        _hud = GetNodeOrNull<Hud>(HudPath);

        // Baked from the yard's static bodies at load, as in the prologue.
        if (GetNodeOrNull<NavigationRegion3D>(NavRegionPath) is { } region)
            region.BakeNavigationMesh(false);
    }

    public override void _ExitTree()
    {
        GameEvents.AlarmRaised -= OnAlarm;
        NoiseBus.Reset();
    }

    /// <summary>Any actor of the yard raised the alarm (GameEvents): the attempt ends, as in a level.</summary>
    private void OnAlarm(Node actor)
    {
        if (Over) return;
        Over = true;
        if (_rig is { FirstPerson: true }) _rig.ExitFirstPerson();
        if (_player != null) _player.InputLocked = true;
        _hud?.ShowBanner("CAUGHT_TITLE", "CAUGHT_BODY");
        After(4.0, () => SceneRouter.Instance?.Restart());
    }

    /// <summary>Runs <paramref name="action"/> later, unless the yard is gone by then (timer child of the yard, FIX-014).</summary>
    private void After(double seconds, Action action)
    {
        var timer = new Timer { WaitTime = seconds, OneShot = true, ProcessMode = ProcessModeEnum.Always };
        timer.Timeout += action;
        AddChild(timer);
        timer.Start();
    }
}

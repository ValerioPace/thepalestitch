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
///
/// Since M1.8 (CR-014) the level holds no mechanics of its own: the round, the
/// hiding places, the bell, the tutorial lines, the objective and the lock are
/// level-kit components configured in the scene. This class only wires their
/// C# events to the HUD and the camera, and decides how the level ends.
/// It has no _Process: the bell and the lock advance in the physics step, and
/// their order (bell, lock, then the rest of the scene) is set by their
/// process_physics_priority in the scene (Guide §23, FIX-007).
/// </summary>
public partial class PrologueLevel : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    [Export] public NodePath HudPath;
    [Export] public NodePath DoorPath;
    [Export] public NodePath NavRegionPath;
    [Export] public NodePath BellPath;
    [Export] public NodePath TutorialPath;
    [Export] public NodePath ObjectivePath;

    private const string ObjectiveReach = "PROLOGUE_OBJ_REACH";
    private const string ObjectivePick = "PROLOGUE_OBJ_PICK";

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private LockInteraction _lock;
    private AmbientNoiseSource _bell;
    private Node _tutorial;
    private ObjectiveTracker _objective;

    private bool _over;

    /// <summary>A new seed for every attempt (D-10), before the guards are ready.</summary>
    public override void _EnterTree()
    {
        RunSeed.Begin();
        GameEvents.AlarmRaised += OnAlarm;
    }

    /// <summary>True once the merchant's lock has given (playability bench).</summary>
    public bool DoorOpened { get; private set; }

    /// <summary>True while the abbey bell is tolling.</summary>
    public bool BellRinging => _bell != null && _bell.Ringing;

    /// <summary>Seconds until the next toll starts (0 while it rings).</summary>
    public float SecondsToBell => _bell != null ? _bell.SecondsToNext : 0f;

    public override void _Ready()
    {
        NoiseBus.Reset();

        _player = GetNode<PlayerController>(PlayerPath);
        _rig = GetNode<CameraRig>(RigPath);
        _hud = GetNode<Hud>(HudPath);
        _lock = GetNode<LockInteraction>(DoorPath);
        _bell = GetNode<AmbientNoiseSource>(BellPath);
        _tutorial = GetNode(TutorialPath);
        _objective = GetNode<ObjectiveTracker>(ObjectivePath);

        // The navigation mesh is baked from the level's static bodies at load:
        // move a wall in the editor and the watch walks round it, no manual bake.
        if (GetNodeOrNull<NavigationRegion3D>(NavRegionPath) is { } region)
            region.BakeNavigationMesh(false);

        _lock.Started += OnLockStarted;
        _lock.Progress += OnLockProgress;
        _lock.Cancelled += OnLockCancelled;
        _lock.Opened += OnLockOpened;
        _bell.RingingChanged += OnBellChanged;
        ForEachHint(t => t.Triggered += OnHint);
        _rig.ViewChanged += OnViewChanged;

        // The tracker set its first objective in its own _Ready, before this one.
        _objective.Changed += OnObjectiveChanged;
        _hud.SetObjective(_objective.Current);
    }

    public override void _ExitTree()
    {
        GameEvents.AlarmRaised -= OnAlarm;
        NoiseBus.Reset();

        if (_lock != null)
        {
            _lock.Started -= OnLockStarted;
            _lock.Progress -= OnLockProgress;
            _lock.Cancelled -= OnLockCancelled;
            _lock.Opened -= OnLockOpened;
        }
        if (_bell != null) _bell.RingingChanged -= OnBellChanged;
        if (_tutorial != null) ForEachHint(t => t.Triggered -= OnHint);
        if (_objective != null) _objective.Changed -= OnObjectiveChanged;
        if (_rig != null) _rig.ViewChanged -= OnViewChanged;
    }

    private void ForEachHint(Action<TutorialTrigger> action)
    {
        foreach (Node child in _tutorial.GetChildren())
            if (child is TutorialTrigger trigger) action(trigger);
    }

    private void OnHint(string key, float seconds) => _hud.Notify(key, seconds);

    private void OnBellChanged(bool ringing) => _hud.SetBell(ringing);

    private void OnObjectiveChanged(string key) => _hud.SetObjective(key);

    private void OnLockStarted()
    {
        TutorialTrigger.SetPaused(_tutorial, true);
        _rig.EnterFirstPerson(_lock.LookTarget, scripted: true);
        _objective.Set(ObjectivePick);
        _hud.SetContextHint("HINT_LOCKPICK");
        _hud.SetProgress(_lock.Fraction);
    }

    private void OnLockProgress(float fraction) => _hud.SetProgress(fraction);

    private void OnLockCancelled()
    {
        _rig.ExitFirstPerson();
        _hud.SetProgress(-1f);
        _hud.SetContextHint("");
        _objective.Set(ObjectiveReach);
        TutorialTrigger.SetPaused(_tutorial, false);
    }

    private void OnLockOpened()
    {
        DoorOpened = true;
        EndMatch();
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
        EndMatch();
        _lock.Stop();
        if (_rig.FirstPerson) _rig.ExitFirstPerson();
        _player.InputLocked = true;
        NoiseBus.AmbientMask = 0f;
        _hud.SetProgress(-1f);
        _hud.SetContextHint("");
        _hud.ShowBanner("CAUGHT_TITLE", "CAUGHT_BODY");
        After(4.0, () => SceneRouter.Instance.Restart());
    }

    /// <summary>
    /// The match is over: the bell stops where it is (the mask is then cleared
    /// by the caller) and no tutorial line shows any more.
    /// </summary>
    private void EndMatch()
    {
        _over = true;
        _bell.SetPhysicsProcess(false);
        TutorialTrigger.SetPaused(_tutorial, true);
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

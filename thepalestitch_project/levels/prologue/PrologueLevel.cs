using System;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;
using ThePaleStitch.UI;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// Prologue, graybox slice: the street, the watchman, the wool merchant's door
/// and, since M2.4, his house (Design n. 4, slice P1): the lock opens the door,
/// the keyhole shows the study, the ledger bears the player's alias, the dead
/// merchant turns his head and the candle dies (moment E), and the dormer of
/// the bedchamber leads out onto the roofs (M2.7, <see cref="RooftopsLevel"/>),
/// where the prologue goes on.
///
/// Since M1.8 (CR-014) the level holds no mechanics of its own: the round, the
/// hiding places, the bell, the tutorial lines, the objective and the lock are
/// level-kit components configured in the scene. This class only wires their
/// C# events to the HUD and the camera, and decides how the level ends.
/// Since M2.4 the cycle of the attempt (seed, noise reset, navigation bake,
/// alarm and restart, sections) is the <see cref="LevelAttempt"/> node
/// <c>Attempt</c>, first child of the root (ADR-023).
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
    [Export] public NodePath AttemptPath;
    [Export] public NodePath BellPath;
    [Export] public NodePath TutorialPath;
    [Export] public NodePath ObjectivePath;
    [Export] public NodePath EntrancePath;
    [Export] public NodePath StudyDoorPath;
    [Export] public NodePath KeyholePath;
    [Export] public NodePath LedgerPath;
    [Export] public NodePath DormerPath;
    [Export] public NodePath CandlePath;
    [Export] public NodePath MerchantPath;
    /// <summary>The merchant's head block, in the visual scene (it only turns).</summary>
    [Export] public NodePath HeadPath;
    /// <summary>The candle's flame, in the visual scene.</summary>
    [Export] public NodePath FlamePath;
    /// <summary>Seconds the ledger page stays on screen before the head turns (S3).</summary>
    [Export] public float PageSeconds = 6f;
    /// <summary>Seconds the head takes to turn (S3).</summary>
    [Export] public float HeadTurnSeconds = 1.5f;
    /// <summary>The arrival of the guards of the trap (M2.5, moment F): a <see cref="TimedArrival"/>.</summary>
    [Export] public NodePath TrapArrivalPath;
    /// <summary>Seconds the subtitle of the shouts at the door stays on screen (M2.5, S4).</summary>
    [Export] public float ShoutSeconds = 4f;
    /// <summary>The dormer shutter to force before the dormer opens (M2.5, revision 2): a <see cref="LockInteraction"/> with fixed seconds.</summary>
    [Export] public NodePath ShutterForcePath;
    /// <summary>The leaf of the dormer shutter (a <see cref="DoorLeaf"/>), opened when it gives.</summary>
    [Export] public NodePath ShutterPath;
    /// <summary>Seconds of each half of the fade from the dormer to the roofs (M2.7).</summary>
    [Export] public float RoofsFade = 0.7f;
    /// <summary>The maid asleep in the kitchen (M2.8, moment D): a <see cref="Sleeper"/>.</summary>
    [Export] public NodePath MaidPath;
    /// <summary>Seconds from the start of the trap to her scream, after the hint of the bell (M2.8): only a line of text.</summary>
    [Export] public float MaidScreamAfter = 7f;
    /// <summary>Seconds the <c>!</c> stays over the maid once the trap has woken her (M2.23).</summary>
    [Export] public float MaidSignSeconds = 3f;
    /// <summary>What the player hears of her (M2.22).</summary>
    [Export] public NodePath MaidSoundsPath;
    /// <summary>The first room of the house (an <see cref="InteriorZone"/>): entering it, he hears that someone sleeps.</summary>
    [Export] public NodePath HearthRoomPath;

    private const string ObjectiveReach = "PROLOGUE_OBJ_REACH";
    private const string ObjectivePick = "PROLOGUE_OBJ_PICK";
    private const string ObjectiveStudy = "PROLOGUE_OBJ_STUDY";
    private const string ObjectiveLedger = "PROLOGUE_OBJ_LEDGER";
    private const string ObjectiveDormer = "PROLOGUE_OBJ_DORMER";
    private const string SectionHouse = "house";
    private const string SectionTrap = "trap";
    private const string ShoutAtTheDoor = "TRAP_SHOUT_DOOR";
    private const string MaidScream = "TRAP_SCREAM_MAID", HouseBreathing = "HOUSE_BREATHING";

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private LockInteraction _lock;
    private AmbientNoiseSource _bell;
    private Node _tutorial;
    private ObjectiveTracker _objective;
    private LevelAttempt _attempt;
    private DoorLeaf _entrance;
    private DoorLeaf _studyDoor;
    private PeepHole _keyhole;
    private Interactable _ledger;
    private LevelExit _dormer;
    private Light3D _candle;
    private Node3D _merchant;
    private Node3D _head;
    private Node3D _flame;
    private TimedArrival _arrival;
    private LockInteraction _shutterForce;
    private DoorLeaf _shutter;
    private Sleeper _maid;
    private MaidSounds _maidSounds;
    private InteriorZone _firstRoom;

    /// <summary>
    /// He has been told of the breathing in this game: not again when the house
    /// starts over, again when the prologue starts from the street. A plain value (ADR-022).
    /// </summary>
    private static bool _breathingTold;

    private bool _over;
    private bool _declaring;

    /// <summary>True while moment E plays: guards and bell stand still, the controls are locked (S5).</summary>
    public bool MomentPlaying { get; private set; }

    /// <summary>True once the candle of the study is out (moment E done, or the "trap" section).</summary>
    public bool CandleOut => _candle != null && !_candle.Visible;

    /// <summary>True once the merchant's lock has given (playability bench).</summary>
    public bool DoorOpened { get; private set; }

    /// <summary>True while the abbey bell is tolling.</summary>
    public bool BellRinging => _bell != null && _bell.Ringing;

    /// <summary>Seconds until the next toll starts (0 while it rings).</summary>
    public float SecondsToBell => _bell != null ? _bell.SecondsToNext : 0f;

    public override void _Ready()
    {
        _attempt = GetNode<LevelAttempt>(AttemptPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _rig = GetNode<CameraRig>(RigPath);
        _hud = GetNode<Hud>(HudPath);
        _lock = GetNode<LockInteraction>(DoorPath);
        _bell = GetNode<AmbientNoiseSource>(BellPath);
        _tutorial = GetNode(TutorialPath);
        _objective = GetNode<ObjectiveTracker>(ObjectivePath);
        _entrance = GetNode<DoorLeaf>(EntrancePath);
        _studyDoor = GetNode<DoorLeaf>(StudyDoorPath);
        _keyhole = GetNode<PeepHole>(KeyholePath);
        _ledger = GetNode<Interactable>(LedgerPath);
        _dormer = GetNode<LevelExit>(DormerPath);
        _candle = GetNode<Light3D>(CandlePath);
        _merchant = GetNode<Node3D>(MerchantPath);
        _head = GetNodeOrNull<Node3D>(HeadPath);
        _flame = GetNodeOrNull<Node3D>(FlamePath);
        _arrival = GetNode<TimedArrival>(TrapArrivalPath);
        _shutterForce = GetNode<LockInteraction>(ShutterForcePath);
        _shutter = GetNode<DoorLeaf>(ShutterPath);
        _maid = GetNode<Sleeper>(MaidPath);
        _maidSounds = GetNodeOrNull<MaidSounds>(MaidSoundsPath);
        _firstRoom = GetNode<InteriorZone>(HearthRoomPath);
        _firstRoom.Entered += OnFirstRoom;
        _shutterForce.Enabled = false;
        _dormer.Enabled = false;

        _attempt.Caught += OnCaught;
        _attempt.SectionStarted += OnSectionStarted;
        _keyhole.Started += OnKeyholeStarted;
        _keyhole.Ended += OnKeyholeEnded;
        _ledger.Interacted += OnLedgerTaken;
        _dormer.Used += OnDormerUsed;
        _lock.Started += OnLockStarted;
        _lock.Progress += OnLockProgress;
        _lock.Cancelled += OnLockCancelled;
        _lock.Opened += OnLockOpened;
        _bell.RingingChanged += OnBellChanged;
        ForEachHint(t => t.Triggered += OnHint);
        _rig.ViewChanged += OnViewChanged;
        _arrival.Warned += OnTrapWarned;
        _arrival.Entered += OnTrapEntered;
        _shutterForce.Started += OnShutterStarted;
        _shutterForce.Progress += OnLockProgress;
        _shutterForce.Cancelled += OnShutterCancelled;
        _shutterForce.Opened += OnShutterOpened;

        // The tracker set its first objective in its own _Ready, before this one.
        _objective.Changed += OnObjectiveChanged;
        _hud.SetObjective(_objective.Current);
    }

    public override void _ExitTree()
    {
        if (_attempt != null)
        {
            _attempt.Caught -= OnCaught;
            _attempt.SectionStarted -= OnSectionStarted;
        }
        if (_keyhole != null)
        {
            _keyhole.Started -= OnKeyholeStarted;
            _keyhole.Ended -= OnKeyholeEnded;
        }
        if (_ledger != null) _ledger.Interacted -= OnLedgerTaken;
        if (_dormer != null) _dormer.Used -= OnDormerUsed;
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
        if (_arrival != null)
        {
            _arrival.Warned -= OnTrapWarned;
            _arrival.Entered -= OnTrapEntered;
        }
        if (_firstRoom != null) _firstRoom.Entered -= OnFirstRoom;
        if (_shutterForce != null)
        {
            _shutterForce.Started -= OnShutterStarted;
            _shutterForce.Progress -= OnLockProgress;
            _shutterForce.Cancelled -= OnShutterCancelled;
            _shutterForce.Opened -= OnShutterOpened;
        }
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

    /// <summary>The lock gives: the door opens and the house begins (M2.4). The bell goes on.</summary>
    private void OnLockOpened()
    {
        _rig.ExitFirstPerson();
        _hud.SetProgress(-1f);
        _hud.SetContextHint("");
        EnterHouse();
        Declare(SectionHouse);
    }

    /// <summary>State of the "house" section: the entrance open, the street's tutorial over, objective the study.</summary>
    private void EnterHouse()
    {
        DoorOpened = true;
        _lock.Stop();
        _lock.Enabled = false;
        _entrance.Open();
        TutorialTrigger.SetPaused(_tutorial, true);
        _objective.Set(ObjectiveStudy);
        _maid.BeginTheNight();
    }

    /// <summary>The level declares a section during play (no teleport: the player is already there).</summary>
    private void Declare(string id)
    {
        _declaring = true;
        _attempt.EnterSection(id);
        _declaring = false;
    }

    /// <summary>
    /// A section starts. During play the level has already applied its state;
    /// at load (<see cref="LevelAttempt.RequestedSection"/>) the level puts the
    /// player on the section's marker and applies the state of its start (G-3).
    /// </summary>
    private void OnSectionStarted(string id)
    {
        if (_declaring)
        {
            // Live, at the end of moment E: the level has applied the rest already.
            if (id == SectionTrap) SpringTheTrap();
            // The lock has just given: a new game reaches the house (a restart does not pass here).
            else if (id == SectionHouse) _breathingTold = false;
            return;
        }
        if (_attempt.FindSection(id) is { } marker)
        {
            _player.GlobalPosition = marker.GlobalPosition + Vector3.Up * 0.05f;
            _player.Velocity = Vector3.Zero;
        }
        EnterHouse();
        if (id == SectionTrap)
        {
            _studyDoor.Open();
            _keyhole.Enabled = false;
            _ledger.Enabled = false;
            TurnHead(1f);
            PutOutCandle();
            ArmTheShutter();
            _objective.Set(ObjectiveDormer);
            SpringTheTrap();
        }
    }

    /// <summary>
    /// Moment F (M2.5, Design n. 4 §3 F): the abbey bell rings without pause
    /// and the guards of the round are on their way, after the written time ×
    /// the difficulty's <c>ScriptedGraceScale</c>. The same at the end of moment
    /// E and at a restart from the "trap" checkpoint: the pair (seed, section)
    /// replays the attempt (G-3, D-41).
    /// </summary>
    private void SpringTheTrap()
    {
        _bell.Hammer();
        GameState state = GameState.Instance;
        float scale = state?.Difficulty != null ? state.Difficulty.Resolve(state.Progression).ScriptedGraceScale : 1f;
        _arrival.Arrive(scale);
        // The bell has woken the maid too: her scream is a line of text, no guard hears it (M2.8).
        _maid.ScreamInTheTrap();
        var tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenInterval(MaidScreamAfter);
        tween.TweenCallback(Callable.From(OnMaidScreamed));
        var sign = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        sign.TweenInterval(MaidSignSeconds);
        sign.TweenCallback(Callable.From(_maid.EndTheScreamSign));
    }

    /// <summary>The first time in the house: someone sleeps in the kitchen. It does not say what to do (D-56).</summary>
    private void OnFirstRoom(InteriorZone zone, Node3D body)
    {
        if (_breathingTold || _attempt.Section != SectionHouse || body != _player) return;
        _breathingTold = true;
        _hud.Notify(HouseBreathing, ShoutSeconds);
    }

    private void OnMaidScreamed()
    {
        if (_over) return;
        _maidSounds?.Scream();
        _hud.Notify(MaidScream, ShoutSeconds);
    }

    /// <summary>
    /// After moment E the dormer is shut by its shutter (revision 2): it must be
    /// forced, a held and noisy work (<see cref="LockInteraction"/> with the
    /// scene's fixed seconds × the difficulty's <c>HeldWorkScale</c>); the dormer
    /// opens once it gives.
    /// </summary>
    private void ArmTheShutter()
    {
        if (_shutter.IsOpen) return;
        GameState state = GameState.Instance;
        _shutterForce.WorkScale = state?.Difficulty != null ? state.Difficulty.Resolve(state.Progression).HeldWorkScale : 1f;
        _shutterForce.Enabled = true;
        _dormer.Enabled = false;
    }

    private void OnShutterStarted()
    {
        _player.InputLocked = true;
        _hud.SetContextHint("HINT_FORCE_SHUTTER");
        _hud.SetProgress(_shutterForce.Fraction);
    }

    private void OnShutterCancelled()
    {
        _player.InputLocked = false;
        _hud.SetProgress(-1f);
        _hud.SetContextHint("");
    }

    /// <summary>The shutter gives: it opens and the dormer is the way out.</summary>
    private void OnShutterOpened()
    {
        _player.InputLocked = false;
        _hud.SetProgress(-1f);
        _hud.SetContextHint("");
        _shutter.Open();
        _dormer.Enabled = true;
    }

    /// <summary>
    /// The first of them sets foot in the house: the bell stops dead (M2.24, D-64), and does not
    /// toll again in this attempt. From here on every noise is heard, the shutter first of all.
    /// </summary>
    private void OnTrapEntered(Node man)
    {
        if (!_bell.Hammering) return;
        _bell.StopHammer();
        _bell.SetPhysicsProcess(false);
    }

    /// <summary>A few seconds before they come in, the guards shout at the door (S4); the shouts inside are the actors' own.</summary>
    private void OnTrapWarned() => _hud.Notify(ShoutAtTheDoor, ShoutSeconds);

    private void OnKeyholeStarted()
    {
        _player.InputLocked = true;
        _hud.SetFirstPerson(true);
        _hud.SetContextHint("HINT_KEYHOLE");
    }

    /// <summary>After the look the study door opens (one look is enough), and the ledger is the objective.</summary>
    private void OnKeyholeEnded()
    {
        _player.InputLocked = false;
        _hud.SetFirstPerson(false);
        _hud.SetContextHint("");
        _keyhole.Enabled = false;
        _studyDoor.Open();
        _objective.Set(ObjectiveLedger);
    }

    /// <summary>
    /// Moment E in graybox (Design n. 4 §3 E): first person on the ledger, the
    /// page with the alias, then the head turns towards the player and the candle
    /// dies as it ends. The guards and the bell stand still meanwhile (S5: their
    /// ProcessMode, not SceneTree.Paused); the sequence runs in the physics step.
    /// </summary>
    private void OnLedgerTaken(Node3D who)
    {
        if (MomentPlaying || !_ledger.Enabled) return;
        MomentPlaying = true;
        _ledger.Enabled = false;
        Freeze(true);
        _rig.EnterFirstPerson(_merchant.GetNode<Node3D>("Ledger").GlobalPosition, scripted: true);
        _hud.Notify(LedgerPage(), PageSeconds);

        float from = _head != null ? _head.Rotation.Y : 0f;
        var tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenInterval(PageSeconds);
        tween.TweenMethod(Callable.From<float>(TurnHead), 0f, 1f, HeadTurnSeconds);
        tween.TweenCallback(Callable.From(EndMoment));
    }

    private void EndMoment()
    {
        PutOutCandle();
        Freeze(false);
        _rig.ExitFirstPerson();
        MomentPlaying = false;
        ArmTheShutter();
        _objective.Set(ObjectiveDormer);
        Declare(SectionTrap);
    }

    /// <summary>The page of the ledger with the chosen alias, translated (CharacterCatalog.AliasKey).</summary>
    public string LedgerPage()
    {
        string alias = GameState.Instance?.Profile?.Alias ?? CharacterCatalog.Aliases[0];
        return Tr("LEDGER_PAGE").Replace("{nickname}", Tr(CharacterCatalog.AliasKey(alias)));
    }

    /// <summary>Turns the head block towards the player's collar, <paramref name="t"/> from 0 to 1.</summary>
    private void TurnHead(float t)
    {
        if (_head == null) return;
        Vector3 to = _player.GlobalPosition - _merchant.GetNode<Node3D>("Head").GlobalPosition;
        float target = Mathf.Atan2(to.X, to.Z);
        _head.Rotation = new Vector3(0f, Mathf.LerpAngle(0f, target, t), 0f);
    }

    private void PutOutCandle()
    {
        _candle.Visible = false;
        if (_flame != null) _flame.Visible = false;
    }

    /// <summary>Stops or restarts the guards, the maid and the bell (S5).</summary>
    private void Freeze(bool frozen)
    {
        var mode = frozen ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
        foreach (Node guard in GetTree().GetNodesInGroup(Watchman.Group)) guard.ProcessMode = mode;
        _maid.ProcessMode = mode;
        _bell.ProcessMode = mode;
    }

    /// <summary>
    /// The dormer: the player climbs out onto the roofs (M2.7, moment G), with
    /// no banner and no menu. <see cref="LevelAttempt.LeaveTo"/> keeps the save
    /// on disk (the last checkpoint of the house) until the roofs enter their
    /// section <see cref="RooftopsLevel.SectionRoofs"/>, which overwrites it.
    /// </summary>
    private void OnDormerUsed(Node3D who)
    {
        if (_over) return;
        EndMatch();
        NoiseBus.AmbientMask = 0f;
        _player.InputLocked = true;
        _hud.SetContextHint("");
        _attempt.LeaveTo(RooftopsLevel.ScenePath, RooftopsLevel.SectionRoofs, RoofsFade);
    }

    /// <summary>
    /// The attempt caught the player (an actor raised the alarm): the level stops
    /// what it runs and shows the banner; <see cref="LevelAttempt"/> restarts it.
    /// </summary>
    private void OnCaught(Node actor)
    {
        if (_over) return;
        EndMatch();
        _lock.Stop();
        if (_rig.FirstPerson) _rig.ExitFirstPerson();
        _player.InputLocked = true;
        NoiseBus.AmbientMask = 0f;
        _hud.SetProgress(-1f);
        _hud.SetContextHint("");
        _hud.ShowBanner("CAUGHT_TITLE", actor is Sleeper ? "CAUGHT_MAID_BODY" : "CAUGHT_BODY");
    }

    /// <summary>
    /// The match is over: the bell stops where it is (the mask is then cleared
    /// by the caller) and no tutorial line shows any more.
    /// </summary>
    private void EndMatch()
    {
        _over = true;
        _bell.SetPhysicsProcess(false);
        _arrival.SetPhysicsProcess(false);
        _shutterForce.Stop();
        TutorialTrigger.SetPaused(_tutorial, true);
    }

    private void OnViewChanged(bool firstPerson) => _hud.SetFirstPerson(firstPerson);
}

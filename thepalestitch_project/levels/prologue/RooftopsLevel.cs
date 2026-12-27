using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;
using ThePaleStitch.UI;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// The roofs of Woolgate, moment G of the prologue in graybox (M2.7, CR-050,
/// Design n. 6 and n. 7): from the dormer of the merchant's house (G0) to the
/// chandler's shop (G5), and from M2.15 down its gutter, through the herb stalls
/// to the drain (G6–G8). From M2.14 the watch shoots and gives chase. The city under the roofs is the
/// street's, with the same names, positions and sizes (HarrowmereMapTests).
///
/// Like <see cref="PrologueLevel"/> it holds no mechanics of its own: tiles
/// (<see cref="SlipEdge"/>), planks (<see cref="BreakablePlank"/>) and the fall
/// (<see cref="FallZone"/>) are kit components configured in the scene, and
/// the cycle of the attempt is the <see cref="LevelAttempt"/> node <c>Attempt</c>
/// (ADR-023). This class only wires them:
/// <list type="bullet">
/// <item>the roofs declare their section <c>roofs</c> as soon as they are
/// loaded, so that "Continue" always finds them (Design n. 6 §7.5), and put
/// the player on its marker;</item>
/// <item><c>Fallen</c> of the fall zone ends the attempt with
/// <see cref="LevelAttempt.Fail"/>;</item>
/// <item>the rotten plank of G0 is brought down <see cref="CatSeconds"/> after
/// the start of the section, at every attempt, counted in the physics step
/// (revision 1.1 of the order): a cat runs across it;</item>
/// <item>a plank that gives hides its mesh of the same name in the visual
/// scene (ADR-021);</item>
/// <item>on the chandler's roof (<see cref="Reached"/>) the pot of grease
/// (<see cref="PickupItem"/>) greases the gutter (<see cref="SlideDescent"/>).
/// Going down he is no fallen man (<see cref="FallZone.Spared"/>), the view
/// turns to the market; at the foot the section <c>gutter</c> starts and the
/// jump is off (D-47: on the ground nobody jumps);</item>
/// <item>the drain has its own section <c>drain</c> (<see cref="Checkpoint"/>)
/// and is forced like a lock (<see cref="LockInteraction"/>). Open, it raises
/// <see cref="Finished"/> once: the provisional end of the graybox. The attempt
/// ends (<see cref="LevelAttempt.End"/>, which deletes the save: the prologue is
/// over, S2 of M2.12), the end banner shows and the game goes home after
/// <see cref="EndSeconds"/>, as the dormer did before M2.7;</item>
/// <item>the jump is switched on (<see cref="PlayerController.JumpEnabled"/>):
/// down to the foot of the gutter the roofs are the only place where Space does anything;</item>
/// <item>the HUD shows the objective, the jump hint at every start of the
/// section and the breath hint the first time the player is out of breath
/// in an attempt (<see cref="GameEvents.StaminaChanged"/>).</item>
/// <item>the archers of the street (<see cref="ArcherPost"/>, M2.14) watch the
/// player from the start of the section, with the difficulty's factors; dead
/// (<see cref="GameEvents.HealthChanged"/> at zero), the attempt is lost;</item>
/// <item>the pursuers (<see cref="RoofPursuit"/>, M2.14) set out from the dormer
/// after their delay: if they reach him the attempt is lost. Where the last
/// plank fell they lay their own; once he hangs on the gutter they can only
/// shout from the edge (M2.15);</item>
/// <item>in the market the archer of the corner (<see cref="BarrageArcher"/>)
/// has one arrow; <see cref="FreeSeconds"/> later (at once, if it struck) the others
/// (<see cref="LaneArcher"/>) cover the stalls. Two men of the watch come in
/// behind him (<c>MarketWatch</c>); starting again from the drain they are
/// <see cref="DrainLeadSeconds"/> away.</item>
/// </list>
/// The dormer of the prologue comes here with <see cref="LevelAttempt.LeaveTo"/>
/// (<see cref="ScenePath"/>, <see cref="SectionRoofs"/>).
/// </summary>
public partial class RooftopsLevel : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    /// <summary>The HUD: objective, hints, end banner.</summary>
    [Export] public NodePath HudPath;
    [Export] public NodePath AttemptPath;
    /// <summary>The <see cref="FallZone"/> under the roofs.</summary>
    [Export] public NodePath FallZonePath;
    /// <summary>Node whose <see cref="BreakablePlank"/> children are the planks of the roofs.</summary>
    [Export] public NodePath PlanksPath;
    /// <summary>Node of the visual scene whose children are the planks' meshes, with the same names.</summary>
    [Export] public NodePath VisualPlanksPath;
    /// <summary>The rotten plank of G0 the cat brings down.</summary>
    [Export] public NodePath CatPlankPath;
    /// <summary>Seconds from the start of the section to the fall of the cat's plank, counted in the physics step.</summary>
    [Export] public double CatSeconds = 1.0;
    /// <summary>The <see cref="Area3D"/> on G5: he has reached the chandler's shop.</summary>
    [Export] public NodePath FinishPath;
    /// <summary>The pot of grease on G5 (M2.15).</summary>
    [Export] public NodePath GreasePath;
    /// <summary>The look of the grease in the visual scene, gone once taken.</summary>
    [Export] public NodePath VisualGreasePath;
    /// <summary>The gutter of G5 (M2.15).</summary>
    [Export] public NodePath GutterPath;
    /// <summary>The drain of the market (M2.15).</summary>
    [Export] public NodePath DrainPath;
    /// <summary>Yaw of the view from the gutter on, degrees: the west side of the shop, the corner and the stalls (PM, M2.15).</summary>
    [Export] public float MarketYawDegrees = -45f;
    /// <summary>The arrows of the scene (M2.14).</summary>
    [Export] public NodePath ArrowsPath;
    /// <summary>Node whose <see cref="ArcherPost"/> children are the archers of the street.</summary>
    [Export] public NodePath ArchersPath;
    /// <summary>The pursuers on the roofs (M2.14).</summary>
    [Export] public NodePath PursuitPath;
    /// <summary>Node whose <see cref="ArcherPost"/> children are the archers of the market (M2.15).</summary>
    [Export] public NodePath MarketArchersPath;
    /// <summary>The two men of the watch on the ground (M2.15).</summary>
    [Export] public NodePath MarketWatchPath;
    /// <summary>The look of the board the pursuers lay, in the visual scene.</summary>
    [Export] public NodePath VisualBridgePath;
    /// <summary>The plank whose fall they answer with their own.</summary>
    [Export] public NodePath LastPlankPath;
    /// <summary>Seconds from the arrow of the corner to the next one in the market (order M2.15 §2).</summary>
    [Export] public float FreeSeconds = 3.5f;
    /// <summary>Seconds the watch is away from the drain when the attempt starts there (order M2.15 §3).</summary>
    [Export] public float DrainLeadSeconds = 8f;
    /// <summary>Seconds a hint of the roofs (jump, breath) stays on screen.</summary>
    [Export] public float HintSeconds = 8f;
    /// <summary>Seconds the gutter's refusal stays on screen (M2.15).</summary>
    [Export] public float WetSeconds = 3f;
    /// <summary>Seconds the warning of the corner stays, or until its arrow leaves: it says who waits, not what to do (D-56).</summary>
    [Export] public float CornerSeconds = 4f;
    /// <summary>Seconds the end banner stays before the menu, as the dormer's did before M2.7.</summary>
    [Export] public double EndSeconds = 7.0;
    /// <summary>Seconds of each half of the fade to the menu after the end banner.</summary>
    [Export] public float EndFade = 1.2f;

    /// <summary>The scene of the roofs, for the level that leads here (the dormer of the prologue).</summary>
    public const string ScenePath = "res://levels/prologue/rooftops.tscn";
    /// <summary>The section of the roofs, at the dormer's exit (G0).</summary>
    public const string SectionRoofs = "roofs";
    /// <summary>The section of the market, at the foot of the gutter (G6).</summary>
    public const string SectionGutter = "gutter";
    /// <summary>The section of the drain (G8).</summary>
    public const string SectionDrain = "drain";

    private const string Objective = "PROLOGUE_OBJ_ROOFS";
    private const string ObjectiveGrease = "PROLOGUE_OBJ_GREASE";
    private const string ObjectiveGutter = "PROLOGUE_OBJ_GUTTER";
    private const string ObjectiveMarket = "PROLOGUE_OBJ_MARKET";
    private const string ObjectiveDrain = "PROLOGUE_OBJ_DRAIN";
    private const string GutterWet = "PROLOGUE_GUTTER_WET";
    private const string ShoutFromTheRoof = "PROLOGUE_SHOUT_ROOFS";
    private const string HintCorner = "HINT_CORNER";
    private const string HintDrain = "HINT_FORCE_DRAIN";
    private const string HintJump = "HINT_JUMP";
    private const string HintBreath = "HINT_BREATH";
    private const string EndTitle = "PROLOGUE_DRAIN_END_TITLE";
    private const string EndBody = "PROLOGUE_DRAIN_END_BODY";

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private LevelAttempt _attempt;
    private FallZone _fall;
    private Node _planks;
    private Node _visualPlanks;
    private BreakablePlank _catPlank;
    private Area3D _finish;
    private ArrowPool _arrows;
    private Node _archers;
    private RoofPursuit _pursuit;
    private Node _marketArchers;
    private BarrageArcher _corner;
    private RoofPursuit _marketWatch;
    private Node3D _visualBridge;
    private Node _lastPlank;

    private bool _loading;
    private bool _catArmed;
    private double _catClock;
    private PickupItem _grease;
    private Node3D _visualGrease;
    private SlideDescent _gutter;
    private LockInteraction _drain;
    private bool _breathShown;

    /// <summary>Raised once, in the physics step the drain gives.</summary>
    public event Action Finished;

    /// <summary>True once the player has been on the chandler's roof (G5) in this attempt.</summary>
    public bool Reached { get; private set; }

    /// <summary>True once <see cref="Finished"/> has been raised: the flight is over, he got away.</summary>
    public bool Escaped { get; private set; }

    /// <summary>The cat's plank of G0 (for the scenarios).</summary>
    public BreakablePlank CatPlank => _catPlank;

    public override void _EnterTree()
    {
        GameEvents.StaminaChanged += OnStaminaChanged;
        GameEvents.HealthChanged += OnHealthChanged;
    }

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        _attempt = GetNode<LevelAttempt>(AttemptPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _rig = GetNodeOrNull<CameraRig>(RigPath);
        _hud = GetNodeOrNull<Hud>(HudPath);
        _fall = GetNode<FallZone>(FallZonePath);
        _planks = GetNode(PlanksPath);
        _visualPlanks = GetNodeOrNull(VisualPlanksPath);
        _catPlank = GetNodeOrNull<BreakablePlank>(CatPlankPath);
        _finish = GetNode<Area3D>(FinishPath);
        _arrows = GetNodeOrNull<ArrowPool>(ArrowsPath);
        _archers = GetNodeOrNull(ArchersPath);
        _pursuit = GetNodeOrNull<RoofPursuit>(PursuitPath);
        if (_pursuit != null)
        {
            _pursuit.Caught += OnTaken;
            _pursuit.Bridged += OnBridged;
            _pursuit.AtTheEnd += OnPursuitAtTheEnd;
        }
        _marketArchers = GetNodeOrNull(MarketArchersPath);
        ForEachArcher(_marketArchers, a => _corner ??= a as BarrageArcher);
        if (_corner != null)
        {
            _corner.Spent += OnCornerSpent;
            _corner.Struck += OnCornerStruck;
        }
        _marketWatch = GetNodeOrNull<RoofPursuit>(MarketWatchPath);
        if (_marketWatch != null) _marketWatch.Caught += OnTaken;
        _visualBridge = GetNodeOrNull<Node3D>(VisualBridgePath);
        _lastPlank = GetNodeOrNull(LastPlankPath);

        _attempt.Caught += OnCaught;
        _attempt.SectionStarted += OnSectionStarted;
        _fall.Fallen += OnFallen;
        _finish.BodyEntered += OnShopReached;
        _grease = GetNode<PickupItem>(GreasePath);
        _visualGrease = GetNodeOrNull<Node3D>(VisualGreasePath);
        _gutter = GetNode<SlideDescent>(GutterPath);
        _drain = GetNode<LockInteraction>(DrainPath);
        // The trade is felt here too (D-54): its numbers are the player's, the work is the kit's.
        if (_player.Traits is { } traits)
        {
            string trade = _player.Profile.TradeId;
            _grease.HoldScale = traits.Of(traits.GreaseHoldScale, trade, 1f);
            _gutter.TimeScale = traits.Of(traits.DescentTimeScale, trade, 1f);
            _drain.WorkScale = traits.Of(traits.DrainWorkScale, trade, 1f);
        }
        _grease.Started += OnGreaseStarted;
        _grease.Progress += OnWork;
        _grease.Cancelled += OnGreaseLeft;
        _grease.Taken += OnGreaseTaken;
        _gutter.Refused += OnGutterRefused;
        _gutter.Started += OnDescentStarted;
        _gutter.Landed += OnDescentLanded;
        _drain.Started += OnDrainStarted;
        _drain.Progress += OnWork;
        _drain.Cancelled += OnDrainLeft;
        _drain.Opened += OnDrainOpened;
        ForEachPlank(p => p.Broke += OnPlankBroke);

        _player.JumpEnabled = true;
        _hud?.SetObjective(Objective);

        // LevelAttempt connected to the root's ready in its _EnterTree, before
        // this: at our turn it has already started the section it was asked for.
        _loading = true;
        Connect(Node.SignalName.Ready, Callable.From(OnLevelReady), (uint)ConnectFlags.OneShot);
    }

    public override void _ExitTree()
    {
        GameEvents.StaminaChanged -= OnStaminaChanged;
        GameEvents.HealthChanged -= OnHealthChanged;
        if (_attempt != null)
        {
            _attempt.Caught -= OnCaught;
            _attempt.SectionStarted -= OnSectionStarted;
        }
        if (_fall != null) _fall.Fallen -= OnFallen;
        if (_pursuit != null)
        {
            _pursuit.Caught -= OnTaken;
            _pursuit.Bridged -= OnBridged;
            _pursuit.AtTheEnd -= OnPursuitAtTheEnd;
        }
        if (_corner != null)
        {
            _corner.Spent -= OnCornerSpent;
            _corner.Struck -= OnCornerStruck;
        }
        if (_marketWatch != null) _marketWatch.Caught -= OnTaken;
        if (_finish != null) _finish.BodyEntered -= OnShopReached;
        if (_grease != null)
        {
            _grease.Started -= OnGreaseStarted;
            _grease.Progress -= OnWork;
            _grease.Cancelled -= OnGreaseLeft;
            _grease.Taken -= OnGreaseTaken;
        }
        if (_gutter != null)
        {
            _gutter.Refused -= OnGutterRefused;
            _gutter.Started -= OnDescentStarted;
            _gutter.Landed -= OnDescentLanded;
        }
        if (_drain != null)
        {
            _drain.Started -= OnDrainStarted;
            _drain.Progress -= OnWork;
            _drain.Cancelled -= OnDrainLeft;
            _drain.Opened -= OnDrainOpened;
        }
        if (_planks != null) ForEachPlank(p => p.Broke -= OnPlankBroke);
    }

    private void ForEachPlank(Action<BreakablePlank> action)
    {
        foreach (Node child in _planks.GetChildren())
            if (child is BreakablePlank plank) action(plank);
    }

    private static void ForEachArcher(Node archers, Action<ArcherPost> action)
    {
        if (archers == null) return;
        foreach (Node child in archers.GetChildren())
            if (child is ArcherPost archer) action(archer);
    }

    /// <summary>The arrows know whom to strike and how hard; the factors of the difficulty.</summary>
    private DifficultyFactors? ReadyTheArrows()
    {
        GameState state = GameState.Instance;
        DifficultyFactors? pace = state?.Difficulty?.Resolve(state.Progression);
        if (_arrows == null) return pace;
        _arrows.Target = _player;
        _arrows.DamageScale = pace?.ArrowDamageScale ?? 1f;
        return pace;
    }

    /// <summary>The section starts: the street has seen him, the archers watch (M2.14).</summary>
    private void RaiseTheStreet()
    {
        DifficultyFactors? pace = ReadyTheArrows();
        ForEachArcher(_archers, a => a.Arm(_player, pace?.ArrowReloadScale ?? 1f));
        _pursuit?.Begin(_player, pace?.PursuitDelayScale ?? 1f);
    }

    /// <summary>
    /// Nobody shoots or runs any more, the arrows in the air strike nobody: the
    /// attempt is over. The scenarios of the bare route (M2.7) call it at the start.
    /// </summary>
    public void CalmTheStreet()
    {
        ForEachArcher(_archers, a => a.StandDown());
        ForEachArcher(_marketArchers, a => a.StandDown());
        _pursuit?.Halt();
        _marketWatch?.Halt();
        if (_arrows != null) _arrows.Target = null;
    }

    /// <summary>Every node is ready: with no section asked for, the roofs start their own (a new checkpoint).</summary>
    private void OnLevelReady()
    {
        if (_attempt.Section.Length == 0) _attempt.EnterSection(SectionRoofs);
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
        if (id is SectionGutter or SectionDrain) OnTheGround(id);
        if (id == SectionRoofs) _hud?.Notify(HintJump, HintSeconds);
        if (id == SectionRoofs) RaiseTheStreet();
        if (id == SectionRoofs && !_catArmed && _catPlank != null)
        {
            _catArmed = true;
            _catClock = 0.0;
            SetPhysicsProcess(true);
        }
    }

    /// <summary>The cat's clock, in the physics step (G8).</summary>
    public override void _PhysicsProcess(double delta)
    {
        _catClock += delta;
        if (_catClock < CatSeconds) return;
        _catArmed = false;
        _catPlank.Break();
        SetPhysicsProcess(false);
    }

    // ------------------------------------------------ G5–G8 (M2.15)

    /// <summary>The market, at its two sections: no jump, the view from the west, what to do.</summary>
    private void OnTheGround(string id)
    {
        _player.JumpEnabled = false;
        _fall.Spared = null;
        _rig?.TurnTo(MarketYawDegrees, atOnce: _loading);
        _hud?.SetObjective(id == SectionGutter ? ObjectiveMarket : ObjectiveDrain);
        if (id == SectionGutter) _hud?.Notify(HintCorner, CornerSeconds);
        RaiseTheMarket(id);
    }

    /// <summary>
    /// At the foot of the gutter the archer of the corner waits and the watch
    /// sets out; reached at a run, the drain changes nothing; starting again
    /// from it, the watch is a given time away and the corner is behind.
    /// </summary>
    private void RaiseTheMarket(string id)
    {
        if (id == SectionDrain && !_loading) return;
        DifficultyFactors? pace = ReadyTheArrows();
        if (id == SectionDrain)
        {
            _marketWatch?.BeginBehind(_player, DrainLeadSeconds);
            return;
        }
        _corner?.Arm(_player, 1f, 0f);
        _marketWatch?.Begin(_player, pace?.PursuitDelayScale ?? 1f);
    }

    /// <summary>The arrow of the corner has left: the others cover the stalls, after the seconds he has free.</summary>
    private void OnCornerSpent()
    {
        _hud?.Dismiss(HintCorner);
        ArmTheStalls(FreeSeconds);
    }

    /// <summary>He did not stop and it struck him: the free seconds were for whoever stops.</summary>
    private void OnCornerStruck() => ArmTheStalls(0f);

    private void ArmTheStalls(float free)
    {
        GameState state = GameState.Instance;
        float reload = state?.Difficulty?.Resolve(state.Progression).ArrowReloadScale ?? 1f;
        ForEachArcher(_marketArchers, a => { if (a != _corner) a.Arm(_player, reload, free); });
    }

    /// <summary>The pursuers have laid their board over the last gap.</summary>
    private void OnBridged()
    {
        if (_visualBridge != null) _visualBridge.Visible = true;
    }

    /// <summary>They are at the gutter with empty hands: they shout, if he still hangs on it.</summary>
    private void OnPursuitAtTheEnd()
    {
        if (_gutter.Rider != null) _hud?.Notify(ShoutFromTheRoof, WetSeconds);
    }

    /// <summary>He is on the chandler's roof: now the grease.</summary>
    private void OnShopReached(Node3D body)
    {
        if (body != _player || Reached || _attempt.Over) return;
        Reached = true;
        if (!_grease.IsTaken) _hud?.SetObjective(ObjectiveGrease);
    }

    private void OnGreaseStarted()
    {
        _player.InputLocked = true;
        _hud?.SetProgress(0f);
    }

    private void OnGreaseLeft()
    {
        _player.InputLocked = false;
        _hud?.SetProgress(-1f);
    }

    /// <summary>The pot is empty, the hands are greased: the gutter holds him now.</summary>
    private void OnGreaseTaken()
    {
        OnGreaseLeft();
        if (_visualGrease != null) _visualGrease.Visible = false;
        _gutter.Greased = true;
        _hud?.Dismiss(GutterWet);
        _hud?.SetObjective(ObjectiveGutter);
    }

    /// <summary>The bar of a held work: the grease, the drain.</summary>
    private void OnWork(float fraction) => _hud?.SetProgress(fraction);

    private void OnGutterRefused() => _hud?.Notify(GutterWet, WetSeconds);

    /// <summary>He holds on: from here nobody can take him from above, and it is no fall. He faces the wall.</summary>
    private void OnDescentStarted(CharacterBody3D body)
    {
        _player.InputLocked = true;
        _player.JumpEnabled = false;
        _player.Visual.Rotation = new Vector3(0f, -Mathf.Pi / 2f, 0f);
        _fall.Spared = body;
        _hud?.Dismiss(GutterWet);
        _rig?.TurnTo(MarketYawDegrees);
        _pursuit?.LetGo();
        ForEachArcher(_archers, a => a.StandDown());
        _corner?.Warn();
    }

    private void OnDescentLanded(CharacterBody3D body)
    {
        if (_attempt.Over) return;
        _player.InputLocked = false;
        _attempt.EnterSection(SectionGutter);
    }

    private void OnDrainStarted()
    {
        _player.InputLocked = true;
        _hud?.SetContextHint(HintDrain);
        _hud?.SetProgress(_drain.Fraction);
    }

    /// <summary>He lets go: the work done stays.</summary>
    private void OnDrainLeft()
    {
        _player.InputLocked = false;
        _hud?.SetContextHint("");
        _hud?.SetProgress(-1f);
    }

    /// <summary>The cover gives, in the physics step: he is away.</summary>
    private void OnDrainOpened()
    {
        if (_attempt.Over) return;
        _hud?.SetProgress(-1f);
        Escaped = true;
        Finished?.Invoke();
        EndTheGraybox();
    }

    /// <summary>
    /// The drain is open: the provisional end of the graybox (M2.7, on the drain from M2.15). The attempt ends
    /// and the save is deleted, the legs stop, the banner shows, then the menu.
    /// </summary>
    private void EndTheGraybox()
    {
        if (_attempt.Over) return;
        _attempt.End();
        CalmTheStreet();
        if (_rig is { FirstPerson: true }) _rig.ExitFirstPerson();
        _player.InputLocked = true;
        if (_hud == null) return;
        _hud.SetContextHint("");
        _hud.ShowBanner(EndTitle, EndBody);
        After(EndSeconds, () => SceneRouter.Instance?.GoHome(EndFade));
    }

    /// <summary>The first time in an attempt the player runs out of breath, the HUD says why he cannot run.</summary>
    private void OnStaminaChanged(float value, float max)
    {
        if (_breathShown || _hud == null || _player == null || _attempt == null || _attempt.Over || !_player.Exhausted) return;
        _breathShown = true;
        _hud.Notify(HintBreath, HintSeconds);
    }

    /// <summary>The player went below the roofs: the attempt is lost, the roofs start again.</summary>
    private void OnFallen(Node3D body) => _attempt.Fail();

    /// <summary>The pursuers reached him (M2.14): the attempt is lost.</summary>
    private void OnTaken() => _attempt.Fail();

    /// <summary>A wound (M2.14): with no health left the attempt is lost.</summary>
    private void OnHealthChanged(float value, float max)
    {
        if (HealthRules.Dead(value)) _attempt?.Fail();
    }

    /// <summary>The attempt is over (a fall, an arrow, a capture): the legs stop; LevelAttempt restarts the roofs.</summary>
    private void OnCaught(Node actor)
    {
        if (_rig is { FirstPerson: true }) _rig.ExitFirstPerson();
        _player.InputLocked = true;
        _grease.Stop();
        _gutter.Stop();
        _drain.Stop();
        CalmTheStreet();
    }

    /// <summary>A plank gave: its mesh in the visual scene goes with it.</summary>
    private void OnPlankBroke(BreakablePlank plank)
    {
        if (plank == _lastPlank && _pursuit != null) _pursuit.BridgeGone = true;
        if (_visualPlanks?.GetNodeOrNull<Node3D>(plank.Name.ToString()) is { } mesh) mesh.Visible = false;
    }

    /// <summary>
    /// Run <paramref name="action"/> after <paramref name="seconds"/>, unless the
    /// level is gone by then (FIX-014): the timer is a child of the level, so it
    /// dies with it.
    /// </summary>
    private void After(double seconds, Action action)
    {
        var timer = new Timer { WaitTime = seconds, OneShot = true, ProcessMode = ProcessModeEnum.Always };
        timer.Timeout += action;
        AddChild(timer);
        timer.Start();
    }
}

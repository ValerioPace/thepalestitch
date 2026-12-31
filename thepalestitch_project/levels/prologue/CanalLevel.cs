using System;
using System.Collections.Generic;
using Godot;
using ThePaleStitch.Audio;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Render;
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
/// <item>a thread pulled (<see cref="TripWire"/>) lets the water go
/// (<see cref="FloodWave"/>); whoever holds a ring (<see cref="HoldRing"/>) is
/// spared, the others are carried back to the node before. The first time the water is heard, and only then, the HUD
/// names the rings; the threads are never named;</item>
/// <item>rotten boards cover a pit (<see cref="MudPit"/>), on the water side only;</item>
/// <item>the watch passes over two gratings (<see cref="GratePatrol"/>): seen there, somebody shouts;</item>
/// <item>two men of the watch come down the shaft after their delay
/// (<see cref="RoofPursuit"/>, × the difficulty's <c>DescentDelayScale</c>): every thread
/// pulled and every shout from a grating brings them <see cref="HurrySeconds"/> nearer. Starting again from
/// <c>basin</c> or <c>sluice</c> they are <see cref="LeadSeconds"/> away. If they reach him, or
/// hold the dam before he is through it, the attempt is lost;</item>
/// <item>rats sleep at two forks (<see cref="RatNest"/>, M2.20); the thread before the dam wakes those of the
/// basin. A staff leans in the niche; starting again from the dam he has it;</item>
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
    /// <summary>Node whose <see cref="TripWire"/> children are the threads; the visual scene has a node of the same name for each, in its stretch.</summary>
    [Export] public NodePath ThreadsPath;
    /// <summary>Node whose <see cref="HoldRing"/> children are the rings.</summary>
    [Export] public NodePath RingsPath;
    [Export] public NodePath FloodPath;
    [Export] public NodePath PitPath;
    /// <summary>Node whose <see cref="GratePatrol"/> children are the gratings the watch passes over.</summary>
    [Export] public NodePath PatrolsPath;
    /// <summary>The two men who come down the shaft (<see cref="RoofPursuit"/>).</summary>
    [Export] public NodePath PursuitPath;
    /// <summary>Seconds they gain for a thread pulled or a shout from a grating.</summary>
    [Export] public float HurrySeconds;
    /// <summary>Seconds they are away when the attempt starts from <c>basin</c> or <c>sluice</c>.</summary>
    [Export] public float LeadSeconds;
    /// <summary>Seconds between their shout at the dam, with nobody through it, and the end of the attempt.</summary>
    [Export] public float ShutInSeconds;
    /// <summary>The fight with the rats (<see cref="MeleeRing"/>, M2.20).</summary>
    [Export] public NodePath FightPath;
    /// <summary>The thread that wakes a nest, and the nest (<see cref="RatNest"/>).</summary>
    [Export] public NodePath WakingThreadPath;
    [Export] public NodePath WokenNestPath;
    /// <summary>Node whose <see cref="RatNest"/> children are the nests.</summary>
    [Export] public NodePath RatsPath;
    /// <summary>The <see cref="SoundBoard"/> of the channel.</summary>
    [Export] public NodePath SoundPath;
    /// <summary>The visual scene: threads, boards, flood.</summary>
    [Export] public NodePath VisualPath;
    /// <summary>Seconds the hint of the rings stays on screen: the rumble and the surge.</summary>
    [Export] public float RingSeconds = 5f;
    /// <summary>Seconds a shout stays on screen.</summary>
    [Export] public float ShoutSeconds = 3f;
    /// <summary>How high the flood stands over the floor at its fullest, metres (presentation).</summary>
    [Export] public float FloodHeight = 0.95f;
    /// <summary>How deep he sinks in the pit, metres (presentation).</summary>
    [Export] public float PitDepth = 0.85f;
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
    private const string HintRing = "HINT_RING";
    private const string ShoutAtTheGrate = "PROLOGUE_SHOUT_GRATE";
    private const string WatchIsComing = "PROLOGUE_CANAL_WATCH";
    private const string ShoutAtTheDam = "PROLOGUE_SHOUT_DAM";
    private const string BellCue = "thread_bell", FloodCue = "flood", ShoutCue = SoundBoard.ShoutKey;
    /// <summary>How fast he sinks and climbs, 1/s (presentation).</summary>
    private const float SinkRate = 9f;
    private const string EndTitle = "PROLOGUE_DAM_END_TITLE";
    private const string EndBody = "PROLOGUE_DAM_END_BODY";

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private LevelAttempt _attempt;
    private LockInteraction _dam;
    private Node _threads;
    private Node _rings;
    private FloodWave _flood;
    private MudPit _pit;
    private Node _patrols;
    private RoofPursuit _pursuit;
    private MeleeRing _fight;
    private Node _wakingThread;
    private RatNest _wokenNest;
    private Node _nests;
    private SoundBoard _sound;
    private Node3D _visual;
    private StretchReveal _stretches;
    private readonly List<Node3D> _sheets = new();
    private readonly List<(Rat Rat, MeshInstance3D Part, bool Eye)> _ratLooks = new();
    private bool _ringTold;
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
        _threads = GetNode(ThreadsPath);
        _rings = GetNode(RingsPath);
        _flood = GetNode<FloodWave>(FloodPath);
        _pit = GetNode<MudPit>(PitPath);
        _patrols = GetNode(PatrolsPath);
        _pursuit = GetNode<RoofPursuit>(PursuitPath);
        _pursuit.SetOut += OnWatchComesDown;
        _pursuit.Caught += OnTaken;
        _pursuit.AtTheEnd += OnWatchAtTheDam;
        _fight = GetNode<MeleeRing>(FightPath);
        _wakingThread = GetNode(WakingThreadPath);
        _wokenNest = GetNode<RatNest>(WokenNestPath);
        _nests = GetNode(RatsPath);
        KeepTheRatsLooks();
        _sound = GetNodeOrNull<SoundBoard>(SoundPath);
        _visual = GetNodeOrNull<Node3D>(VisualPath);
        _stretches = _visual?.GetNodeOrNull<StretchReveal>("Stretches");
        if (_stretches != null)
            foreach (Node part in _stretches.GetChildren())
                if (part.GetNodeOrNull<Node3D>("Flood") is { } sheet) _sheets.Add(sheet);
        ForEach<TripWire>(_threads, t => t.Rang += OnThreadPulled);
        ForEach<HoldRing>(_rings, r => { r.Grabbed += OnRingHeld; r.LetGo += OnRingLeft; });
        ForEach<GratePatrol>(_patrols, g => { g.Spotted += OnSeenAtTheGrate; g.Watch(_player); });
        _flood.Watch(_player);
        _flood.Rumbled += OnWaterHeard;
        _flood.Surged += OnSurge;
        _flood.Ebbed += OnEbb;
        _flood.Swept += OnSwept;
        _flood.PutDown += OnPutDown;
        _pit.Fell += OnFellIn;
        _pit.Out += OnClimbedOut;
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
        if (_pursuit != null)
        {
            _pursuit.SetOut -= OnWatchComesDown;
            _pursuit.Caught -= OnTaken;
            _pursuit.AtTheEnd -= OnWatchAtTheDam;
        }
        if (_threads != null) ForEach<TripWire>(_threads, t => t.Rang -= OnThreadPulled);
        if (_rings != null) ForEach<HoldRing>(_rings, r => { r.Grabbed -= OnRingHeld; r.LetGo -= OnRingLeft; });
        if (_patrols != null) ForEach<GratePatrol>(_patrols, g => g.Spotted -= OnSeenAtTheGrate);
        if (_flood != null)
        {
            _flood.Rumbled -= OnWaterHeard;
            _flood.Surged -= OnSurge;
            _flood.Ebbed -= OnEbb;
            _flood.Swept -= OnSwept;
            _flood.PutDown -= OnPutDown;
        }
        if (_pit != null)
        {
            _pit.Fell -= OnFellIn;
            _pit.Out -= OnClimbedOut;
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
        if (!_loading) return;
        // The niche of the staff is behind him.
        if (id == SectionSluice) _player.TakeStaff(_fight);
        if (id == SectionCanal)
        {
            GameState state = GameState.Instance;
            _pursuit.Begin(_player, state?.Difficulty?.Resolve(state.Progression).DescentDelayScale ?? 1f);
        }
        else _pursuit.BeginBehind(_player, LeadSeconds);
    }

    private static void ForEach<T>(Node parent, Action<T> action) where T : Node
    {
        foreach (Node child in parent.GetChildren())
            if (child is T found) action(found);
    }

    // ------------------------------------------------ the dangers

    /// <summary>What is seen of the water and of the man in the mud (presentation only).</summary>
    public override void _Process(double delta)
    {
        foreach (Node3D sheet in _sheets)
        {
            sheet.Visible = _flood.Level > 0f;
            sheet.Position = Vector3.Up * (FloodHeight * _flood.Level);
        }
        if (_stretches != null) HideTheRats();
        float sink = _pit.Inside != null && !_attempt.Over ? -PitDepth : 0f;
        Vector3 body = _player.Visual.Position;
        if (body.Y != sink) _player.Visual.Position = body with { Y = Mathf.Abs(body.Y - sink) < 0.005f ? sink : Mathf.Lerp(body.Y, sink, 1f - Mathf.Exp(-SinkRate * (float)delta)) };
    }

    /// <summary>In the stretches he cannot see, of a rat only the eyes show; of a dead one nothing (presentation).</summary>
    private void HideTheRats()
    {
        foreach ((Rat rat, MeshInstance3D part, bool eye) in _ratLooks)
            part.Visible = _stretches.Shows(rat.GlobalPosition) || (eye && rat.Standing);
    }

    private void KeepTheRatsLooks() => ForEach<RatNest>(_nests, nest =>
    {
        foreach (Rat rat in nest.Rats)
            if (rat.GetNodeOrNull(rat.LookPath) is { } look)
                foreach (Node part in look.GetChildren())
                    if (part is MeshInstance3D mesh) _ratLooks.Add((rat, mesh, mesh.Name.ToString().StartsWith("Eye", StringComparison.Ordinal)));
    });

    /// <summary>The bell rings, the thread is down, the water comes.</summary>
    private void OnThreadPulled(TripWire thread)
    {
        if (_visual?.FindChild(thread.Name, owned: false)?.GetNodeOrNull<Node3D>("Linen") is { } linen) linen.Visible = false;
        _sound?.Cue(BellCue);
        _flood.Release();
        _pursuit.Hasten(HurrySeconds);
        if (thread == _wakingThread) _wokenNest.Wake();
    }

    private void OnWaterHeard()
    {
        _sound?.Cue(FloodCue);
        if (_ringTold) return;
        _ringTold = true;
        _hud?.Notify(HintRing, RingSeconds);
    }

    /// <summary>
    /// The surge drives the rats off: for as long as it runs their nest is out of
    /// their leash, so they let go of him and run home (<see cref="Rat.Nest"/>).
    /// Whoever holds a ring is not eaten there.
    /// </summary>
    private void OnSurge() => ForEach<RatNest>(_nests, nest => { foreach (Rat rat in nest.Rats) rat.Nest = nest.GlobalPosition + Vector3.Down * 1000f + Vector3.Right * 1000f; });

    private void OnEbb() => ForEach<RatNest>(_nests, nest => { foreach (Rat rat in nest.Rats) rat.Nest = nest.GlobalPosition; });

    private void OnRingHeld()
    {
        _player.InputLocked = true;
        _flood.Holding = true;
    }

    private void OnRingLeft()
    {
        _player.InputLocked = false;
        _flood.Holding = false;
    }

    /// <summary>The water has him: torn from the dam, over boards and threads without touching them.</summary>
    private void OnSwept()
    {
        _dam.TearAway();
        _player.InputLocked = true;
        Afloat(true);
    }

    private void OnPutDown()
    {
        _player.InputLocked = false;
        Afloat(false);
    }

    private void Afloat(bool on)
    {
        _pit.Drowned = on;
        ForEach<TripWire>(_threads, t => t.Slack = on);
    }

    private void OnFellIn()
    {
        if (_visual?.FindChild("Boards", owned: false) is Node3D boards) boards.Visible = false;
        _player.InputLocked = true;
        _flood.Wedged = true;
    }

    private void OnClimbedOut()
    {
        _player.InputLocked = false;
        _flood.Wedged = false;
    }

    private void OnSeenAtTheGrate(GratePatrol grate)
    {
        _sound?.Cue(ShoutCue);
        _hud?.Notify(ShoutAtTheGrate, ShoutSeconds);
        _pursuit.Hasten(HurrySeconds);
    }

    // ------------------------------------------------ the watch

    /// <summary>The lid is off: he can see their light and hear them.</summary>
    private void OnWatchComesDown()
    {
        _sound?.Cue(ShoutCue);
        _hud?.Notify(WatchIsComing, ShoutSeconds);
    }

    /// <summary>They reached him: the attempt is lost.</summary>
    private void OnTaken() => _attempt.Fail();

    /// <summary>They stand at the dam and he is still behind them, hidden somewhere: there is no way out any more.</summary>
    private void OnWatchAtTheDam()
    {
        if (_attempt.Over) return;
        _sound?.Cue(ShoutCue);
        _hud?.Notify(ShoutAtTheDam, ShutInSeconds);
        After(ShutInSeconds, () => _attempt.Fail());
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
        _pursuit.Halt();
        _fight.Halt();
        _flood.Stop();
        _pit.Stop();
        ForEach<HoldRing>(_rings, r => r.Stop());
        ForEach<TripWire>(_threads, t => t.Slack = true);
        ForEach<GratePatrol>(_patrols, g => g.Watch(null));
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

using System;
using System.Collections.Generic;
using System.Linq;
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
/// The labyrinth under the abbey, moment H of the prologue in graybox (M2.16,
/// revision 4, D-66; CR-065): from the shaft of the drain down the running water to
/// the makeshift dam. Like <see cref="RooftopsLevel"/> it holds no mechanics
/// of its own: it wires kit components configured in the scene.
/// <list type="bullet">
/// <item><b>The pack.</b> Three rats walk the loop (<see cref="RatNest.RoundPath"/>). The first time
/// they pass its thread while he is near, one of them pulls it: from a distance he sees
/// what a thread does (<see cref="StretchReveal.Glimpse"/>);</item>
/// <item><b>The run.</b> Past the corner of <c>chase</c> a grating crashes behind him
/// (<see cref="CrashTrigger"/>): the pack comes, always from behind, and the watch is called
/// (<see cref="RoofPursuit"/>, × the difficulty's <c>DescentDelayScale</c>);</item>
/// <item><b>The staff</b> in the niche of <c>basin</c>, after the run;</item>
/// <item><b>The den.</b> Five rats, a thread at its mouth, a dry tunnel round it;</item>
/// <item>a thread pulled (<see cref="TripWire"/>) lets go the <see cref="FloodWave"/> of the same
/// name: silence, rumble, water. Whoever is in it and holds no ring (<see cref="HoldRing"/>)
/// drowns. The rings answer, and the HUD names them, only from a bell to the end of the water
/// (revision 3); every thread brings the watch <see cref="HurrySeconds"/> nearer;</item>
/// <item><b>The dam</b> gives to a plain lock of the kit until M2.19 (<see cref="LockInteraction"/>);
/// from there the river takes him (<see cref="RiversideLevel"/>).</item>
/// </list>
/// The sections <c>canal</c>, <c>chase</c>, <c>basin</c>, <c>sluice</c> start with a
/// <see cref="Checkpoint"/>; at load the player goes to the marker. Nobody jumps down here (D-47).
/// </summary>
public partial class CanalLevel : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    [Export] public NodePath HudPath;
    [Export] public NodePath AttemptPath;
    /// <summary>The provisional lock of the dam, at the end of the channel.</summary>
    [Export] public NodePath DamPath;
    /// <summary>Node whose <see cref="TripWire"/> children are the threads; the visual scene has a <c>Thread…</c> for each, in its stretch.</summary>
    [Export] public NodePath ThreadsPath;
    /// <summary>Node whose <see cref="FloodWave"/> children have the names of the threads that let them go.</summary>
    [Export] public NodePath FloodsPath;
    /// <summary>Node whose <see cref="HoldRing"/> children are the rings.</summary>
    [Export] public NodePath RingsPath;
    /// <summary>The grating that comes down (<see cref="CrashTrigger"/>).</summary>
    [Export] public NodePath CrashPath;
    /// <summary>The two men who come down the shaft (<see cref="RoofPursuit"/>).</summary>
    [Export] public NodePath PursuitPath;
    /// <summary>Seconds they gain for a thread pulled.</summary>
    [Export] public float HurrySeconds;
    /// <summary>Seconds they are away when the attempt starts from <c>basin</c> or <c>sluice</c>.</summary>
    [Export] public float LeadSeconds;
    /// <summary>Seconds between their shout at the dam, with nobody through it, and the end of the attempt.</summary>
    [Export] public float ShutInSeconds;
    /// <summary>The fight with the rats (<see cref="MeleeRing"/>, M2.20).</summary>
    [Export] public NodePath FightPath;
    /// <summary>Node whose <see cref="RatNest"/> children are the nests, the pack and the den among them.</summary>
    [Export] public NodePath RatsPath;
    [Export] public NodePath PackPath;
    [Export] public NodePath DenPath;
    /// <summary>Where the pack comes from when the grating falls, if he cannot see it.</summary>
    [Export] public NodePath PackBehindPath;
    /// <summary>The <see cref="SoundBoard"/> of the channel.</summary>
    [Export] public NodePath SoundPath;
    /// <summary>The visual scene.</summary>
    [Export] public NodePath VisualPath;
    /// <summary>In this round of the pack one of them pulls the thread of the loop, if nobody has.</summary>
    [Export] public int ThreadOnRound = 3;
    /// <summary>With no pack left to run after him, the watch is on him so many seconds after the grating (revision 4).</summary>
    [Export] public float WatchInsteadSeconds = 6f;
    /// <summary>How far the view moves to show him the water in the loop, metres, and until when he is near, metres along the right road.</summary>
    [Export] public Vector3 LoopAside = new(-3f, 0f, -3f);
    [Export] public float LessonToMetres = 18f;
    /// <summary>Breath he spends under water, points per second (revision 4 §4).</summary>
    [Export] public float BreathPerSecond = 20f;
    /// <summary>Share of his breath he has again when he takes the staff, at the end of the run.</summary>
    [Export] public float StaffBreath = 0.8f;
    /// <summary>Seconds a shout stays on screen.</summary>
    [Export] public float ShoutSeconds = 3f;
    /// <summary>Seconds of each half of the fade to the river bank.</summary>
    [Export] public float EndFade = 1.2f;

    /// <summary>The scene of the channel, for the level that leads here (the drain of the market).</summary>
    public const string ScenePath = "res://levels/prologue/canal.tscn";
    /// <summary>The first section, at the foot of the shaft.</summary>
    public const string SectionCanal = "canal";
    /// <summary>The corner before the grating that falls.</summary>
    public const string SectionChase = "chase";
    /// <summary>The niche of the staff, after the run.</summary>
    public const string SectionBasin = "basin";
    /// <summary>The section of the dam.</summary>
    public const string SectionSluice = "sluice";

    private const string ObjectiveWater = "PROLOGUE_OBJ_CANAL";
    private const string ObjectiveDam = "PROLOGUE_OBJ_DAM";
    private const string HintDam = "HINT_DAM";
    private const string HintRing = "HINT_RING";
    private const string WatchIsComing = "PROLOGUE_CANAL_WATCH";
    private const string ShoutAtTheDam = "PROLOGUE_SHOUT_DAM";
    private const string BellCue = "thread_bell", FloodCue = "flood", CrashCue = "crash", ShoutCue = SoundBoard.ShoutKey;
    /// <summary>What he still sees behind him when the grating has fallen, and for how long, seconds.</summary>
    private static readonly string[] BehindParts = { "S05", "JE" };
    private const float DustSeconds = 1.1f;
    private static readonly Vector3 BehindAside = new(-1.6f, 0f, -1.6f);
    private const float BehindSeconds = 1.4f;
    /// <summary>The end in the water: seconds, m/s, share of the view, metres up and then down.</summary>
    private const float DrownSeconds = 1.6f, DrownSpeed = 3.2f, DrownClose = 0.55f, DrownFloat = 0.5f, DrownSink = 0.5f;
    /// <summary>What he glimpses of the loop when a rat pulls its thread.</summary>
    private static readonly string[] LoopParts = { "JD", "LoopE0", "LoopE", "JP", "LoopN", "JQ" };
    /// <summary>How the bell of a thread swings, seconds, radians and 1/s, and how the grating of the vault falls, seconds and metres (presentation).</summary>
    private const float BellSeconds = 3f, BellAngle = 0.9f, BellRate = 16f, FallSeconds = 0.5f, GratingHeight = 2.05f;

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private LevelAttempt _attempt;
    private LockInteraction _dam;
    private Node _threads;
    private Node _rings;
    private readonly List<FloodWave> _floods = new();
    private CrashTrigger _crash;
    private RoofPursuit _pursuit;
    private MeleeRing _fight;
    private Node _nests;
    private RatNest _pack;
    private Node3D _packBehind;
    private WrittenRoute _way;
    private SoundBoard _sound;
    private Node3D _visual;
    private StretchReveal _stretches;
    private readonly List<(FloodWave[] Floods, Node3D Sheet, Vector3 At)> _sheets = new();
    private readonly List<(Rat Rat, Node3D Look)> _ratLooks = new();
    private readonly List<(Node3D Bell, float Left)> _bells = new();
    private Node3D _grating;
    private int _rounds;
    private Node3D _staff;
    private bool _byRat;
    private readonly List<RatNest> _allNests = new();
    private bool _loading;

    /// <summary>Raised once, in the physics step the dam gives.</summary>
    public event Action Finished;

    /// <summary>The water has taken him: a moment, then the attempt is lost.</summary>
    public bool Drowning { get; private set; }

    /// <summary>True once <see cref="Finished"/> has been raised.</summary>
    public bool Escaped { get; private set; }

    /// <summary>Metres he has gone along the right road.</summary>
    public float Along => _way.Nearest(_player.GlobalPosition, out _);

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
        _way = new WrittenRoute(GetNode<PointSetNode>("Way").Points);

        _threads = GetNode(ThreadsPath);
        ForEach<TripWire>(_threads, t => t.Rang += OnThreadPulled);
        ForEach<FloodWave>(GetNode(FloodsPath), _floods.Add);
        foreach (FloodWave flood in _floods)
        {
            flood.Watch(_player);
            flood.Rumbled += OnWaterHeard;
            flood.Took += OnTaken;
            flood.Ebbed += OnWaterGone;
        }
        _rings = GetNode(RingsPath);
        ForEach<HoldRing>(_rings, r => { r.Grabbed += OnRingHeld; r.LetGo += OnRingLeft; });
        _crash = GetNode<CrashTrigger>(CrashPath);
        _crash.Fell += OnCrash;
        _pursuit = GetNode<RoofPursuit>(PursuitPath);
        _pursuit.SetOut += OnWatchComesDown;
        _pursuit.Caught += OnReached;
        _pursuit.AtTheEnd += OnWatchAtTheDam;
        _fight = GetNode<MeleeRing>(FightPath);
        _nests = GetNode(RatsPath);
        ForEach<RatNest>(_nests, _allNests.Add);
        _pack = GetNode<RatNest>(PackPath);
        _packBehind = GetNode<Node3D>(PackBehindPath);
        _staff = GetNodeOrNull<Node3D>("StickNiche");
        if (_staff is PickupItem pickup) pickup.Taken += OnStaffTaken;
        _pack.AtCorner += OnPackAtCorner;
        _sound = GetNodeOrNull<SoundBoard>(SoundPath);
        LookRound();
        _player.JumpEnabled = false;

        // LevelAttempt connected to the root's ready in its _EnterTree, before
        // this: at our turn it has already started the section it was asked for.
        _loading = true;
        Connect(Node.SignalName.Ready, Callable.From(OnLevelReady), (uint)ConnectFlags.OneShot);
    }

    /// <summary>The nodes of the visual scene that move (ADR-021): sheets of water, the grating, the rats.</summary>
    private void LookRound()
    {
        _visual = GetNodeOrNull<Node3D>(VisualPath);
        _stretches = _visual?.GetNodeOrNull<StretchReveal>("Stretches");
        if (_stretches == null) return;
        foreach (Node part in _stretches.GetChildren())
        {
            if (part.GetNodeOrNull<Node3D>("Flood") is not { } sheet || part.GetNodeOrNull<Node3D>("Floor") is not { } floor) continue;
            _sheets.Add((_floods.Where(f => f.Runs(floor.GlobalPosition)).ToArray(), sheet, floor.GlobalPosition));
        }
        _grating = _stretches.FindChild("Falling", owned: false) as Node3D;
        ForEach<RatNest>(_nests, nest =>
        {
            foreach (Rat rat in nest.Rats)
                if (rat.GetNodeOrNull<Node3D>(rat.LookPath) is { } look) _ratLooks.Add((rat, look));
        });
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
        if (_threads != null) ForEach<TripWire>(_threads, t => t.Rang -= OnThreadPulled);
        foreach (FloodWave flood in _floods)
        {
            flood.Rumbled -= OnWaterHeard;
            flood.Took -= OnTaken;
            flood.Ebbed -= OnWaterGone;
        }
        if (_rings != null) ForEach<HoldRing>(_rings, r => { r.Grabbed -= OnRingHeld; r.LetGo -= OnRingLeft; });
        if (_crash != null) _crash.Fell -= OnCrash;
        if (_pack != null) _pack.AtCorner -= OnPackAtCorner;
        if (IsInstanceValid(_staff) && _staff is PickupItem pickup) pickup.Taken -= OnStaffTaken;
        if (_pursuit == null) return;
        _pursuit.SetOut -= OnWatchComesDown;
        _pursuit.Caught -= OnReached;
        _pursuit.AtTheEnd -= OnWatchAtTheDam;
    }

    /// <summary>Every node is ready: with no section asked for, the channel starts its own.</summary>
    private void OnLevelReady()
    {
        if (_attempt.Section.Length == 0) _attempt.EnterSection(SectionCanal);
        _loading = false;
    }

    /// <summary>A section starts: at load the player goes to its marker, the camera with him, and what is behind him is over.</summary>
    private void OnSectionStarted(string id)
    {
        _hud?.SetObjective(id == SectionSluice ? ObjectiveDam : ObjectiveWater);
        if (!_loading) return;
        if (_attempt.FindSection(id) is { } marker)
        {
            _player.GlobalPosition = marker.GlobalPosition + Vector3.Up * 0.05f;
            _player.Velocity = Vector3.Zero;
            _player.ResetPhysicsInterpolation();
            if (_rig != null) _rig.GlobalPosition = marker.GlobalPosition;
        }
        if (id is SectionBasin or SectionSluice)
        {
            _crash.SetDeferred(Area3D.PropertyName.Monitoring, false);
            if (_grating != null)
            {
                _grating.Visible = true;
                _grating.Position += Vector3.Down * GratingHeight;
            }
            _pursuit.BeginBehind(_player, LeadSeconds);
        }
        if (id == SectionBasin) SendThePack(new Vector3(-62f, _packBehind.GlobalPosition.Y, 11f), Vector3.Right);
        if (id != SectionSluice) return;
        _player.TakeStaff(_fight);
        _pack.Visible = false;
        _pack.ProcessMode = ProcessModeEnum.Disabled;
        foreach (Rat rat in _pack.Rats) rat.Put(_packBehind.GlobalPosition);
    }

    private static void ForEach<T>(Node parent, Action<T> action) where T : Node
    {
        foreach (Node child in parent.GetChildren())
            if (child is T found) action(found);
    }

    // ------------------------------------------------ what is seen

    /// <summary>The water, the bells, the rats in the dark (presentation only).</summary>
    public override void _Process(double delta)
    {
        foreach ((FloodWave[] floods, Node3D sheet, Vector3 at) in _sheets)
        {
            FloodWave high = null;
            foreach (FloodWave flood in floods)
                if (flood.Wet && (high == null || flood.HeightAt(at) > high.HeightAt(at))) high = flood;
            sheet.Visible = high != null;
            if (high != null) DrawWater(sheet, high, at);
        }
        // A rat where he cannot see is not there for his eyes either (revision 3).
        if (_stretches != null)
        {
            foreach ((Rat rat, Node3D look) in _ratLooks) look.Visible = _stretches.Shows(rat.GlobalPosition);
            if (IsInstanceValid(_staff)) _staff.Visible = _stretches.Shows(_staff.GlobalPosition);
        }
        for (int i = _bells.Count - 1; i >= 0; i--)
        {
            (Node3D bell, float left) = _bells[i];
            left -= (float)delta;
            float fade = Mathf.Max(0f, left / BellSeconds);
            bell.Rotation = new Vector3(BellAngle * fade * Mathf.Sin(left * BellRate), 0f, 0f);
            bell.Scale = Vector3.One * (1f + fade * (0.6f + 0.3f * Mathf.Sin(left * BellRate * 1.5f)));
            if (left <= 0f) _bells.RemoveAt(i); else _bells[i] = (bell, left);
        }
    }

    /// <summary>Tells the shader of a sheet where the wave is: the front runs over it by itself.</summary>
    private static void DrawWater(Node3D sheet, FloodWave flood, Vector3 at)
    {
        float late = flood.LateAt(at, out Vector3 way);
        foreach (Node child in sheet.GetChildren())
        {
            if (child is not GeometryInstance3D look) continue;
            look.SetInstanceShaderParameter("clock", flood.Clock);
            look.SetInstanceShaderParameter("lasts", new Vector3(flood.RumbleSeconds, flood.SurgeSeconds, flood.EbbSeconds));
            look.SetInstanceShaderParameter("middle", new Vector2(at.X, at.Z));
            look.SetInstanceShaderParameter("flow", new Vector2(way.X, way.Z));
            look.SetInstanceShaderParameter("late", late);
        }
    }

    // ------------------------------------------------ the pack and its thread

    /// <summary>A round begins at the corner on his road.</summary>
    private void OnPackAtCorner(int corner)
    {
        if (corner == 0) _rounds++;
    }

    /// <summary>In the third round, if nobody has touched it, the last of them pulls the thread.</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (_attempt.Over) return;
        Water();
        if (_threads.GetNodeOrNull<TripWire>("Pack") is not { Down: false } thread) return;
        if (_pack.Rats.Length == 0 || _pack.Rats[^1].Now != Rat.Mood.Roaming || _rounds < ThreadOnRound - 1) return;
        float behind = thread.GlobalPosition.X - _pack.Rats[^1].GlobalPosition.X;
        bool there = Mathf.Abs(_pack.Rats[^1].GlobalPosition.Z - thread.GlobalPosition.Z) < 0.8f && behind is > 0.3f and < 0.8f;
        if (!there) return;
        _byRat = true;
        thread.Pull();
        _byRat = false;
    }

    /// <summary>The bell rings, the thread is down, its water comes; from now on the rings answer.</summary>
    private void OnThreadPulled(TripWire thread)
    {
        _sound?.Cue(BellCue);
        if (_visual?.FindChild($"Thread{thread.Name}", owned: false) is { } look)
        {
            if (look.GetNodeOrNull<Node3D>("Linen") is { } linen) linen.Visible = false;
            if (look.GetNodeOrNull<Node3D>("Bell") is { } bell) _bells.Add((bell, BellSeconds));
        }
        FloodWave flood = _floods.First(f => f.Name == thread.Name);
        flood.Release();
        float seconds = flood.Whole;
        // A bell over their heads wakes the nest it hangs by; the pack that rang it itself runs from the water instead.
        if (!_byRat) (thread.Name == "Den" ? GetNode<RatNest>(DenPath) : _pack).Notice();
        ForEach<HoldRing>(_rings, r => r.Enabled = true);
        if (_byRat)
        {
            // From a distance he sees what a thread does; caught in it, he needs a ring like anybody.
            if (Along <= LessonToMetres)
            {
                _stretches?.Glimpse(LoopParts, seconds + flood.EbbSeconds);
                LookAside(LoopAside, seconds + flood.EbbSeconds);
            }
            // They feel it coming: the others run from it, the one at the thread does not get away.
            Vector3[] flight = GetNode<PointSetNode>("Flight").Points;
            for (int i = 0; i < _pack.Rats.Length - 1; i++) _pack.Rats[i].FleeAlong(flight);
            _pack.Rats[^1].Hush();
            if (flood.Runs(_player.GlobalPosition)) _hud?.Notify(HintRing, seconds);
            return;
        }
        _hud?.Notify(HintRing, seconds);
        _pursuit.Hasten(HurrySeconds);
    }

    private void OnWaterHeard() => _sound?.Cue(FloodCue);

    /// <summary>The front is at somebody: a rat in it is gone; a man at a ring is under it and spends his breath, and with none left his hand opens.</summary>
    private void Water()
    {
        bool under = false;
        foreach (RatNest nest in _allNests)
            foreach (Rat rat in nest.Rats) rat.Swims = false;
        foreach (FloodWave flood in _floods)
        {
            if (!flood.Running) continue;
            under |= flood.Holding && flood.Takes(_player.GlobalPosition);
            foreach (RatNest nest in _allNests)
                foreach (Rat rat in nest.Rats)
                {
                    rat.Swims |= flood.Rises(rat.GlobalPosition);
                    if (rat.Standing && flood.Takes(rat.GlobalPosition)) rat.Drown();
                }
        }
        _player.Drain = under ? BreathPerSecond : 0f;
        if (under && _player.StaminaValue <= 0f) ForEach<HoldRing>(_rings, r => r.LetSlip());
    }

    /// <summary>It has taken him: he goes with it a few metres, the view closes in, and the attempt is lost (revision 4 §4).</summary>
    private void OnTaken(Vector3 way)
    {
        if (_attempt.Over || Drowning) return;
        Drowning = true;
        _dam.Stop();
        _player.InputLocked = true;
        _player.SetSlip(way * DrownSpeed);
        _rig?.CloseIn(DrownClose, DrownSeconds);
        if (_stretches != null) _stretches.Alone = true;
        Tween end = CreateTween().SetParallel();
        end.TweenProperty(_player.Visual, "rotation:x", Mathf.Pi * 0.45f, DrownSeconds * 0.4f);
        end.TweenProperty(_player.Visual, "position:y", _player.Visual.Position.Y + DrownFloat, DrownSeconds * 0.4f);
        end.Chain().TweenProperty(_player.Visual, "position:y", _player.Visual.Position.Y - DrownSink, DrownSeconds * 0.6f);
        After(DrownSeconds, () =>
        {
            _player.SetSlip(Vector3.Zero);
            _attempt.Fail();
        });
    }

    /// <summary>The water has passed: the rings are iron again.</summary>
    private void OnWaterGone()
    {
        foreach (Rat rat in _pack.Rats) rat.ComeBack();
        if (_floods.Any(f => f.Running)) return;
        ForEach<HoldRing>(_rings, r => r.Enabled = false);
        _hud?.Dismiss(HintRing);
    }

    private void OnRingHeld()
    {
        _player.InputLocked = true;
        foreach (FloodWave flood in _floods) flood.Holding = true;
    }

    private void OnRingLeft()
    {
        _player.InputLocked = false;
        foreach (FloodWave flood in _floods) flood.Holding = false;
    }

    // ------------------------------------------------ the run

    /// <summary>The grating comes down behind him: the pack comes, and somebody up there has heard.</summary>
    private void OnCrash()
    {
        if (_attempt.Over) return;
        _sound?.Cue(CrashCue);
        if (_grating != null)
        {
            _grating.Visible = true;
            _stretches?.Glimpse(BehindParts, BehindSeconds);
            CreateTween().TweenProperty(_grating, "position:y", _grating.Position.Y - GratingHeight, FallSeconds).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
            Dust();
            LookAside(BehindAside, BehindSeconds);
        }
        GameState state = GameState.Instance;
        if (_pack.Left == 0)
        {
            _pursuit.BeginBehind(_player, WatchInsteadSeconds);
            return;
        }
        _pursuit.Begin(_player, state?.Difficulty?.Resolve(state.Progression).DescentDelayScale ?? 1f);
        SendThePack(_packBehind.GlobalPosition, Vector3.Forward);
    }

    /// <summary>He has run all the way here; with the staff in his hands he turns, and breathes (revision 4: the revenge).</summary>
    private void OnStaffTaken() => _player.CatchBreath(StaffBreath);

    /// <summary>A pale cloud where it has fallen (presentation).</summary>
    private void Dust()
    {
        if (_grating.GetParent().GetNodeOrNull<Node3D>("Dust") is not { } dust) return;
        dust.Visible = true;
        Tween cloud = CreateTween().SetParallel();
        foreach (Node child in dust.GetChildren())
        {
            var puff = (GeometryInstance3D)child;
            cloud.TweenProperty(puff, "scale", puff.Scale * 1.6f, DustSeconds).SetTrans(Tween.TransitionType.Quint).SetEase(Tween.EaseType.Out);
            cloud.TweenProperty(puff, "position:y", puff.Position.Y + 0.5f, DustSeconds);
            cloud.TweenMethod(Callable.From<float>(t => puff.Transparency = t), 0.62f, 1f, DustSeconds);
        }
        cloud.Chain().TweenCallback(Callable.From(() => dust.Visible = false));
    }

    /// <summary>The view goes a little towards something, and comes back.</summary>
    private void LookAside(Vector3 way, float seconds)
    {
        if (_rig == null) return;
        _rig.Aside = way;
        After(seconds, () => _rig.Aside = Vector3.Zero);
    }

    /// <summary>The pack after him; from <paramref name="place"/>, unless he can see where it is.</summary>
    private void SendThePack(Vector3 place, Vector3 row)
    {
        bool seen = !_loading && _stretches != null && _pack.Rats.Any(r => _stretches.Shows(r.GlobalPosition));
        if (!seen) _pack.Gather(place, row);
        _pack.Wake();
    }

    // ------------------------------------------------ the watch

    /// <summary>The lid is off: he can see their light and hear them.</summary>
    private void OnWatchComesDown()
    {
        _sound?.Cue(ShoutCue);
        _hud?.Notify(WatchIsComing, ShoutSeconds);
    }

    /// <summary>They reached him: the attempt is lost.</summary>
    private void OnReached() => _attempt.Fail();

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

    /// <summary>The dam gives, in the physics step: out on the river bank (M2.21), with the staff he found.</summary>
    private void OnDamOpened()
    {
        if (_attempt.Over) return;
        Escaped = true;
        Finished?.Invoke();
        Still();
        _hud?.SetProgress(-1f);
        _hud?.SetContextHint("");
        RiversideLevel.ReachedFrom(_attempt, EndFade);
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
        foreach (FloodWave flood in _floods) flood.Stop();
        ForEach<HoldRing>(_rings, r => r.Stop());
        ForEach<TripWire>(_threads, t => t.Slack = true);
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

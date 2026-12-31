using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;
using ThePaleStitch.UI;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// The river bank, the last scene of the prologue in graybox (M2.21, CR-070,
/// Design n. 9 §7): one way, from the mouth of the channel to the mooring stone.
/// Like the other levels it holds no mechanics of its own.
/// <list type="bullet">
/// <item>along the way the silent men come (<see cref="SilentCame"/>), then the
/// watch (<see cref="WatchCame"/>): the sergeant shouts, five men run in and their
/// lanterns cross on the stone. Who they are and how they fight is in <see cref="RiversideMen"/>;</item>
/// <item>in the circle, after the shout, and only there, the thief may leave his
/// staff and kneel (<see cref="PickupItem"/> <c>Yield</c>, <see cref="RiverRules.MayYield"/>);</item>
/// <item>kneeling is the end: a blow, black, and <see cref="CellLevel"/>. It must
/// look like one more death, so the cut is the one of a restart.</item>
/// </list>
/// Nothing tells him what to do. After two deaths here the sergeant says it.
/// </summary>
public partial class RiversideLevel : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    [Export] public NodePath HudPath;
    [Export] public NodePath AttemptPath;
    /// <summary>The fight of the bank (<see cref="MeleeRing"/>).</summary>
    [Export] public NodePath RingPath;
    /// <summary>The mooring stone: the middle of the circle.</summary>
    [Export] public NodePath StonePath;
    /// <summary>The beams that cross on the stone, hidden until the shout.</summary>
    [Export] public NodePath LanternsPath;
    /// <summary>The two groups (<see cref="RiversideMen"/>).</summary>
    [Export] public NodePath MenPath;
    /// <summary>The way from the mouth to the stone (<see cref="PatrolRoute"/>).</summary>
    [Export] public NodePath WayPath;
    [Export] public NodePath YieldPath;
    [Export] public NodePath VisualPath;
    /// <summary>Metres along the way after which the silent men come.</summary>
    [Export] public float SilentAfterMetres = 6f;
    /// <summary>Metres along the way, or seconds, after which the watch is there.</summary>
    [Export] public float WatchAfterMetres = 14f;
    [Export] public float WatchAfterSeconds = 12f;
    /// <summary>Radius of the circle of the lanterns, metres.</summary>
    [Export] public float CircleRadius = 1.5f;
    /// <summary>Deaths on the bank after which the sergeant says where to go.</summary>
    [Export] public int InsistAfterDeaths = 2;
    /// <summary>Seconds from the knees to the blow.</summary>
    [Export] public float BlowAfter = 2.4f;
    /// <summary>Seconds of the cut to black after the blow: that of a restart.</summary>
    [Export] public float CellFade = 0.25f;
    /// <summary>Seconds the shout stays on screen.</summary>
    [Export] public float ShoutSeconds = 4f;

    /// <summary>The scene of the bank, for the level that leads here (the channel).</summary>
    public const string ScenePath = "res://levels/prologue/riverside.tscn";
    /// <summary>Its one section.</summary>
    public const string SectionRiverside = "riverside";

    private const string ShoutAlive = "RIVER_SHOUT_ALIVE", ShoutKneel = "RIVER_SHOUT_KNEEL";
    /// <summary>How low he kneels, metres, and how fast, 1/s (presentation).</summary>
    private const float KneelDepth = 0.55f, KneelRate = 6f;

    /// <summary>
    /// Deaths on this bank since it was first reached, across the restarts. A
    /// plain value (ADR-022): it holds no object of the scene.
    /// </summary>
    public static int Deaths { get; private set; }

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private LevelAttempt _attempt;
    private MeleeRing _ring;
    private Node3D _stone;
    private Node3D _lanterns;
    private PickupItem _yield;
    private RiversideMen _men;
    private Node3D _droppedStaff;
    private float[] _way = Array.Empty<float>();
    private bool _loading;
    private float _kneeling;

    /// <summary>The silent men come out, once.</summary>
    public event Action SilentCame;
    /// <summary>The watch is there and the sergeant has shouted, once.</summary>
    public event Action WatchCame;
    /// <summary>He has left the staff and kneels, once.</summary>
    public event Action Surrendered;

    /// <summary>Metres along the way, and seconds since the start.</summary>
    public float Along { get; private set; }
    public float Seconds { get; private set; }
    public bool SilentThere { get; private set; }
    /// <summary>The sergeant has shouted, from the gate: the five are running in.</summary>
    public bool Shouted { get; private set; }
    /// <summary>The five are in their places and the lanterns burn on the stone.</summary>
    public bool WatchThere { get; private set; }
    /// <summary>He has struck one of the watch: from now on nobody wants him alive.</summary>
    public bool StruckTheWatch { get; private set; }
    /// <summary>He has given himself up.</summary>
    public bool Yielded { get; private set; }

    /// <summary>The fight of the bank, and who fights it.</summary>
    public MeleeRing Ring => _ring;
    public RiversideMen Men => _men;

    public override void _EnterTree() => GameEvents.HealthChanged += OnHealthChanged;

    public override void _Ready()
    {
        _attempt = GetNode<LevelAttempt>(AttemptPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _rig = GetNodeOrNull<CameraRig>(RigPath);
        _hud = GetNodeOrNull<Hud>(HudPath);
        _ring = GetNode<MeleeRing>(RingPath);
        _stone = GetNode<Node3D>(StonePath);
        _lanterns = GetNode<Node3D>(LanternsPath);
        _yield = GetNode<PickupItem>(YieldPath);
        _men = GetNode<RiversideMen>(MenPath);
        _droppedStaff = GetNodeOrNull<Node3D>(VisualPath)?.GetNodeOrNull<Node3D>("DroppedStaff");
        Vector3[] way = GetNode<PatrolRoute>(WayPath).Points;
        _way = new float[way.Length * 2];
        for (int i = 0; i < way.Length; i++) (_way[2 * i], _way[2 * i + 1]) = (way[i].X, way[i].Z);

        _attempt.Caught += OnCaught;
        _attempt.SectionStarted += OnSectionStarted;
        _yield.Started += OnYieldStarted;
        _yield.Progress += OnYieldProgress;
        _yield.Cancelled += OnYieldLeft;
        _yield.Taken += OnYielded;
        _men.WatchInPlace += OnWatchInPlace;
        _men.WatchProvoked += OnWatchStruck;
        _player.JumpEnabled = false;
        _lanterns.Visible = false;

        // LevelAttempt starts the section asked for on the root's ready, before this.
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
        if (_men != null)
        {
            _men.WatchInPlace -= OnWatchInPlace;
            _men.WatchProvoked -= OnWatchStruck;
        }
        if (_yield == null) return;
        _yield.Started -= OnYieldStarted;
        _yield.Progress -= OnYieldProgress;
        _yield.Cancelled -= OnYieldLeft;
        _yield.Taken -= OnYielded;
    }

    private void OnLevelReady()
    {
        if (_attempt.Section.Length == 0) _attempt.EnterSection(SectionRiverside);
        // The staff of the channel is still in his hands; starting again from here he has it all the same.
        _player.TakeStaff(_ring);
        // The keys were told in the channel; here nobody suggests anything.
        _hud?.Dismiss("HINT_STAFF");
        _hud?.SetObjective("");
        _loading = false;
    }

    private void OnSectionStarted(string id)
    {
        if (!_loading || _attempt.FindSection(id) is not { } marker) return;
        _player.GlobalPosition = marker.GlobalPosition + Vector3.Up * 0.05f;
        _player.Velocity = Vector3.Zero;
        _player.Visual.Rotation = marker.Rotation;
        _player.ResetPhysicsInterpolation();
        if (_rig != null) _rig.GlobalPosition = marker.GlobalPosition;
    }

    /// <summary>Who comes when, and whether he may give himself up: in the physics step (G8).</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (_attempt.Over) return;
        Seconds += (float)delta;
        if (Yielded)
        {
            _kneeling += (float)delta;
            if (_kneeling >= BlowAfter) Blow();
            return;
        }
        Vector3 feet = _player.GlobalPosition;
        Along = Mathf.Max(Along, RiverRules.Along(_way, feet.X, feet.Z));
        if (!SilentThere && RiverRules.SilentCome(Along, SilentAfterMetres, RiverRules.WatchComes(Along, Seconds, WatchAfterMetres, WatchAfterSeconds)))
        {
            SilentThere = true;
            _men.SendSilent();
            SilentCame?.Invoke();
        }
        if (!Shouted && RiverRules.WatchComes(Along, Seconds, WatchAfterMetres, WatchAfterSeconds)) Shout();
        if (_yield.Taking) return;
        Vector3 off = feet - _stone.GlobalPosition;
        _yield.Enabled = RiverRules.MayYield(new Vector2(off.X, off.Z).Length(), CircleRadius, WatchThere, StruckTheWatch);
    }

    private void Shout()
    {
        Shouted = true;
        _hud?.Notify(RiverRules.SergeantInsists(Deaths, InsistAfterDeaths) ? ShoutKneel : ShoutAlive, ShoutSeconds);
        _men.SendWatch();
        WatchCame?.Invoke();
    }

    /// <summary>Five beams cross on the stone: the only light of the bank, and the only way out.</summary>
    private void OnWatchInPlace()
    {
        WatchThere = true;
        _lanterns.Visible = true;
    }

    /// <summary>He has struck one of them: nobody wants him alive any more in this attempt.</summary>
    private void OnWatchStruck() => StruckTheWatch = true;

    // ------------------------------------------------ the surrender

    private void OnYieldStarted()
    {
        _player.InputLocked = true;
        _men.Witness(true);
        _hud?.SetProgress(0f);
    }

    private void OnYieldProgress(float share) => _hud?.SetProgress(share);

    /// <summary>He lets go: he has the staff and his legs again.</summary>
    private void OnYieldLeft()
    {
        _player.InputLocked = false;
        _men.Witness(false);
        _hud?.SetProgress(-1f);
    }

    /// <summary>The staff falls and he kneels: from here on nobody touches him but the sergeant.</summary>
    private void OnYielded()
    {
        if (_attempt.Over) return;
        Yielded = true;
        _hud?.SetProgress(-1f);
        _player.DropStaff();
        if (_droppedStaff != null)
        {
            Vector3 right = _player.Visual.GlobalBasis.X.Normalized();
            _droppedStaff.GlobalTransform = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f), _player.GlobalPosition + right * 0.6f + Vector3.Up * 0.1f);
            _droppedStaff.Visible = true;
        }
        _ring.Halt();
        _men.Close(_player);
        Surrendered?.Invoke();
    }

    /// <summary>He sinks on his knees (presentation only).</summary>
    public override void _Process(double delta)
    {
        if (!Yielded) return;
        Vector3 body = _player.Visual.Position;
        _player.Visual.Position = body with { Y = Mathf.Lerp(body.Y, -KneelDepth, 1f - Mathf.Exp(-KneelRate * (float)delta)) };
    }

    /// <summary>A blow on the neck: the same cut as a death.</summary>
    private void Blow()
    {
        Deaths = 0;
        _attempt.LeaveTo(CellLevel.ScenePath, CellLevel.SectionCell, CellFade);
    }

    // ------------------------------------------------ the end of an attempt

    private void OnHealthChanged(float value, float max)
    {
        if (HealthRules.Dead(value) && !Yielded) _attempt?.Fail();
    }

    private void OnCaught(Node actor)
    {
        Deaths++;
        if (_rig is { FirstPerson: true }) _rig.ExitFirstPerson();
        _yield.Stop();
        _hud?.SetProgress(-1f);
        _player.InputLocked = true;
        _ring.Halt();
    }

    /// <summary>From the level that leads here, alive: the bank for the first time, no deaths on it yet.</summary>
    public static bool ReachedFrom(LevelAttempt attempt, float fadeSeconds)
    {
        Forget();
        return attempt.LeaveTo(ScenePath, SectionRiverside, fadeSeconds);
    }

    /// <summary>For the scenarios: the bank as if it were reached for the first time.</summary>
    public static void Forget() => Deaths = 0;
}

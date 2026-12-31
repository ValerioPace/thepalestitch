using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Audio;

/// <summary>
/// The sound of a level (M2.10, S4): a node at the bottom of the game scene that
/// listens to events that already exist and plays the sounds of its
/// <see cref="SoundBank"/>. It decides nothing: it emits no noise and no event,
/// has no physics step, no body and no group, and the game does not know it is
/// there (Architecture §13.11, Guide §21.8). The game noise stays the
/// <see cref="NoiseBus"/>.
///
/// When it is ready it synthesises the streams of the bank (owned by this node,
/// no static cache) and creates once a fixed set of players: four for the
/// footsteps in turn, one per other sound. No node is created per sound, no
/// pool. The listener is the active camera.
///
/// No <c>AudioStreamPlayer3D</c>, and no volume changed while a player plays (M2.25). A
/// placed player hands the engine new volumes at every physics step, and the engine frees
/// the old ones two frames later, trusting the audio thread to be done with them. A
/// scenario runs a frame in a fraction of a millisecond: the audio thread can read freed
/// memory, and the program dies. So how far a sound is counts once, when it starts
/// (<see cref="SoundSynth.DistanceDb"/>, the engine's own curve).
///
/// <list type="table">
/// <item><term><c>GameEvents.PlayerChanged</c></term><description>remembers the surface underfoot</description></item>
/// <item><term><c>NoiseBus.Emitted</c>, Footstep</term><description>a step of that surface, 20·log10(radius / ReferenceRadius) dB</description></item>
/// <item><term><c>NoiseBus.Emitted</c>, Tool</term><description>scrape, where the noise was made</description></item>
/// <item><term><c>NoiseBus.Emitted</c>, Voice</term><description>shout, where the noise was made</description></item>
/// <item><term><c>AmbientNoiseSource.RingingChanged</c> and <c>NoiseBus.AmbientMask</c></term><description>the bell, as loud as it masks</description></item>
/// <item><term><c>LockInteraction.Opened</c></term><description>the latch</description></item>
/// <item><term><c>DoorLeaf.Opened</c></term><description>the hinges</description></item>
/// <item><term><c>GameEvents.AlarmRaised</c></term><description>the alarm chord, once per attempt</description></item>
/// </list>
/// </summary>
[GlobalClass]
public partial class SoundBoard : Node
{
    public const string BellKey = "bell_toll";
    public const string ScrapeKey = "lock_scrape";
    public const string LatchKey = "lock_open";
    public const string DoorKey = "door_open";
    public const string ShoutKey = "guard_shout";
    public const string AlarmKey = "alarm_sting";

    /// <summary>The volume of a silent player, in dB.</summary>
    private const float SilentDb = -80f;

    /// <summary>Players of the footsteps, used in turn so that steps overlap.</summary>
    private const int StepPlayers = 4;

    /// <summary>Longest wait, in real milliseconds, for the audio thread to drop stopped sounds when the node leaves.</summary>
    private const ulong ReleaseWaitMs = 200;

    /// <summary>The sounds of this level.</summary>
    [Export] public SoundBank Bank { get; set; }

    /// <summary>The <see cref="AmbientNoiseSource"/> of the bell; empty = none.</summary>
    [Export] public NodePath BellPath { get; set; }

    /// <summary>The <see cref="LockInteraction"/> whose opening clicks; empty = none.</summary>
    [Export] public NodePath LockPath { get; set; }

    /// <summary>The <see cref="DoorLeaf"/> nodes that creak when they open.</summary>
    [Export] public Godot.Collections.Array<NodePath> DoorPaths { get; set; } = new();

    private readonly Dictionary<string, AudioStreamWav[]> _streams = new();
    private readonly Dictionary<string, SoundDef> _defs = new();
    private readonly Dictionary<string, AudioStreamPlayer> _players = new();
    private readonly Dictionary<string, Vector3> _origins = new();
    private readonly Dictionary<string, string> _stepKeys = new();
    private readonly Dictionary<string, int> _played = new();
    private readonly Dictionary<string, float> _lastVolumeDb = new();
    private readonly List<DoorLeaf> _doors = new();
    private readonly AudioStreamPlayer[] _steps = new AudioStreamPlayer[StepPlayers];

    private AmbientNoiseSource _bell;
    private LockInteraction _lock;
    private string _surfaceKey;
    private string _stepKey;
    private string _stepsAs;
    private int _nextStep;
    private int _stepCount;
    private bool _bellRinging;
    private bool _alarmPlayed;
    private bool _live;

    /// <summary>How many times each key was played (for the scenarios).</summary>
    public IReadOnlyDictionary<string, int> Played => _played;

    /// <summary>The volume in dB each key was last played or set at (for the scenarios).</summary>
    public IReadOnlyDictionary<string, float> LastVolumeDb => _lastVolumeDb;

    /// <summary>Where each placed sound was last made (for the scenarios).</summary>
    public IReadOnlyDictionary<string, Vector3> Origins => _origins;

    /// <summary>Milliseconds the synthesis took when the node became ready (budget 50 ms, S2).</summary>
    public double SynthesisMs { get; private set; }

    /// <summary>Key of the footstep sound of the surface the player stands on.</summary>
    public string StepKey => _stepKey;

    public override void _EnterTree()
    {
        GameEvents.PlayerChanged += OnPlayerChanged;
        GameEvents.AlarmRaised += OnAlarm;
        NoiseBus.Emitted += OnNoise;
    }

    public override void _ExitTree()
    {
        GameEvents.PlayerChanged -= OnPlayerChanged;
        GameEvents.AlarmRaised -= OnAlarm;
        NoiseBus.Emitted -= OnNoise;
        if (_bell != null && IsInstanceValid(_bell)) _bell.RingingChanged -= OnRinging;
        if (_lock != null && IsInstanceValid(_lock)) _lock.Opened -= OnLatch;
        foreach (DoorLeaf door in _doors)
            if (IsInstanceValid(door)) door.Opened -= OnDoor;
        _bell = null;
        _lock = null;
        _doors.Clear();
        Release();
    }

    public override void _Ready()
    {
        if (Bank == null)
        {
            GD.PushError($"{Name}: SoundBoard without a Bank");
            return;
        }
        foreach (string error in Bank.Validate()) GD.PushError($"{Name}: {error}");

        var watch = Stopwatch.StartNew();
        Synthesise();
        watch.Stop();
        SynthesisMs = watch.Elapsed.TotalMilliseconds;

        CreatePlayers();
        foreach (SurfaceType surface in Enum.GetValues<SurfaceType>())
            _stepKeys[SurfaceZone.NameKey(surface)] = SoundBank.StepPrefix + surface.ToString().ToLowerInvariant();
        _stepKey = SoundBank.StepPrefix + SurfaceType.Cobble.ToString().ToLowerInvariant();

        _bell = Resolve<AmbientNoiseSource>(BellPath);
        if (_bell != null) _bell.RingingChanged += OnRinging;
        _lock = Resolve<LockInteraction>(LockPath);
        if (_lock != null) _lock.Opened += OnLatch;
        if (DoorPaths != null)
            foreach (NodePath path in DoorPaths)
                if (Resolve<DoorLeaf>(path) is { } door)
                {
                    door.Opened += OnDoor;
                    _doors.Add(door);
                }
        _live = true;
    }

    /// <summary>The bell follows the mask: it is as loud as it covers (periodic or hammering).</summary>
    public override void _Process(double delta)
    {
        if (!_live || !_players.TryGetValue(BellKey, out AudioStreamPlayer bell)) return;
        float mask = NoiseBus.AmbientMask;
        if (mask > 0f || _bellRinging)
        {
            float db = _defs[BellKey].VolumeDb + LinearDb(mask);
            if (bell.VolumeDb != db) bell.VolumeDb = db;   // only when the mask changes, not at every frame
            _lastVolumeDb[BellKey] = db;
            if (mask > 0f && !bell.Playing) bell.Play();
        }
        else if (bell.Playing)
        {
            bell.Stop();
            _lastVolumeDb[BellKey] = SilentDb;
        }
    }

    // ---- Listeners ----------------------------------------------------------

    private void OnPlayerChanged(GameEvents.PlayerStatus status)
    {
        if (!_live || string.Equals(status.SurfaceKey, _surfaceKey, StringComparison.Ordinal)) return;
        _surfaceKey = status.SurfaceKey;
        if (_surfaceKey != null && _stepKeys.TryGetValue(_surfaceKey, out string key) && _streams.ContainsKey(key)) _stepKey = key;
    }

    private void OnNoise(NoiseEvent noise)
    {
        if (!_live) return;
        switch (noise.Kind)
        {
            case NoiseKind.Footstep: Step(noise.Radius); break;
            case NoiseKind.Tool: CueAt(ScrapeKey, noise.Origin); break;
            case NoiseKind.Voice: CueAt(ShoutKey, noise.Origin); break;
        }
    }

    private void OnRinging(bool ringing)
    {
        if (!_live) return;
        _bellRinging = ringing;
        if (!ringing || !_players.TryGetValue(BellKey, out AudioStreamPlayer bell)) return;
        // Each toll starts from its first stroke.
        bell.Stop();
        bell.VolumeDb = _defs[BellKey].VolumeDb + LinearDb(NoiseBus.AmbientMask);
        bell.Play();
        Count(BellKey, bell.VolumeDb);
    }

    private void OnLatch() => Play(LatchKey);

    private void OnDoor() => Play(DoorKey);

    private void OnAlarm(Node actor)
    {
        if (!_live || _alarmPlayed) return;
        _alarmPlayed = true;
        Play(AlarmKey);
    }

    /// <summary>
    /// Plays the sound called <paramref name="key"/> for the level script, for what happens
    /// only in that level, <paramref name="gainDb"/> louder or softer than its own volume;
    /// nothing if the bank has none.
    /// </summary>
    public void Cue(string key, float gainDb = 0f)
    {
        if (_live && _players.ContainsKey(key)) Start(key, _defs[key].VolumeDb + gainDb);
    }

    /// <summary>The same, heard from where it happens (M2.25): an arrow, a shout.</summary>
    public void CueAt(string key, Vector3 origin, float gainDb = 0f)
    {
        if (_live && _players.ContainsKey(key)) Start(key, _defs[key].VolumeDb + gainDb + Far(key, origin));
    }

    /// <summary>
    /// The steps sound as <paramref name="key"/> whatever the surface is called, until null
    /// (M2.25): on the roofs the lead of the top and the tiles of the edge are one surface for the game.
    /// </summary>
    public void StepsAs(string key) => _stepsAs = key;

    /// <summary>Cuts a sound short: the breath that stops (M2.22).</summary>
    public void Hush(string key)
    {
        if (_live && _players.TryGetValue(key, out AudioStreamPlayer player)) player.Stop();
    }

    // ---- Playing --------------------------------------------------------------

    private void Step(float radius)
    {
        string key = _stepsAs ?? _stepKey;
        if (!_streams.TryGetValue(key, out AudioStreamWav[] variants)) return;
        // The radius is already masked by the bell: a louder step sounds louder (CR-007).
        float db = _defs[key].VolumeDb + 20f * MathF.Log10(Math.Max(radius, 1e-3f) / Bank.ReferenceRadius);
        AudioStreamPlayer player = _steps[_nextStep];
        _nextStep = (_nextStep + 1) % StepPlayers;
        player.Stop();
        player.Stream = variants[_stepCount % variants.Length];
        _stepCount++;
        player.VolumeDb = db;
        player.Play();
        Count(key, db);
    }

    private void Play(string key)
    {
        if (_live && _players.ContainsKey(key)) Start(key, _defs[key].VolumeDb);
    }

    /// <summary>The volume is written while the player is still: see the note of the class.</summary>
    private void Start(string key, float db)
    {
        db = Math.Max(SilentDb, db);
        AudioStreamPlayer player = _players[key];
        player.Stop();
        player.VolumeDb = db;
        player.Play();
        Count(key, db);
    }

    /// <summary>How much softer a placed sound is from there to the camera, dB.</summary>
    private float Far(string key, Vector3 origin)
    {
        _origins[key] = origin;
        SoundDef def = _defs[key];
        if (!def.Positional || GetViewport()?.GetCamera3D() is not { } ear) return 0f;
        return SoundSynth.DistanceDb(ear.GlobalPosition.DistanceTo(origin), def.UnitSize, def.MaxDistance);
    }

    private void Count(string key, float db)
    {
        _played[key] = _played.TryGetValue(key, out int n) ? n + 1 : 1;
        _lastVolumeDb[key] = db;
    }

    // ---- Set-up -------------------------------------------------------------

    private void Synthesise()
    {
        foreach (SoundDef def in Bank.Sounds)
        {
            if (def == null || string.IsNullOrEmpty(def.Key) || _defs.ContainsKey(def.Key)) continue;
            int count = Math.Max(1, def.Variants);
            var variants = new AudioStreamWav[count];
            for (int v = 0; v < count; v++)
            {
                short[] pcm = SoundSynth.Generate(def.Generator, def.Params, v);
                var stream = new AudioStreamWav
                {
                    Format = AudioStreamWav.FormatEnum.Format16Bits,
                    MixRate = SoundSynth.MixRate,
                    Stereo = false,
                    Data = SoundSynth.ToBytes(pcm),
                };
                if (SoundSynth.Loops(def.Generator))
                {
                    stream.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                    stream.LoopBegin = 0;
                    stream.LoopEnd = pcm.Length;
                }
                variants[v] = stream;
            }
            _defs[def.Key] = def;
            _streams[def.Key] = variants;
            _played[def.Key] = 0;
            _lastVolumeDb[def.Key] = SilentDb;
        }
    }

    private void CreatePlayers()
    {
        for (int i = 0; i < StepPlayers; i++)
        {
            _steps[i] = new AudioStreamPlayer { Name = $"Step{i}" };
            AddChild(_steps[i]);
        }
        string stepBus = null;
        foreach ((string key, SoundDef def) in _defs)
        {
            if (key.StartsWith(SoundBank.StepPrefix, StringComparison.Ordinal))
            {
                stepBus ??= def.Bus;
                continue;
            }
            AudioStreamWav stream = _streams[key][0];
            var player = new AudioStreamPlayer { Stream = stream, Bus = def.Bus, VolumeDb = def.VolumeDb };
            player.Name = key;
            AddChild(player);
            _players[key] = player;
        }
        foreach (AudioStreamPlayer step in _steps) step.Bus = stepBus ?? "Master";
    }

    /// <summary>Stops the players and lets go of the streams this node made (it owns them).</summary>
    private void Release()
    {
        _live = false;
        foreach (AudioStreamPlayer step in _steps)
            if (step != null && IsInstanceValid(step)) { step.Stop(); step.Stream = null; }
        foreach (AudioStreamPlayer player in _players.Values)
            if (IsInstanceValid(player)) { player.Stop(); player.Stream = null; }
        // A stopped playback is dropped by the audio thread at its next mix, a few
        // milliseconds later; until then it holds its stream. Wait for it (only
        // when something was still playing, at most ReleaseWaitMs), or a program
        // that quits right after unloading the scene reports both as leaked.
        ulong until = Time.GetTicksMsec() + ReleaseWaitMs;
        while (StillHeld() && Time.GetTicksMsec() < until) OS.DelayUsec(1000);
        foreach (AudioStreamWav[] variants in _streams.Values)
            foreach (AudioStreamWav stream in variants) stream.Dispose();
        _streams.Clear();
    }

    /// <summary>True while a playback of the audio thread still holds one of the streams (this node holds one reference).</summary>
    private bool StillHeld()
    {
        foreach (AudioStreamWav[] variants in _streams.Values)
            foreach (AudioStreamWav stream in variants)
                if (stream.GetReferenceCount() > 1) return true;
        return false;
    }

    private T Resolve<T>(NodePath path) where T : Node
    {
        if (path == null || path.IsEmpty) return null;
        T node = GetNodeOrNull<T>(path);
        if (node == null) GD.PushError($"{Name}: {path} is not a {typeof(T).Name}");
        return node;
    }

    private static float LinearDb(float linear) => linear > 0f ? Math.Max(SilentDb, 20f * MathF.Log10(linear)) : SilentDb;
}

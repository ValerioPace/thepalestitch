using System;
using System.Collections.Generic;
using Godot;
using ThePaleStitch.LevelKit;

namespace ThePaleStitch.Audio;

/// <summary>
/// The sound of a dam and of its sluices (M2.19, CR-065): a node beside the
/// <see cref="SoundBoard"/> of the level, with a bank of its own
/// (<c>dam_bank.tres</c>). It listens to a <see cref="Dam"/> and to its parts and
/// decides nothing: the eye is told the same things by <see cref="GrooveLook"/>
/// and <see cref="TensionLook"/>.
///
/// The iron has two voices that change into each other with its grip: rough and
/// broken away from the groove, full and even in it. They sound only while it turns.
/// </summary>
[GlobalClass]
public partial class DamSounds : Node
{
    public const string RoughKey = "iron_rough", FullKey = "iron_full", PushKey = "iron_push", SetKey = "groove_set",
        SlipKey = "iron_slip", GroanKey = "boards_groan", StrikeKey = "water_strike", RopeKey = "rope_run",
        KnotKey = "rope_knot", StrainKey = "boards_strain", GiveKey = "dam_gives";

    private const float SilentDb = -80f;
    /// <summary>How fast a voice follows the hand, 1/s; the turning that sounds at full volume, degrees a second.</summary>
    private const float FollowRate = 22f, FullTurn = 80f;
    /// <summary>Longest wait, in real milliseconds, for the audio thread to drop stopped sounds when the node leaves.</summary>
    private const ulong ReleaseWaitMs = 200;

    [Export] public SoundBank Bank { get; set; }
    [Export] public NodePath DamPath { get; set; }

    private readonly Dictionary<string, AudioStreamPlayer> _players = new();
    private readonly Dictionary<string, SoundDef> _defs = new();
    private readonly Dictionary<string, float> _level = new();
    private readonly Dictionary<string, int> _played = new();
    private Dam _dam;

    /// <summary>How many times each sound was started, and how loud each voice is now, 0..1 (scenarios).</summary>
    public IReadOnlyDictionary<string, int> Played => _played;
    public float VoiceOf(string key) => _level.GetValueOrDefault(key);

    public override void _Ready()
    {
        _dam = GetNodeOrNull<Dam>(DamPath);
        if (Bank == null || _dam == null)
        {
            GD.PushError($"DamSounds {Name}: Bank and DamPath are needed.");
            SetProcess(false);
            return;
        }
        foreach (string error in Bank.Validate()) GD.PushError($"{Name}: {error}");
        foreach (SoundDef def in Bank.Sounds) Make(def);
        foreach (GrooveLock sluice in _dam.Sluices)
        {
            sluice.GrooveSet += OnSet;
            sluice.Slipped += OnSlipped;
            sluice.Groaned += OnGroaned;
            sluice.Struck += OnStruck;
        }
        _dam.Line.Ran += OnKnot;
        _dam.Giving += OnGiving;
        _dam.Gave += OnGave;
    }

    private void Make(SoundDef def)
    {
        short[] pcm = SoundSynth.Generate(def.Generator, def.Params);
        var stream = new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SoundSynth.MixRate, Stereo = false, Data = SoundSynth.ToBytes(pcm),
        };
        bool loops = SoundSynth.Loops(def.Generator);
        if (loops)
        {
            stream.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            stream.LoopEnd = pcm.Length;
        }
        var player = new AudioStreamPlayer { Name = def.Key, Stream = stream, Bus = def.Bus, VolumeDb = loops ? SilentDb : def.VolumeDb };
        AddChild(player);
        _players[def.Key] = player;
        _defs[def.Key] = def;
        _played[def.Key] = 0;
        _level[def.Key] = 0f;
    }

    public override void _ExitTree()
    {
        if (_dam != null && IsInstanceValid(_dam))
        {
            foreach (GrooveLock sluice in _dam.Sluices)
            {
                if (sluice == null || !IsInstanceValid(sluice)) continue;
                sluice.GrooveSet -= OnSet;
                sluice.Slipped -= OnSlipped;
                sluice.Groaned -= OnGroaned;
                sluice.Struck -= OnStruck;
            }
            if (_dam.Line != null && IsInstanceValid(_dam.Line)) _dam.Line.Ran -= OnKnot;
            _dam.Giving -= OnGiving;
            _dam.Gave -= OnGave;
        }
        Release();
    }

    private void OnSet(int done) => Play(SetKey);
    private void OnSlipped() => Play(SlipKey);
    private void OnGroaned() => Play(GroanKey);
    private void OnStruck(bool caught) => Play(StrikeKey);
    private void OnKnot() => Play(KnotKey);
    private void OnGiving(bool lost) => Play(GroanKey);
    private void OnGave(float damage, bool lost) => Play(GiveKey);

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        GrooveLock at = null;
        foreach (GrooveLock sluice in _dam.Sluices)
            if (sluice.Working) at = sluice;
        float turning = at == null ? 0f : Mathf.Clamp(Mathf.Abs(at.Turning) / FullTurn, 0f, 1f);
        // A slow turn is still heard: it is then that he listens.
        float hand = turning > 0f ? 0.45f + 0.55f * turning : 0f;
        float grip = at?.Grip ?? 0f;
        Voice(RoughKey, hand * (1f - grip), 0.85f + 0.3f * turning, dt);
        Voice(FullKey, hand * grip, 0.9f + 0.25f * turning, dt);
        Voice(PushKey, at is { Pushing: true } ? GrooveRules.Seated(grip) ? 1f : 0.3f : 0f, 1f + 0.6f * (at?.PushShare ?? 0f), dt);
        TensionLine line = _dam.Line;
        Voice(RopeKey, line.Running ? 1f : 0f, 0.9f + 0.25f * line.Share, dt);
        Voice(StrainKey, line.IsGone ? 0f : line.Strain, 0.8f + 0.5f * line.Strain, dt);
    }

    /// <summary>A looping sound follows the hand: how loud, 0..1, and how high.</summary>
    private void Voice(string key, float to, float pitch, float dt)
    {
        if (!_players.TryGetValue(key, out AudioStreamPlayer player)) return;
        float now = Mathf.Lerp(_level[key], to, 1f - Mathf.Exp(-FollowRate * dt));
        if (now < 0.004f && to <= 0f) now = 0f;
        _level[key] = now;
        if (now <= 0f)
        {
            if (player.Playing) player.Stop();
            return;
        }
        player.VolumeDb = _defs[key].VolumeDb + Mathf.LinearToDb(now);
        player.PitchScale = pitch;
        if (player.Playing) return;
        player.Play();
        _played[key]++;
    }

    private void Play(string key)
    {
        if (!_players.TryGetValue(key, out AudioStreamPlayer player)) return;
        player.Play();
        _played[key]++;
    }

    /// <summary>Lets go of the streams this node made, once the audio thread has dropped them (see <see cref="SoundBoard"/>).</summary>
    private void Release()
    {
        var streams = new List<AudioStream>();
        foreach (AudioStreamPlayer player in _players.Values)
        {
            if (!IsInstanceValid(player)) continue;
            streams.Add(player.Stream);
            player.Stop();
            player.Stream = null;
        }
        _players.Clear();
        ulong until = Time.GetTicksMsec() + ReleaseWaitMs;
        while (streams.Exists(s => s.GetReferenceCount() > 1) && Time.GetTicksMsec() < until) OS.DelayUsec(1000);
        foreach (AudioStream stream in streams) stream.Dispose();
    }
}

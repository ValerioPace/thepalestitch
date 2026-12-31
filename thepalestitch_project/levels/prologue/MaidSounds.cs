using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Audio;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// What the player hears of the maid (M2.22): a slow, heavy breath, one sound for
/// every rise of her blanket. It stops when a noise troubles her: the silence is
/// the alarm. Then the straw as she turns over, the candle, the scream.
///
/// Only for the ear of the player: nothing here is a noise of the game, no guard
/// hears it. How loud the breath is follows the same walls as the noises: from the
/// front door the kitchen wall muffles it, in line with her door it is clear.
/// </summary>
public partial class MaidSounds : Node
{
    [Export] public NodePath MaidPath;
    [Export] public NodePath BoardPath;
    [Export] public NodePath PlayerPath;
    /// <summary>Within this distance the breath is at its own volume; beyond, 6 dB less each time it doubles, metres.</summary>
    [Export] public float NearMetres;

    private const string BreathKey = "maid_breath", TurnKey = "maid_turns", CandleKey = "maid_candle", ScreamKey = "maid_scream";

    private Sleeper _maid;
    private SoundBoard _board;
    private PlayerController _player;
    private HearingProbe _probe;

    public override void _Ready()
    {
        _maid = GetNode<Sleeper>(MaidPath);
        _board = GetNode<SoundBoard>(BoardPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _probe = new HearingProbe();
        _maid.Pose.Breathed += OnBreath;
        _maid.Pose.TurnedOver += OnTurn;
        _maid.Pose.Lit += OnCandle;
        GameEvents.AlarmRaised += OnAlarm;
    }

    public override void _ExitTree()
    {
        GameEvents.AlarmRaised -= OnAlarm;
        if (_maid == null || !IsInstanceValid(_maid)) return;
        _maid.Pose.Breathed -= OnBreath;
        _maid.Pose.TurnedOver -= OnTurn;
        _maid.Pose.Lit -= OnCandle;
    }

    /// <summary>How much softer than its own volume the breath reaches the player, dB.</summary>
    public float BreathGainDb()
    {
        Vector3 pillow = _maid.Perception.Eyes, ear = _player.Head.GlobalPosition;
        float distance = pillow.DistanceTo(ear);
        // The share of a noise that the walls between let through: the rule of the game, read and not emitted.
        var breath = new NoiseEvent(pillow - Vector3.Up, 1f, NoiseKind.Voice, _maid);
        float walls = NoiseBus.AudibleRadius(_player.GetWorld3D().DirectSpaceState, breath, ear, _probe);
        return 20f * Mathf.Log(walls * NearMetres / Mathf.Max(NearMetres, distance)) / Mathf.Log(10f);
    }

    private void OnBreath() => _board.Cue(BreathKey, BreathGainDb());

    private void OnTurn()
    {
        _board.Hush(BreathKey);
        _board.Cue(TurnKey);
    }

    private void OnCandle() => _board.Cue(CandleKey);

    /// <summary>Her scream, when she has seen him or, in the trap, when the level says it.</summary>
    public void Scream()
    {
        _board.Hush(BreathKey);
        _board.Cue(ScreamKey);
    }

    private void OnAlarm(Node actor)
    {
        if (actor == _maid) Scream();
    }
}

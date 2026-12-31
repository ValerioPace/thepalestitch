using System.Collections.Generic;
using Godot;
using ThePaleStitch.Audio;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// What the player hears of the men who come for him in the trap (M2.24, D-64): the
/// door beaten in, then their boots, through the house and up the stairs, louder as they
/// come. With the bell silent the time that is left is told by the ear.
///
/// Only for the ear of the player: no noise of the game comes of it. The volume follows
/// distance and walls, by the rule of the noises, read and never emitted.
/// </summary>
public partial class TrapSounds : Node
{
    [Export] public NodePath ArrivalPath;
    [Export] public NodePath BoardPath;
    [Export] public NodePath PlayerPath;
    /// <summary>Within this distance a boot is at its own volume, metres.</summary>
    [Export] public float NearMetres;
    /// <summary>Metres between two boots.</summary>
    [Export] public float StrideMetres;

    private const string DoorKey = "trap_door", BootKey = "trap_boot";

    private sealed class Walker
    {
        public Node3D Body;
        public Vector3 Last;
        public float Gone;
    }

    private readonly List<Walker> _men = new();
    private TimedArrival _arrival;
    private SoundBoard _board;
    private PlayerController _player;
    private HearingProbe _probe;

    public override void _Ready()
    {
        _arrival = GetNode<TimedArrival>(ArrivalPath);
        _board = GetNode<SoundBoard>(BoardPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _probe = new HearingProbe();
        _arrival.Warned += OnDoor;
        _arrival.Entered += OnMan;
        SetProcess(false);
    }

    public override void _ExitTree()
    {
        if (_arrival == null || !IsInstanceValid(_arrival)) return;
        _arrival.Warned -= OnDoor;
        _arrival.Entered -= OnMan;
    }

    private void OnDoor() => _board.Cue(DoorKey);

    private void OnMan(Node man)
    {
        if (man is not Node3D body) return;
        _men.Add(new Walker { Body = body, Last = body.GlobalPosition });
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        foreach (Walker man in _men)
        {
            if (!IsInstanceValid(man.Body) || !man.Body.IsInsideTree()) continue;
            Vector3 at = man.Body.GlobalPosition;
            man.Gone += at.DistanceTo(man.Last);
            man.Last = at;
            if (man.Gone < StrideMetres) continue;
            man.Gone = 0f;
            _board.Cue(BootKey, HeardThroughWalls.GainDb(_player, at, man.Body, NearMetres, _probe));
        }
    }
}

/// <summary>How much softer than its own volume a sound of the house reaches the player.</summary>
internal static class HeardThroughWalls
{
    /// <summary>
    /// dB, 0 within <paramref name="nearMetres"/>, then 6 less each time the distance doubles, and what the walls take.
    /// <paramref name="feet"/> is the ground under the source: the rule of the noises starts one metre above it.
    /// </summary>
    public static float GainDb(PlayerController player, Vector3 feet, Node3D source, float nearMetres, HearingProbe probe)
    {
        Vector3 ear = player.Head.GlobalPosition;
        float distance = (feet + Vector3.Up).DistanceTo(ear);
        float walls = NoiseBus.AudibleRadius(player.GetWorld3D().DirectSpaceState, new NoiseEvent(feet, 1f, NoiseKind.Voice, source), ear, probe);
        return 20f * Mathf.Log(walls * nearMetres / Mathf.Max(nearMetres, distance)) / Mathf.Log(10f);
    }
}

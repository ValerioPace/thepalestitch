using System;
using System.Collections.Generic;
using Godot;
using ThePaleStitch.LevelKit;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// The two groups of the river bank (M2.21, CR-070, Design n. 9 §7), both made
/// of <see cref="Swordsman"/>s of the same <see cref="MeleeRing"/> (at most two
/// attack at once):
/// <list type="bullet">
/// <item>three <b>silent</b> men come out of the dark, stand a moment and go for him;</item>
/// <item>five of the <b>watch</b> run in from the gate to a half circle beyond the
/// stone and stay there: they neither advance nor strike until one of them is
/// struck, then all five fight (<see cref="WatchProvoked"/>).</item>
/// </list>
/// While he gives himself up the silent men stop at the edge of the light: there
/// are witnesses. A blow already begun is finished. When he kneels they step back
/// into the dark and the sergeant walks up to him.
/// </summary>
public partial class RiversideMen : Node3D
{
    [Export] public PackedScene SilentScene;
    [Export] public PackedScene WatchScene;
    [Export] public NodePath RingPath;
    /// <summary>Markers where the silent men come out, and where the watch stands.</summary>
    [Export] public NodePath SilentSpotsPath;
    [Export] public NodePath GuardSpotsPath;
    /// <summary>Where the watch comes running from.</summary>
    [Export] public NodePath GatePath;
    [Export] public NodePath StonePath;
    /// <summary>Seconds a silent man stands where he came out before he moves: the time to see him.</summary>
    [Export] public float PauseSeconds;
    /// <summary>Seconds the watch takes from the gate to its places.</summary>
    [Export] public float RunInSeconds;
    /// <summary>While he gives himself up, a silent man this near the stone stops, metres.</summary>
    [Export] public float WitnessMetres;
    /// <summary>Which of the watch is the sergeant.</summary>
    [Export] public int SergeantIndex;

    /// <summary>After the surrender (presentation): the steps back of the silent, m/s and metres; the sergeant's pace and how near he comes.</summary>
    private const float BackSpeed = 1.3f, BackMetres = 3f, SergeantSpeed = 1.8f, SergeantNear = 0.95f;

    private readonly List<Swordsman> _silent = new();
    private readonly List<Swordsman> _watch = new();
    private readonly List<Vector3> _starts = new();
    private readonly List<Vector3> _back = new();
    private MeleeRing _ring;
    private Node3D _stone;
    private Node3D _spots;
    private float _pause = -1f, _runIn = -1f;
    private bool _witnessed;
    private Node3D _kneeling;

    /// <summary>One of the watch was struck: from now on all five fight. Once.</summary>
    public event Action WatchProvoked;
    /// <summary>The five are in their places. Once.</summary>
    public event Action WatchInPlace;

    public IReadOnlyList<Swordsman> Silent => _silent;
    public IReadOnlyList<Swordsman> Watch => _watch;
    public bool Provoked { get; private set; }

    public override void _Ready()
    {
        _ring = GetNode<MeleeRing>(RingPath);
        _stone = GetNode<Node3D>(StonePath);
        _spots = GetNode<Node3D>(GuardSpotsPath);
        SetPhysicsProcess(false);
    }

    /// <summary>The three come out of the dark.</summary>
    public void SendSilent()
    {
        if (_silent.Count > 0) return;
        foreach (Node spot in GetNode(SilentSpotsPath).GetChildren())
            if (spot is Marker3D marker) _silent.Add(Make(SilentScene, $"Silent{_silent.Count + 1}", marker.GlobalPosition, marker.GlobalRotation));
        _pause = PauseSeconds;
        SetPhysicsProcess(true);
    }

    /// <summary>The five run in from the gate.</summary>
    public void SendWatch()
    {
        if (_watch.Count > 0) return;
        Vector3 gate = GetNode<Node3D>(GatePath).GlobalPosition;
        for (int i = 0; i < _spots.GetChildCount(); i++)
        {
            // Two abreast in the gate, so that nobody starts inside another.
            Vector3 from = gate + new Vector3((i % 3 - 1) * 0.95f, 0f, (i / 3) * -0.95f);
            Swordsman man = Make(WatchScene, $"Watch{i + 1}", from, Vector3.Zero);
            man.Provoked += OnProvoked;
            _watch.Add(man);
            _starts.Add(from);
        }
        _runIn = 0f;
        SetPhysicsProcess(true);
    }

    private Swordsman Make(PackedScene scene, string name, Vector3 at, Vector3 rotation)
    {
        var man = scene.Instantiate<Swordsman>();
        man.Name = name;
        man.Ring = _ring;
        man.Waiting = true;
        AddChild(man);
        man.GlobalPosition = at;
        man.GlobalRotation = rotation;
        man.ResetPhysicsInterpolation();
        return man;
    }

    public override void _ExitTree()
    {
        foreach (Swordsman man in _watch) man.Provoked -= OnProvoked;
    }

    private void OnProvoked(Swordsman man)
    {
        if (Provoked) return;
        Provoked = true;
        foreach (Swordsman other in _watch) other.Wake();
        WatchProvoked?.Invoke();
    }

    /// <summary>
    /// He is leaving the staff in the light (true) or has let go (false): in the
    /// first case the silent men near the stone stop, in the second they come on.
    /// </summary>
    public void Witness(bool yielding)
    {
        if (_witnessed && !yielding && _pause <= 0f)
            foreach (Swordsman man in _silent) man.Wake();
        _witnessed = yielding;
    }

    /// <summary>He kneels: the silent go back to the dark, the sergeant comes.</summary>
    public void Close(Node3D kneeling)
    {
        _kneeling = kneeling;
        foreach (Swordsman man in _silent)
        {
            man.StandOff();
            Vector3 away = man.GlobalPosition - _stone.GlobalPosition;
            away.Y = 0f;
            _back.Add(man.GlobalPosition + away.Normalized() * BackMetres);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_pause > 0f && (_pause -= dt) <= 0f)
            foreach (Swordsman man in _silent) man.Wake();
        if (_runIn >= 0f) RunIn(dt);
        if (_kneeling != null) End(dt);
        else if (_witnessed)
            foreach (Swordsman man in _silent)
                if (!man.Waiting && RiverRules.InTheCircle(Flat(man.GlobalPosition - _stone.GlobalPosition), WitnessMetres)) man.StandOff();
    }

    private void RunIn(float dt)
    {
        _runIn += dt;
        float share = Mathf.Clamp(_runIn / RunInSeconds, 0f, 1f);
        for (int i = 0; i < _watch.Count; i++)
        {
            var spot = _spots.GetChild<Node3D>(i);
            // Struck on the way in, he fights where he is.
            if (!_watch[i].Waiting) continue;
            Place(_watch[i], _starts[i].Lerp(spot.GlobalPosition, share), share < 1f ? Yaw(spot.GlobalPosition - _starts[i]) : spot.GlobalRotation.Y);
        }
        if (share < 1f) return;
        _runIn = -1f;
        WatchInPlace?.Invoke();
    }

    private void End(float dt)
    {
        for (int i = 0; i < _silent.Count; i++)
        {
            if (!_silent[i].Standing || _silent[i].Now == Swordsman.Mood.Raising) continue;
            Vector3 at = _silent[i].GlobalPosition;
            Vector3 next = at.MoveToward(_back[i], BackSpeed * dt);
            if (_ring.Clear(at, _back[i])) Place(_silent[i], next, Yaw(_kneeling.GlobalPosition - at));
        }
        Swordsman sergeant = SergeantIndex < _watch.Count ? _watch[SergeantIndex] : null;
        if (sergeant is not { Standing: true }) return;
        Vector3 to = _kneeling.GlobalPosition - sergeant.GlobalPosition;
        to.Y = 0f;
        // Round the stone, not through it.
        Vector3 off = sergeant.GlobalPosition - _stone.GlobalPosition;
        off.Y = 0f;
        Vector3 way = to.Normalized();
        if (off.Length() < 1f) way = (way + off.Normalized().Rotated(Vector3.Up, Mathf.Pi / 2f)).Normalized();
        if (to.Length() > SergeantNear) Place(sergeant, sergeant.GlobalPosition + way * SergeantSpeed * dt, Yaw(to));
    }

    private static void Place(Swordsman man, Vector3 at, float yaw)
    {
        man.GlobalPosition = at with { Y = man.GlobalPosition.Y };
        man.Rotation = new Vector3(0f, Mathf.LerpAngle(man.Rotation.Y, yaw, 0.25f), 0f);
    }

    private static float Yaw(Vector3 way) => Mathf.Atan2(-way.X, -way.Z);

    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
}

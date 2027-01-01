using System;
using System.Collections.Generic;
using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The flood of a channel (M2.16, Design n. 9 §4; revision 4 §4): let go
/// (<see cref="Release"/>), nothing for <see cref="SilentSeconds"/>; then it rumbles and the water
/// climbs for <see cref="RumbleSeconds"/>; then the front comes down the written path
/// <see cref="WayPath"/> at <see cref="FrontSpeed"/>, and wherever it has come the surge lasts
/// <see cref="SurgeSeconds"/>. It runs only in the boxes of <see cref="ExtentPath"/>: whoever stands higher than they are is dry.
///
/// Whoever is in the surge and holds on to nothing (<see cref="Holding"/>) is taken
/// (<see cref="Took"/>): the level says what becomes of him. It knows no player: the level hands it the man
/// (<see cref="Watch"/>) and draws the water at <see cref="HeightAt"/>. A second release
/// while it runs follows the first. No randomness, no allocation per step; the numbers are in the scene (G4).
/// </summary>
[GlobalClass]
public partial class FloodWave : Node3D
{
    /// <summary>The way of the water, from where it comes (a <see cref="PointSetNode"/>).</summary>
    [Export] public NodePath WayPath;
    /// <summary>Where it runs, box by box: the <see cref="CollisionShape3D"/> children of this node.</summary>
    [Export] public NodePath ExtentPath;
    /// <summary>Seconds of silence after it is let go, before the rumble (revision 3).</summary>
    [Export] public float SilentSeconds;
    /// <summary>Seconds of rumble and rising water before the front sets out.</summary>
    [Export] public float RumbleSeconds;
    /// <summary>How fast the front comes down the way, m/s.</summary>
    [Export] public float FrontSpeed;
    /// <summary>Seconds of the surge, wherever it has come.</summary>
    [Export] public float SurgeSeconds;
    /// <summary>Seconds the water takes to fall after it (presentation).</summary>
    [Export] public float EbbSeconds;

    /// <summary>The silence is over: it can be heard.</summary>
    public event Action Rumbled;
    /// <summary>The front sets out.</summary>
    public event Action Surged;
    /// <summary>The last of it has passed: the water falls.</summary>
    public event Action Ebbed;
    /// <summary>It has taken the man, going that way (unit length); once for each release.</summary>
    public event Action<Vector3> Took;

    /// <summary>He holds on to something: the level says so.</summary>
    public bool Holding { get; set; }
    /// <summary>Whether there is water of it anywhere, the last of the ebb too.</summary>
    public bool Wet => _way != null && _clock > 0f && _clock < RumbleSeconds + Travel + SurgeSeconds + EbbSeconds;
    /// <summary>Whether it is let go and not over.</summary>
    public bool Running { get; private set; }

    /// <summary>The water climbs to this share of its height before the surge (presentation).</summary>
    private const float Brim = 0.3f;

    private readonly List<(Transform3D In, Vector3 Half)> _extent = new();
    private WrittenRoute _way;
    private Node3D _body;
    private float _clock;
    private bool _took;
    private int _waiting;

    /// <summary>Seconds the front needs from one end of the way to the other.</summary>
    private float Travel => _way.Length / FrontSpeed;
    /// <summary>Seconds from the release until the last of the surge has passed.</summary>
    public float Whole => SilentSeconds + RumbleSeconds + Travel + SurgeSeconds;

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        if (GetNodeOrNull<PointSetNode>(WayPath) is not { } way || GetNodeOrNull(ExtentPath) is not { } extent || !(FrontSpeed > 0f))
        {
            GD.PushError($"FloodWave {Name}: WayPath, ExtentPath and FrontSpeed are needed.");
            return;
        }
        _way = new WrittenRoute(way.Points);
        foreach (Node child in extent.GetChildren())
            if (child is CollisionShape3D { Shape: BoxShape3D box } shape) _extent.Add((shape.GlobalTransform.AffineInverse(), box.Size / 2f));
    }

    /// <summary>The man it can take.</summary>
    public void Watch(Node3D body) => _body = body;

    /// <summary>Lets the water go; while it runs, once more after it.</summary>
    public void Release()
    {
        if (_way == null) return;
        if (Running) _waiting++;
        else Begin();
    }

    private void Begin()
    {
        Running = true;
        _clock = -SilentSeconds;
        _took = false;
        SetPhysicsProcess(true);
        if (SilentSeconds <= 0f) Rumbled?.Invoke();
    }

    /// <summary>The attempt is over: it touches nobody any more, the water stays as it is.</summary>
    public void Stop()
    {
        Running = false;
        _waiting = 0;
        SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        bool before = _clock < RumbleSeconds, silent = _clock < 0f;
        _clock += (float)delta;
        if (silent && _clock >= 0f) Rumbled?.Invoke();
        if (Running && before && _clock >= RumbleSeconds) Surged?.Invoke();
        if (Running && !_took && !Holding && _body != null && Takes(_body.GlobalPosition))
        {
            _took = true;
            _way.At(_way.Nearest(_body.GlobalPosition, out _), out Vector3 along);
            Took?.Invoke(along);
        }
        float last = RumbleSeconds + Travel + SurgeSeconds;
        if (Running && _clock >= last)
        {
            Running = false;
            Ebbed?.Invoke();
            if (_waiting > 0)
            {
                _waiting--;
                Begin();
                return;
            }
        }
        if (!Running && _clock >= last + EbbSeconds) SetPhysicsProcess(false);
    }

    /// <summary>Whether the surge is at a point now, and takes whoever holds on to nothing there.</summary>
    public bool Takes(Vector3 point) => Running && Runs(point) && CanalRules.Surges(ClockAt(point), RumbleSeconds, SurgeSeconds);

    /// <summary>Whether the water has begun to rise at a point: a man wades, a rat swims.</summary>
    public bool Rises(Vector3 point) => Running && _clock > 0f && Runs(point);

    /// <summary>How high the water stands at a point, 0..1 (presentation).</summary>
    public float HeightAt(Vector3 point) => _way == null ? 0f : CanalRules.Height(ClockAt(point), _clock, RumbleSeconds, SurgeSeconds, EbbSeconds, Brim);

    /// <summary>Seconds since the rumble began (presentation: <c>flood.gdshader</c>).</summary>
    public float Clock => _clock;
    /// <summary>How late the front is at a point, seconds, and which way it goes there.</summary>
    public float LateAt(Vector3 point, out Vector3 way)
    {
        float along = _way.Nearest(point, out _);
        _way.At(along, out way);
        return along / FrontSpeed;
    }

    /// <summary>The clock of the water at a point: behind the front by the time it takes to come there.</summary>
    private float ClockAt(Vector3 point) => _clock - _way.Nearest(point, out _) / FrontSpeed;

    /// <summary>Whether the water runs at a point; above the boxes one is dry (a step).</summary>
    public bool Runs(Vector3 point)
    {
        foreach ((Transform3D toBox, Vector3 half) in _extent)
        {
            Vector3 at = toBox * point;
            if (Mathf.Abs(at.X) <= half.X + 0.01f && Mathf.Abs(at.Z) <= half.Z + 0.01f && at.Y <= half.Y) return true;
        }
        return false;
    }
}

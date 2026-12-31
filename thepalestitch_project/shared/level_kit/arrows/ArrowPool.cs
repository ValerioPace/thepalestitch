using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using Num = System.Numerics.Vector3;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The arrows of a scene (M2.14, CR-064, CR-059): a fixed set made with the
/// scene and used again in turn, a free one first, then the one stuck for
/// longest; an arrow in flight is never taken, and with every arrow in flight
/// <see cref="Loose"/> says no. Nothing is made or freed during the game.
///
/// An arrow is a formula (<see cref="ArrowRules"/>), not a physics body: in
/// each physics step (G8) it goes from where it was to where it is; the first
/// of the two it meets on that stretch counts, a body of the world, where it
/// stays stuck, or the <see cref="Target"/>, whom it wounds. The mark on the
/// ground shows where it is going for the whole flight.
/// Place it after the player in the scene, so it meets him where he is now.
/// </summary>
[GlobalClass]
public partial class ArrowPool : Node3D
{
    /// <summary>The numbers: <c>arrow.tres</c>.</summary>
    [Export] public ArrowDef Arrow { get; set; }
    /// <summary>What an arrow looks like, its point at the origin and flying towards −Z; a <c>Trail</c> child shows only in flight.</summary>
    [Export] public PackedScene ArrowVisual { get; set; }
    /// <summary>The mark on the ground.</summary>
    [Export] public PackedScene MarkVisual { get; set; }
    /// <summary>Arrows in the set.</summary>
    [Export] public int Size { get; set; }

    /// <summary>Whom the arrows may strike; null = nobody.</summary>
    public IArrowTarget Target { get; set; }

    /// <summary>× the health an arrow takes, from the difficulty.</summary>
    public float DamageScale { get; set; } = 1f;

    /// <summary>An arrow left: its place in the set.</summary>
    public event Action<int> Loosed;

    /// <summary>An arrow ended its flight: its place in the set, and whether it struck the target.</summary>
    public event Action<int, bool> Ended;

    /// <summary>Longest an arrow may fly before it is given up, in multiples of its time of flight: over the edge of the scene there is nothing to meet.</summary>
    private const float LostAfter = 4f;
    /// <summary>The mark lies this much over the ground, metres: no z-fighting.</summary>
    private const float MarkLift = 0.03f;
    /// <summary>How far below the aim the ground is looked for, metres.</summary>
    private const float GroundSearch = 3f;
    /// <summary>Seconds a stuck arrow takes to fade at the end of its time (presentation).</summary>
    private const float FadeSeconds = 0.6f;

    private struct Flight
    {
        public Vector3 From, Launch, Now, Aim;
        public float Clock, Seconds;
        public bool Strikes;
    }

    private Flight[] _flights = Array.Empty<Flight>();
    private long[] _state = Array.Empty<long>();
    private Node3D[] _arrows = Array.Empty<Node3D>();
    private Node3D[] _trails = Array.Empty<Node3D>();
    private Node3D[] _marks = Array.Empty<Node3D>();
    private float[] _stuckFor = Array.Empty<float>();
    private GeometryInstance3D[][] _looks = Array.Empty<GeometryInstance3D[]>();
    private RayCast3D _ray;
    private Num _gravity;
    private long _stuck;
    private int _flying;

    /// <summary>Arrows in the air now.</summary>
    public int Flying => _flying;

    /// <summary>Arrows loosed since the scene started, and those refused because every arrow was in flight.</summary>
    public int LoosedCount { get; private set; }
    public int RefusedCount { get; private set; }

    /// <summary>Place in the set of the last arrow loosed; −1 = none yet.</summary>
    public int LastLoosed { get; private set; } = -1;

    /// <summary>State of an arrow for the scenarios: aim, start, launch velocity, position now, seconds of flight.</summary>
    public Vector3 AimOf(int i) => _flights[i].Aim;
    public Vector3 FromOf(int i) => _flights[i].From;
    public Vector3 LaunchOf(int i) => _flights[i].Launch;
    public Vector3 PositionOf(int i) => _flights[i].Now;
    public float ClockOf(int i) => _flights[i].Clock;
    public bool InFlight(int i) => _state[i] == ArrowRules.Flying;
    public bool MarkShown(int i) => _marks[i].Visible;
    public Vector3 MarkPosition(int i) => _marks[i].GlobalPosition;
    public bool ArrowShown(int i) => _arrows[i].Visible;

    public override void _Ready()
    {
        if (Arrow == null || ArrowVisual == null || MarkVisual == null || Size < 1)
        {
            GD.PushError($"ArrowPool {Name}: Arrow, ArrowVisual, MarkVisual and Size are needed.");
            SetPhysicsProcess(false);
            return;
        }
        _gravity = new Num(0f, -(float)ProjectSettings.GetSetting("physics/3d/default_gravity"), 0f);
        _flights = new Flight[Size];
        _state = new long[Size];
        _arrows = new Node3D[Size];
        _trails = new Node3D[Size];
        _marks = new Node3D[Size];
        _stuckFor = new float[Size];
        _looks = new GeometryInstance3D[Size][];
        for (int i = 0; i < Size; i++)
        {
            _arrows[i] = Make(ArrowVisual, $"Arrow{i}");
            _trails[i] = _arrows[i].GetNodeOrNull<Node3D>("Trail");
            _marks[i] = Make(MarkVisual, $"Mark{i}");
            _state[i] = ArrowRules.Free;
            _looks[i] = Looks(_arrows[i]);
        }
        _ray = new RayCast3D
        {
            Name = "Ray", Enabled = false, TopLevel = true,
            CollisionMask = PhysicsLayers.OccluderMask, HitFromInside = false,
        };
        AddChild(_ray);
        SetPhysicsProcess(false);
    }

    private static GeometryInstance3D[] Looks(Node3D arrow)
    {
        var looks = new System.Collections.Generic.List<GeometryInstance3D>();
        foreach (Node child in arrow.GetChildren())
            if (child is GeometryInstance3D look && child.Name != "Trail") looks.Add(look);
        return looks.ToArray();
    }

    private Node3D Make(PackedScene scene, string name)
    {
        var node = scene.Instantiate<Node3D>();
        node.Name = name;
        node.TopLevel = true;
        node.Visible = false;
        AddChild(node);
        return node;
    }

    /// <summary>
    /// Looses an arrow from <paramref name="from"/> that would reach
    /// <paramref name="aim"/> in <paramref name="flight"/> seconds. False, and
    /// nothing happens, if every arrow of the set is in flight. Call it in the physics step.
    /// </summary>
    public bool Loose(Vector3 from, Vector3 aim, float flight)
    {
        int i = ArrowRules.Next(_state);
        if (i < 0)
        {
            RefusedCount++;
            return false;
        }
        // Every field is written: an arrow used again is as a new one.
        _flights[i] = new Flight
        {
            From = from, Now = from, Aim = aim, Clock = 0f, Seconds = flight, Strikes = Target != null,
            Launch = ToGodot(ArrowRules.Launch(ToNum(from), ToNum(aim), _gravity, flight)),
        };
        _state[i] = ArrowRules.Flying;
        _flying++;
        LastLoosed = i;
        LoosedCount++;
        Fade(i, 0f);
        Show(i, _flights[i].Launch, inFlight: true);
        _arrows[i].ResetPhysicsInterpolation();
        PlaceMark(i, aim);
        SetPhysicsProcess(true);
        Loosed?.Invoke(i);
        return true;
    }

    /// <summary>Height of the target's chest once he is at a point: over the ground there, or as now where there is none (a gap).</summary>
    public float ChestOver(Vector3 aim)
    {
        if (Target == null) return aim.Y;
        float chest = Target.Chest.Y - Target.Feet.Y;
        return Meet(aim + Vector3.Up * chest, aim + Vector3.Down * GroundSearch) ? _ray.GetCollisionPoint().Y + chest : aim.Y;
    }

    /// <summary>The mark lies on the ground under the aim; over a gap, at the height of the feet of whoever would be there.</summary>
    private void PlaceMark(int i, Vector3 aim)
    {
        float chest = Target != null ? Target.Chest.Y - Target.Feet.Y : 0f;
        // An aim on the ground itself (M2.15, the lanes) is met only from above.
        Vector3 at = Meet(aim, aim + Vector3.Down * GroundSearch) || Meet(aim + Vector3.Up * chest, aim + Vector3.Down * GroundSearch) ? _ray.GetCollisionPoint() : aim + Vector3.Down * chest;
        _marks[i].GlobalPosition = at + Vector3.Up * MarkLift;
        _marks[i].Visible = true;
        _marks[i].ResetPhysicsInterpolation();
    }

    /// <summary>Whether something of the world stands between two points; then the ray holds where. No query is built (G9).</summary>
    private bool Meet(Vector3 from, Vector3 to)
    {
        _ray.GlobalPosition = from;
        _ray.TargetPosition = to - from;
        _ray.ForceRaycastUpdate();
        return _ray.IsColliding();
    }

    public override void _PhysicsProcess(double delta)
    {
        bool stuck = false;
        for (int i = 0; i < _state.Length; i++)
        {
            if (_state[i] == ArrowRules.Flying)
            {
                Step(i, (float)delta);
                stuck |= _state[i] != ArrowRules.Flying && _arrows[i].Visible;
            }
            else if (_arrows[i].Visible) stuck |= Linger(i, (float)delta);
        }
        if (_flying == 0 && !stuck) SetPhysicsProcess(false);
    }

    /// <summary>A stuck arrow stays for a while, then fades. Only its look goes: which arrow is used next does not change.</summary>
    private bool Linger(int i, float dt)
    {
        _stuckFor[i] += dt;
        float left = Arrow.StuckSeconds - _stuckFor[i];
        if (left <= 0f)
        {
            _arrows[i].Visible = false;
            return false;
        }
        if (left < FadeSeconds) Fade(i, 1f - left / FadeSeconds);
        return true;
    }

    private void Fade(int i, float share)
    {
        foreach (GeometryInstance3D look in _looks[i]) look.Transparency = share;
    }

    private void Step(int i, float dt)
    {
        ref Flight f = ref _flights[i];
        Vector3 before = f.Now;
        f.Clock += dt;
        Num launch = ToNum(f.Launch);
        Vector3 now = ToGodot(ArrowRules.At(ToNum(f.From), launch, _gravity, f.Clock));
        Vector3 heading = ToGodot(ArrowRules.VelocityAt(launch, _gravity, f.Clock));

        bool wall = Meet(before, now);
        Vector3 end = wall ? _ray.GetCollisionPoint() : now;
        if (f.Strikes && Target != null &&
            ArrowRules.Distance(ToNum(before), ToNum(end), ToNum(Target.Feet), ToNum(Target.Crown), out _) <= Arrow.HitRadius)
        {
            f.Now = end;
            End(i, ArrowRules.Free, heading, struck: true);
            Target.Wound(Arrow.Damage * DamageScale, Arrow.StaggerSeconds);
            return;
        }
        f.Now = end;
        if (wall) End(i, ++_stuck, heading, struck: false);
        else if (f.Clock > f.Seconds * LostAfter) End(i, ArrowRules.Free, heading, struck: false);
        else Show(i, heading, inFlight: true);
    }

    private void End(int i, long state, Vector3 heading, bool struck)
    {
        _state[i] = state;
        _stuckFor[i] = 0f;
        _flying--;
        _marks[i].Visible = false;
        Show(i, heading, inFlight: false);
        if (state == ArrowRules.Free) _arrows[i].Visible = false;
        Ended?.Invoke(i, struck);
    }

    private void Show(int i, Vector3 heading, bool inFlight)
    {
        Node3D arrow = _arrows[i];
        Vector3 up = Mathf.Abs(heading.Normalized().Y) > 0.99f ? Vector3.Right : Vector3.Up;
        arrow.GlobalTransform = new Transform3D(Basis.LookingAt(heading, up), _flights[i].Now);
        if (!arrow.Visible) arrow.Visible = true;
        if (_trails[i] is { } trail && trail.Visible != inFlight) trail.Visible = inFlight;
    }

    private static Num ToNum(Vector3 v) => new(v.X, v.Y, v.Z);
    private static Vector3 ToGodot(Num v) => new(v.X, v.Y, v.Z);
}

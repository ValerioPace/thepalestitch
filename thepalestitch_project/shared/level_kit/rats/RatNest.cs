using System;
using Godot;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A nest of rats (M2.20, CR-070). It makes its rats with the scene, one at
/// each <see cref="Marker3D"/> of <see cref="PlacesPath"/> (or among its own
/// children), or <see cref="Count"/> of them around itself with no markers.
/// They wake one by one as the man comes near; <see cref="Wake"/> wakes them
/// all at once (a bell). Farther than the leash from the nest they give up.
///
/// The level has nothing to wire but <see cref="RingPath"/>. A drain never has
/// more than eight rats (Design n. 9 §1).
/// </summary>
[GlobalClass]
public partial class RatNest : Node3D
{
    /// <summary>The fight the rats belong to.</summary>
    [Export] public NodePath RingPath;
    /// <summary>The numbers of its rats: <c>rat.tres</c>.</summary>
    [Export] public RatDef Def { get; set; }
    /// <summary>The rat: <c>Rat.tscn</c>.</summary>
    [Export] public PackedScene RatScene { get; set; }
    /// <summary>Node whose <see cref="Marker3D"/> children are where they sleep; empty = the nest itself.</summary>
    [Export] public NodePath PlacesPath;
    /// <summary>Rats, when there are no markers.</summary>
    [Export] public int Count { get; set; }

    /// <summary>The round they walk, all together (M2.16, revision 4): a closed path of <see cref="Marker3D"/>; empty = they sleep.</summary>
    [Export] public NodePath RoundPath;
    /// <summary>How fast they walk it, m/s; how long they stop to sniff at every corner, seconds; how far one is behind the other, metres.</summary>
    [Export] public float RoundSpeed;
    [Export] public float SniffSeconds;
    [Export] public float Spacing;

    /// <summary>Whether they are stopped at a corner, sniffing.</summary>
    public bool Sniffing => _sniff > 0f;
    /// <summary>Metres the first of them has walked along the round.</summary>
    public float Walked { get; private set; }
    /// <summary>Raised when the first of them reaches a corner of the round, with its number in the path.</summary>
    public event Action<int> AtCorner;

    private WrittenRoute _round;
    private float[] _corners = Array.Empty<float>();
    private float _sniff;
    private float _hush, _since;
    private HearingProbe _ears;

    /// <summary>Whether they walk a round.</summary>
    public bool HasRound => _round != null;
    /// <summary>Whether they have gone still, all at once (the ear of the player: silence is the alarm).</summary>
    public bool Hushed => _hush > 0f;
    /// <summary>The newest crumb of the trail when one of them last saw or heard him.</summary>
    public int LastCrumb { get; private set; } = -1;
    /// <summary>The same, when one of them last saw him: his corners are counted from there.</summary>
    private int _seenAt = -1;
    /// <summary>They go still; then, with a shriek, they come (sounds, scenarios).</summary>
    public event Action WentStill;
    public event Action Shrieked;

    private MeleeRing _ring;

    /// <summary>With no markers they sleep on a ring this wide, metres.</summary>
    private const float Spread = 0.55f;

    /// <summary>Its rats.</summary>
    public Rat[] Rats { get; private set; } = Array.Empty<Rat>();

    /// <summary>How many still stand.</summary>
    public int Left
    {
        get
        {
            int left = 0;
            foreach (Rat rat in Rats)
                if (rat.Standing) left++;
            return left;
        }
    }

    public override void _Ready()
    {
        if (Def == null || RatScene == null || GetNodeOrNull<MeleeRing>(RingPath) is not { } ring)
        {
            GD.PushError($"RatNest {Name}: RingPath, Def and RatScene are needed.");
            return;
        }
        if (RoundPath is { IsEmpty: false } && GetNodeOrNull<PointSetNode>(RoundPath) is { } round)
        {
            Vector3[] points = round.Points;
            _round = new WrittenRoute(points, closed: true);
            _corners = new float[points.Length];
            for (int i = 1; i < points.Length; i++) _corners[i] = _corners[i - 1] + new Vector2(points[i].X - points[i - 1].X, points[i].Z - points[i - 1].Z).Length();
        }
        _ring = ring;
        if (Def.HearScale > 0f)
        {
            _ears = new HearingProbe();
            NoiseBus.Emitted += OnNoise;
        }
        SetPhysicsProcess(_round != null || Def.HearScale > 0f);
        Node places = PlacesPath is { IsEmpty: false } ? GetNodeOrNull(PlacesPath) : this;
        var beds = new System.Collections.Generic.List<Vector3>();
        if (places != null)
            foreach (Node child in places.GetChildren())
                if (child is Marker3D bed) beds.Add(bed.GlobalPosition);
        if (beds.Count == 0)
            for (int i = 0; i < Count; i++)
                beds.Add(GlobalPosition + (Count == 1 ? Vector3.Zero : Vector3.Forward.Rotated(Vector3.Up, Mathf.Tau * i / Count) * Spread));

        Rats = new Rat[beds.Count];
        for (int i = 0; i < Rats.Length; i++)
        {
            var rat = RatScene.Instantiate<Rat>();
            rat.Name = $"Rat{i}";
            rat.Ring = ring;
            rat.Def = Def;
            rat.Nest = GlobalPosition;
            rat.Home = this;
            rat.Number = i;
            rat.TopLevel = true;
            // Before it enters the tree: its bed is where it is when it is ready.
            rat.Position = beds[i];
            AddChild(rat);
            Rats[i] = rat;
        }
    }

    public override void _ExitTree()
    {
        if (_ears != null) NoiseBus.Emitted -= OnNoise;
    }

    /// <summary>One pair of ears for all: the nearest that stands.</summary>
    private void OnNoise(NoiseEvent noise)
    {
        if (!_ring.Live) return;
        Rat near = null;
        foreach (Rat rat in Rats)
            if (rat.Standing && (near == null || rat.GlobalPosition.DistanceSquaredTo(noise.Origin) < near.GlobalPosition.DistanceSquaredTo(noise.Origin))) near = rat;
        if (near == null) return;
        float far = near.GlobalPosition.DistanceTo(noise.Origin);
        if (!RatRules.Hears(far, noise.Radius, Def.HearScale)) return;   // walls only take away
        float reaches = NoiseBus.AudibleRadius(GetWorld3D().DirectSpaceState, noise, near.GlobalPosition + Vector3.Up * 0.3f, _ears);
        if (RatRules.Hears(far, reaches, Def.HearScale)) Notice();
    }

    /// <summary>One of them has seen, touched or heard him: still and silent for a moment, all of them, then they come.</summary>
    public void Notice()
    {
        Sensed();
        if (_hush > 0f) return;
        bool idle = false;
        foreach (Rat rat in Rats) idle |= rat.Now is Rat.Mood.Asleep or Rat.Mood.Roaming or Rat.Mood.Searching or Rat.Mood.GoingHome or Rat.Mood.Fleeing;
        if (!idle) return;
        foreach (Rat rat in Rats) rat.Hush();
        _hush = Def.HushSeconds;
        WentStill?.Invoke();
    }

    /// <summary>He was seen or heard just now.</summary>
    public void Sensed(bool seen = false)
    {
        if (seen || _seenAt < 0) _seenAt = _ring.Newest;
        _since = 0f;
        LastCrumb = _ring.Newest;
    }

    /// <summary>Corners he has turned since one of them last saw him.</summary>
    public int Corners => _ring.CornersFrom(_seenAt);

    /// <summary>Whether they have lost him.</summary>
    public bool HasLost => _since >= Def.LostSeconds && RatRules.Lost(Corners, _since, Def.LostCorners, Def.LostSeconds);

    /// <summary>A point of the round a little ahead of a place on it.</summary>
    public Vector3 AheadOnRound(Vector3 place)
    {
        float at = _round.Nearest(place, out _) + 0.8f;
        return _round.At(at > _round.Length ? at - _round.Length : at, out _);
    }

    /// <summary>The next step along the round, the short way, from a place to whoever stands on it; false if he is not on it.</summary>
    public bool TowardsOnRound(Vector3 place, Vector3 him, out Vector3 next)
    {
        const float wide = 1.2f, step = 0.8f;
        float to = _round.Nearest(him, out _);
        Vector3 off = _round.At(to, out _) - him;
        next = place;
        if (off.X * off.X + off.Z * off.Z > wide * wide) return false;
        float at = _round.Nearest(place, out _), ahead = Mathf.PosMod(to - at, _round.Length);
        if (Mathf.Min(ahead, _round.Length - ahead) < step) return false;
        next = _round.At(Mathf.PosMod(at + (ahead <= _round.Length / 2f ? step : -step), _round.Length), out _);
        return true;
    }

    /// <summary>The place in the round of the rat <paramref name="number"/>, now.</summary>
    public Vector3 PlaceInRound(int number)
    {
        float at = Walked - number * Spacing;
        while (at < 0f) at += _round.Length;
        return _round.At(at, out _);
    }

    /// <summary>The round goes on as long as one of them walks it.</summary>
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _since += dt;
        if (_hush > 0f)
        {
            _hush -= dt;
            if (_hush <= 0f) Wake();
            return;
        }
        if (_round == null) return;
        bool any = false;
        foreach (Rat rat in Rats) any |= rat.Now == Rat.Mood.Roaming;
        if (!any) return;
        if (_sniff > 0f)
        {
            _sniff -= dt;
            return;
        }
        float before = Walked;
        Walked += RoundSpeed * dt;
        for (int i = 0; i < _corners.Length; i++)
        {
            float corner = i == 0 ? _round.Length : _corners[i];
            if (before >= corner || Walked < corner) continue;
            Walked = i == 0 ? 0f : corner;
            _sniff = SniffSeconds;
            AtCorner?.Invoke(i);
            return;
        }
    }

    /// <summary>Puts them all in a place, in a row (the level: when nobody sees them).</summary>
    public void Gather(Vector3 place, Vector3 row)
    {
        for (int i = 0; i < Rats.Length; i++)
            if (Rats[i].Standing) Rats[i].Put(place + row * (i * Spacing));
    }

    /// <summary>Wakes them all: they come wherever he is, within the leash.</summary>
    public void Wake()
    {
        _hush = 0f;
        Sensed(seen: true);
        foreach (Rat rat in Rats) rat.Wake();
        Shrieked?.Invoke();
    }
}

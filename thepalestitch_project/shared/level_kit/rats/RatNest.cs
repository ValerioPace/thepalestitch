using System;
using Godot;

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
        SetPhysicsProcess(_round != null);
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
            rat.Home = _round != null ? this : null;
            rat.Number = i;
            rat.TopLevel = true;
            // Before it enters the tree: its bed is where it is when it is ready.
            rat.Position = beds[i];
            AddChild(rat);
            Rats[i] = rat;
        }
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
        bool any = false;
        foreach (Rat rat in Rats) any |= rat.Now == Rat.Mood.Roaming;
        if (!any) return;
        float dt = (float)delta;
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
        foreach (Rat rat in Rats) rat.Wake();
    }
}

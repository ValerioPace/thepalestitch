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
            rat.TopLevel = true;
            // Before it enters the tree: its bed is where it is when it is ready.
            rat.Position = beds[i];
            AddChild(rat);
            Rats[i] = rat;
        }
    }

    /// <summary>Wakes them all: they come wherever he is, within the leash.</summary>
    public void Wake()
    {
        foreach (Rat rat in Rats) rat.Wake();
    }
}

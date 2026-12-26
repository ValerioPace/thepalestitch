using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The tiles at the edge of a roof (M2.7, CR-050, Design n. 6): whoever stands
/// in the area drifts towards <see cref="Outward"/>, ever faster up to
/// <see cref="MaxSpeed"/>. The nearer the edge the steeper the roof (M2.14, step
/// 1c): the pull grows with the depth in the band, from
/// <see cref="InnerAcceleration"/> to <see cref="OuterAcceleration"/>
/// (<see cref="RoofRules.SlipAcceleration"/>, <see cref="RoofRules.SlipSpeed"/>).
/// Leaving the area stops the drift and a later entry starts again from 0.
/// The depth is read from the shape of the area along <see cref="Outward"/>,
/// on the flat, at the centre of the walker.
///
/// It pushes nobody itself: in every physics step it hands the velocity to the
/// <see cref="IRoofWalker"/> inside, which adds it to its own in its own step.
/// The speed is summed in <c>_PhysicsProcess</c> (G8, FIX-007), the step's
/// time added first: the first step inside already drifts a little. Give the
/// edges a lower <c>process_physics_priority</c> than the player (e.g. −1),
/// so the player moves with the drift of the current step (Guide §23.3).
/// Physics processing runs only while someone is inside; no allocation per step.
///
/// Like <see cref="TutorialTrigger"/> it sits on the interactables layer, its
/// mask is the player layer, and it is not monitorable. Where two edges overlap
/// (a corner) the last to run in the step wins; better not to overlap them.
/// The numbers (3 m/s, 1.5 to 5.5 m/s², a band of 0.8 m) are written in the scene (G4): the
/// defaults here drift nobody.
/// </summary>
[GlobalClass]
public partial class SlipEdge : Area3D
{
    /// <summary>Direction towards the outside of the roof, world axes; only its horizontal part counts, normalised. Zero = no drift.</summary>
    [Export] public Vector3 Outward = Vector3.Zero;

    /// <summary>Top speed of the drift, m/s.</summary>
    [Export] public float MaxSpeed;

    /// <summary>Pull at the inner side of the band, m/s².</summary>
    [Export] public float InnerAcceleration;

    /// <summary>Pull at the open edge, m/s².</summary>
    [Export] public float OuterAcceleration;

    private struct Inside
    {
        public Node3D Body;
        public IRoofWalker Walker;
        public float Speed;
    }

    private readonly List<Inside> _inside = new(2);
    private Vector3 _direction;
    private float _innerSide;
    private float _width;
    private Vector3 _side;
    private float _sideCentre, _sideHalf, _centreY, _halfY;

    /// <summary>The horizontal, normalised direction of the drift (zero if <see cref="Outward"/> is vertical or zero).</summary>
    public Vector3 Direction => _direction;

    /// <summary>Walkers in the area now.</summary>
    public int WalkersInside => _inside.Count;

    /// <summary>Whether a point of the plan is on this band, whatever its height within the area (M2.14: the pursuers keep off the tiles).</summary>
    public bool Covers(Vector3 point)
    {
        float depth = _direction.Dot(point) - _innerSide;
        if (depth < 0f || depth > _width) return false;
        return Mathf.Abs(_side.Dot(point) - _sideCentre) <= _sideHalf && Mathf.Abs(point.Y - _centreY) <= _halfY;
    }

    public override void _EnterTree()
    {
        CollisionLayer = PhysicsLayers.Interactables;
        CollisionMask = PhysicsLayers.Player;
        Monitoring = true;
        Monitorable = false;
        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;
    }

    public override void _Ready()
    {
        var flat = new Vector3(Outward.X, 0f, Outward.Z);
        _direction = flat.LengthSquared() > 0f ? flat.Normalized() : Vector3.Zero;
        if (_direction == Vector3.Zero)
            GD.PushError($"SlipEdge {Name}: Outward must have a horizontal direction.");
        MeasureBand();
        SetPhysicsProcess(false);
    }

    /// <summary>Where the band starts along the drift and how wide it is, from its first box (the bands do not move).</summary>
    private void MeasureBand()
    {
        foreach (Node child in GetChildren())
        {
            if (child is not CollisionShape3D { Shape: BoxShape3D box } shape) continue;
            Basis basis = shape.GlobalBasis;
            float half = 0.5f * (Mathf.Abs(_direction.Dot(basis.X)) * box.Size.X
                + Mathf.Abs(_direction.Dot(basis.Y)) * box.Size.Y
                + Mathf.Abs(_direction.Dot(basis.Z)) * box.Size.Z);
            _innerSide = _direction.Dot(shape.GlobalPosition) - half;
            _width = 2f * half;
            _side = _direction.Cross(Vector3.Up);
            _sideCentre = _side.Dot(shape.GlobalPosition);
            _sideHalf = 0.5f * (Mathf.Abs(_side.Dot(basis.X)) * box.Size.X + Mathf.Abs(_side.Dot(basis.Y)) * box.Size.Y + Mathf.Abs(_side.Dot(basis.Z)) * box.Size.Z);
            _centreY = shape.GlobalPosition.Y;
            _halfY = 0.5f * box.Size.Y;
            return;
        }
        GD.PushError($"SlipEdge {Name}: no box shape to measure the band.");
    }

    public override void _ExitTree()
    {
        BodyEntered -= OnBodyEntered;
        BodyExited -= OnBodyExited;
        // Leaving the tree with someone inside: stop the drift if the walker outlives the edge.
        foreach (Inside i in _inside)
            if (IsInstanceValid(i.Body) && i.Body.IsInsideTree()) i.Walker.SetSlip(Vector3.Zero);
        _inside.Clear();
    }

    private void OnBodyEntered(Node3D body)
    {
        if (body is not IRoofWalker walker || IndexOf(body) >= 0) return;
        _inside.Add(new Inside { Body = body, Walker = walker, Speed = 0f });
        SetPhysicsProcess(true);
    }

    private void OnBodyExited(Node3D body)
    {
        int index = IndexOf(body);
        if (index < 0) return;
        Inside left = _inside[index];
        _inside.RemoveAt(index);
        left.Walker.SetSlip(Vector3.Zero);
        if (_inside.Count == 0) SetPhysicsProcess(false);
    }

    /// <summary>The drift of this step, for every walker inside.</summary>
    public override void _PhysicsProcess(double delta)
    {
        for (int k = 0; k < _inside.Count; k++)
        {
            Inside i = _inside[k];
            float depth = _direction.Dot(i.Body.GlobalPosition) - _innerSide;
            float pull = RoofRules.SlipAcceleration(depth, _width, InnerAcceleration, OuterAcceleration);
            i.Speed = RoofRules.SlipSpeed(i.Speed, pull, MaxSpeed, (float)delta);
            _inside[k] = i;
            i.Walker.SetSlip(_direction * i.Speed);
        }
    }

    private int IndexOf(Node3D body)
    {
        for (int k = 0; k < _inside.Count; k++)
            if (_inside[k].Body == body) return k;
        return -1;
    }
}

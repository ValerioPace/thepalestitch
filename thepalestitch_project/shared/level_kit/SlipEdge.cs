using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The tiles at the edge of a roof (M2.7, CR-050, Design n. 6): whoever stands
/// in the area drifts towards <see cref="Outward"/>, ever faster, from 0 to
/// <see cref="MaxSpeed"/> over <see cref="RampSeconds"/> (<see cref="RoofRules.SlipSpeed"/>);
/// leaving the area stops the drift and a later entry starts the ramp again from 0.
///
/// It pushes nobody itself: in every physics step it hands the velocity to the
/// <see cref="IRoofWalker"/> inside, which adds it to its own in its own step.
/// The clock is summed in <c>_PhysicsProcess</c> (G8, FIX-007), the step's
/// time added first: the first step inside already drifts a little. Give the
/// edges a lower <c>process_physics_priority</c> than the player (e.g. −1),
/// so the player moves with the drift of the current step (Guide §23.3).
/// Physics processing runs only while someone is inside; no allocation per step.
///
/// Like <see cref="TutorialTrigger"/> it sits on the interactables layer, its
/// mask is the player layer, and it is not monitorable. Where two edges overlap
/// (a corner) the last to run in the step wins; better not to overlap them.
/// The numbers (3 m/s, 1 s, a band of 0.8 m) are written in the scene (G4): the
/// defaults here drift nobody.
/// </summary>
[GlobalClass]
public partial class SlipEdge : Area3D
{
    /// <summary>Direction towards the outside of the roof, world axes; only its horizontal part counts, normalised. Zero = no drift.</summary>
    [Export] public Vector3 Outward = Vector3.Zero;

    /// <summary>Top speed of the drift, m/s.</summary>
    [Export] public float MaxSpeed;

    /// <summary>Seconds from the entry to the top speed; 0 = the top speed at once.</summary>
    [Export] public float RampSeconds;

    private struct Inside
    {
        public Node3D Body;
        public IRoofWalker Walker;
        public double Seconds;
    }

    private readonly List<Inside> _inside = new(2);
    private Vector3 _direction;

    /// <summary>The horizontal, normalised direction of the drift (zero if <see cref="Outward"/> is vertical or zero).</summary>
    public Vector3 Direction => _direction;

    /// <summary>Walkers in the area now.</summary>
    public int WalkersInside => _inside.Count;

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
        SetPhysicsProcess(false);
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
        _inside.Add(new Inside { Body = body, Walker = walker, Seconds = 0.0 });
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
            i.Seconds += delta;
            _inside[k] = i;
            i.Walker.SetSlip(_direction * RoofRules.SlipSpeed(i.Seconds, MaxSpeed, RampSeconds));
        }
    }

    private int IndexOf(Node3D body)
    {
        for (int k = 0; k < _inside.Count; k++)
            if (_inside[k].Body == body) return k;
        return -1;
    }
}

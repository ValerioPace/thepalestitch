using System;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A plank laid between two roofs (M2.7, CR-050, Design n. 6). It holds for
/// <see cref="HoldSeconds"/> from the first contact of an <see cref="IRoofWalker"/>,
/// then gives: in that physics step it takes itself off the world layer (the
/// collider is gone for the player, the guards and every sight or sound ray)
/// and raises <see cref="Broke"/>, once. The clock runs from the first contact
/// and does not stop when the walker steps off. A negative hold is a sound
/// plank, never breaks; a hold of 0 is a rotten plank, which gives in the first
/// physics step after the contact (<see cref="RoofRules.Breaks"/>). No randomness.
///
/// The contact is seen by an <see cref="Area3D"/> child, the sensor (the first
/// <c>Area3D</c> child, or <see cref="SensorPath"/>), a thin box on top of the
/// plank: the kit recognises an <see cref="IRoofWalker"/> without knowing the
/// player (G5), and the plank needs no collision report of its own. The sensor
/// is set like <see cref="TutorialTrigger"/>: interactables layer, player mask,
/// not monitorable. The clock is summed in <c>_PhysicsProcess</c> (G8), only
/// after a contact and until the plank gives. What it looks like when broken is
/// the level's (ADR-021: the visual scene listens to <see cref="Broke"/>).
/// The number is written in the scene (G4): the default is a sound plank.
/// </summary>
[GlobalClass]
public partial class BreakablePlank : StaticBody3D
{
    /// <summary>Seconds from the first contact to the break; negative = never (sound), 0 = at once (rotten).</summary>
    [Export] public float HoldSeconds = -1f;

    /// <summary>The sensor of the contact; empty = the first <see cref="Area3D"/> child.</summary>
    [Export] public NodePath SensorPath;

    /// <summary>Raised once, in the physics step the plank gives, with the plank.</summary>
    public event Action<BreakablePlank> Broke;

    /// <summary>True once an <see cref="IRoofWalker"/> has touched the plank in this attempt.</summary>
    public bool Touched { get; private set; }

    /// <summary>True once the plank has given.</summary>
    public bool Broken { get; private set; }

    /// <summary>Seconds since the first contact, summed in the physics step.</summary>
    public double SinceContact { get; private set; }

    private Area3D _sensor;

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        _sensor = SensorPath != null && !SensorPath.IsEmpty ? GetNodeOrNull<Area3D>(SensorPath) : FirstSensor();
        if (_sensor == null)
        {
            GD.PushError($"BreakablePlank {Name}: no Area3D sensor (SensorPath or an Area3D child).");
            return;
        }
        _sensor.CollisionLayer = PhysicsLayers.Interactables;
        _sensor.CollisionMask = PhysicsLayers.Player;
        _sensor.Monitoring = RoofRules.CanBreak(HoldSeconds);
        _sensor.Monitorable = false;
        _sensor.BodyEntered += OnBodyEntered;
    }

    public override void _ExitTree()
    {
        if (_sensor != null) _sensor.BodyEntered -= OnBodyEntered;
    }

    private Area3D FirstSensor()
    {
        int n = GetChildCount();
        for (int i = 0; i < n; i++)
            if (GetChild(i) is Area3D area) return area;
        return null;
    }

    /// <summary>The first contact starts the clock; the plank gives in the physics step (signals come before it).</summary>
    private void OnBodyEntered(Node3D body)
    {
        if (Touched || Broken || body is not IRoofWalker || !RoofRules.CanBreak(HoldSeconds)) return;
        Touched = true;
        SinceContact = 0.0;
        SetPhysicsProcess(true);
    }

    public override void _PhysicsProcess(double delta)
    {
        SinceContact += delta;
        if (!RoofRules.Breaks(HoldSeconds, Touched, SinceContact)) return;
        Broken = true;
        SetPhysicsProcess(false);
        CollisionLayer = 0;
        CollisionMask = 0;
        _sensor.Monitoring = false;
        Broke?.Invoke(this);
    }
}

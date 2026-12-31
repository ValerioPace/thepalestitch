using System;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A pit of mud under rotten boards (M2.16, Design n. 9 §4): the first
/// <see cref="IRoofWalker"/> who treads on them goes through
/// (<see cref="Fell"/>), is wounded, stays stuck and climbs out on
/// <see cref="OutPath"/>, all in <see cref="StuckSeconds"/> (<see cref="Out"/>).
/// From then on the open pit is a hole nobody walks into again: the body at
/// <see cref="RimPath"/> joins the world.
///
/// It holds the man where he is after his own physics step, as
/// <see cref="SlideDescent"/> does; the level stops his legs and draws the rest.
/// Under water (<see cref="Drowned"/>) the boards hold: whoever is carried over
/// them does not fall. Runs in the physics step only while someone is in it (G8).
/// The numbers are in the scene (G4).
/// </summary>
[GlobalClass]
public partial class MudPit : Area3D
{
    /// <summary>Where he climbs out: a <see cref="Marker3D"/>, his feet.</summary>
    [Export] public NodePath OutPath;
    /// <summary>The rim that closes the open pit: a static body on no layer until then.</summary>
    [Export] public NodePath RimPath;
    /// <summary>Seconds from the fall to the way out, the climb included.</summary>
    [Export] public float StuckSeconds;
    /// <summary>Seconds of the climb, the last of them.</summary>
    [Export] public float ClimbSeconds;
    /// <summary>Health the fall takes, points.</summary>
    [Export] public float Damage;
    /// <summary>Stagger of that wound, seconds before the trade's factor.</summary>
    [Export] public float StaggerSeconds;

    /// <summary>He has gone through the boards.</summary>
    public event Action Fell;
    /// <summary>He is out, on his feet.</summary>
    public event Action Out;

    /// <summary>True once the boards have given.</summary>
    public bool Open { get; private set; }
    /// <summary>Who is in it, or null.</summary>
    public CharacterBody3D Inside { get; private set; }
    /// <summary>While true the boards hold: the flood is over them.</summary>
    public bool Drowned { get; set; }

    /// <summary>Seconds to sink to the middle of the pit (presentation of the fall).</summary>
    private const float SinkSeconds = 0.25f;

    private Vector3 _from;
    private float _clock;

    public override void _EnterTree()
    {
        CollisionLayer = PhysicsLayers.Interactables;
        CollisionMask = PhysicsLayers.Player;
        Monitoring = true;
        Monitorable = false;
        ProcessPhysicsPriority = 1;
        BodyEntered += OnBodyEntered;
    }

    public override void _ExitTree() => BodyEntered -= OnBodyEntered;

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        if (GetNodeOrNull<Node3D>(OutPath) == null || GetNodeOrNull<StaticBody3D>(RimPath) == null)
            GD.PushError($"MudPit {Name}: OutPath and RimPath are needed.");
    }

    private void OnBodyEntered(Node3D body)
    {
        if (Open || Drowned || body is not (CharacterBody3D and IRoofWalker)) return;
        Open = true;
        Inside = (CharacterBody3D)body;
        _from = Inside.GlobalPosition;
        _clock = 0f;
        SetPhysicsProcess(true);
        Fell?.Invoke();
        (Inside as IArrowTarget)?.Wound(Damage, StaggerSeconds);
    }

    /// <summary>Lets go of him where he is, without an event: the attempt is over.</summary>
    public void Stop()
    {
        Inside = null;
        SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Inside == null) { SetPhysicsProcess(false); return; }
        _clock += (float)delta;
        Vector3 middle = GlobalPosition with { Y = _from.Y };
        float climbed = CanalRules.Climbed(_clock, StuckSeconds, ClimbSeconds);
        Inside.GlobalPosition = climbed > 0f
            ? middle.Lerp(GetNode<Node3D>(OutPath).GlobalPosition with { Y = _from.Y }, climbed)
            : _from.Lerp(middle, Mathf.Min(1f, _clock / SinkSeconds));
        Inside.Velocity = Vector3.Zero;
        if (climbed < 1f) return;
        Inside = null;
        SetPhysicsProcess(false);
        GetNode<StaticBody3D>(RimPath).CollisionLayer = PhysicsLayers.World;
        Out?.Invoke();
    }
}

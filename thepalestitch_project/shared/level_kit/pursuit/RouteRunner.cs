using Godot;
using ThePaleStitch.Rules;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A man of the watch who runs round a written path in the street (M2.14,
/// Design n. 6 §5): the ones who reach whoever falls. He sees and takes nobody:
/// the fall itself ends the attempt. Moved in the physics step (G8).
/// </summary>
[GlobalClass]
public partial class RouteRunner : LanternBearer
{
    /// <summary>The path, closed: a node with <see cref="Marker3D"/> children, in order.</summary>
    [Export] public NodePath RoutePath;
    /// <summary>His speed, m/s.</summary>
    [Export] public float Speed;

    private WrittenRoute _route;
    private float _travelled;

    public override void _Ready()
    {
        base._Ready();
        if (GetNodeOrNull<PointSetNode>(RoutePath) is { } route) _route = new WrittenRoute(route.Points, closed: true);
        else GD.PushError($"RouteRunner {Name}: no RoutePath.");
        SetPhysicsProcess(_route != null);
        if (_route != null) Stand(_route.At(0f, out Vector3 heading), heading, 1f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _travelled = PursuitRules.Advance(_travelled, Speed, dt, _route.Length);
        if (_travelled >= _route.Length) _travelled = 0f;
        Stand(_route.At(_travelled, out Vector3 heading), heading, dt);
    }
}

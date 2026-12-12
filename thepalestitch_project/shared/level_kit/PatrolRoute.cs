using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The round of a guard: its <see cref="Marker3D"/> children, in tree order, are
/// the waypoints. Assign this node to <c>Watchman.PatrolPath</c>.
/// </summary>
[Tool]
[GlobalClass]
public partial class PatrolRoute : PointSetNode
{
    /// <summary>Whether the guard goes back from the last point to the first.</summary>
    [Export] public bool Loop { get; set; } = true;

    protected override bool DrawsLoop => Loop;
    protected override Color GizmoColor => new(0.95f, 0.75f, 0.2f);
}

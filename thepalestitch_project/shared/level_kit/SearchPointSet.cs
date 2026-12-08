using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The hiding places a guard checks when it searches: its <see cref="Marker3D"/>
/// children, in tree order, are the places. Assign this node to
/// <c>Watchman.SearchPath</c>.
/// </summary>
[Tool]
[GlobalClass]
public partial class SearchPointSet : PointSetNode
{
    protected override bool DrawsCrosses => true;
    protected override Color GizmoColor => new(0.3f, 0.8f, 0.95f);
}

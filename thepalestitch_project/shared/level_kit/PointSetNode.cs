using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A <see cref="Node3D"/> whose <see cref="Marker3D"/> children, in tree order,
/// are an ordered set of points. The guard reads it through its
/// <c>PatrolPath</c> / <c>SearchPath</c> exports as a plain Node3D with Marker3D
/// children: it does not know this type. In the editor it draws the points.
/// </summary>
[Tool]
public abstract partial class PointSetNode : Node3D
{
    private MeshInstance3D _gizmo;
    private ImmediateMesh _mesh;

    /// <summary>Global positions of the marker children, in tree order. Allocates: call it when the level is set up, not every tick.</summary>
    public Vector3[] Points
    {
        get
        {
            int count = 0;
            foreach (Node child in GetChildren())
            {
                if (child is Marker3D) count++;
            }
            var points = new Vector3[count];
            int i = 0;
            foreach (Node child in GetChildren())
            {
                if (child is Marker3D marker) points[i++] = marker.GlobalPosition;
            }
            return points;
        }
    }

    /// <summary>Whether the debug line joins the last point to the first.</summary>
    protected virtual bool DrawsLoop => false;

    /// <summary>Colour of the editor drawing.</summary>
    protected virtual Color GizmoColor => Colors.White;

    /// <summary>Whether to draw a cross on every point (hiding places) or a line through them (route).</summary>
    protected virtual bool DrawsCrosses => false;

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
        {
            _mesh = new ImmediateMesh();
            _gizmo = new MeshInstance3D
            {
                Mesh = _mesh,
                TopLevel = true,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    AlbedoColor = GizmoColor,
                    NoDepthTest = true,
                },
            };
            AddChild(_gizmo, false, InternalMode.Front);
            return;
        }

        SetProcess(false);
        if (PointSetRules.Validate(Points.Length) == PointSetIssue.Empty)
        {
            GD.PushError($"{GetType().Name} '{GetPath()}' has no Marker3D child: the guard would have nowhere to go.");
        }
    }

    public override void _Process(double delta)
    {
        if (!Engine.IsEditorHint() || _mesh == null) return;

        _gizmo.GlobalTransform = Transform3D.Identity;
        _mesh.ClearSurfaces();
        Vector3[] points = Points;
        if (points.Length == 0) return;

        _mesh.SurfaceBegin(Mesh.PrimitiveType.Lines);
        if (DrawsCrosses)
        {
            const float arm = 0.4f;
            foreach (Vector3 p in points)
            {
                _mesh.SurfaceAddVertex(p + new Vector3(-arm, 0f, -arm));
                _mesh.SurfaceAddVertex(p + new Vector3(arm, 0f, arm));
                _mesh.SurfaceAddVertex(p + new Vector3(-arm, 0f, arm));
                _mesh.SurfaceAddVertex(p + new Vector3(arm, 0f, -arm));
            }
        }
        else
        {
            int segments = PointSetRules.SegmentCount(points.Length, DrawsLoop);
            for (int i = 0; i < segments; i++)
            {
                _mesh.SurfaceAddVertex(points[i]);
                _mesh.SurfaceAddVertex(points[PointSetRules.NextIndex(i, points.Length, DrawsLoop)]);
            }
        }
        _mesh.SurfaceEnd();
    }
}

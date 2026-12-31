using System.Collections.Generic;
using Godot;
using ThePaleStitch.Player;

namespace ThePaleStitch.Render;

/// <summary>
/// Shows only where he is (M2.16, revision 2): a place under the ground is a
/// set of stretches between joints, each a child of this node with its look and
/// a <see cref="CsgPolygon3D"/> called <c>Floor</c>, whose plan says where it is.
/// In a stretch he sees it and its two joints; at a joint, every stretch that
/// touches it, and not where they lead. The rest fades in
/// <see cref="Seconds"/> and is not drawn: what shines there (eyes, a lantern) still shows.
///
/// The tall faces of the walls (<see cref="QuadMesh"/>, one side only) vanish
/// by themselves when the camera is behind them; one that would still stand
/// between the camera and the man fades out for as long as it does.
///
/// In a view that is not the isometric one everything is there: walls hide
/// what must be hidden. Rendering only: it reads the player's position and the
/// camera in <c>_Process</c>, touches no collider and no light (R1, R4, R5).
/// </summary>
public partial class StretchReveal : Node3D
{
    /// <summary>Name of each stretch → the names of its joints (an array); every other child is a joint.</summary>
    [Export] public Godot.Collections.Dictionary Joints { get; set; } = new();

    /// <summary>Seconds of the fade.</summary>
    [Export] public float Seconds = 0.4f;
    /// <summary>The dark beyond a corner (<c>dark_beyond.gdshader</c>): at a joint every mouth shows only its beginning, blind or not
    /// (M2.16, revision 4); null = none.</summary>
    [Export] public ShaderMaterial Veil { get; set; }
    /// <summary>How far a mouth shows, metres past the edge of the joint, and over how many more it goes dark.</summary>
    [Export] public float MouthMetres = 1.7f;
    [Export] public float MouthFade = 1f;

    /// <summary>Seconds in which a face that covers him goes, or comes back.</summary>
    private const float ClearSeconds = 0.12f;
    /// <summary>What must stay in sight of him: heights over his feet, and how wide he is, metres; and the margin round a face.</summary>
    private static readonly float[] Heights = { 0.05f, 0.9f, 1.8f };
    private const float HalfWidth = 0.4f, Margin = 0.25f;

    private sealed class Face
    {
        public GeometryInstance3D Look;
        public Transform3D ToLocal;
        public Vector3 Facing;
        public Vector2 Half;
        public float Cleared;
    }

    private sealed class Part
    {
        public string Name;
        public Node3D Node;
        public bool Joint;
        public Vector2[] Plan;
        public float Shown;
        public readonly HashSet<Part> With = new();
        public readonly List<GeometryInstance3D> Looks = new();
        public readonly List<Face> Faces = new();
    }

    /// <summary>Seconds a glimpse still lasts, and of what (<see cref="Glimpse"/>).</summary>
    private float _glimpse;
    private readonly HashSet<string> _glimpsed = new();

    private readonly List<Part> _parts = new();
    private Part _here;
    private Node3D _player;

    /// <summary>Only the part he is in, nothing of its neighbours: the end of somebody, seen from near.</summary>
    public bool Alone { get; set; }

    /// <summary>How dark it is beyond the mouths now, 0..1, and how far they show from the middle of the joint, metres (scenarios).</summary>
    public float Dark { get; private set; }
    public float MouthReach { get; private set; }

    /// <summary>Name of the part he is in (scenarios).</summary>
    public string Here => _here?.Name ?? "";

    /// <summary>How much of a part shows, 0..1 (scenarios).</summary>
    public float ShownOf(string name)
    {
        foreach (Part part in _parts)
            if (part.Name == name) return part.Shown;
        return 0f;
    }

    /// <summary>Something that happens elsewhere is seen from here for a while (revision 4: the water in the loop of the pack).</summary>
    public void Glimpse(IEnumerable<string> parts, float seconds)
    {
        _glimpsed.Clear();
        foreach (string part in parts) _glimpsed.Add(part);
        _glimpse = seconds;
    }

    /// <summary>Whether a place is in what shows now: whoever is elsewhere is in the dark.</summary>
    public bool Shows(Vector3 point)
    {
        var at = new Vector2(point.X, point.Z);
        foreach (Part part in _parts)
            if (part.Shown > 0f && Geometry2D.IsPointInPolygon(at, part.Plan)) return true;
        return false;
    }

    public override void _Ready()
    {
        var byName = new Dictionary<string, Part>();
        foreach (Node child in GetChildren())
        {
            if (child is not Node3D node) continue;
            if (node.GetNodeOrNull<CsgPolygon3D>("Floor") is not { } floor)
            {
                GD.PushError($"StretchReveal {Name}: {child.Name} has no Floor.");
                continue;
            }
            var part = new Part { Name = child.Name, Node = node, Joint = !Joints.ContainsKey(child.Name.ToString()), Plan = new Vector2[floor.Polygon.Length] };
            for (int i = 0; i < part.Plan.Length; i++)
            {
                Vector3 at = floor.GlobalTransform * new Vector3(floor.Polygon[i].X, floor.Polygon[i].Y, 0f);
                part.Plan[i] = new Vector2(at.X, at.Z);
            }
            Collect(node, part);
            _parts.Add(part);
            byName[part.Name] = part;
        }
        foreach ((Variant stretch, Variant joints) in Joints)
            foreach (string joint in joints.AsStringArray())
            {
                if (!byName.TryGetValue(stretch.AsString(), out Part a) || !byName.TryGetValue(joint, out Part b))
                {
                    GD.PushError($"StretchReveal {Name}: no {stretch} or no {joint}.");
                    continue;
                }
                a.With.Add(b);
                b.With.Add(a);
            }
        foreach (Part part in _parts) Show(part, 0f);
        if (Veil == null) return;
        // One sheet over the whole view: the shader puts it there and reads how far each point is.
        AddChild(new MeshInstance3D
        {
            Name = "Veil", TopLevel = true, Mesh = new QuadMesh { Size = Vector2.One * 2f }, MaterialOverride = Veil,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(Vector3.One * -500f, Vector3.One * 1000f),
        });
    }

    /// <summary>At a joint the mouths go dark after their beginning; in a stretch it is all there.</summary>
    private void Darken(bool isometric, float step)
    {
        if (Veil == null) return;
        bool joint = isometric && _here is { Joint: true };
        Dark = isometric ? Mathf.MoveToward(Dark, joint ? 1f : 0f, step) : 0f;
        if (joint)
        {
            Vector2 low = _here.Plan[0], high = low;
            foreach (Vector2 point in _here.Plan)
            {
                low = low.Min(point);
                high = high.Max(point);
            }
            Vector2 half = (high - low) / 2f;
            MouthReach = half.X + MouthMetres;
            Veil.SetShaderParameter("middle", low + half);
            Veil.SetShaderParameter("reach", half + Vector2.One * MouthMetres);
            Veil.SetShaderParameter("fade", MouthFade);
        }
        Veil.SetShaderParameter("strength", Dark);
    }

    private static void Collect(Node node, Part part)
    {
        if (node is MeshInstance3D { Mesh: QuadMesh quad } wall)
            part.Faces.Add(new Face { Look = wall, ToLocal = wall.GlobalTransform.AffineInverse(), Facing = wall.GlobalBasis.Z.Normalized(), Half = quad.Size / 2f });
        else if (node is GeometryInstance3D look) part.Looks.Add(look);
        foreach (Node child in node.GetChildren()) Collect(child, part);
    }

    public override void _Process(double delta)
    {
        if (_player == null || !IsInstanceValid(_player)) _player = GetTree().GetFirstNodeInGroup(PlayerController.Group) as Node3D;
        if (_player == null) return;
        Vector3 at = _player.GlobalPosition;
        Part before = _here;
        _here = Find(new Vector2(at.X, at.Z)) ?? _here;
        Camera3D camera = GetViewport()?.GetCamera3D();
        bool isometric = camera == null || camera.Projection == Camera3D.ProjectionType.Orthogonal;
        if (_glimpse > 0f) _glimpse -= (float)delta;
        // The first look, and a cut to the eyes, are whole at once.
        float step = before == null || !isometric ? 1f : (float)delta / Mathf.Max(Seconds, 0.001f);
        Darken(isometric, step);
        foreach (Part part in _parts)
        {
            float target = !isometric || part == _here || (!Alone && _here != null && _here.With.Contains(part)) || (_glimpse > 0f && _glimpsed.Contains(part.Name)) ? 1f : 0f;
            if (part.Shown != target) Show(part, Mathf.MoveToward(part.Shown, target, step));
            if (part.Shown > 0f) Clear(part, at, isometric ? camera : null, (float)delta);
        }
    }

    /// <summary>The part under a point: a joint before a stretch, and the one he is in before another.</summary>
    private Part Find(Vector2 point)
    {
        Part found = null;
        foreach (Part part in _parts)
        {
            if (!Geometry2D.IsPointInPolygon(point, part.Plan)) continue;
            if (part.Joint) return part;
            if (found == null || part == _here) found = part;
        }
        return found;
    }

    /// <summary>The faces of a part between him and the camera go; the others come back.</summary>
    private static void Clear(Part part, Vector3 feet, Camera3D camera, float dt)
    {
        foreach (Face face in part.Faces)
        {
            float target = camera != null && Covers(face, feet, camera.GlobalBasis) ? 1f : 0f;
            if (face.Cleared == target) continue;
            face.Cleared = Mathf.MoveToward(face.Cleared, target, dt / ClearSeconds);
            face.Look.Transparency = 1f - part.Shown * (1f - face.Cleared);
        }
    }

    private static bool Covers(Face face, Vector3 feet, Basis camera)
    {
        if (face.Facing.Dot(camera.Z) <= 0f) return false;   // it shows its back: it is not drawn
        Vector3 towards = face.ToLocal.Basis * camera.Z;
        if (Mathf.Abs(towards.Z) < 1e-5f) return false;
        foreach (float height in Heights)
            for (int side = -1; side <= 1; side++)
            {
                Vector3 from = face.ToLocal * (feet + Vector3.Up * height + camera.X * (side * HalfWidth));
                float t = -from.Z / towards.Z;
                if (t <= 0f) continue;
                Vector3 hit = from + towards * t;
                // Local axes are scaled with the wall: so is the margin.
                float margin = Margin * face.ToLocal.Basis.X.Length();
                if (Mathf.Abs(hit.X) <= face.Half.X + margin && Mathf.Abs(hit.Y) <= face.Half.Y + Margin) return true;
            }
        return false;
    }

    private static void Show(Part part, float shown)
    {
        part.Shown = shown;
        part.Node.Visible = shown > 0f;
        foreach (GeometryInstance3D look in part.Looks) look.Transparency = 1f - shown;
        foreach (Face face in part.Faces) face.Look.Transparency = 1f - shown * (1f - face.Cleared);
    }
}

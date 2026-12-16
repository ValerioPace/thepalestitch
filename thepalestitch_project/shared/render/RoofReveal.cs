using System.Collections.Generic;
using Godot;
using ThePaleStitch.Player;

namespace ThePaleStitch.Render;

/// <summary>
/// Roofs that lift (M2.1 step 4, D-01, Design n. 3 §3): while the player is
/// inside <see cref="Size"/> (a box centred on this node), the visual groups
/// in <see cref="Lifted"/> (upper floors, attic, roof) vanish in
/// <see cref="Seconds"/>. Meshes drawn with <c>hatch.gdshader</c> dissolve
/// through its <c>fade</c> instance parameter (stitch dots); every other mesh
/// (the grey <c>StandardMaterial3D</c> blocks of the graybox, M2.11) fades
/// through <see cref="GeometryInstance3D.Transparency"/>. The hatched ones keep
/// <c>Transparency</c> at 0: they write encoded light into the opaque buffer,
/// which alpha blending would spoil.
///
/// Facades cut low (M2.11 step 3, S1): the wall nodes in <see cref="Cut"/>
/// (the outer walls of this floor) that face the camera are cut to
/// <see cref="CutHeight"/> while the player is inside: the part of each mesh
/// above the cut fades like a lifted group, and a low copy of the part below
/// takes its place. Which walls face the camera is read every frame, so the
/// cut follows the camera's quarter turns.
///
/// The house is whole in a view that is not the isometric one (first person,
/// keyhole: a camera that is not orthographic): the first person is unchanged.
///
/// Several reveals may fade the same mesh (a first-floor wall is lifted from
/// the ground floor and cut from the first floor): each mesh takes the largest
/// fade any reveal asks of it.
///
/// Rendering only: the colliders stay, and so does their shadow. On start each
/// hidden mesh gets a shadow-only twin and stops casting itself, so the moon
/// stays out of the house as the sensor says (R1); the low copies cast none.
/// Reads the player's position and the camera in <c>_Process</c>; never
/// touches the game.
/// </summary>
public partial class RoofReveal : Node3D
{
    /// <summary>Size of the box, centred on this node, where the roof is lifted.</summary>
    [Export] public Vector3 Size = new(4f, 3f, 4f);

    /// <summary>Visual groups that vanish (for example World/MerchantHouse/Roof).</summary>
    [Export] public Godot.Collections.Array<NodePath> Lifted = new();

    /// <summary>Seconds of the dissolve (Design n. 3 §3: 0.25 s).</summary>
    [Export] public float Seconds = 0.25f;

    /// <summary>
    /// Outer wall nodes of this floor (each a module with its meshes as
    /// children, origin on the floor, thin along its local Z): those facing
    /// the camera are cut to <see cref="CutHeight"/> while the player is inside.
    /// </summary>
    [Export] public Godot.Collections.Array<NodePath> Cut = new();

    /// <summary>Height of the cut, metres above the wall node's origin (S1: 1 m).</summary>
    [Export] public float CutHeight = 1f;

    /// <summary>0 roof in place, 1 roof gone.</summary>
    public float Fade { get; private set; }

    /// <summary>Whether the player is inside the box (in the isometric view) on the last frame.</summary>
    public bool Inside { get; private set; }

    /// <summary>The meshes and CSG shapes of the lifted groups (for the scenarios).</summary>
    public IReadOnlyList<GeometryInstance3D> Faded => _faded;

    /// <summary>The cut walls (for the scenarios).</summary>
    public IReadOnlyList<Node3D> CutWalls => _walls;

    /// <summary>Whether the wall faces the camera on the last frame (for the scenarios).</summary>
    public bool Facing(Node3D wall) => _facing.TryGetValue(wall, out bool f) && f;

    /// <summary>Meshes of a cut wall whose upper part fades (for the scenarios).</summary>
    public IReadOnlyList<MeshInstance3D> UpperParts(Node3D wall) => _uppers.TryGetValue(wall, out var list) ? list : System.Array.Empty<MeshInstance3D>();

    /// <summary>Low copies standing in for a cut wall (for the scenarios).</summary>
    public IReadOnlyList<MeshInstance3D> LowParts(Node3D wall) => _lows.TryGetValue(wall, out var list) ? list : System.Array.Empty<MeshInstance3D>();

    private const string HatchShaderPath = "res://shared/render/hatch.gdshader";

    /// <summary>Every reveal in the tree: a mesh takes the largest fade asked of it.</summary>
    private static readonly List<RoofReveal> All = new();

    private readonly List<GeometryInstance3D> _faded = new();
    private readonly HashSet<GeometryInstance3D> _fadedSet = new();
    private readonly List<Node3D> _walls = new();
    private readonly Dictionary<Node3D, List<MeshInstance3D>> _uppers = new();
    private readonly Dictionary<Node3D, List<MeshInstance3D>> _lows = new();
    private readonly Dictionary<GeometryInstance3D, Node3D> _upperWall = new();
    private readonly Dictionary<Node3D, bool> _facing = new();
    private readonly Dictionary<Node3D, Vector3> _outward = new();
    private Node3D _player;
    private float _applied = -1f;

    public override void _EnterTree() => All.Add(this);

    public override void _ExitTree() => All.Remove(this);

    public override void _Ready()
    {
        foreach (NodePath path in Lifted)
            if (GetNodeOrNull(path) is Node group)
                Collect(group);
        foreach (GeometryInstance3D geometry in _faded)
            AddShadowTwin(geometry);
        foreach (NodePath path in Cut)
            if (GetNodeOrNull(path) is Node3D wall)
                PrepareCut(wall);
    }

    private void Collect(Node node)
    {
        if (node is MeshInstance3D or CsgShape3D && node is GeometryInstance3D geometry && _fadedSet.Add(geometry)) _faded.Add(geometry);
        foreach (Node child in node.GetChildren()) Collect(child);
    }

    /// <summary>A shadow-only twin, once per mesh even when two reveals fade it.</summary>
    private static void AddShadowTwin(GeometryInstance3D geometry)
    {
        if (geometry is not MeshInstance3D mesh || mesh.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off) return;
        var twin = new MeshInstance3D
        {
            Name = mesh.Name + "Shadow",
            Mesh = mesh.Mesh,
            Transform = mesh.Transform,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
        };
        mesh.GetParent().CallDeferred(Node.MethodName.AddChild, twin);
        mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>
    /// Splits the meshes of a wall at <see cref="CutHeight"/> (in the wall's
    /// frame): wholly below, they stay; wholly above, they fade; across, they
    /// fade and a box of their footprint up to the cut stands in for them.
    /// </summary>
    private void PrepareCut(Node3D wall)
    {
        var uppers = new List<MeshInstance3D>();
        var lows = new List<MeshInstance3D>();
        foreach (Node child in wall.GetChildren())
        {
            if (child is not MeshInstance3D mesh || mesh.Mesh == null) continue;
            Aabb box = mesh.Transform * mesh.Mesh.GetAabb();
            if (box.End.Y <= CutHeight + 0.001f) continue;
            uppers.Add(mesh);
            _upperWall[mesh] = wall;
            AddShadowTwin(mesh);
            if (box.Position.Y >= CutHeight - 0.001f) continue;
            float height = CutHeight - box.Position.Y;
            var low = new MeshInstance3D
            {
                Name = mesh.Name + "Low",
                Mesh = new BoxMesh { Size = new Vector3(box.Size.X, height, box.Size.Z) },
                MaterialOverride = mesh.GetActiveMaterial(0),
                Position = new Vector3(box.GetCenter().X, box.Position.Y + height / 2f, box.GetCenter().Z),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            wall.CallDeferred(Node.MethodName.AddChild, low);
            lows.Add(low);
        }
        _walls.Add(wall);
        _uppers[wall] = uppers;
        _lows[wall] = lows;
        _facing[wall] = false;
        // Outward: the wall's thin axis, pointing away from the centre of the box.
        Vector3 normal = wall.GlobalBasis.Z;
        normal.Y = 0f;
        normal = normal.Normalized();
        Vector3 away = wall.GlobalPosition - GlobalPosition;
        if (normal.Dot(away) < 0f) normal = -normal;
        _outward[wall] = normal;
    }

    public override void _Process(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup(PlayerController.Group) as Node3D;
        if (_player == null) return;
        Camera3D camera = GetViewport()?.GetCamera3D();
        bool isometric = camera == null || camera.Projection == Camera3D.ProjectionType.Orthogonal;
        Vector3 local = GlobalTransform.AffineInverse() * _player.GlobalPosition;
        Vector3 half = Size / 2f;
        Inside = isometric && Mathf.Abs(local.X) <= half.X && Mathf.Abs(local.Y) <= half.Y && Mathf.Abs(local.Z) <= half.Z;
        float target = Inside ? 1f : 0f;
        // Out of the isometric view the house is whole at once: the first person is unchanged.
        float next = isometric ? Mathf.MoveToward(Fade, target, (float)delta / Mathf.Max(Seconds, 0.001f)) : 0f;
        bool facingChanged = UpdateFacing(camera);
        if (next == Fade && next == target && _applied == target && !facingChanged) return;
        Fade = next;
        _applied = next;
        foreach (GeometryInstance3D geometry in _faded)
            Apply(geometry);
        foreach (Node3D wall in _walls)
        {
            bool cut = _facing[wall] && Fade > 0f;
            foreach (MeshInstance3D upper in _uppers[wall]) Apply(upper);
            foreach (MeshInstance3D low in _lows[wall]) low.Visible = cut;
        }
    }

    /// <summary>Which walls face the camera (horizontally); true if any changed.</summary>
    private bool UpdateFacing(Camera3D camera)
    {
        if (_walls.Count == 0) return false;
        Vector3 back = camera != null ? camera.GlobalBasis.Z : Vector3.Back;
        back.Y = 0f;
        back = back.LengthSquared() > 0.0001f ? back.Normalized() : Vector3.Back;
        bool changed = false;
        foreach (Node3D wall in _walls)
        {
            bool facing = _outward[wall].Dot(back) > 0.2f;
            if (facing == _facing[wall]) continue;
            _facing[wall] = facing;
            changed = true;
        }
        return changed;
    }

    /// <summary>What this reveal asks of a geometry: its fade if lifted or cut and facing, else 0.</summary>
    private float Asked(GeometryInstance3D geometry)
    {
        if (_fadedSet.Contains(geometry)) return Fade;
        if (_upperWall.TryGetValue(geometry, out Node3D wall) && _facing[wall]) return Fade;
        return 0f;
    }

    /// <summary>Gives the geometry the largest fade any reveal asks of it.</summary>
    private static void Apply(GeometryInstance3D geometry)
    {
        float fade = 0f;
        foreach (RoofReveal reveal in All) fade = Mathf.Max(fade, reveal.Asked(geometry));
        geometry.SetInstanceShaderParameter("fade", fade);
        geometry.Transparency = IsHatched(geometry) ? 0f : fade;
    }

    /// <summary>
    /// Whether the geometry is drawn with the hatch shader. Read when the fade
    /// changes, not once: <see cref="EngravingLook"/> converts the meshes on its
    /// first frame, after this node is ready.
    /// </summary>
    private static bool IsHatched(GeometryInstance3D geometry)
    {
        Material material = geometry.MaterialOverride;
        if (material == null && geometry is MeshInstance3D mesh && mesh.Mesh != null && mesh.Mesh.GetSurfaceCount() > 0)
            material = mesh.GetSurfaceOverrideMaterial(0) ?? mesh.Mesh.SurfaceGetMaterial(0);
        return material is ShaderMaterial shader && shader.Shader?.ResourcePath == HatchShaderPath;
    }
}

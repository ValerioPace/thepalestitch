using Godot;
using ThePaleStitch.Player;

namespace ThePaleStitch.Render;

/// <summary>
/// Roofs that lift (M2.1 step 4, D-01, Design n. 3 §3): while the player is
/// inside <see cref="Size"/> (a box centred on this node), the visual groups
/// in <see cref="Lifted"/> (upper floors, attic, roof) vanish with a dissolve of
/// stitch dots in <see cref="Seconds"/>, through the <c>fade</c> instance
/// parameter of <c>hatch.gdshader</c>.
///
/// Rendering only: the colliders stay, and so does their shadow. On start each
/// hidden mesh gets a shadow-only twin and stops casting itself, so the moon
/// stays out of the house as the sensor says (R1). Reads the player's position
/// in <c>_Process</c>; never touches the game.
/// </summary>
public partial class RoofReveal : Node3D
{
    /// <summary>Size of the box, centred on this node, where the roof is lifted.</summary>
    [Export] public Vector3 Size = new(4f, 3f, 4f);

    /// <summary>Visual groups that vanish (for example World/MerchantHouse/Roof).</summary>
    [Export] public Godot.Collections.Array<NodePath> Lifted = new();

    /// <summary>Seconds of the dissolve (Design n. 3 §3: 0.25 s).</summary>
    [Export] public float Seconds = 0.25f;

    /// <summary>0 roof in place, 1 roof gone.</summary>
    public float Fade { get; private set; }

    /// <summary>Whether the player is inside the box on the last frame.</summary>
    public bool Inside { get; private set; }

    private readonly System.Collections.Generic.List<GeometryInstance3D> _faded = new();
    private Node3D _player;

    public override void _Ready()
    {
        foreach (NodePath path in Lifted)
            if (GetNodeOrNull(path) is Node group)
                Collect(group);
        foreach (GeometryInstance3D geometry in _faded)
        {
            if (geometry is not MeshInstance3D mesh) continue;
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
    }

    private void Collect(Node node)
    {
        if (node is MeshInstance3D or CsgShape3D && node is GeometryInstance3D geometry) _faded.Add(geometry);
        foreach (Node child in node.GetChildren()) Collect(child);
    }

    public override void _Process(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup(PlayerController.Group) as Node3D;
        if (_player == null) return;
        Vector3 local = GlobalTransform.AffineInverse() * _player.GlobalPosition;
        Vector3 half = Size / 2f;
        Inside = Mathf.Abs(local.X) <= half.X && Mathf.Abs(local.Y) <= half.Y && Mathf.Abs(local.Z) <= half.Z;
        float target = Inside ? 1f : 0f;
        float next = Mathf.MoveToward(Fade, target, (float)delta / Mathf.Max(Seconds, 0.001f));
        if (Mathf.IsEqualApprox(next, Fade) && next == target && _applied == target) return;
        Fade = next;
        _applied = next;
        foreach (GeometryInstance3D geometry in _faded)
            geometry.SetInstanceShaderParameter("fade", Fade);
    }

    private float _applied = -1f;
}

using Godot;
using ThePaleStitch.Player;

namespace ThePaleStitch.Render;

/// <summary>
/// The character's silhouette through walls in a scene without the engraving
/// look (M2.11, D-01, Design n. 3 §3; step 5 of M2.3 brought forward): it finds
/// the player by the <c>player</c> group and gives every mesh under him
/// <c>silhouette.tres</c> as <see cref="GeometryInstance3D.MaterialOverlay"/>,
/// as <see cref="EngravingLook"/> does, without the screen finish. The
/// silhouette says WHERE he is, never how lit he is (R3).
///
/// Rendering only: it runs in <c>_Process</c>, looks the player up again when
/// he changes (a new attempt) and never touches a body or a game number (R4, R5).
/// </summary>
public partial class SilhouetteApplier : Node
{
    /// <summary>The silhouette overlay (the same resource as the engraving look's).</summary>
    public const string SilhouetteMaterialPath = "res://shared/render/silhouette.tres";

    /// <summary>Meshes that received the overlay for the current player (for the scenarios).</summary>
    public int Applied { get; private set; }

    private Material _silhouette;
    private Node _player;

    public override void _Ready() => _silhouette = GD.Load<Material>(SilhouetteMaterialPath);

    public override void _Process(double delta)
    {
        Node player = GetTree().GetFirstNodeInGroup(PlayerController.Group);
        if (player == null || player == _player) return;
        _player = player;
        Applied = 0;
        Apply(player);
    }

    private void Apply(Node node)
    {
        if (node is MeshInstance3D mesh && mesh.MaterialOverlay == null)
        {
            mesh.MaterialOverlay = _silhouette;
            Applied++;
        }
        foreach (Node child in node.GetChildren()) Apply(child);
    }
}

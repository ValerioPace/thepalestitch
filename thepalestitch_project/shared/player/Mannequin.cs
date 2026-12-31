using Godot;
using ThePaleStitch.Character;

namespace ThePaleStitch.Player;

/// <summary>
/// Graybox body: a hooded, hunched shape that takes the colours of the chosen
/// garb. Stands in for the real model in the creation screen and in play.
/// Replace the meshes, keep <see cref="Apply"/>.
/// </summary>
public partial class Mannequin : Node3D
{
    /// <summary>Degrees per second. Used by the creation screen to show the figure all round.</summary>
    [Export] public float TurnSpeed;

    private static readonly string[] Limbs =
    {
        "Trunk/ArmLeft/Sleeve", "Trunk/ArmRight/Sleeve", "LegLeft/Thigh", "LegRight/Thigh", "LegLeft/Knee/Shin", "LegRight/Knee/Shin",
    };

    public override void _Ready()
    {
        // Turned every rendered frame on the creation screen: no physics interpolation.
        if (TurnSpeed != 0f) PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
    }

    public override void _Process(double delta)
    {
        if (TurnSpeed != 0f)
            RotateY(Mathf.DegToRad(TurnSpeed) * (float)delta);
    }

    public void Apply(DyeDef dye)
    {
        Paint("Trunk/Body", dye.Cloth);
        Paint("Trunk/Hood", dye.Cloth.Darkened(0.15f));
        Paint("Trunk/Belt", dye.Trim);
        Paint("Trunk/Cowl", dye.Trim.Darkened(0.2f));
        foreach (string limb in Limbs) Paint(limb, dye.Cloth.Lightened(0.18f));
    }

    private void Paint(string nodeName, Color color)
    {
        if (GetNodeOrNull<MeshInstance3D>(nodeName) is not { } mesh) return;
        mesh.MaterialOverride = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.95f };
    }
}

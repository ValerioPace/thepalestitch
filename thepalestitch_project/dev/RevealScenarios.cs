using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Render;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the visible interiors in graybox (M2.11, CR-001, D-01): the
/// roofs that lift on the grey <c>StandardMaterial3D</c> blocks as well as on
/// the hatched ones. Rendering only: they read node properties and the light
/// sensor, never a game number.
/// </summary>
public static partial class Scenarios
{
    /// <summary>
    /// M2.11 step 1, A5: a grey block (plain <c>StandardMaterial3D</c>) under a
    /// <see cref="RoofReveal"/> reaches <c>Transparency</c> 1 inside the box and
    /// goes back to 0 outside; the hatched roof of the lookdev scene keeps
    /// <c>Transparency</c> 0 and fades through its <c>fade</c> parameter only.
    /// Negative: the reveal under test is disabled.
    /// </summary>
    private static async Task RoofRevealFadesGreyBlocks(ScenarioContext c)
    {
        await c.Load(LookdevScene);
        // After the engraving look's first frame: the grey block stays a StandardMaterial3D.
        await c.Frames(10);
        var hatchedReveal = c.Scene.GetNode<RoofReveal>("RoofReveal");

        var group = new Node3D { Name = "GreyBlockGroup", Position = new Vector3(11f, 6f, 1f) };
        var block = new MeshInstance3D
        {
            Name = "GreyBlock",
            Mesh = new BoxMesh { Size = new Vector3(1f, 1f, 1f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.4f, 0.4f, 0.4f) },
        };
        group.AddChild(block);
        c.Scene.AddChild(group);
        var reveal = new RoofReveal
        {
            Name = "GreyReveal",
            Position = hatchedReveal.Position,
            Size = hatchedReveal.Size,
            Lifted = new Godot.Collections.Array<NodePath> { new NodePath("../GreyBlockGroup") },
        };
        c.Scene.AddChild(reveal);
        if (ScenarioContext.Negative) reveal.ProcessMode = Node.ProcessModeEnum.Disabled;
        await c.Frames(2);

        await PlacePlayer(c, LookdevPoints[0], 0.3);
        c.Check("outside, the grey block is opaque", block.Transparency == 0f, $"transparency {block.Transparency:0.00}");
        c.Check("the grey block is still a StandardMaterial3D", block.MaterialOverride is StandardMaterial3D);
        await PlacePlayer(c, new Vector3(11f, 0.05f, 1.2f), 0.4);
        c.Check("inside, the grey block reaches transparency 1 within 0.4 s", reveal.Inside && block.Transparency == 1f,
            $"transparency {block.Transparency:0.00}");
        c.Check("the grey block casts no shadow itself (shadow-only twin)", block.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off
            && group.GetChildren().OfType<MeshInstance3D>().Any(m => m.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly));
        var hatched = hatchedReveal.Faded.ToList();
        c.Check("the hatched roof fades through its parameter, not through transparency", hatchedReveal.Fade == 1f
            && hatched.Count > 0 && hatched.All(g => g.Transparency == 0f && (float)g.GetInstanceShaderParameter("fade") == 1f),
            $"{hatched.Count} hatched meshes, fade {hatchedReveal.Fade:0.00}");
        await PlacePlayer(c, new Vector3(7.5f, 0.05f, 1f), 0.4);
        c.Check("outside again, the grey block is opaque", !reveal.Inside && block.Transparency == 0f,
            $"transparency {block.Transparency:0.00}");
    }
}

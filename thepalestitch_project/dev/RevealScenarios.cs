using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Frontend;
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

    // ------------------------------------------------ the merchant's house (M2.11 step 2)

    private const string HouseVisual = "Visual/World/MerchantHouse";
    private static readonly Vector3 RevealStreet = new(22f, 0.05f, -5.5f);       // in front of the merchant's door
    private static readonly Vector3 RevealStoreroom = new(23f, 0.05f, -12f);     // the storeroom (fondaco)
    private static readonly Vector3 RevealStair = new(25.75f, 1.8f, -12.2f);     // half way up the stairs (falls on the ramp)
    private static readonly Vector3 RevealCorridor = new(22f, 3.05f, -14.5f);    // the corridor, at the keyhole
    private static readonly Vector3 RevealChamber = new(19f, 3.05f, -12f);       // the chamber

    /// <summary>Transparency of every faded geometry of the groups, (min, max).</summary>
    private static (float Min, float Max) GroupTransparency(IEnumerable<GeometryInstance3D> all, Node group)
    {
        var mine = all.Where(g => group.IsAncestorOf(g)).Select(g => g.Transparency).ToList();
        return mine.Count == 0 ? (-1f, -1f) : (mine.Min(), mine.Max());
    }

    /// <summary>
    /// M2.11 step 2, A2, A3, A4: in the prologue the player is carried into the
    /// storeroom, onto the stairs, into the corridor and the chamber. On the
    /// ground floor the first floor, attic and roof are gone (in 0.25 s), on the
    /// first floor the attic and roof; in the street nothing is faded. The
    /// colliders stay, the light sensor reads the same in three points of the
    /// house with the roof in place and with it gone (the moon stays out), and
    /// the player's meshes carry the silhouette. Negative: the reveals and the
    /// silhouette applier are disabled.
    /// </summary>
    private static async Task PrologueHouseReveal(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        var ground = c.Scene.GetNode<RoofReveal>($"{HouseVisual}/RevealGround");
        var first = c.Scene.GetNode<RoofReveal>($"{HouseVisual}/RevealFirst");
        var applier = c.Scene.GetNode<SilhouetteApplier>("Visual/SilhouetteApplier");
        if (ScenarioContext.Negative)
            foreach (Node n in new Node[] { ground, first, applier }) n.ProcessMode = Node.ProcessModeEnum.Disabled;
        await c.Frames(6);
        Node groundGroup = c.Scene.GetNode($"{HouseVisual}/Ground");
        Node firstGroup = c.Scene.GetNode($"{HouseVisual}/First");
        Node atticGroup = c.Scene.GetNode($"{HouseVisual}/Attic");
        Node roofGroup = c.Scene.GetNode($"{HouseVisual}/Roof");
        var faded = ground.Faded.Concat(first.Faded).Distinct().ToList();
        var groundMeshes = groundGroup.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<GeometryInstance3D>().ToList();
        var bodies = c.Scene.GetNode("World/MerchantHouse").FindChildren("*", nameof(StaticBody3D), true, false).Cast<StaticBody3D>().ToList();
        c.Check("the reveals collect the upper floors, attic and roof", ground.Faded.Count > 0 && first.Faded.Count > 0
            && first.Faded.All(g => ground.Faded.Contains(g)), $"ground {ground.Faded.Count}, first {first.Faded.Count}");

        string Describe() =>
            $"ground {ground.Fade:0.00}/{(ground.Inside ? "in" : "out")}, first {first.Fade:0.00}/{(first.Inside ? "in" : "out")}, "
            + $"G {GroupTransparency(groundMeshes, groundGroup).Max:0.00} F {GroupTransparency(faded, firstGroup).Min:0.00}-{GroupTransparency(faded, firstGroup).Max:0.00} "
            + $"A {GroupTransparency(faded, atticGroup).Min:0.00} R {GroupTransparency(faded, roofGroup).Min:0.00}, y {c.Player.GlobalPosition.Y:0.00}";
        bool All(Node group, float value) { var t = GroupTransparency(faded, group); return t.Min == value && t.Max == value; }
        bool GroundOpaque() => groundMeshes.All(g => g.Transparency == 0f);

        Put(c, RevealStreet);
        await c.Wait(0.4);
        c.Check("in the street nothing is faded", !ground.Inside && !first.Inside && ground.Fade == 0f && first.Fade == 0f
            && faded.All(g => g.Transparency == 0f) && GroundOpaque(), Describe());

        Put(c, RevealStoreroom);
        await c.Wait(0.125);
        float half = ground.Fade;
        await c.Wait(0.175);
        c.Check("in the storeroom: first floor, attic and roof gone in 0.25 s", half > 0f && half < 1f && ground.Inside && ground.Fade == 1f
            && All(firstGroup, 1f) && All(atticGroup, 1f) && All(roofGroup, 1f) && GroundOpaque(), $"half way {half:0.00}; {Describe()}");

        Put(c, RevealStair);
        await c.Wait(0.4);
        c.Check("on the stairs (below the first floor): first floor, attic and roof gone", c.Player.GlobalPosition.Y < 2.9f && ground.Inside
            && All(firstGroup, 1f) && All(atticGroup, 1f) && All(roofGroup, 1f) && GroundOpaque(), Describe());

        Put(c, RevealCorridor);
        await c.Wait(0.4);
        c.Check("in the corridor: attic and roof gone, first floor back", first.Inside && !ground.Inside
            && All(firstGroup, 0f) && All(atticGroup, 1f) && All(roofGroup, 1f) && GroundOpaque(), Describe());

        Put(c, RevealChamber);
        await c.Wait(0.4);
        c.Check("in the chamber: attic and roof gone, first floor in place", first.Inside && !ground.Inside
            && All(firstGroup, 0f) && All(atticGroup, 1f) && All(roofGroup, 1f) && GroundOpaque(), Describe());

        Put(c, RevealStreet);
        await c.Wait(0.4);
        c.Check("back in the street, the house is whole", !ground.Inside && !first.Inside && faded.All(g => g.Transparency == 0f), Describe());

        c.Check("the house's colliders stay", bodies.Count > 0 && bodies.All(b => b.IsInsideTree() && b.CollisionLayer != 0), $"{bodies.Count} bodies");
        var twins = faded.OfType<MeshInstance3D>().ToList();
        int withTwin = twins.Count(m => m.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off
            && m.GetParent().GetChildren().OfType<MeshInstance3D>().Any(t => t != m && t.Mesh == m.Mesh && t.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly));
        c.Check("every faded mesh keeps its shadow (shadow-only twin)", twins.Count > 0 && withTwin == twins.Count, $"{withTwin}/{twins.Count}");

        // A3: the sensor reads the same with the roof in place and with it gone (the moon stays out).
        var reveals = new[] { ground, first };
        foreach (var (name, at) in new[] { ("storeroom", RevealStoreroom), ("corridor", RevealCorridor), ("chamber", RevealChamber) })
        {
            // Out in the street first, so the roof is back before the reveals are frozen.
            Put(c, RevealStreet);
            await c.Wait(0.4);
            foreach (var r in reveals) r.ProcessMode = Node.ProcessModeEnum.Disabled;
            Put(c, at);
            await c.Wait(1.5);
            var before = Enumerable.Range(0, c.Player.Sensor.PointCount).Select(c.Player.Sensor.PointLight).ToArray();
            bool roofInPlace = reveals.All(r => r.Fade == 0f);
            if (!ScenarioContext.Negative) foreach (var r in reveals) r.ProcessMode = Node.ProcessModeEnum.Inherit;
            await c.Wait(1.5);
            var after = Enumerable.Range(0, c.Player.Sensor.PointCount).Select(c.Player.Sensor.PointLight).ToArray();
            bool lifted = reveals.Any(r => r.Fade == 1f);
            float gap = before.Zip(after, (a, b) => Mathf.Abs(a - b)).Max();
            c.Check($"{name}: same light with the roof in place and gone (A3)", roofInPlace && lifted && gap <= 0.01f,
                $"max gap {gap:0.000}; before {string.Join(" ", before.Select(v => v.ToString("0.000")))}, after {string.Join(" ", after.Select(v => v.ToString("0.000")))}");
        }

        // A4: the silhouette on the player's meshes (not on the guards').
        var playerMeshes = c.Player.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>().ToList();
        c.Check("the player's meshes carry the silhouette", playerMeshes.Count > 0 && applier.Applied == playerMeshes.Count
            && playerMeshes.All(m => m.MaterialOverlay is ShaderMaterial s && s.Shader.ResourcePath.EndsWith("silhouette.gdshader")),
            $"{applier.Applied}/{playerMeshes.Count} meshes");
        var guardMeshes = c.Tree.GetNodesInGroup(ThePaleStitch.Actors.Watchman.Group).Cast<Node>()
            .SelectMany(g => g.FindChildren("*", nameof(MeshInstance3D), true, false)).Cast<MeshInstance3D>().ToList();
        c.Check("the guards have no silhouette", guardMeshes.All(m => m.MaterialOverlay == null), $"{guardMeshes.Count} meshes");
    }
}

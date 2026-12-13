using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Render;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the lookdev scene and of the generated modules (M2.1 step 5:
/// A2, A3, A4, A5). Headless, the hatching is checked on what the materials
/// receive: the lights and numbers <see cref="EngravingLook"/> passes to the
/// shaders, put through the shader's formula, must give the light the
/// <see cref="LightSensor"/> measures, in 20 points. With a window (the
/// committente's PC, revision 3) <c>lookdev_hatch_pixels</c> reads the bands
/// on screen in the same 20 points and <c>lookdev_frame_time</c> measures the
/// frame time; headless they only leave a note.
/// </summary>
public static partial class Scenarios
{
    private const string LookdevScene = "res://dev/scenes/LookdevAlley.tscn";

    /// <summary>The 20 points of A2 (player positions on the ground): alley, torch, cover, house, yard.</summary>
    private static readonly Vector3[] LookdevPoints =
    {
        new(-13f, 0.05f, 0f), new(-10f, 0.05f, -3.5f), new(-6f, 0.05f, -4.2f), new(-6f, 0.05f, -2f),
        new(-6f, 0.05f, 0.5f), new(-6f, 0.05f, 2.5f), new(-9.3f, 0.05f, -4.4f), new(-2f, 0.05f, 0.7f),
        new(-2f, 0.05f, 2.4f), new(0f, 0.05f, -4.4f), new(2f, 0.05f, 0f), new(4f, 0.05f, 6.5f),
        new(-12f, 0.05f, 6.5f), new(6f, 0.05f, -4f), new(7.5f, 0.05f, 1f), new(11f, 0.05f, 1.2f),
        new(12.4f, 0.05f, 2.4f), new(9.6f, 0.05f, -0.6f), new(14.6f, 0.05f, 0f), new(15f, 0.05f, 6.5f),
    };

    /// <summary>Physics steps over which the sensor and the shader model are averaged at each point.</summary>
    private const int LookdevSamples = 60;

    /// <summary>
    /// Largest gap allowed between the averaged sensor and the shader model at
    /// a body point: the sensor measures every 3 steps and smooths (6 per
    /// second), so it trails the guard's moving lantern by a few hundredths.
    /// The bands must agree anyway (outside ±<see cref="HatchRules.EdgeBlend"/> of an edge).
    /// </summary>
    private const float LookdevTolerance = 0.05f;

    // ---------------------------------------------------------------- helpers

    private static EngravingLook Look(ScenarioContext c) => c.Scene?.GetNodeOrNull<EngravingLook>("EngravingLook");

    private static async Task PlacePlayer(ScenarioContext c, Vector3 at, double settle)
    {
        var player = c.Player;
        player.GlobalPosition = at;
        player.Velocity = Vector3.Zero;
        await c.Wait(settle);
    }

    /// <summary>
    /// The light the world shader computes at <paramref name="point"/>, from the
    /// uniforms <see cref="EngravingLook"/> set on the world material (the
    /// shader's formula: floor, lamps on the (1 − d/r)² curve with a hard spot
    /// cone, moon), with the visibility of each light tested like the sensor.
    /// </summary>
    private static float ShaderModelLight(ScenarioContext c, EngravingLook look, Vector3 point, Rid exclude)
    {
        ShaderMaterial m = look.WorldMaterial;
        float floor = m.GetShaderParameter("ambient_floor").AsSingle();
        int count = m.GetShaderParameter("lamp_count").AsInt32();
        Vector4[] posRange = m.GetShaderParameter("lamp_pos_range").AsVector4Array();
        Vector4[] param = m.GetShaderParameter("lamp_params").AsVector4Array();
        Vector4[] spot = m.GetShaderParameter("lamp_spot").AsVector4Array();
        float sky = m.GetShaderParameter("sky_light").AsSingle();
        var space = look.GetWorld3D().DirectSpaceState;
        var exclusions = new Godot.Collections.Array<Rid> { exclude };

        bool Blocked(Vector3 from, Vector3 to)
        {
            // --negative: a shader that ignored shadows; the check must then fail (Guide §29.2).
            if (ScenarioContext.Negative) return false;
            var ray = PhysicsRayQueryParameters3D.Create(from, to, PhysicsLayers.OccluderMask, exclusions);
            return space.IntersectRay(ray).Count > 0;
        }

        float sum = floor;
        for (int i = 0; i < count; i++)
        {
            var p = new Vector3(posRange[i].X, posRange[i].Y, posRange[i].Z);
            float d = p.DistanceTo(point);
            if (d >= posRange[i].W) continue;
            if (param[i].Z > 0.5f && (point - p).Normalized().Dot(new Vector3(spot[i].X, spot[i].Y, spot[i].Z)) < spot[i].W) continue;
            if (Blocked(point, p)) continue;
            float t = 1f - d / posRange[i].W;
            sum += param[i].X * t * t;
        }
        if (sky > 0f && c.Scene.GetNodeOrNull<DirectionalLight3D>("Moon") is { } moon
            && !Blocked(point, point + moon.GlobalBasis.Z.Normalized() * 80f))
            sum += sky;
        return Mathf.Clamp(sum, 0f, 1f);
    }

    /// <summary>The band a light shows, or -1 when it lies within the declared tolerance of a band edge.</summary>
    private static int ClearBand(float light, float tolerance)
    {
        if (MathF.Abs(light - HatchRules.DarkBelow) < tolerance || MathF.Abs(light - HatchRules.LitAt) < tolerance) return -1;
        return HatchRules.Level(light);
    }

    // ---------------------------------------------------------------- scenarios

    /// <summary>The scene loads with the look applied and every visible light a game light (R1, revision 3).</summary>
    private static async Task LookdevAlleyLoads(ScenarioContext c)
    {
        await c.Load(LookdevScene);
        await c.Frames(10);
        var look = Look(c);
        c.Check("the scene has the engraving look", look != null);
        if (look == null) return;
        c.Check("meshes are drawn with the hatch materials", look.Converted > 10, $"{look.Converted} converted");

        var lights = new List<Light3D>();
        void Collect(Node n)
        {
            if (n is Light3D l) lights.Add(l);
            foreach (Node child in n.GetChildren()) Collect(child);
        }
        Collect(c.Scene);
        var stray = lights.Where(l => l.IsVisibleInTree() && !l.IsInGroup(LightSensor.LightGroup)).Select(l => l.Name.ToString()).ToList();
        c.Check("every visible light is a game light (R1)", stray.Count == 0, string.Join(", ", stray));
        var presence = c.Player.GetNodeOrNull<Light3D>("Presence");
        c.Check("the player's Presence light is off (revision 3)", presence != null && !presence.IsVisibleInTree());

        int lamps = lights.Count(l => l.IsVisibleInTree() && l.IsInGroup(LightSensor.LightGroup) && l is not DirectionalLight3D);
        c.Check("every lamp reaches the shaders", look.LampCount == lamps, $"{look.LampCount} passed, {lamps} in the scene");

        var sensor = c.Player.Sensor;
        c.Check("the sensor's numbers are read, not copied",
            look.SensorNumbers == (sensor.AmbientFloor, sensor.LocalLightWeight, sensor.SkyLightWeight),
            $"{look.SensorNumbers}");
        c.Check("the screen thresholds are the guards'",
            Mathf.IsEqualApprox(look.ScreenMaterial.GetShaderParameter("dark_below").AsSingle(), PerceptionRules.MinSalience)
            && Mathf.IsEqualApprox(look.ScreenMaterial.GetShaderParameter("lit_at").AsSingle(), PerceptionRules.LitAt));
        bool actorsCastNoShadow = c.Guard.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>()
            .All(m => m.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off);
        c.Check("actors cast no shadow (the sensor's rays stop only on the world)", actorsCastNoShadow);
    }

    /// <summary>
    /// A2 headless: in 20 points the light the shader computes at each body
    /// point from the uniforms agrees with the sensor, and the scene offers
    /// the three bands. Averaged over <see cref="LookdevSamples"/> steps (torch flicker).
    /// </summary>
    private static async Task LookdevHatchFollowsSensor(ScenarioContext c)
    {
        await c.Load(LookdevScene);
        await c.Frames(10);
        var look = Look(c);
        var player = c.Player;
        var sensor = player.Sensor;
        Rid self = player.GetRid();
        var bands = new int[3];
        int disagreements = 0, edges = 0;
        float worst = 0f;
        var detail = new List<string>();
        for (int p = 0; p < LookdevPoints.Length; p++)
        {
            await PlacePlayer(c, LookdevPoints[p], 1.5);
            var sensed = new float[sensor.PointCount];
            var model = new float[sensor.PointCount];
            for (int s = 0; s < LookdevSamples; s++)
            {
                await c.Frames(1);
                for (int i = 0; i < sensor.PointCount; i++)
                {
                    sensed[i] += sensor.PointLight(i) / LookdevSamples;
                    model[i] += ShaderModelLight(c, look, player.BodyPointWorld(i), self) / LookdevSamples;
                }
            }
            for (int i = 0; i < sensor.PointCount; i++)
            {
                float gap = MathF.Abs(sensed[i] - model[i]);
                worst = MathF.Max(worst, gap);
                int a = ClearBand(sensed[i], HatchRules.EdgeBlend), b = ClearBand(model[i], HatchRules.EdgeBlend);
                if (a < 0 || b < 0) edges++;
                else if (a != b || gap > LookdevTolerance)
                {
                    disagreements++;
                    detail.Add($"P{p + 1}#{i}: sensor {sensed[i]:0.000}, shader {model[i]:0.000}");
                }
            }
            float exposure = sensed.Average();
            bands[HatchRules.Level(exposure)]++;
            c.Note($"P{p + 1} {LookdevPoints[p]}: sensor {exposure:0.000} → band {HatchRules.Level(exposure)}");
        }
        c.Check("shader and sensor agree in the 20 points (A2)", disagreements == 0,
            $"{disagreements} disagreements, {edges} body points within ±{HatchRules.EdgeBlend} of an edge, worst gap {worst:0.000}; " + string.Join("; ", detail.Take(6)));
        c.Check("the scene shows the three bands", bands.All(n => n >= 2),
            $"lit {bands[HatchRules.None]}, half {bands[HatchRules.Medium]}, dark {bands[HatchRules.Dense]}");
    }

    /// <summary>A4: the roof and the upper floor vanish when the player walks in, their colliders and shadow stay.</summary>
    private static async Task LookdevRoofLiftsInside(ScenarioContext c)
    {
        await c.Load(LookdevScene);
        await c.Frames(10);
        var reveal = c.Scene.GetNode<RoofReveal>("RoofReveal");
        var roofVisual = c.Scene.GetNode<Node>("Visual/World/MerchantHouse/Roof");
        var roofBodies = c.Scene.GetNode<Node>("World/MerchantHouse/Roof").FindChildren("*", nameof(StaticBody3D), true, false);
        await PlacePlayer(c, LookdevPoints[0], 0.3);
        c.Check("outside, the roof is in place", !reveal.Inside && reveal.Fade == 0f, $"fade {reveal.Fade:0.00}");
        await PlacePlayer(c, new Vector3(11f, 0.05f, 1.2f), 0.4);
        c.Check("inside, the roof is gone within 0.4 s", reveal.Inside && reveal.Fade == 1f, $"fade {reveal.Fade:0.00}");
        c.Check("the roof's colliders stay", roofBodies.Count == 4 && roofBodies.Cast<StaticBody3D>().All(b => b.IsInsideTree() && b.CollisionLayer != 0),
            $"{roofBodies.Count} bodies");
        var meshes = roofVisual.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>().ToList();
        int shadowTwins = meshes.Count(m => m.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
        int faded = meshes.Count(m => m.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off);
        c.Check("the roof still casts its shadow (shadow-only twins)", shadowTwins == 4 && faded == 4, $"{shadowTwins} twins, {faded} faded meshes");
        c.Check("the moon stays out under the lifted roof (only the candle lights him)", c.Player.Sensor.Exposure < PerceptionRules.LitAt,
            $"exposure {c.Player.Sensor.Exposure:0.000}");
        await PlacePlayer(c, new Vector3(7.5f, 0.05f, 1f), 0.4);
        c.Check("outside again, the roof is back", !reveal.Inside && reveal.Fade == 0f, $"fade {reveal.Fade:0.00}");
    }

    /// <summary>A4, R3: the silhouette is on the player only and reads no light.</summary>
    private static async Task LookdevSilhouetteOnPlayer(ScenarioContext c)
    {
        await c.Load(LookdevScene);
        await c.Frames(10);
        var look = Look(c);
        var playerMeshes = c.Player.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>().ToList();
        var guardMeshes = c.Guard.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>().ToList();
        c.Check("the player's meshes have the silhouette", playerMeshes.Count > 0
            && playerMeshes.All(m => m.MaterialOverlay is ShaderMaterial s && s.Shader.ResourcePath.EndsWith("silhouette.gdshader")),
            $"{playerMeshes.Count} meshes");
        c.Check("the player's meshes use the character material", playerMeshes.All(m => m.MaterialOverride == look.CharacterMaterial));
        c.Check("the guard has no silhouette", guardMeshes.All(m => m.MaterialOverlay == null));
        string code = FileAccess.GetFileAsString("res://shared/render/silhouette.gdshader");
        c.Check("the silhouette reads no light (R3)", !code.Contains("LIGHT") && !code.Contains("screen_texture") && !code.Contains("lamp"));
    }

    /// <summary>A3: the saved meshes are what the generator builds again, in the box of their definition.</summary>
    private static async Task KitgenMeshesMatchDefinitions(ScenarioContext c)
    {
        await c.Frames(1);
        int modules = 0;
        foreach (string file in DirAccess.GetFilesAt(ModuleMeshes.DefinitionFolder))
        {
            if (!file.EndsWith(".tres")) continue;
            modules++;
            string module = file.GetBaseName();
            var def = GD.Load<ModuleDef>($"{ModuleMeshes.DefinitionFolder}/{file}");
            var (min, max) = ModuleMesher.Envelope(ModuleMeshes.From(def));
            for (int k = 0; k < ModuleMeshes.DefaultVariants; k++)
            {
                var saved = GD.Load<ArrayMesh>(ModuleMeshes.MeshPath(module, k));
                var fresh = ModuleMeshes.Build(def, ModuleMeshes.DefaultSeed + k);
                Vector3[] a = saved.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                Vector3[] b = fresh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                c.Check($"{module} v{k}: same seed, same mesh", a.Length == b.Length && a.SequenceEqual(b), $"{a.Length} / {b.Length} vertices");
                Aabb box = saved.GetAabb();
                bool inBox = box.Position.IsEqualApprox(new Vector3(min.X, min.Y, min.Z)) && box.End.IsEqualApprox(new Vector3(max.X, max.Y, max.Z));
                c.Check($"{module} v{k}: mesh box is the definition's", inBox, $"{box}");
                c.Check($"{module} v{k}: within budget", a.Length / 3 <= ModuleMesher.MaxTriangles, $"{a.Length / 3} triangles");
            }
            var visual = GD.Load<PackedScene>(ModuleMeshes.VisualPath(module)).Instantiate();
            var collider = GD.Load<PackedScene>($"{ModuleMeshes.DefinitionFolder}/{module}.tscn").Instantiate();
            c.Check($"{module}: visual node named like the body", visual.Name == collider.Name && visual is MeshInstance3D,
                $"{visual.Name} / {collider.Name}");
            visual.Free();
            collider.Free();
        }
        c.Check("every module definition has its meshes", modules == 7, $"{modules} definitions");
    }

    /// <summary>
    /// A2 with a window (revision 3): the Bands view read pixel by pixel at the
    /// visible body points of the 20 points agrees with the sensor, within
    /// ±<see cref="HatchRules.EdgeBlend"/> of a band edge. Headless: a note.
    /// </summary>
    private static async Task LookdevHatchPixels(ScenarioContext c)
    {
        if (DisplayServer.GetName() == "headless")
        {
            c.Note("lookdev_hatch_pixels needs a window: run it on the PC without --headless (Guide §30.7).");
            return;
        }
        await c.Load(LookdevScene);
        await c.Frames(10);
        var look = Look(c);
        look.DebugView = 1;
        var player = c.Player;
        var sensor = player.Sensor;
        var camera = c.Scene.GetViewport().GetCamera3D();
        var space = look.GetWorld3D().DirectSpaceState;
        var exclusions = new Godot.Collections.Array<Rid> { player.GetRid() };
        int read = 0, disagreements = 0, edges = 0, hidden = 0;
        var detail = new List<string>();
        for (int p = 0; p < LookdevPoints.Length; p++)
        {
            await PlacePlayer(c, LookdevPoints[p], 1.5);
            await look.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            Image image = c.Scene.GetViewport().GetTexture().GetImage();
            Vector2 scale = new Vector2(image.GetWidth(), image.GetHeight()) / c.Scene.GetViewport().GetVisibleRect().Size;
            for (int i = 0; i < sensor.PointCount; i++)
            {
                Vector3 point = player.BodyPointWorld(i);
                if (camera.IsPositionBehind(point)) { hidden++; continue; }
                Vector2 screen = camera.UnprojectPosition(point);
                Vector3 from = camera.ProjectRayOrigin(screen);
                var ray = PhysicsRayQueryParameters3D.Create(from, point, PhysicsLayers.OccluderMask, exclusions);
                if (space.IntersectRay(ray).Count > 0) { hidden++; continue; }
                var pixel = (Vector2I)(screen * scale);
                if (pixel.X < 0 || pixel.Y < 0 || pixel.X >= image.GetWidth() || pixel.Y >= image.GetHeight()) { hidden++; continue; }
                float v = image.GetPixelv(pixel).R;
                int seen = v < 0.15f ? HatchRules.Dense : v < 0.75f ? HatchRules.Medium : HatchRules.None;
                int expected = ClearBand(sensor.PointLight(i), HatchRules.EdgeBlend);
                read++;
                if (expected < 0) edges++;
                else if (seen != expected)
                {
                    disagreements++;
                    detail.Add($"P{p + 1}#{i}: pixel {v:0.00} band {seen}, sensor {sensor.PointLight(i):0.000} band {expected}");
                }
            }
        }
        look.DebugView = 0;
        c.Check("pixels and sensor agree at the visible body points (A2 with a window)", disagreements == 0 && read > 0,
            $"{read} read, {hidden} hidden, {edges} at an edge, {disagreements} disagreements; " + string.Join("; ", detail.Take(8)));
    }

    /// <summary>A5: frame time of the lookdev scene with a window. Headless: a note.</summary>
    private static async Task LookdevFrameTime(ScenarioContext c)
    {
        if (DisplayServer.GetName() == "headless")
        {
            c.Note("lookdev_frame_time needs a window: run it on the PC without --headless and without --fixed-fps (Guide §30.7).");
            return;
        }
        await c.Load(LookdevScene);
        await c.Wait(2.0);
        ulong start = Time.GetTicksUsec();
        long frames = Engine.GetFramesDrawn();
        await c.Wait(5.0);
        double seconds = (Time.GetTicksUsec() - start) / 1e6;
        double drawn = Engine.GetFramesDrawn() - frames;
        double ms = seconds * 1000.0 / Math.Max(drawn, 1);
        c.Note($"lookdev frame time: {ms:0.00} ms ({drawn / seconds:0} fps) over {seconds:0.0} s, {RenderingServer.GetVideoAdapterName()}, {DisplayServer.WindowGetSize()}");
        c.Check("frame time measured", drawn > 0, $"{ms:0.00} ms");
    }
}

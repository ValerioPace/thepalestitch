using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Render;

/// <summary>
/// The engraving look of a scene (M2.1, D-23, D-42, ADR-025): put one in a
/// scene and every mesh in it is drawn with the light-driven hatching.
///
/// On the first frame it gives each <see cref="MeshInstance3D"/> and root
/// CSG shape the world material (the character's, for the meshes of the
/// <c>player</c> group), with the palette entry nearest to its old colour;
/// meshes that already use <c>hatch.gdshader</c> keep their own. It adds the
/// full-screen pass that turns the summed light into strokes and the light
/// screen finish. Every frame it passes the game lights (group
/// <see cref="LightSensor.LightGroup"/>) to the materials, with the weights
/// and the floor read from the scene's <see cref="LightSensor"/> and the
/// thresholds read from <see cref="HatchRules"/>: one source for the numbers (R1).
/// The player's meshes also get the silhouette overlay (<c>silhouette.tres</c>,
/// D-01): a dashed bone contour where a wall hides him.
///
/// Rendering only: it runs in <c>_Process</c>, never touches a body, a light
/// or a game number, and the game plays the same without it (R4, R5).
/// </summary>
public partial class EngravingLook : Node3D
{
    private const int MaxLamps = 8;
    private const string WorldMaterialPath = "res://shared/render/hatch_world.tres";
    private const string CharacterMaterialPath = "res://shared/render/hatch_character.tres";
    private const string SilhouetteMaterialPath = "res://shared/render/silhouette.tres";
    private const string ScreenShaderPath = "res://shared/render/hatch_screen.gdshader";
    private const string FinishShaderPath = "res://shared/render/finish.gdshader";

    /// <summary>Zone fog boxes in world space (at most 4); not volumetric (revision 3, point 4).</summary>
    [Export] public Godot.Collections.Array<Aabb> FogZones = new();

    /// <summary>
    /// What the screen pass shows: 0 the look; 1 flat bands (white no strokes,
    /// grey medium, black dense: the A2 pixel check); 2 the raw summed light as grey.
    /// </summary>
    [Export(PropertyHint.Enum, "Look,Bands,Light")] public int DebugView;

    /// <summary>The world material shared by every converted mesh.</summary>
    public ShaderMaterial WorldMaterial { get; private set; }

    /// <summary>The character material (sparser strokes, outline).</summary>
    public ShaderMaterial CharacterMaterial { get; private set; }

    /// <summary>The screen pass material.</summary>
    public ShaderMaterial ScreenMaterial { get; private set; }

    /// <summary>Meshes converted on the first frame (for the scenarios).</summary>
    public int Converted { get; private set; }

    /// <summary>Lamps passed to the materials on the last frame.</summary>
    public int LampCount { get; private set; }

    /// <summary>Sensor numbers read at start: ambient floor, lamp weight, sky weight.</summary>
    public (float Floor, float Local, float Sky) SensorNumbers { get; private set; }

    private bool _applied;
    private Material _silhouette;
    private CanvasLayer _finish;
    private Godot.Collections.Array<Node> _lights;
    private readonly Vector4[] _posRange = new Vector4[MaxLamps];
    private readonly Vector4[] _params = new Vector4[MaxLamps];
    private readonly Vector4[] _spot = new Vector4[MaxLamps];
    private readonly Vector4[] _spotExtra = new Vector4[MaxLamps];

    public override void _Ready()
    {
        WorldMaterial = GD.Load<ShaderMaterial>(WorldMaterialPath);
        CharacterMaterial = GD.Load<ShaderMaterial>(CharacterMaterialPath);
        ScreenMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(ScreenShaderPath), RenderPriority = -100 };
        AddScreenPass();
        AddFinish();
        AddEnvironment();
    }

    public override void _Process(double delta)
    {
        if (!_applied)
        {
            _applied = true;
            ReadSensorNumbers();
            SetStaticUniforms();
            Convert(GetTree().CurrentScene ?? GetParent());
            _lights = GetTree().GetNodesInGroup(LightSensor.LightGroup);
        }
        UpdateLights();
        ScreenMaterial.SetShaderParameter("debug_bands", DebugView);
        // The control views are read pixel by pixel: no grain, vignette or toning on them.
        if (_finish != null) _finish.Visible = DebugView == 0;
    }

    private void SetStaticUniforms()
    {
        ScreenMaterial.SetShaderParameter("dark_below", HatchRules.DarkBelow);
        ScreenMaterial.SetShaderParameter("lit_at", HatchRules.LitAt);
        ScreenMaterial.SetShaderParameter("edge_blend", HatchRules.EdgeBlend);
        var palette = new Color[HatchRules.PaletteSize];
        for (int i = 0; i < palette.Length; i++) palette[i] = Srgb(EngravingPalette.Hex[i]);
        ScreenMaterial.SetShaderParameter("palette", palette);
        ScreenMaterial.SetShaderParameter("night_color", Srgb(EngravingPalette.Night));
        ScreenMaterial.SetShaderParameter("ink_color", Srgb(EngravingPalette.Night));
        ScreenMaterial.SetShaderParameter("moon_color", Srgb(EngravingPalette.Moon));
        ScreenMaterial.SetShaderParameter("flame_color", Srgb(EngravingPalette.Flame));
        ScreenMaterial.SetShaderParameter("bone_color", Srgb(EngravingPalette.Bone));

        int fogs = Mathf.Min(FogZones.Count, 4);
        var lo = new Vector4[4];
        var hi = new Vector4[4];
        for (int i = 0; i < fogs; i++)
        {
            Aabb box = FogZones[i];
            lo[i] = new Vector4(box.Position.X, box.Position.Y, box.Position.Z, 0f);
            hi[i] = new Vector4(box.End.X, box.End.Y, box.End.Z, 0f);
        }
        ScreenMaterial.SetShaderParameter("fog_count", fogs);
        ScreenMaterial.SetShaderParameter("fog_min", lo);
        ScreenMaterial.SetShaderParameter("fog_max", hi);
    }

    /// <summary>An sRGB colour: the shader's source_color hint makes it linear.</summary>
    private static Color Srgb(string hex)
    {
        var (r, g, b) = EngravingPalette.Rgb(hex);
        return new Color(r, g, b);
    }

    private void AddScreenPass()
    {
        var quad = new MeshInstance3D
        {
            Name = "HatchScreenPass",
            Mesh = new QuadMesh { Size = new Vector2(2f, 2f) },
            MaterialOverride = ScreenMaterial,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin = 16384f,
            IgnoreOcclusionCulling = true,
        };
        AddChild(quad);
    }

    private void AddFinish()
    {
        var layer = new CanvasLayer { Name = "Finish", Layer = -1 };
        _finish = layer;
        var rect = new ColorRect
        {
            Name = "FinishRect",
            Material = new ShaderMaterial { Shader = GD.Load<Shader>(FinishShaderPath) },
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(rect);
        AddChild(layer);
    }

    private void AddEnvironment()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = Colors.Black,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = Colors.Black,
            AmbientLightEnergy = 0f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
            TonemapMode = Godot.Environment.ToneMapper.Linear,
            GlowEnabled = false,
            FogEnabled = false,
        };
        AddChild(new WorldEnvironment { Name = "EngravingEnvironment", Environment = env });
    }

    private void ReadSensorNumbers()
    {
        LightSensor sensor = FindSensor(GetTree().CurrentScene ?? GetParent());
        bool owned = sensor == null;
        sensor ??= new LightSensor();
        SensorNumbers = (sensor.AmbientFloor, sensor.LocalLightWeight, sensor.SkyLightWeight);
        if (owned) sensor.Free();
        foreach (ShaderMaterial m in new[] { WorldMaterial, CharacterMaterial })
            m.SetShaderParameter("ambient_floor", SensorNumbers.Floor);
    }

    private static LightSensor FindSensor(Node node)
    {
        if (node is LightSensor sensor) return sensor;
        foreach (Node child in node.GetChildren())
            if (FindSensor(child) is { } found) return found;
        return null;
    }

    private void Convert(Node node)
    {
        if (node == this) return;
        if (node is MeshInstance3D or CsgShape3D && node is GeometryInstance3D geometry && IsDrawn(geometry))
        {
            bool character = InGroup(geometry, PlayerController.Group);
            // Actors cast no shadow: the sensor's rays only stop on the world layer (R1).
            if (character || InGroup(geometry, Watchman.Group))
                geometry.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            Material current = CurrentMaterial(geometry);
            bool hatched = current is ShaderMaterial sm && sm.Shader?.ResourcePath == WorldMaterial.Shader.ResourcePath;
            if (!hatched || character)
            {
                if (!hatched) geometry.SetInstanceShaderParameter("palette_code", PaletteEntry(current));
                geometry.MaterialOverride = character ? CharacterMaterial : WorldMaterial;
                // The silhouette through walls (D-01): only for the player's meshes.
                if (character) geometry.MaterialOverlay = _silhouette ??= GD.Load<Material>(SilhouetteMaterialPath);
                Converted++;
            }
        }
        foreach (Node child in node.GetChildren())
            Convert(child);
    }

    private static bool IsDrawn(GeometryInstance3D geometry) =>
        geometry is not CsgShape3D csg || csg.IsRootShape();

    private static bool InGroup(Node node, string group)
    {
        for (Node n = node; n != null; n = n.GetParent())
            if (n.IsInGroup(group)) return true;
        return false;
    }

    private static Material CurrentMaterial(GeometryInstance3D geometry)
    {
        if (geometry.MaterialOverride != null) return geometry.MaterialOverride;
        if (geometry is MeshInstance3D mesh && mesh.Mesh != null && mesh.Mesh.GetSurfaceCount() > 0)
            return mesh.GetSurfaceOverrideMaterial(0) ?? mesh.Mesh.SurfaceGetMaterial(0);
        if (geometry is CsgPrimitive3D primitive) return primitive.Get("material").As<Material>();
        return null;
    }

    private static int PaletteEntry(Material material)
    {
        if (material is BaseMaterial3D standard)
        {
            if (standard.EmissionEnabled) return EngravingPalette.FirstSelfLit;
            Color c = standard.AlbedoColor;
            return EngravingPalette.Nearest(c.R, c.G, c.B);
        }
        return 0;
    }

    private void UpdateLights()
    {
        int lamps = 0;
        float sky = 0f;
        if (_lights != null)
        {
            foreach (Node node in _lights)
            {
                if (!IsInstanceValid(node) || node is not Light3D light || !light.IsVisibleInTree()) continue;
                if (light is DirectionalLight3D)
                {
                    sky += light.LightEnergy * SensorNumbers.Sky;
                    continue;
                }
                if (lamps >= MaxLamps) continue;
                Vector3 p = light.GlobalPosition;
                bool warm = light.LightColor.R > light.LightColor.B;
                if (light is OmniLight3D omni)
                {
                    _posRange[lamps] = new Vector4(p.X, p.Y, p.Z, omni.OmniRange);
                    _params[lamps] = new Vector4(light.LightEnergy * SensorNumbers.Local, omni.OmniAttenuation, 0f, warm ? 1f : 0f);
                    _spot[lamps] = Vector4.Zero;
                    _spotExtra[lamps] = Vector4.Zero;
                }
                else if (light is SpotLight3D spot)
                {
                    Vector3 dir = -spot.GlobalBasis.Z.Normalized();
                    _posRange[lamps] = new Vector4(p.X, p.Y, p.Z, spot.SpotRange);
                    _params[lamps] = new Vector4(light.LightEnergy * SensorNumbers.Local, spot.SpotAttenuation, 1f, warm ? 1f : 0f);
                    _spot[lamps] = new Vector4(dir.X, dir.Y, dir.Z, Mathf.Cos(Mathf.DegToRad(spot.SpotAngle)));
                    _spotExtra[lamps] = new Vector4(spot.SpotAngleAttenuation, 0f, 0f, 0f);
                }
                else continue;
                lamps++;
            }
        }
        LampCount = lamps;
        foreach (ShaderMaterial m in new[] { WorldMaterial, CharacterMaterial })
        {
            m.SetShaderParameter("lamp_count", lamps);
            m.SetShaderParameter("lamp_pos_range", _posRange);
            m.SetShaderParameter("lamp_params", _params);
            m.SetShaderParameter("lamp_spot", _spot);
            m.SetShaderParameter("lamp_spot_extra", _spotExtra);
            m.SetShaderParameter("sky_light", sky);
        }
    }
}

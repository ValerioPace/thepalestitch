using System.Text;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Stealth debug overlay (CR-020), toggled with F3 in debug builds only.
///
/// In the world: each guard's focal cone (long), peripheral arc (wide, short)
/// and presence circle, coloured by state; his hiding places; the seven body
/// points of the player as crosses (white hidden, grey dark, yellow lit, red lit
/// and in the focal cone); every light ray the player's light sensor tested
/// (yellow lights him, dark red blocked). On screen: the numbers behind it all.
/// </summary>
public partial class DebugOverlay : Node
{
    private static readonly StringName Toggle = "debug_overlay";

    private MeshInstance3D _lines;
    private ImmediateMesh _mesh;
    private StandardMaterial3D _material;
    private CanvasLayer _layer;
    private Label _text;
    private bool _on;

    public bool On => _on;

    public override void _Ready()
    {
        if (!OS.IsDebugBuild())
        {
            QueueFree();
            return;
        }
        ProcessMode = ProcessModeEnum.Always;

        _mesh = new ImmediateMesh();
        _material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            NoDepthTest = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        _lines = new MeshInstance3D
        {
            Name = "Lines",
            Mesh = _mesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            Visible = false,
        };
        AddChild(_lines);

        _layer = new CanvasLayer { Layer = 90, Visible = false };
        var panel = new PanelContainer { Position = new Vector2(24, 110) };
        _text = new Label();
        _text.AddThemeFontSizeOverride("font_size", 18);
        _text.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        panel.AddChild(_text);
        _layer.AddChild(panel);
        AddChild(_layer);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed(Toggle)) return;
        SetOn(!_on);
        GetViewport().SetInputAsHandled();
    }

    public void SetOn(bool on)
    {
        _on = on;
        _lines.Visible = on;
        _layer.Visible = on;
        if (GetTree().GetFirstNodeInGroup(PlayerController.Group) is PlayerController player && player.Sensor != null)
            player.Sensor.RecordRays = on;
        if (!on) _mesh.ClearSurfaces();
    }

    public override void _Process(double delta)
    {
        if (!_on) return;
        var player = GetTree().GetFirstNodeInGroup(PlayerController.Group) as PlayerController;
        if (player?.Sensor != null) player.Sensor.RecordRays = true;

        _mesh.ClearSurfaces();
        var text = new StringBuilder();
        text.AppendLine($"F3 debug · {Engine.GetFramesPerSecond()} fps · campana {NoiseBus.AmbientMask:0.00} · seme {RunSeed.Current}");
        bool begun = false;

        void Line(Vector3 a, Vector3 b, Color color)
        {
            if (!begun)
            {
                _mesh.SurfaceBegin(Mesh.PrimitiveType.Lines, _material);
                begun = true;
            }
            _mesh.SurfaceSetColor(color);
            _mesh.SurfaceAddVertex(a);
            _mesh.SurfaceSetColor(color);
            _mesh.SurfaceAddVertex(b);
        }

        if (player != null)
        {
            text.AppendLine($"Giocatore  {player.CurrentStance}{(player.SneakToggled ? " (furtivo fissato)" : "")}  superficie {player.CurrentSurface}");
            text.AppendLine($"  esposizione {player.Sensor.Exposure:0.00} × personaggio {player.Profile.VisibilityMultiplier:0.00} → visibilità {player.Visibility:0.00}");
            text.AppendLine($"  ultimo passo {player.LastNoiseRadius:0.0} m  (personaggio ×{player.Profile.NoiseMultiplier:0.00})");
            foreach (LightSensor.LightRay ray in player.Sensor.Rays)
                Line(ray.Point, ray.Light, ray.Blocked ? new Color(0.5f, 0.1f, 0.1f, 0.6f) : new Color(1f, 0.85f, 0.3f, 0.35f + ray.Contribution));

            var guardForPoints = GetTree().GetFirstNodeInGroup(Watchman.Group) as Watchman;
            var parts = new StringBuilder("  parti ");
            for (int i = 0; i < player.BodyPointCount; i++)
            {
                Vector3 p = player.BodyPointWorld(i);
                float salience = player.PointSalience(i);
                ViewZone zone = guardForPoints?.PartZones[i] ?? ViewZone.Outside;
                Color color = salience >= PerceptionRules.LitAt
                    ? zone == ViewZone.Focal ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.85f, 0.2f)
                    : zone == ViewZone.Outside ? new Color(1f, 1f, 1f, 0.5f) : new Color(0.55f, 0.55f, 0.6f);
                const float s = 0.07f;
                Line(p + new Vector3(-s, 0, 0), p + new Vector3(s, 0, 0), color);
                Line(p + new Vector3(0, -s, 0), p + new Vector3(0, s, 0), color);
                Line(p + new Vector3(0, 0, -s), p + new Vector3(0, 0, s), color);
                parts.Append($"{PerceptionRules.Body[i].Part.ToString()[..2]} {salience:0.00}{ZoneMark(zone)}  ");
            }
            text.AppendLine(parts.ToString().TrimEnd());
        }

        foreach (Node node in GetTree().GetNodesInGroup(Watchman.Group))
        {
            if (node is not Watchman guard) continue;
            Color state = guard.Current switch
            {
                StateKind.Alert => new Color(0.9f, 0.15f, 0.1f),
                StateKind.Investigate => new Color(1f, 0.75f, 0.2f),
                StateKind.Search => new Color(0.95f, 0.5f, 0.15f),
                _ => new Color(0.85f, 0.85f, 0.85f),
            };
            Vector3 eyes = guard.EyesPosition;
            Vector3 ground = new(eyes.X, guard.GlobalPosition.Y + 0.05f, eyes.Z);
            Vector3 forward = -guard.GlobalBasis.Z;
            forward = new Vector3(forward.X, 0, forward.Z).Normalized();
            float half = Mathf.DegToRad(guard.Perception.Profile.ViewHalfAngleDegrees);

            // Cone: two edges and an arc at full range.
            Vector3 left = forward.Rotated(Vector3.Up, half) * guard.Perception.Profile.ViewRange;
            Vector3 right = forward.Rotated(Vector3.Up, -half) * guard.Perception.Profile.ViewRange;
            Line(ground, ground + left, state);
            Line(ground, ground + right, state);
            const int arc = 16;
            for (int i = 0; i < arc; i++)
            {
                Vector3 a = forward.Rotated(Vector3.Up, Mathf.Lerp(half, -half, i / (float)arc)) * guard.Perception.Profile.ViewRange;
                Vector3 b = forward.Rotated(Vector3.Up, Mathf.Lerp(half, -half, (i + 1) / (float)arc)) * guard.Perception.Profile.ViewRange;
                Line(ground + a, ground + b, state);
            }
            // Peripheral arc: wide and short.
            float wide = Mathf.DegToRad(guard.Perception.Profile.PeripheralHalfAngleDegrees);
            Line(ground, ground + forward.Rotated(Vector3.Up, wide) * guard.Perception.Profile.PeripheralRange, state with { A = 0.45f });
            Line(ground, ground + forward.Rotated(Vector3.Up, -wide) * guard.Perception.Profile.PeripheralRange, state with { A = 0.45f });
            for (int i = 0; i < arc; i++)
            {
                Vector3 a = forward.Rotated(Vector3.Up, Mathf.Lerp(wide, -wide, i / (float)arc)) * guard.Perception.Profile.PeripheralRange;
                Vector3 b = forward.Rotated(Vector3.Up, Mathf.Lerp(wide, -wide, (i + 1) / (float)arc)) * guard.Perception.Profile.PeripheralRange;
                Line(ground + a, ground + b, state with { A = 0.45f });
            }
            // Presence circle, for the player's current posture.
            float presence = PerceptionRules.PresenceRadius(player?.Crouched ?? false);
            for (int i = 0; i < arc; i++)
            {
                Vector3 a = Vector3.Forward.Rotated(Vector3.Up, Mathf.Tau * i / arc) * presence;
                Vector3 b = Vector3.Forward.Rotated(Vector3.Up, Mathf.Tau * (i + 1) / arc) * presence;
                Line(ground + a, ground + b, state with { A = 0.5f });
            }
            // Hiding places he searches.
            foreach (Vector3 spot in guard.SearchPoints)
            {
                Line(spot + new Vector3(-0.3f, 0.05f, -0.3f), spot + new Vector3(0.3f, 0.05f, 0.3f), new Color(0.6f, 0.4f, 1f, 0.7f));
                Line(spot + new Vector3(-0.3f, 0.05f, 0.3f), spot + new Vector3(0.3f, 0.05f, -0.3f), new Color(0.6f, 0.4f, 1f, 0.7f));
            }
            if (guard.Look != LookPhase.None)
                Line(eyes, guard.LookPoint, new Color(1f, 0.65f, 0.2f, 0.9f));

            float distance = 0f;
            if (player != null)
            {
                Vector3 target = player.GlobalPosition + Vector3.Up;
                distance = eyes.DistanceTo(target);
                var query = PhysicsRayQueryParameters3D.Create(eyes, target, PhysicsLayers.OccluderMask,
                    new Godot.Collections.Array<Rid> { guard.GetRid(), player.GetRid() });
                bool blocked = guard.GetWorld3D().DirectSpaceState.IntersectRay(query).Count > 0;
                Line(eyes, target, blocked ? new Color(0.6f, 0.1f, 0.1f, 0.5f) : new Color(0.3f, 0.9f, 0.4f, 0.8f));
            }
            text.AppendLine($"{guard.Name}  {guard.Current}  sguardo {guard.Look}  sospetto {guard.Suspicion:0.00}  vista {guard.LastVerdict} {guard.LastSight:0.00}  distanza {distance:0.0} m  occhiate {guard.Glances}");
        }

        if (begun) _mesh.SurfaceEnd();
        static string ZoneMark(ViewZone zone) => zone switch { ViewZone.Focal => "F", ViewZone.Peripheral => "p", _ => "" };
        _text.Text = text.ToString().TrimEnd();
    }
}

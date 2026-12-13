using System.Collections.Generic;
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
///
/// Above each guard the step of his alert level and his unrest (CR-025); a line from the point of a shout to whoever heard it (CR-034). In the top right
/// corner the difficulty and progression (D-22): while the panel is on, F4
/// cycles the grade (novice, normal, hard) and F5 the progression (0, 0.5, 1),
/// effective from the next attempt. The texts live here only, in dev/: no
/// localisation keys (a tool, not the game).
/// </summary>
public partial class DebugOverlay : Node
{
    private static readonly StringName Toggle = "debug_overlay";

    /// <summary>Cycles the difficulty while the panel is on (not an input action: a tool of the debug build, D-22).</summary>
    public const Key CycleDifficultyKey = Key.F4;

    /// <summary>Cycles the progression while the panel is on.</summary>
    public const Key CycleProgressionKey = Key.F5;

    private MeshInstance3D _lines;
    private ImmediateMesh _mesh;
    private StandardMaterial3D _material;
    private CanvasLayer _layer;
    private Label _text;
    private Label _corner;
    private readonly List<Label3D> _marks = new();
    private bool _on;

    /// <summary>For each guard, how many shouts he had heard when last looked at and the physics step it changed: the line of a shout fades after <see cref="ShoutLineSeconds"/> (CR-034).</summary>
    private readonly Dictionary<Watchman, (int Heard, ulong Frame)> _shouts = new();

    /// <summary>Seconds the line from a shout to the one who heard it stays drawn.</summary>
    private const double ShoutLineSeconds = 4.0;

    public bool On => _on;

    public override void _Ready()
    {
        if (!OS.IsDebugBuild())
        {
            QueueFree();
            return;
        }
        ProcessMode = ProcessModeEnum.Always;
        // A global must not keep scene objects across a scene change (Architecture 13.11, rule 3).
        GetTree().Connect(SceneTree.SignalName.TreeChanged, Callable.From(DropGoneShouts));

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

        var corner = new PanelContainer();
        _corner = new Label { AutoTranslateMode = AutoTranslateModeEnum.Disabled, HorizontalAlignment = HorizontalAlignment.Right };
        _corner.AddThemeFontSizeOverride("font_size", 18);
        corner.AddChild(_corner);
        _layer.AddChild(corner);
        corner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.Minsize, 24);
        corner.GrowHorizontal = Control.GrowDirection.Begin;
        AddChild(_layer);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(Toggle))
        {
            SetOn(!_on);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!_on || @event is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.PhysicalKeycode == CycleDifficultyKey) CycleDifficulty();
        else if (key.PhysicalKeycode == CycleProgressionKey) CycleProgression();
        else return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Next grade: novice → normal → hard → novice. Effective from the next attempt.</summary>
    public void CycleDifficulty()
    {
        int at = System.Array.IndexOf(DevDifficulty.Names, DevDifficulty.Active);
        string next = DevDifficulty.Names[(at + 1) % DevDifficulty.Names.Length];
        DevDifficulty.Set(next, DevDifficulty.Progression);
    }

    /// <summary>Next progression: 0 → 0.5 → 1 → 0. Effective from the next attempt.</summary>
    public void CycleProgression()
    {
        float[] steps = DevDifficulty.Steps;
        int at = System.Array.FindIndex(steps, s => Mathf.IsEqualApprox(s, DevDifficulty.Progression));
        GameState.Instance.SetProgression(steps[(at + 1) % steps.Length]);
    }

    /// <summary>Forgets the guards whose scene is gone, so the overlay holds no freed node.</summary>
    private void DropGoneShouts()
    {
        if (_shouts.Count == 0) return;
        List<Watchman> gone = null;
        foreach (Watchman guard in _shouts.Keys)
            if (!GodotObject.IsInstanceValid(guard) || !guard.IsInsideTree()) (gone ??= new List<Watchman>()).Add(guard);
        if (gone != null) foreach (Watchman guard in gone) _shouts.Remove(guard);
    }

    public void SetOn(bool on)
    {
        _on = on;
        _lines.Visible = on;
        _layer.Visible = on;
        if (GetTree().GetFirstNodeInGroup(PlayerController.Group) is PlayerController player && player.Sensor != null)
            player.Sensor.RecordRays = on;
        if (!on) _shouts.Clear();
        if (!on) _mesh.ClearSurfaces();
        if (!on) foreach (Label3D mark in _marks) mark.Visible = false;
    }

    public override void _Process(double delta)
    {
        if (!_on) return;
        var player = GetTree().GetFirstNodeInGroup(PlayerController.Group) as PlayerController;
        if (player?.Sensor != null) player.Sensor.RecordRays = true;

        _mesh.ClearSurfaces();
        var text = new StringBuilder();
        text.AppendLine($"F3 debug · {Engine.GetFramesPerSecond()} fps · campana {NoiseBus.AmbientMask:0.00} · seme {RunSeed.Current} · sezione {(GetTree().CurrentScene?.GetNodeOrNull<LevelKit.LevelAttempt>("Attempt")?.Section is { Length: > 0 } section ? section : "inizio")}");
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

        int marks = 0;
        foreach (Node node in GetTree().GetNodesInGroup(Watchman.Group))
        {
            if (node is not Watchman guard) continue;
            Color state = guard.Current switch
            {
                StateKind.Alert => new Color(0.9f, 0.15f, 0.1f),
                StateKind.Investigate => new Color(1f, 0.75f, 0.2f),
                StateKind.Search => new Color(0.95f, 0.5f, 0.15f),
                StateKind.Hunt => new Color(0.8f, 0.3f, 0.75f),
                _ => new Color(0.85f, 0.85f, 0.85f),
            };
            Vector3 eyes = guard.EyesPosition;
            Vector3 ground = new(eyes.X, guard.GlobalPosition.Y + 0.05f, eyes.Z);
            Vector3 forward = -guard.GlobalBasis.Z;
            forward = new Vector3(forward.X, 0, forward.Z).Normalized();
            // The cone of the alert level (CR-025), not the base one.
            float half = Mathf.DegToRad(guard.Perception.ViewHalfAngleDegrees);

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
            AwarenessComponent mind = guard.Awareness;
            text.AppendLine($"  allerta {mind.Level}{(mind.ForcedLevel != null ? " (forzata)" : "")}  inquietudine {mind.Unrest:0.00} = tempo {mind.TimeUnrest:0.00} + eventi {mind.EventUnrest:0.00}" +
                            $"  ({mind.Elapsed:0} s)  cono ±{guard.Perception.ViewHalfAngleDegrees:0.#}°  preavviso {guard.Gaze.ReactionTime:0.00} s");

            // The alert network (CR-034): a line from the point of the shout to whoever heard it.
            if (guard.Allies is { } allies)
            {
                ulong now = Engine.GetPhysicsFrames();
                if (!_shouts.TryGetValue(guard, out var seen) || seen.Heard != allies.ShoutsHeard)
                    _shouts[guard] = seen = (allies.ShoutsHeard, now);
                bool fresh = allies.ShoutsHeard > 0 && (now - seen.Frame) < ShoutLineSeconds * Engine.PhysicsTicksPerSecond;
                if (fresh)
                {
                    Color call = new(1f, 0.3f, 0.85f, 0.95f);
                    Vector3 from = allies.LastShoutHeard + Vector3.Up;
                    Line(from, eyes, call);
                    Line(from + new Vector3(-0.4f, 0, 0), from + new Vector3(0.4f, 0, 0), call);
                    Line(from + new Vector3(0, 0, -0.4f), from + new Vector3(0, 0, 0.4f), call);
                    Line(from + new Vector3(0, -0.4f, 0), from + new Vector3(0, 0.4f, 0), call);
                }
                if (allies.ShoutsGiven > 0 || allies.ShoutsHeard > 0 || allies.CompanionsSeen > 0)
                    text.AppendLine($"  rete: grida date {allies.ShoutsGiven}, udite {allies.ShoutsHeard}{(fresh ? " (linea)" : "")}, compagni visti in perlustrazione {allies.CompanionsSeen}" +
                                    (allies.Searching ? "  [in perlustrazione]" : ""));
            }

            // Above his head: the step of the alert level and unrest (CR-025), never in the HUD (D-07b).
            if (marks == _marks.Count)
            {
                var label = new Label3D
                {
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                    NoDepthTest = true,
                    FixedSize = true,
                    PixelSize = 0.0012f,
                    FontSize = 28,
                    OutlineSize = 8,
                    TopLevel = true,
                    AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                    PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
                };
                AddChild(label);
                _marks.Add(label);
            }
            Label3D mark = _marks[marks++];
            mark.Visible = true;
            mark.Modulate = state;
            mark.GlobalPosition = guard.GetGlobalTransformInterpolated().Origin + Vector3.Up * 2.3f;
            mark.Text = $"gradino {(int)mind.Level}/{(int)AlertLevel.Hunting} {mind.Level} · {mind.Unrest:0.00}";
        }
        for (int i = marks; i < _marks.Count; i++) _marks[i].Visible = false;

        _corner.Text = $"difficoltà {DevDifficulty.Active} · avanzamento {DevDifficulty.Progression:0.##}\n" +
                       $"F4 difficoltà · F5 avanzamento (dal prossimo tentativo)";

        if (begun) _mesh.SurfaceEnd();
        static string ZoneMark(ViewZone zone) => zone switch { ViewZone.Focal => "F", ViewZone.Peripheral => "p", _ => "" };
        _text.Text = text.ToString().TrimEnd();
    }
}

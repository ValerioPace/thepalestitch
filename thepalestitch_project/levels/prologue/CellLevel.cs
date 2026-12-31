using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.UI;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// The cell, where the prologue ends (M2.21, Design n. 9 §8). Two seconds of
/// black: it was one more death. Then a drop, the moon through a grating, the
/// thief on the straw. He gets up by himself, can take three steps, the gaoler
/// speaks from outside; black again, and the title of chapter one. The attempt
/// is won: the save goes and the game returns to the menu.
/// </summary>
public partial class CellLevel : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    [Export] public NodePath HudPath;
    [Export] public NodePath AttemptPath;
    /// <summary>The drop that falls, in the visual scene.</summary>
    [Export] public NodePath DropPath;
    /// <summary>Seconds of black and silence before anything is seen.</summary>
    [Export] public float BlackSeconds = 2f;
    /// <summary>Seconds in which the dark thins out.</summary>
    [Export] public float FadeSeconds = 1.2f;
    /// <summary>Seconds on the straw, from the end of the black.</summary>
    [Export] public float LyingSeconds = 6f;
    /// <summary>Seconds on his feet before the gaoler speaks, and how long his words stay.</summary>
    [Export] public float GaolerAfter = 4f;
    [Export] public float GaolerSeconds = 5f;
    /// <summary>Seconds of the title before the menu, and of each half of the fade to it.</summary>
    [Export] public double TitleSeconds = 6.0;
    [Export] public float EndFade = 1.2f;

    public const string ScenePath = "res://levels/prologue/cell.tscn";
    public const string SectionCell = "cell";

    private const string Gaoler = "CELL_GAOLER", Title = "CHAPTER_ONE_TITLE", Body = "CHAPTER_ONE_BODY";
    /// <summary>Lying on his back (presentation): radians, height; seconds to get up; seconds from a drop to the next.</summary>
    private const float Lying = Mathf.Pi / 2f, LyingHeight = 0.32f, RiseSeconds = 1.4f, DropEvery = 1.9f;

    private PlayerController _player;
    private Hud _hud;
    private LevelAttempt _attempt;
    private Node3D _drop;
    private ColorRect _black;
    private float _dropFrom;
    private bool _spoken;

    /// <summary>Seconds since the scene started, summed in the physics step.</summary>
    public float Seconds { get; private set; }
    public bool OnHisFeet { get; private set; }
    public bool Ended { get; private set; }

    /// <summary>Raised once, when the title of chapter one shows: the prologue is over.</summary>
    public event Action Finished;

    private float UpAt => BlackSeconds + LyingSeconds;

    public override void _Ready()
    {
        _attempt = GetNode<LevelAttempt>(AttemptPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _hud = GetNodeOrNull<Hud>(HudPath);
        _drop = GetNodeOrNull<Node3D>(DropPath);
        _dropFrom = _drop?.Position.Y ?? 0f;
        _player.JumpEnabled = false;
        _player.InputLocked = true;
        PoseLying(1f);
        var layer = new CanvasLayer { Name = "Black", Layer = 90 };
        _black = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        _black.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(_black);
        AddChild(layer);
        Connect(Node.SignalName.Ready, Callable.From(OnLevelReady), (uint)ConnectFlags.OneShot);
    }

    private void OnLevelReady()
    {
        if (_attempt.Section.Length == 0) _attempt.EnterSection(SectionCell);
        _hud?.SetObjective("");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Ended) return;
        Seconds += (float)delta;
        if (!OnHisFeet && Seconds >= UpAt + RiseSeconds)
        {
            OnHisFeet = true;
            _player.InputLocked = false;
        }
        if (!OnHisFeet) return;
        float up = Seconds - UpAt - RiseSeconds;
        if (!_spoken && up >= GaolerAfter)
        {
            _spoken = true;
            _hud?.Notify(Gaoler, GaolerSeconds);
        }
        if (up >= GaolerAfter + GaolerSeconds) End();
    }

    /// <summary>The dark thins out, the drop falls, he gets up (presentation only).</summary>
    public override void _Process(double delta)
    {
        _black.Color = new Color(0f, 0f, 0f, Ended ? 1f : Mathf.Clamp(1f - (Seconds - BlackSeconds) / FadeSeconds, 0f, 1f));
        if (_drop != null)
        {
            float t = Mathf.PosMod(Seconds - BlackSeconds, DropEvery);
            float y = _dropFrom - 4.9f * t * t;
            _drop.Visible = y > 0f && Seconds > BlackSeconds;
            _drop.Position = _drop.Position with { Y = Mathf.Max(0f, y) };
        }
        if (!OnHisFeet) PoseLying(1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((Seconds - UpAt) / RiseSeconds, 0f, 1f)));
        else if (_player.Visual.Rotation.X != 0f) PoseLying(0f);
    }

    private void PoseLying(float share)
    {
        _player.Visual.Rotation = new Vector3(Lying * share, share > 0f ? 0f : _player.Visual.Rotation.Y, 0f);
        _player.Visual.Position = new Vector3(0f, LyingHeight * share, 0f);
    }

    /// <summary>Black, and the title: the attempt is won, the save is deleted.</summary>
    private void End()
    {
        Ended = true;
        _player.InputLocked = true;
        _attempt.End();
        Finished?.Invoke();
        _hud?.ShowBanner(Title, Body);
        // The words stay over the black, which is above the HUD's layer.
        if (_hud != null) _hud.Layer = _black.GetParent<CanvasLayer>().Layer + 1;
        var timer = new Timer { WaitTime = TitleSeconds, OneShot = true, ProcessMode = ProcessModeEnum.Always };
        timer.Timeout += () => SceneRouter.Instance?.GoHome(EndFade);
        AddChild(timer);
        timer.Start();
    }
}

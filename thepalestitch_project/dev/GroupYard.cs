using Godot;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.UI;

namespace ThePaleStitch.Dev;

/// <summary>
/// The group test yard (M1.7, CR-034): a walled graybox with two crossing rounds,
/// a gate with a sentry post and two dark hiding places. It does for the
/// scenarios what a level does for the game, and nothing more. Since M2.4 the
/// cycle of the attempt (a seed per attempt, the navigation mesh baked at load,
/// the alarm that ends the attempt and restarts it) is the
/// <see cref="LevelAttempt"/> node <c>Attempt</c> (ADR-023), as in the prologue.
/// It knows no level (Architecture §13): it lives in dev/ and uses shared/ only.
/// </summary>
public partial class GroupYard : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    [Export] public NodePath HudPath;
    [Export] public NodePath AttemptPath;

    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private LevelAttempt _attempt;

    /// <summary>True once an actor of the yard has raised the alarm: the attempt is over (read by GroupBench).</summary>
    public bool Over => _attempt != null && _attempt.Over;

    public override void _Ready()
    {
        _player = GetNodeOrNull<PlayerController>(PlayerPath);
        _rig = GetNodeOrNull<CameraRig>(RigPath);
        _hud = GetNodeOrNull<Hud>(HudPath);
        _attempt = GetNode<LevelAttempt>(AttemptPath);
        _attempt.Caught += OnCaught;
    }

    public override void _ExitTree()
    {
        if (_attempt != null) _attempt.Caught -= OnCaught;
    }

    /// <summary>The attempt caught the player: the yard stops him and shows the banner; the attempt restarts it.</summary>
    private void OnCaught(Node actor)
    {
        if (_rig is { FirstPerson: true }) _rig.ExitFirstPerson();
        if (_player != null) _player.InputLocked = true;
        _hud?.ShowBanner("CAUGHT_TITLE", "CAUGHT_BODY");
    }
}

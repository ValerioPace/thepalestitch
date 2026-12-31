using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;
using ThePaleStitch.UI;

namespace ThePaleStitch.Dev;

/// <summary>
/// The yard where the dam is tried (M2.19, CR-065, D-62): a stretch of drain
/// with two sluices, the boards across and the rope. It does what a level does:
/// first person at work, the hints, the trade, the water that hurts. It knows
/// no level (Architecture §13). F6 plays it.
/// </summary>
public partial class DamYard : Node3D
{
    private PlayerController _player;
    private CameraRig _rig;
    private Hud _hud;
    private Node3D _look, _boards;
    private MeshInstance3D _water;
    private float _full;

    public Dam Dam { get; private set; }
    /// <summary>Health the water took; negative = it has not come yet.</summary>
    public float Damage { get; private set; } = -1f;
    /// <summary>The boards are gone and he can go on.</summary>
    public bool Clear => Damage >= 0f && _player.Alive;

    public override void _EnterTree() => RunSeed.Begin();

    public override void _ExitTree() => NoiseBus.Reset();

    public override void _Ready()
    {
        NoiseBus.Reset();
        _player = GetNode<PlayerController>("Player");
        _rig = GetNode<CameraRig>("CameraRig");
        _hud = GetNode<Hud>("Hud");
        _look = GetNode<Node3D>("Look");
        _boards = GetNode<Node3D>("Look/Boards");
        _water = GetNode<MeshInstance3D>("Look/Water");
        _full = 1.6f;
        Dam = GetNode<Dam>("Dam");
        Dam.HoldsOn = () => Input.IsActionPressed(InputActions.Interact);
        Dam.Drained += OnDrained;
        Dam.Gave += OnGave;
        foreach (GrooveLock sluice in Dam.Sluices)
        {
            Arm(sluice);
            sluice.Started += OnWork;
            sluice.Left += OnLeft;
        }
        Dam.Line.Started += OnWork;
        Dam.Line.Left += OnLeft;
        ShowWater();
        _hud.SetObjective("");
    }

    /// <summary>What the trade changes, as every level does (D-54).</summary>
    private void Arm(GrooveLock sluice)
    {
        TradeTraitsDef traits = _player.Traits;
        string trade = _player.Profile.TradeId;
        sluice.WidthScale = traits.Of(traits.GrooveWidthScale, trade, 1f);
        sluice.PushScale = traits.Of(traits.GroovePushScale, trade, 1f);
        sluice.WarningScale = traits.Of(traits.WaterWarnScale, trade, 1f);
        sluice.SlipScale = traits.Of(traits.SlipLossScale, trade, 1f);
    }

    private void OnWork(HandWork work)
    {
        if (work.StandPoint is { } stand)
        {
            _player.GlobalPosition = stand + Vector3.Up * 0.02f;
            _player.Velocity = Vector3.Zero;
            _player.ResetPhysicsInterpolation();
        }
        _hud.SetContextHint(work is TensionLine ? "HINT_ROPE" : "HINT_SLUICE");
        _hud.SetFirstPerson(true);
        _rig.EnterFirstPerson(work.GlobalPosition, scripted: true);
    }

    private void OnLeft(HandWork work)
    {
        _hud.SetContextHint("");
        _hud.SetFirstPerson(false);
        _rig.ExitFirstPerson();
    }

    private void OnDrained(int open)
    {
        for (int i = 0; i < Dam.Sluices.Count; i++)
            _look.GetNode<Node3D>(i == 0 ? "StreamNorth" : "StreamSouth").Visible = Dam.Sluices[i].IsOpen;
    }

    private void OnGave(float damage, bool lost)
    {
        Damage = damage;
        _boards.Visible = _water.Visible = false;
        GetNode<CollisionShape3D>("World/Boards/Shape").Disabled = true;
        if (damage > 0f) _player.Wound(damage, Dam.Def.StaggerSeconds);
        if (!_player.Alive) _player.InputLocked = true;
    }

    public override void _Process(double delta)
    {
        if (!Dam.HasGiven) ShowWater();
    }

    private void ShowWater()
    {
        float height = Mathf.Max(0.05f, _full * Dam.Level);
        _water.Scale = new Vector3(1f, height, 1f);
        _water.Position = _water.Position with { Y = height / 2f };
    }
}

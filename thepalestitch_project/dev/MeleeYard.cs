using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// The yard where the fight is tried (M2.20, CR-070; ORDINE M2.20 §4): a
/// corridor as wide as the drain (2.6 m) that bends into a court of 16 m by 16. It is
/// a stage for scenarios and for a look in the editor (F6), not a level: whoever
/// uses it puts the enemies in. It knows no level (Architecture §13).
/// </summary>
public partial class MeleeYard : Node3D
{
    /// <summary>West end of the corridor, its bend, and the middle of the court (feet).</summary>
    public static readonly Vector3 CorridorWest = new(-22f, 0.05f, 0f), CorridorEast = new(-4f, 0.05f, 0f), Court = new(-4f, 0.05f, 16f);

    private PlayerController _player;

    public MeleeRing Ring { get; private set; }
    public StaffPickup Pickup { get; private set; }

    /// <summary>Times the ring said that the staff had broken.</summary>
    public int StaffsBroken { get; private set; }

    public override void _EnterTree()
    {
        RunSeed.Begin();
        GameEvents.HealthChanged += OnHealth;
    }

    public override void _ExitTree()
    {
        GameEvents.HealthChanged -= OnHealth;
        NoiseBus.Reset();
    }

    public override void _Ready()
    {
        NoiseBus.Reset();
        _player = GetNode<PlayerController>("Player");
        Ring = GetNode<MeleeRing>("Ring");
        Pickup = GetNode<StaffPickup>("Staff");
        Ring.StaffBroke += () => StaffsBroken++;
    }

    /// <summary>He is dead: he stays where he is. The scenarios read it; with F6 the scene is started again by hand.</summary>
    private void OnHealth(float value, float max)
    {
        if (value <= 0f && _player != null) _player.InputLocked = true;
    }

    /// <summary>A nest of rats, asleep, at a point of the yard.</summary>
    public RatNest AddNest(Vector3 at, int rats)
    {
        var nest = GD.Load<PackedScene>("res://shared/level_kit/rats/RatNest.tscn").Instantiate<RatNest>();
        nest.Name = $"Nest{GetChildCount()}";
        nest.Count = rats;
        nest.RingPath = "../Ring";
        nest.Position = at;
        AddChild(nest);
        return nest;
    }

    /// <summary>A man with a sword at a point of the yard.</summary>
    public Swordsman AddMan(Vector3 at)
    {
        var man = GD.Load<PackedScene>("res://shared/level_kit/melee/Swordsman.tscn").Instantiate<Swordsman>();
        man.Name = $"Man{GetChildCount()}";
        man.RingPath = "../Ring";
        man.Position = at;
        AddChild(man);
        return man;
    }

    /// <summary>Puts the player somewhere, still.</summary>
    public void Put(Vector3 feet, float yawDegrees = 0f)
    {
        _player.GlobalPosition = feet;
        _player.Velocity = Vector3.Zero;
        _player.Visual.Rotation = new Vector3(0f, Mathf.DegToRad(yawDegrees), 0f);
        _player.ResetPhysicsInterpolation();
        GetNode<Node3D>("CameraRig").GlobalPosition = feet;
    }
}

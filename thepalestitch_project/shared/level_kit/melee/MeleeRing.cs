using System;
using System.Collections.Generic;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The fight of a scene (M2.20, CR-070; Design n. 9 §6): who can be struck, who
/// attacks now, and the trail of the man they are after. One in a scene is
/// enough; rats, swordsmen and the staff to pick up point to it.
///
/// <b>Who attacks.</b> A foe asks (<see cref="Ask"/>) before he gets ready for a
/// blow and gives his turn back when it is over: at most
/// <see cref="MeleeRingDef.MostAttackers"/> have it, the others keep their distance.
///
/// <b>The trail.</b> Where the target has walked, a crumb every so often: whoever
/// does not see him follows it. It never leads into a wall, and it asks the level
/// for no navigation mesh and no written path.
///
/// Every query uses one ray, made with the scene: nothing is allocated in play.
/// </summary>
[GlobalClass]
public partial class MeleeRing : Node3D
{
    /// <summary>The numbers: <c>ring.tres</c>.</summary>
    [Export] public MeleeRingDef Def { get; set; }

    /// <summary>
    /// Whom they are after. The level may set it; left alone, it is the first
    /// <see cref="IMeleeTarget"/> among the things that can be perceived: the player.
    /// </summary>
    public IMeleeTarget Target { get; set; }

    /// <summary>× the health every bite and blow takes, from the difficulty.</summary>
    public float DamageScale { get; set; } = 1f;

    /// <summary>The staff has broken, once per staff: the level hears it here.</summary>
    public event Action StaffBroke;

    /// <summary>One of them is down (a man: alive, gravely hurt, a witness).</summary>
    public event Action<IMeleeFoe> Fell;

    /// <summary>The ground is looked for this far above and below a point, metres.</summary>
    private const float GroundAbove = 0.6f, GroundBelow = 0.8f;
    /// <summary>Height of the eyes over the feet when they look for the way, metres: over a kerb, under a crate.</summary>
    private const float EyeHeight = 0.45f;

    private readonly List<IMeleeFoe> _foes = new();
    private readonly List<IMeleeFoe> _attacking = new();
    private RayCast3D _ray;
    private Vector3[] _trail = Array.Empty<Vector3>();
    private int _crumbs;

    /// <summary>Everyone the staff could strike, standing or not.</summary>
    public IReadOnlyList<IMeleeFoe> Foes => _foes;

    /// <summary>How many are attacking now, and the most there have ever been (scenarios).</summary>
    public int Attacking => _attacking.Count;
    public int MostSeenAttacking { get; private set; }

    /// <summary>True once <see cref="Halt"/> was called: nobody moves any more.</summary>
    public bool Halted { get; private set; }

    /// <summary>Whether there is someone alive to go after.</summary>
    public bool Live => !Halted && Target is { Alive: true };

    public override void _Ready()
    {
        _ray = new RayCast3D { Name = "Ray", Enabled = false, TopLevel = true, CollisionMask = PhysicsLayers.OccluderMask };
        AddChild(_ray);
        if (Def == null)
        {
            GD.PushError($"MeleeRing {Name}: Def (ring.tres) is needed.");
            SetPhysicsProcess(false);
            return;
        }
        _trail = new Vector3[Math.Max(1, Def.TrailLength)];
    }

    /// <summary>Ends the fight where it is: the attempt is over.</summary>
    public void Halt() => Halted = true;

    public void Join(IMeleeFoe foe)
    {
        if (!_foes.Contains(foe)) _foes.Add(foe);
    }

    public void Leave(IMeleeFoe foe)
    {
        _foes.Remove(foe);
        _attacking.Remove(foe);
    }

    /// <summary>May he attack now? The turn is his until <see cref="Release"/>.</summary>
    public bool Ask(IMeleeFoe foe) => Ask(foe, Def.MostAttackers);

    /// <summary>The same, if no more than <paramref name="most"/> would have it.</summary>
    public bool Ask(IMeleeFoe foe, int most)
    {
        if (_attacking.Contains(foe)) return true;
        if (!Live || !MeleeRules.MayAttack(_attacking.Count, Math.Min(most, Def.MostAttackers))) return false;
        _attacking.Add(foe);
        MostSeenAttacking = Math.Max(MostSeenAttacking, _attacking.Count);
        return true;
    }

    public void Release(IMeleeFoe foe) => _attacking.Remove(foe);

    /// <summary>He is down: his turn is free and the level hears it.</summary>
    public void Down(IMeleeFoe foe)
    {
        Release(foe);
        Fell?.Invoke(foe);
    }

    /// <summary>The bearer's staff has broken.</summary>
    public void BreakStaff() => StaffBroke?.Invoke();

    public override void _PhysicsProcess(double delta)
    {
        Target ??= FindTarget();
        if (Target == null) return;
        Vector3 feet = Target.Feet;
        int upon = 0;
        for (int i = 0; i < _foes.Count; i++)
            if (!_foes[i].IsMan && _foes[i].Standing && _foes[i].Roused && _foes[i].Place.DistanceSquaredTo(feet) <= Def.SwarmMetres * Def.SwarmMetres) upon++;
        Target.Hamper(RatRules.Pace(Halted ? 0 : upon, Def.SwarmCount, Def.SwarmPace));
        if (_crumbs > 0 && Crumb(_crumbs - 1).DistanceSquaredTo(feet) < Def.TrailSpacing * Def.TrailSpacing) return;
        _trail[_crumbs % _trail.Length] = feet;
        _crumbs++;
    }

    private IMeleeTarget FindTarget()
    {
        foreach (Node node in GetTree().GetNodesInGroup(Perceivables.Group))
            if (node is IMeleeTarget target) return target;
        return null;
    }

    /// <summary>Number of the newest crumb of the trail; −1 with none.</summary>
    public int Newest => _crumbs - 1;

    /// <summary>Whether crumb <paramref name="number"/> is still kept.</summary>
    public bool Kept(int number) => number >= 0 && number < _crumbs && number >= _crumbs - _trail.Length;

    /// <summary>Where crumb <paramref name="number"/> is: only a <see cref="Kept"/> one.</summary>
    public Vector3 Crumb(int number) => _trail[number % _trail.Length];

    /// <summary>The newest crumb he sees from <paramref name="feet"/>, or −1.</summary>
    public int CrumbSeenFrom(Vector3 feet) => CrumbSeenFrom(feet, Newest);

    /// <summary>The same, none newer than <paramref name="last"/>.</summary>
    public int CrumbSeenFrom(Vector3 feet, int last)
    {
        for (int i = Math.Min(last, Newest); Kept(i); i--)
            if (Clear(feet, Crumb(i))) return i;
        return -1;
    }

    /// <summary>Corners of the trail from crumb <paramref name="number"/> to the target.</summary>
    public int CornersFrom(int number)
    {
        const float degrees = 50f;
        var held = System.Numerics.Vector2.Zero;
        int corners = 0;
        // Two crumbs at a time: a man who sways turns no corner.
        for (int i = Math.Max(number, _crumbs - _trail.Length); Kept(i + 2); i++)
        {
            Vector3 step = Crumb(i + 2) - Crumb(i);
            if (RatRules.Turns(ref held, new System.Numerics.Vector2(step.X, step.Z), degrees)) corners++;
        }
        return corners;
    }

    /// <summary>Whether nothing of the world stands between two pairs of feet.</summary>
    public bool Clear(Vector3 feetA, Vector3 feetB)
    {
        Vector3 up = Vector3.Up * EyeHeight;
        return !Meets(feetA + up, feetB + up);
    }

    /// <summary>The ground under a point; false over a drop.</summary>
    public bool Ground(Vector3 feet, out float height)
    {
        bool found = Meets(feet + Vector3.Up * GroundAbove, feet + Vector3.Down * GroundBelow);
        height = found ? _ray.GetCollisionPoint().Y : feet.Y;
        return found;
    }

    private bool Meets(Vector3 from, Vector3 to)
    {
        _ray.GlobalPosition = from;
        _ray.TargetPosition = to - from;
        _ray.ForceRaycastUpdate();
        return _ray.IsColliding();
    }
}

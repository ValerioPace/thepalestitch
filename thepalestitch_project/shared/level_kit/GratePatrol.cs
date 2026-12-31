using System;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The watch that passes over a grating (M2.16, Design n. 9 §3): at a steady
/// beat a lantern comes (its glow grows for <see cref="WarnSeconds"/>, and sees
/// nobody yet), stands there <see cref="Seconds"/>, and goes. Whoever is under it
/// meanwhile, within <see cref="Radius"/> on the flat, is seen:
/// <see cref="Spotted"/>, once for this grating.
///
/// Where the round starts comes from the seed of the attempt and the node's
/// name (G8). It knows no player: the level hands it the man. The lantern is the
/// <see cref="Light3D"/> at <see cref="LightPath"/>, whose energy in the scene is the
/// full one; it counts for the light sensor like any other. The numbers are in the scene (G4).
/// </summary>
[GlobalClass]
public partial class GratePatrol : Node3D
{
    [Export] public NodePath LightPath;
    /// <summary>Seconds from one passage to the next.</summary>
    [Export] public float Every;
    /// <summary>Seconds the lantern stands over the grating.</summary>
    [Export] public float Seconds;
    /// <summary>Seconds before, in which its glow can be seen coming.</summary>
    [Export] public float WarnSeconds;
    /// <summary>Radius of what it lights on the ground, metres.</summary>
    [Export] public float Radius;

    /// <summary>They have seen him under the grating, once.</summary>
    public event Action<GratePatrol> Spotted;

    /// <summary>The glow of the lantern now, 0..1.</summary>
    public float Glow { get; private set; }
    /// <summary>True once he has been seen here.</summary>
    public bool Seen { get; private set; }

    private Light3D _light;
    private float _full;
    private float _clock;
    private Node3D _man;

    public override void _Ready()
    {
        _light = GetNodeOrNull<Light3D>(LightPath);
        if (_light == null || !(Every > 0f))
        {
            GD.PushError($"GratePatrol {Name}: LightPath and an Every above 0 are needed.");
            SetPhysicsProcess(false);
            return;
        }
        _full = _light.LightEnergy;
        _clock = (float)RunSeed.For(Name).NextDouble() * Every;
        Shine();
    }

    /// <summary>Whom it looks for; null = nobody.</summary>
    public void Watch(Node3D man) => _man = man;

    /// <summary>Seconds until the lantern stands there, 0 while it does (scenarios).</summary>
    public float Until => Mathf.Max(0f, Every - Seconds - _clock % Every);

    public override void _PhysicsProcess(double delta)
    {
        _clock += (float)delta;
        Shine();
        if (Seen || _man == null || !CanalRules.Shines(Glow)) return;
        Vector3 off = _man.GlobalPosition - GlobalPosition;
        if (new Vector2(off.X, off.Z).Length() > Radius) return;
        Seen = true;
        Spotted?.Invoke(this);
    }

    private void Shine()
    {
        Glow = CanalRules.Glow(_clock, Every, Seconds, WarnSeconds);
        // The coming lantern is dimmer than a proportion would say: standing there must be unmistakable.
        _light.LightEnergy = _full * (CanalRules.Shines(Glow) ? 1f : 0.35f * Glow);
        _light.Visible = Glow > 0f;
    }
}

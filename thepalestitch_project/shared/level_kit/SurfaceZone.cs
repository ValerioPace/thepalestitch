using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>Whoever wants to know the ground underfoot (the player's footsteps).</summary>
public interface ISurfaceWalker
{
    void EnterSurface(SurfaceZone zone);
    void ExitSurface(SurfaceZone zone);
}

public enum SurfaceType
{
    Cobble,
    Straw,
    Gravel,
    Wood,
    Mud,
    /// <summary>Worn boards that creak (the middle of the worn steps, M2.4, S4).</summary>
    CreakingWood,
    /// <summary>Boards along the wall, where they do not give (M2.4, S4).</summary>
    WallWood,
    /// <summary>Roof tiles (M2.14): as loud as cobbles, only the name differs.</summary>
    Tiles,
    /// <summary>Running water, ankle deep (M2.16, the abbey channel).</summary>
    Water,
}

/// <summary>
/// An area of floor with its own footstep loudness. Where zones overlap the
/// one with the highest Area3D priority wins (planks laid over gravel).
/// Ground outside every zone counts as cobbles.
/// </summary>
public partial class SurfaceZone : Area3D
{
    [Export] public SurfaceType Surface = SurfaceType.Cobble;

    public float NoiseMultiplier => Loudness(Surface);

    public static float Loudness(SurfaceType surface) => surface switch
    {
        SurfaceType.Straw => 0.45f,
        SurfaceType.Mud => 0.70f,
        SurfaceType.Cobble => 1.00f,
        SurfaceType.Wood => 1.25f,
        SurfaceType.Gravel => 1.60f,
        SurfaceType.CreakingWood => 1.60f,
        SurfaceType.WallWood => 0.70f,
        SurfaceType.Tiles => 1.00f,
        SurfaceType.Water => 1.50f,
        _ => 1.00f,
    };

    public static string NameKey(SurfaceType surface) => NameKeys[(int)surface];

    /// <summary>Translation keys by surface, built once (the HUD reads them every step).</summary>
    private static readonly string[] NameKeys = System.Array.ConvertAll(
        System.Enum.GetValues<SurfaceType>(), s => $"SURFACE_{s.ToString().ToUpperInvariant()}");

    public override void _Ready()
    {
        BodyEntered += body => { if (body is ISurfaceWalker walker) walker.EnterSurface(this); };
        BodyExited += body => { if (body is ISurfaceWalker walker) walker.ExitSurface(this); };
    }
}

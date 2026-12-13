using System;

namespace ThePaleStitch.LevelKit;

/// <summary>Kinds of module of the modular kit (M2.4, D-24); the values are written in the definitions (.tres): append only.</summary>
public enum ModuleKind
{
    Wall,
    Corner,
    WallDoor,
    WallWindow,
    Floor,
    StairRamp,
    RoofPitch,
}

/// <summary>
/// The pure rules of the modular kit (M2.4, D-24, plan of M2 §3 rule 5): the
/// grid (2 m in plan, 3 m per storey, 0.5 m sub-grid), the measures of the
/// modules, and the checks a building made of modules must pass (on the grid,
/// inside its envelope, under the moon's shadow plane). No Godot types, so the
/// unit tests compile it in.
/// </summary>
public static class ModuleRules
{
    /// <summary>Grid in plan (D-24).</summary>
    public const float Plan = 2f;
    /// <summary>Height of a storey (D-24).</summary>
    public const float Storey = 3f;
    /// <summary>Sub-grid (D-24): every module origin lies on it.</summary>
    public const float SubGrid = 0.5f;
    /// <summary>Tolerance of the grid checks, in metres.</summary>
    public const float Epsilon = 0.001f;

    /// <summary>Wall: 2 m long, one storey high, 0.5 m thick.</summary>
    public const float WallLength = 2f, WallHeight = 3f, WallThickness = 0.5f;
    /// <summary>Opening of the wall with a door: 1.0 × 2.0 m, from the floor.</summary>
    public const float DoorWidth = 1f, DoorHeight = 2f;
    /// <summary>Opening of the wall with a window: 1.0 × 1.0 m, sill at 1.0 m.</summary>
    public const float WindowWidth = 1f, WindowHeight = 1f, WindowSill = 1f;
    /// <summary>Floor slab: 2 × 2 m, 0.5 m thick; its top is the walking level.</summary>
    public const float SlabSize = 2f, SlabThickness = 0.5f;
    /// <summary>Stair ramp: 2 m wide, 3.6 m long in plan, twelve risers of 0.25 m.</summary>
    public const float RampWidth = 2f, RampRun = 3.6f, Riser = 0.25f;
    /// <summary>Risers of a ramp: one storey.</summary>
    public const int RampRisers = 12;
    /// <summary>Roof pitch: 2 × 2 m in plan, rising 1 m from the eave to the ridge.</summary>
    public const float RoofRun = 2f, RoofRise = 1f;
    /// <summary>Steepest floor the player walks on (CharacterBody3D floor_max_angle, Godot default).</summary>
    public const float MaxWalkableDegrees = 45f;

    /// <summary>Height climbed by a ramp.</summary>
    public static float RampRise => RampRisers * Riser;

    /// <summary>Slope of a ramp, in degrees (≈ 39.8°).</summary>
    public static float RampDegrees => (float)(Math.Atan2(RampRise, RampRun) * 180.0 / Math.PI);

    /// <summary>True if <paramref name="v"/> is a multiple of <paramref name="step"/>.</summary>
    public static bool OnStep(float v, float step)
    {
        double k = Math.Round(v / step);
        return Math.Abs(v - k * step) <= Epsilon;
    }

    /// <summary>True if the value lies on the 0.5 m sub-grid.</summary>
    public static bool OnSubGrid(float v) => OnStep(v, SubGrid);

    /// <summary>True if a module origin lies on the sub-grid in all three axes.</summary>
    public static bool OnGrid(float x, float y, float z) => OnSubGrid(x) && OnSubGrid(y) && OnSubGrid(z);

    /// <summary>True if a yaw, in degrees, is a multiple of 90°.</summary>
    public static bool RightAngle(float yawDegrees) => OnStep(yawDegrees, 90f);

    /// <summary>True if an opening of <paramref name="width"/> × <paramref name="height"/> from <paramref name="sill"/> fits in a wall module with posts on both sides.</summary>
    public static bool OpeningFits(float width, float height, float sill) =>
        width > 0f && height > 0f && sill >= 0f && width < WallLength - Epsilon && sill + height <= WallHeight + Epsilon;

    /// <summary>True if the box [min, max] lies inside the envelope [envMin, envMax] (componentwise, with the tolerance).</summary>
    public static bool Inside((float X, float Y, float Z) min, (float X, float Y, float Z) max,
                              (float X, float Y, float Z) envMin, (float X, float Y, float Z) envMax) =>
        min.X >= envMin.X - Epsilon && min.Y >= envMin.Y - Epsilon && min.Z >= envMin.Z - Epsilon &&
        max.X <= envMax.X + Epsilon && max.Y <= envMax.Y + Epsilon && max.Z <= envMax.Z + Epsilon;

    /// <summary>
    /// Highest point allowed at (x, z) above a block whose top is <paramref name="top"/>,
    /// so that its shadow under a directional light does not change: the light
    /// travels in plan along (<paramref name="dirX"/>, <paramref name="dirZ"/>) (normalised
    /// here) and drops <paramref name="dropPerMetre"/> metres per metre. A point may rise
    /// above the top by <paramref name="dropPerMetre"/> for each metre that separates it,
    /// along the light, from the upper edges where the light leaves the block
    /// (<paramref name="minX"/>..<paramref name="maxX"/>, <paramref name="minZ"/>..<paramref name="maxZ"/>).
    /// </summary>
    public static float MaxHeightUnderLight(float x, float z, float minX, float maxX, float minZ, float maxZ,
                                            float top, float dirX, float dirZ, float dropPerMetre)
    {
        double len = Math.Sqrt(dirX * dirX + dirZ * dirZ);
        if (len < 1e-6) return top;
        double dx = dirX / len, dz = dirZ / len;
        double t = double.PositiveInfinity;
        if (dx < -1e-6) t = Math.Min(t, (x - minX) / -dx);
        if (dx > 1e-6) t = Math.Min(t, (maxX - x) / dx);
        if (dz < -1e-6) t = Math.Min(t, (z - minZ) / -dz);
        if (dz > 1e-6) t = Math.Min(t, (maxZ - z) / dz);
        if (double.IsInfinity(t) || t < 0) t = 0;
        return (float)(top + dropPerMetre * t);
    }
}

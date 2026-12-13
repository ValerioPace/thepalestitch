using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Definition of one module of the kit (M2.4, plan of M2 §3 rule 5): kind,
/// measures and opening, on the grid of D-24. The colliders are the scene of
/// the same name in <c>shared/level_kit/modules/</c> (<c>wall.tres</c> ↔
/// <c>wall.tscn</c>); the meshes are the Render lane's, in
/// <c>shared/render/modules/</c>. The scenes do not reference their definition:
/// a level never loads a C# resource per module (ADR-022); the unit tests check
/// that each scene matches its definition (<c>ModuleRules</c>).
/// </summary>
[GlobalClass]
public partial class ModuleDef : Resource
{
    /// <summary>What the module is.</summary>
    [Export] public ModuleKind Kind = ModuleKind.Wall;
    /// <summary>Outer measures: width (x), height (y), depth (z), in metres.</summary>
    [Export] public Vector3 Size;
    /// <summary>Opening (door or window): width and height; zero when there is none.</summary>
    [Export] public Vector2 Opening;
    /// <summary>Height of the bottom of the opening above the module's base.</summary>
    [Export] public float OpeningSill;
}

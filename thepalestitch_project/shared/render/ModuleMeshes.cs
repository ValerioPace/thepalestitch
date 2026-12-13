using Godot;
using ThePaleStitch.LevelKit;
using Num = System.Numerics;

namespace ThePaleStitch.Render;

/// <summary>
/// Turns the triangles of <see cref="ModuleMesher"/> into Godot meshes and
/// names the files of the generated modules (M2.1 step 3, D-20, D-24). The
/// generator (<c>dev/kitgen</c>) writes them in <see cref="Folder"/>; the
/// definitions it reads stay in <c>shared/level_kit/modules/</c> (Levels lane,
/// read only).
/// </summary>
public static class ModuleMeshes
{
    /// <summary>Folder of the generated meshes and visual scenes.</summary>
    public const string Folder = "res://shared/render/modules";

    /// <summary>Folder of the module definitions and collider scenes.</summary>
    public const string DefinitionFolder = "res://shared/level_kit/modules";

    /// <summary>Seed of the versioned meshes.</summary>
    public const int DefaultSeed = 1;

    /// <summary>Variants written per module (variant k uses seed + k).</summary>
    public const int DefaultVariants = 2;

    /// <summary>Path of variant <paramref name="variant"/> of a module's mesh.</summary>
    public static string MeshPath(string module, int variant) => $"{Folder}/{module}_v{variant}.tres";

    /// <summary>Path of a module's visual scene.</summary>
    public static string VisualPath(string module) => $"{Folder}/{module}_visual.tscn";

    /// <summary>The measures of a definition, for the pure mesher.</summary>
    public static ModuleMesher.Definition From(ModuleDef def) =>
        new(def.Kind, new Num.Vector3(def.Size.X, def.Size.Y, def.Size.Z),
            new Num.Vector2(def.Opening.X, def.Opening.Y), def.OpeningSill);

    /// <summary>Palette entry of a module kind (EngravingPalette): stone for masonry, wood for the rest.</summary>
    public static int PaletteEntry(ModuleKind kind) => kind switch
    {
        ModuleKind.Floor => 5,
        ModuleKind.StairRamp => 6,
        ModuleKind.RoofPitch => 6,
        _ => 1,
    };

    /// <summary>The mesh of a module for a seed.</summary>
    public static ArrayMesh Build(ModuleDef def, int seed) => ToArrayMesh(ModuleMesher.Build(From(def), seed));

    /// <summary>One flat-shaded surface from generated triangles.</summary>
    public static ArrayMesh ToArrayMesh(ModuleMesher.MeshData data)
    {
        var vertices = new Vector3[data.Vertices.Count];
        var normals = new Vector3[data.Normals.Count];
        for (int i = 0; i < vertices.Length; i++)
        {
            Num.Vector3 v = data.Vertices[i], n = data.Normals[i];
            vertices[i] = new Vector3(v.X, v.Y, v.Z);
            normals[i] = new Vector3(n.X, n.Y, n.Z);
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}

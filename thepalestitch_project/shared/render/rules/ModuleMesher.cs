using System;
using System.Collections.Generic;
using System.Numerics;
using ThePaleStitch.LevelKit;

namespace ThePaleStitch.Render;

/// <summary>
/// Faceted visual meshes of the kit modules, generated from code (M2.1 step 3,
/// D-20, D-24, CR-042 first part). A module's mesh fills exactly the box of
/// its <c>ModuleDef</c> and of its collider scene (same origin convention),
/// is at most <see cref="MaxTriangles"/> triangles, and the same seed gives
/// the same mesh. Stone courses with irregular blocks on walls and corners,
/// planks on floors, steps on the stair, shingle rows on the roof.
///
/// Pure .NET (System.Numerics): the unit tests build every module without
/// Godot; <c>ModuleMeshes</c> turns the triangles into an <c>ArrayMesh</c>.
/// Triangles are listed clockwise seen from outside (Godot's front faces).
/// </summary>
public static class ModuleMesher
{
    /// <summary>Budget of a module (Design n. 2 §3.2).</summary>
    public const int MaxTriangles = 600;

    /// <summary>Depth of the mortar joints and of the irregular relief, metres.</summary>
    public const float Relief = 0.03f;

    /// <summary>Gap between two blocks, metres.</summary>
    public const float Joint = 0.012f;

    /// <summary>A generated mesh: flat-shaded triangles, three vertices each.</summary>
    public sealed class MeshData
    {
        public List<Vector3> Vertices { get; } = new();
        public List<Vector3> Normals { get; } = new();
        public int Triangles => Vertices.Count / 3;

        /// <summary>Smallest box holding every vertex.</summary>
        public (Vector3 Min, Vector3 Max) Bounds()
        {
            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            foreach (Vector3 v in Vertices)
            {
                min = Vector3.Min(min, v);
                max = Vector3.Max(max, v);
            }
            return (min, max);
        }
    }

    /// <summary>Measures of a module, as in its <c>ModuleDef</c>.</summary>
    public readonly record struct Definition(ModuleKind Kind, Vector3 Size, Vector2 Opening, float OpeningSill);

    /// <summary>The box (min, max) of a module in its own space, as its collider scene places it.</summary>
    public static (Vector3 Min, Vector3 Max) Envelope(Definition def)
    {
        Vector3 s = def.Size;
        return def.Kind switch
        {
            ModuleKind.Corner => (Vector3.Zero, s),
            ModuleKind.Floor => (new Vector3(-s.X / 2, -s.Y, -s.Z / 2), new Vector3(s.X / 2, 0f, s.Z / 2)),
            _ => (new Vector3(-s.X / 2, 0f, 0f), new Vector3(s.X / 2, s.Y, s.Z)),
        };
    }

    /// <summary>Builds the mesh of a module with a seed.</summary>
    public static MeshData Build(Definition def, int seed)
    {
        var mesh = new MeshData();
        var random = new SplitMix(seed * 7919 + (int)def.Kind);
        var (min, max) = Envelope(def);
        switch (def.Kind)
        {
            case ModuleKind.Wall:
            case ModuleKind.WallDoor:
            case ModuleKind.WallWindow:
                Wall(mesh, random, def, min, max);
                break;
            case ModuleKind.Corner:
                Pillar(mesh, random, min, max);
                break;
            case ModuleKind.Floor:
                Floor(mesh, random, min, max);
                break;
            case ModuleKind.StairRamp:
                Stair(mesh, random, min, max);
                break;
            case ModuleKind.RoofPitch:
                Roof(mesh, random, min, max);
                break;
        }
        return mesh;
    }

    // ------------------------------------------------------------ modules

    private static void Wall(MeshData mesh, SplitMix random, Definition def, Vector3 min, Vector3 max)
    {
        // Core pieces: the same layout as the colliders (piers, lintel, sill).
        var pieces = new List<(Vector2 Lo, Vector2 Hi)>();
        if (def.Opening.X <= 0f)
            pieces.Add((new Vector2(min.X, min.Y), new Vector2(max.X, max.Y)));
        else
        {
            float half = def.Opening.X / 2f, bottom = min.Y + def.OpeningSill, top = bottom + def.Opening.Y;
            pieces.Add((new Vector2(min.X, min.Y), new Vector2(-half, max.Y)));
            pieces.Add((new Vector2(half, min.Y), new Vector2(max.X, max.Y)));
            pieces.Add((new Vector2(-half, top), new Vector2(half, max.Y)));
            if (bottom > min.Y) pieces.Add((new Vector2(-half, min.Y), new Vector2(half, bottom)));
        }
        foreach (var (lo, hi) in pieces)
            Box(mesh, new Vector3(lo.X, lo.Y, min.Z + Relief), new Vector3(hi.X, hi.Y, max.Z - Relief), faceFront: true, faceBack: true);

        // Stone courses on both faces; one block of the front face touches the envelope.
        Courses(mesh, random, pieces, min.Z, -1f, min, max);
        Courses(mesh, random, pieces, max.Z, +1f, min, max);
    }

    private static void Courses(MeshData mesh, SplitMix random, List<(Vector2 Lo, Vector2 Hi)> pieces,
        float faceZ, float outward, Vector3 min, Vector3 max)
    {
        const int Rows = 5;
        float rowHeight = (max.Y - min.Y) / Rows;
        bool touched = false;
        for (int row = 0; row < Rows; row++)
        {
            float y0 = min.Y + row * rowHeight, y1 = y0 + rowHeight;
            float x = min.X;
            float shift = row % 2 == 0 ? 0f : random.Range(0.15f, 0.35f);
            while (x < max.X - 0.01f)
            {
                float width = (x == min.X && shift > 0f) ? shift : random.Range(0.55f, 0.9f);
                float x1 = MathF.Min(max.X, x + width);
                if (max.X - x1 < 0.2f) x1 = max.X;
                foreach (var (lo, hi) in pieces)
                {
                    // The block, clipped to each core piece it overlaps.
                    float bx0 = MathF.Max(x, lo.X), bx1 = MathF.Min(x1, hi.X);
                    float by0 = MathF.Max(y0, lo.Y), by1 = MathF.Min(y1, hi.Y);
                    if (bx1 - bx0 < 0.05f || by1 - by0 < 0.05f) continue;
                    float depth = touched ? random.Range(0f, Relief) : 0f;
                    touched = true;
                    float outer = faceZ - outward * depth;
                    float inner = faceZ - outward * Relief;
                    Block(mesh,
                        new Vector3(bx0 + (bx0 > min.X ? Joint : 0f), by0 + (by0 > min.Y ? Joint : 0f), MathF.Min(inner, outer)),
                        new Vector3(bx1 - (bx1 < max.X ? Joint : 0f), by1 - (by1 < max.Y ? Joint : 0f), MathF.Max(inner, outer)),
                        outward > 0 ? Face.PosZ : Face.NegZ);
                }
                x = x1;
            }
        }
    }

    private static void Pillar(MeshData mesh, SplitMix random, Vector3 min, Vector3 max)
    {
        // Joints show the core behind the quoins.
        Box(mesh, min + new Vector3(Relief, 0f, Relief), max - new Vector3(Relief, 0f, Relief), true, true, top: false);
        const int Rows = 6;
        float rowHeight = (max.Y - min.Y) / Rows;
        for (int row = 0; row < Rows; row++)
        {
            float y0 = min.Y + row * rowHeight + (row > 0 ? Joint : 0f);
            float y1 = min.Y + (row + 1) * rowHeight - (row < Rows - 1 ? Joint : 0f);
            // Quoins: the first one flush with the envelope, the others set back by up to Relief.
            float d = row == 0 ? 0f : random.Range(0f, Relief);
            Face faces = row == Rows - 1 ? Face.Sides | Face.Top : Face.Sides;
            Cuboid(mesh, new Vector3(min.X + d, y0, min.Z + d), new Vector3(max.X - d, y1, max.Z - d), faces);
        }
    }

    private static void Floor(MeshData mesh, SplitMix random, Vector3 min, Vector3 max)
    {
        Box(mesh, min, new Vector3(max.X, max.Y - Relief, max.Z), faceFront: true, faceBack: true, top: false);
        const int Planks = 5;
        float width = (max.Z - min.Z) / Planks;
        for (int i = 0; i < Planks; i++)
        {
            float z0 = min.Z + i * width + (i > 0 ? Joint : 0f);
            float z1 = min.Z + (i + 1) * width - (i < Planks - 1 ? Joint : 0f);
            float top = i == 0 ? max.Y : max.Y - random.Range(0f, Relief * 0.6f);
            Block(mesh, new Vector3(min.X, max.Y - Relief, z0), new Vector3(max.X, top, z1), Face.Top);
        }
    }

    private static void Stair(MeshData mesh, SplitMix random, Vector3 min, Vector3 max)
    {
        // The steps of ModuleRules: RampRisers risers of Riser metres over the run.
        int steps = ModuleRules.RampRisers;
        float run = (max.Z - min.Z) / steps;
        float rise = (max.Y - min.Y) / steps;
        for (int i = 0; i < steps; i++)
        {
            float z1 = max.Z - i * run;
            float z0 = max.Z - (i + 1) * run;
            float top = min.Y + (i + 1) * rise - (i < steps - 1 ? random.Range(0f, 0.02f) : 0f);
            Block(mesh, new Vector3(min.X, min.Y, z0), new Vector3(max.X, top, z1), Face.All & ~Face.Bottom);
        }
    }

    private static void Roof(MeshData mesh, SplitMix random, Vector3 min, Vector3 max)
    {
        // Wedge: vertical back face at z = min, slope down to y = min at z = max.
        float h = max.Y - min.Y, run = max.Z - min.Z;
        float under = Relief;
        Vector3 a0 = new(min.X, min.Y, min.Z), a1 = new(max.X, min.Y, min.Z);
        Vector3 b0 = new(min.X, max.Y - under, min.Z), b1 = new(max.X, max.Y - under, min.Z);
        Vector3 c0 = new(min.X, min.Y, max.Z), c1 = new(max.X, min.Y, max.Z);
        Quad(mesh, a0, a1, b1, b0, new Vector3(0, 0, -1));                 // back
        Quad(mesh, a0, c0, c1, a1, new Vector3(0, -1, 0));                 // bottom
        Tri(mesh, a0, b0, c0, new Vector3(-1, 0, 0));                      // sides
        Tri(mesh, a1, c1, b1, new Vector3(1, 0, 0));

        // Shingle rows on the slope, each lifted up to the envelope's slope plane.
        const int Rows = 5;
        Vector3 slopeNormal = Vector3.Normalize(new Vector3(0f, run, h));
        for (int row = 0; row < Rows; row++)
        {
            float t0 = (float)row / Rows, t1 = (float)(row + 1) / Rows;
            float x = min.X;
            while (x < max.X - 0.01f)
            {
                float x1 = MathF.Min(max.X, x + random.Range(0.3f, 0.6f));
                if (max.X - x1 < 0.15f) x1 = max.X;
                float lift = row == 0 && x == min.X ? under : random.Range(under * 0.3f, under);
                Vector3 p00 = SlopePoint(min, max, x + Joint, t0, lift - under);
                Vector3 p01 = SlopePoint(min, max, x1 - Joint, t0, lift - under);
                Vector3 p10 = SlopePoint(min, max, x + Joint, t1, lift - under);
                Vector3 p11 = SlopePoint(min, max, x1 - Joint, t1, lift - under);
                Quad(mesh, p00, p01, p11, p10, slopeNormal);
                // Lower edge of the shingle, down to the core slope.
                Vector3 e0 = SlopePoint(min, max, x + Joint, t1, -under);
                Vector3 e1 = SlopePoint(min, max, x1 - Joint, t1, -under);
                if (lift > 0.001f) Quad(mesh, p10, p11, e1, e0, Vector3.Normalize(new Vector3(0f, -h, run)));
                x = x1;
            }
        }
        // Core slope under the shingles.
        Quad(mesh, b0, b1, c1, c0, slopeNormal);
    }

    /// <summary>A point of the roof slope at parameter t (0 top edge, 1 eaves), lifted along the vertical.</summary>
    private static Vector3 SlopePoint(Vector3 min, Vector3 max, float x, float t, float lift)
    {
        float y = max.Y - t * (max.Y - min.Y);
        float z = min.Z + t * (max.Z - min.Z);
        return new Vector3(x, MathF.Min(max.Y, MathF.Max(min.Y, y + lift)), z);
    }

    // ------------------------------------------------------------ primitives

    [Flags]
    private enum Face
    {
        NegX = 1, PosX = 2, Bottom = 4, Top = 8, NegZ = 16, PosZ = 32,
        Sides = NegX | PosX | NegZ | PosZ,
        All = 63,
    }

    /// <summary>A block standing out of a face: its outer face and the four sides around it.</summary>
    private static void Block(MeshData mesh, Vector3 lo, Vector3 hi, Face outer)
    {
        Face faces = outer switch
        {
            Face.PosZ => Face.PosZ | Face.NegX | Face.PosX | Face.Bottom | Face.Top,
            Face.NegZ => Face.NegZ | Face.NegX | Face.PosX | Face.Bottom | Face.Top,
            Face.Top => Face.Top | Face.NegX | Face.PosX | Face.NegZ | Face.PosZ,
            _ => outer,
        };
        Cuboid(mesh, lo, hi, faces);
    }

    private static void Box(MeshData mesh, Vector3 lo, Vector3 hi, bool faceFront, bool faceBack, bool top = true)
    {
        Face faces = Face.NegX | Face.PosX | Face.Bottom;
        if (top) faces |= Face.Top;
        if (faceFront) faces |= Face.PosZ;
        if (faceBack) faces |= Face.NegZ;
        Cuboid(mesh, lo, hi, faces);
    }

    private static void Cuboid(MeshData mesh, Vector3 lo, Vector3 hi, Face faces)
    {
        Vector3 p000 = new(lo.X, lo.Y, lo.Z), p100 = new(hi.X, lo.Y, lo.Z), p010 = new(lo.X, hi.Y, lo.Z), p110 = new(hi.X, hi.Y, lo.Z);
        Vector3 p001 = new(lo.X, lo.Y, hi.Z), p101 = new(hi.X, lo.Y, hi.Z), p011 = new(lo.X, hi.Y, hi.Z), p111 = new(hi.X, hi.Y, hi.Z);
        if (faces.HasFlag(Face.NegX)) Quad(mesh, p000, p001, p011, p010, new Vector3(-1, 0, 0));
        if (faces.HasFlag(Face.PosX)) Quad(mesh, p100, p110, p111, p101, new Vector3(1, 0, 0));
        if (faces.HasFlag(Face.Bottom)) Quad(mesh, p000, p100, p101, p001, new Vector3(0, -1, 0));
        if (faces.HasFlag(Face.Top)) Quad(mesh, p010, p011, p111, p110, new Vector3(0, 1, 0));
        if (faces.HasFlag(Face.NegZ)) Quad(mesh, p000, p010, p110, p100, new Vector3(0, 0, -1));
        if (faces.HasFlag(Face.PosZ)) Quad(mesh, p001, p101, p111, p011, new Vector3(0, 0, 1));
    }

    private static void Quad(MeshData mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
    {
        Tri(mesh, a, b, c, outward);
        Tri(mesh, a, c, d, outward);
    }

    private static void Tri(MeshData mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        if (n.LengthSquared() < 1e-12f) return;
        // Godot's front faces are clockwise: the cross product points inwards.
        if (Vector3.Dot(n, outward) > 0f) (b, c) = (c, b);
        Vector3 normal = Vector3.Normalize(outward);
        mesh.Vertices.Add(a);
        mesh.Vertices.Add(b);
        mesh.Vertices.Add(c);
        mesh.Normals.Add(normal);
        mesh.Normals.Add(normal);
        mesh.Normals.Add(normal);
    }

    /// <summary>Small deterministic generator (SplitMix64): the same seed, the same mesh on every platform.</summary>
    private sealed class SplitMix
    {
        private ulong _state;

        public SplitMix(int seed) => _state = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL;

        public float Next()
        {
            ulong z = _state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return (z >> 40) / (float)(1UL << 24);
        }

        public float Range(float lo, float hi) => lo + (hi - lo) * Next();
    }
}

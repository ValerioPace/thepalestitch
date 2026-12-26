using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace ThePaleStitch.Render;

/// <summary>
/// The dressing of the graybox roofs, generated from code (M2.17, CR-068, D-20):
/// slates on the flat part, courses of tiles falling to the edge, eaves and
/// plain timber framing on the walls, stone courses on the cover, boards on the
/// planks. It takes boxes and bands measured in the scene and gives flat-shaded
/// triangles with a colour per vertex: one mesh and one material per element.
/// The same seed gives the same mesh.
///
/// Two rules against the defects of the first trial (order §6): the flat part
/// is one plane, slates told apart by tone and by a hair of tilt in the normal,
/// so nothing thinner than a pixel flickers in the distance; under the tiles
/// lies a closed surface mitred at 45°, so no corner has a hole.
/// Pure .NET (System.Numerics): <c>dev/kitgen/RoofKitGen</c> writes the files,
/// <c>RoofDressingTests</c> checks shape, envelope and colours.
/// </summary>
public static class RoofMesher
{
    /// <summary>Seed of the versioned meshes.</summary>
    public const int DefaultSeed = 7;

    /// <summary>How far a cap may stick out of the collider of its cover, metres per side (order §2).</summary>
    public const float CapOverhang = 0.05f;

    /// <summary>How far timbers and tiles stick out of the walls, metres.</summary>
    public const float WallRelief = 0.05f;

    /// <summary>Triangles with a normal and a colour (sRGB) per vertex, clockwise seen from outside.</summary>
    public sealed class MeshData
    {
        public List<Vector3> Vertices { get; } = new();
        public List<Vector3> Normals { get; } = new();
        public List<Vector3> Colors { get; } = new();
        public int Triangles => Vertices.Count / 3;

        /// <summary>Smallest box holding every vertex.</summary>
        public (Vector3 Min, Vector3 Max) Bounds() =>
            (Vertices.Aggregate(Vector3.Min), Vertices.Aggregate(Vector3.Max));
    }

    /// <summary>An axis-aligned rectangle of the plan.</summary>
    public readonly record struct Rect(float X0, float Z0, float X1, float Z1)
    {
        public bool Contains(float x, float z) => x > X0 && x < X1 && z > Z0 && z < Z1;
    }

    /// <summary>A building with a walkable roof: its plan, the height of the roof, the colour of its walls.</summary>
    public readonly record struct Roof(Rect Plan, float Top, Vector3 Wall);

    /// <summary>What the boards of a plank look like.</summary>
    public enum BoardState { Sound, Rotten, Yielding }

    // Starting colours of the order (prova.py), sRGB.
    private static readonly Vector3 Slate = new(0.165f, 0.16f, 0.155f);
    private static readonly Vector3 Tile = new(0.62f, 0.40f, 0.32f);
    private static readonly Vector3 Stone = new(0.27f, 0.255f, 0.24f);
    private static readonly Vector3 Timber = new(0.095f, 0.07f, 0.052f);

    private const int Courses = 3;
    private const float TileWidth = 0.36f;
    /// <summary>Height of the lower end of a tile over the slope line, and of its upper end.</summary>
    private const float TileLow = 0.045f, TileHigh = 0.005f;
    /// <summary>The row of ridge tiles where the slope begins: its width and height over the roof.</summary>
    private const float CrestWidth = 0.10f, CrestHeight = 0.01f;

    // ------------------------------------------------------------ measures

    /// <summary>
    /// The strips of a roof from the bands of tiles of the scene. North and
    /// south bands take the whole length, west and east ones stand between them
    /// (Guide §26.20): where two meet at a corner the strips share it on the
    /// 45° line.
    /// </summary>
    public static List<RoofStrip> Strips(Roof roof, IEnumerable<Rect> bands)
    {
        const float Eps = 1e-3f;
        Rect p = roof.Plan;
        var sides = new List<(RoofSide Side, Rect Band)>();
        foreach (Rect b in bands)
        {
            bool alongX = b.X1 - b.X0 > b.Z1 - b.Z0;
            RoofSide side =
                alongX && MathF.Abs(b.Z0 - p.Z0) < Eps ? RoofSide.North :
                alongX && MathF.Abs(b.Z1 - p.Z1) < Eps ? RoofSide.South :
                !alongX && MathF.Abs(b.X0 - p.X0) < Eps ? RoofSide.West :
                !alongX && MathF.Abs(b.X1 - p.X1) < Eps ? RoofSide.East :
                throw new ArgumentException($"band {b} is on no side of the roof {p}");
            float depth = alongX ? b.Z1 - b.Z0 : b.X1 - b.X0;
            if (MathF.Abs(depth - RoofSlope.Width) > Eps)
                throw new ArgumentException($"band {b} is {depth} m wide, the slope is drawn for {RoofSlope.Width}");
            sides.Add((side, b));
        }

        var strips = new List<RoofStrip>();
        foreach (var (side, b) in sides)
        {
            if (side is RoofSide.North or RoofSide.South)
            {
                // A hip where a west or east band starts right behind this end.
                bool Meets(RoofSide other) => sides.Any(o => o.Side == other
                    && (side == RoofSide.North ? MathF.Abs(o.Band.Z0 - b.Z1) < Eps : MathF.Abs(o.Band.Z1 - b.Z0) < Eps)
                    && b.X0 < o.Band.X0 + Eps && b.X1 > o.Band.X1 - Eps);
                strips.Add(new RoofStrip(side, b.X0, b.X1, side == RoofSide.North ? p.Z0 : p.Z1, roof.Top,
                    Meets(RoofSide.West), Meets(RoofSide.East)));
            }
            else
            {
                bool Meets(RoofSide other) => sides.Any(o => o.Side == other
                    && (other == RoofSide.North ? MathF.Abs(o.Band.Z1 - b.Z0) < Eps : MathF.Abs(o.Band.Z0 - b.Z1) < Eps)
                    && o.Band.X0 < b.X0 + Eps && o.Band.X1 > b.X1 - Eps);
                bool north = Meets(RoofSide.North), south = Meets(RoofSide.South);
                strips.Add(new RoofStrip(side, north ? p.Z0 : b.Z0, south ? p.Z1 : b.Z1, side == RoofSide.West ? p.X0 : p.X1, roof.Top, north, south));
            }
        }
        return strips;
    }

    // ------------------------------------------------------------ buildings

    /// <summary>A building, in world coordinates: flat roof, slopes, walls.</summary>
    public static MeshData Building(Roof roof, IReadOnlyList<Rect> bands, int seed)
    {
        var mesh = new MeshData();
        var random = new Random(seed);
        List<RoofStrip> strips = Strips(roof, bands);
        foreach (Rect flat in FlatParts(roof.Plan, bands)) Slates(mesh, random, flat, roof.Top);
        foreach (RoofStrip strip in strips) TileStrip(mesh, random, roof, strip);
        foreach (RoofSide side in Enum.GetValues<RoofSide>()) WallSide(mesh, roof, side, strips);
        return mesh;
    }

    /// <summary>The flat part of a roof: the plan without its bands, in few rectangles.</summary>
    public static List<Rect> FlatParts(Rect plan, IReadOnlyList<Rect> bands)
    {
        List<float> Cuts(float lo, float hi, IEnumerable<float> inner)
        {
            var cuts = new List<float> { lo };
            foreach (float c in inner.Where(c => c > lo + 1e-3f && c < hi - 1e-3f).OrderBy(c => c))
                if (c - cuts[^1] > 1e-3f) cuts.Add(c);
            cuts.Add(hi);
            return cuts;
        }
        List<float> xs = Cuts(plan.X0, plan.X1, bands.SelectMany(b => new[] { b.X0, b.X1 }));
        List<float> zs = Cuts(plan.Z0, plan.Z1, bands.SelectMany(b => new[] { b.Z0, b.Z1 }));
        var free = new bool[xs.Count - 1, zs.Count - 1];
        for (int i = 0; i < xs.Count - 1; i++)
            for (int j = 0; j < zs.Count - 1; j++)
                free[i, j] = !bands.Any(b => b.Contains((xs[i] + xs[i + 1]) / 2f, (zs[j] + zs[j + 1]) / 2f));

        var parts = new List<Rect>();
        while (true)
        {
            // The largest free rectangle first: the middle of the roof stays in one piece.
            float best = 0f;
            (int I0, int J0, int I1, int J1) at = default;
            for (int i0 = 0; i0 < xs.Count - 1; i0++)
                for (int j0 = 0; j0 < zs.Count - 1; j0++)
                {
                    int jEnd = zs.Count - 1;
                    for (int i1 = i0; i1 < xs.Count - 1 && free[i1, j0]; i1++)
                    {
                        int j = j0;
                        while (j < jEnd && free[i1, j]) j++;
                        jEnd = j;
                        float area = (xs[i1 + 1] - xs[i0]) * (zs[jEnd] - zs[j0]);
                        if (area > best + 1e-4f) (best, at) = (area, (i0, j0, i1, jEnd));
                    }
                }
            if (best <= 0f) return parts;
            for (int i = at.I0; i <= at.I1; i++)
                for (int j = at.J0; j < at.J1; j++) free[i, j] = false;
            parts.Add(new Rect(xs[at.I0], zs[at.J0], xs[at.I1 + 1], zs[at.J1]));
        }
    }

    /// <summary>Slates in rows on one plane; under them a dark bed closes the hairlines between two rows.</summary>
    private static void Slates(MeshData mesh, Random random, Rect r, float top)
    {
        Flat(mesh, r, top - 0.03f, Slate * 0.8f, Vector3.UnitY);
        int rows = Math.Max(1, (int)MathF.Round((r.X1 - r.X0) / 0.6f));
        float width = (r.X1 - r.X0) / rows;
        for (int i = 0; i < rows; i++)
        {
            float x0 = r.X0 + i * width, x1 = i == rows - 1 ? r.X1 : x0 + width;
            float z = r.Z0;
            bool first = true;
            while (z < r.Z1 - 1e-3f)
            {
                float length = first && i % 2 == 1 ? Range(random, 0.4f, 0.6f) : Range(random, 0.8f, 1.3f);
                first = false;
                float z1 = r.Z1 - (z + length) < 0.35f ? r.Z1 : z + length;
                var normal = Vector3.Normalize(new Vector3(Range(random, -0.05f, 0.05f), 1f, Range(random, -0.05f, 0.05f)));
                Flat(mesh, new Rect(x0, z, x1, z1), top, Slate * (0.92f + 0.07f * random.Next(3)), normal);
                z = z1;
            }
        }
    }

    // ------------------------------------------------------------ slopes

    private static Vector3 At(RoofStrip s, float along, float fromEdge, float y)
    {
        float across = s.Edge - s.Outward * fromEdge;
        return s.AlongX ? new Vector3(along, y, across) : new Vector3(across, y, along);
    }

    private static Vector3 Out(RoofStrip s) => s.AlongX ? new Vector3(0, 0, s.Outward) : new Vector3(s.Outward, 0, 0);

    private static Vector3 AlongAxis(RoofStrip s) => s.AlongX ? Vector3.UnitX : Vector3.UnitZ;

    /// <summary>The slope line, continued beyond the edge for the overhang of the last course.</summary>
    private static float Line(RoofStrip s, float fromEdge) => s.Top - RoofSlope.Fall * (1f - fromEdge / RoofSlope.Width);

    private static void TileStrip(MeshData mesh, Random random, Roof roof, RoofStrip s)
    {
        const float W = RoofSlope.Width;
        const float Over = -0.04f;
        float Lo(float o) => s.Lo + (s.HipLo ? o : 0f);
        float Hi(float o) => s.Hi - (s.HipHi ? o : 0f);
        Vector3 outward = Out(s);
        Vector3 up = Vector3.UnitY + outward * 0.1f;

        // The closed bed: no hole at a corner or between two tiles.
        Quad(mesh, At(s, Lo(0f), 0f, Line(s, 0f)), At(s, Hi(0f), 0f, Line(s, 0f)), At(s, Hi(W), W, s.Top), At(s, Lo(W), W, s.Top), Tile * 0.4f, up);

        for (int course = 0; course < Courses; course++)
        {
            float o0 = course == 0 ? Over : course * W / Courses, o1 = (course + 1) * W / Courses;
            float y0 = Line(s, o0) + TileLow, y1 = Line(s, o1) + TileHigh;
            float foot = course == 0 ? y0 - 0.06f : Line(s, o0) + TileHigh - 0.01f;
            for (float a = s.Lo - (course % 2 == 1 ? TileWidth / 2f : TileWidth); a < s.Hi + TileWidth; a += TileWidth)
            {
                float a0 = MathF.Max(a, Lo(o0)), b0 = MathF.Min(a + TileWidth, Hi(o0));
                float a1 = MathF.Max(a, Lo(o1)), b1 = MathF.Min(a + TileWidth, Hi(o1));
                Vector3 tone = Tile * (0.72f + 0.14f * random.Next(5));
                if (b0 - a0 < 1e-3f) continue;
                if (b1 < a1) a1 = b1 = a1 > Hi(o1) ? Hi(o1) : Lo(o1);
                Quad(mesh, At(s, a0, o0, y0), At(s, b0, o0, y0), At(s, b1, o1, y1), At(s, a1, o1, y1), tone, up);
                Quad(mesh, At(s, a0, o0, foot), At(s, b0, o0, foot), At(s, b0, o0, y0), At(s, a0, o0, y0), tone * 0.55f, outward);
            }
        }
        // The underside of the overhang.
        float under = Line(s, Over) + TileLow - 0.06f;
        Quad(mesh, At(s, Lo(Over), Over, under), At(s, Hi(Over), Over, under), At(s, Hi(0f), 0f, under), At(s, Lo(0f), 0f, under), Tile * 0.3f, -Vector3.UnitY);

        // The crest: where the slope begins, readable also from behind.
        float inner = W - CrestWidth, crest = s.Top + CrestHeight;
        for (float a = s.Lo; a < s.Hi; a += TileWidth)
        {
            float a0 = MathF.Max(a, Lo(inner)), b0 = MathF.Min(a + TileWidth, Hi(inner));
            float a1 = MathF.Max(a, Lo(W)), b1 = MathF.Min(a + TileWidth, Hi(W));
            if (b0 - a0 < 1e-3f) continue;
            if (b1 < a1) a1 = b1 = a1 > Hi(W) ? Hi(W) : Lo(W);
            Vector3 tone = Tile * (0.95f + 0.08f * random.Next(3));
            Quad(mesh, At(s, a0, inner, crest), At(s, b0, inner, crest), At(s, b1, W, crest), At(s, a1, W, crest), tone, Vector3.UnitY);
            Quad(mesh, At(s, a0, inner, Line(s, inner)), At(s, b0, inner, Line(s, inner)), At(s, b0, inner, crest), At(s, a0, inner, crest), tone * 0.55f, outward);
            Quad(mesh, At(s, a1, W, s.Top), At(s, b1, W, s.Top), At(s, b1, W, crest), At(s, a1, W, crest), tone * 0.55f, -outward);
        }

        // The hip tiles on the 45° lines; each corner belongs to its north or south strip.
        if (s.AlongX)
        {
            if (s.HipLo) Hip(mesh, random, s, s.Lo, 1f);
            if (s.HipHi) Hip(mesh, random, s, s.Hi, -1f);
        }

        // A square end: against the flat roof (a plank rests there) a cheek, at the end of the roof a gable.
        Rect p = roof.Plan;
        float first = s.AlongX ? p.X0 : p.Z0, last = s.AlongX ? p.X1 : p.Z1;
        if (!s.HipLo) End(mesh, s, s.Lo, MathF.Abs(s.Lo - first) < 1e-3f, -1f, roof.Wall);
        if (!s.HipHi) End(mesh, s, s.Hi, MathF.Abs(s.Hi - last) < 1e-3f, 1f, roof.Wall);
    }

    private static void End(MeshData mesh, RoofStrip s, float along, bool gable, float outwards, Vector3 wall)
    {
        const float W = RoofSlope.Width;
        Vector3 axis = AlongAxis(s) * outwards;
        Vector3 low = At(s, along, 0f, Line(s, 0f)), high = At(s, along, W, s.Top);
        if (gable) Tri(mesh, low, high, At(s, along, W, Line(s, 0f)), wall, axis);
        else Tri(mesh, low, high, At(s, along, 0f, s.Top), Slate * 1.25f, -axis);
    }

    private static void Hip(MeshData mesh, Random random, RoofStrip s, float corner, float inwards)
    {
        const int Pieces = 3;
        const float Half = 0.07f, Rise = 0.055f, Skirt = 0.02f;
        Vector3 side = Vector3.Normalize(AlongAxis(s) * inwards + Out(s)) * Half;
        Vector3 down = Vector3.Normalize(Out(s) - AlongAxis(s) * inwards);
        var lower = new Vector3(0f, Rise - Skirt, 0f);
        for (int i = 0; i < Pieces; i++)
        {
            float o0 = i * RoofSlope.Width / Pieces - (i == 0 ? 0.03f : 0.02f), o1 = (i + 1) * RoofSlope.Width / Pieces;
            Vector3 a = At(s, corner + inwards * o0, o0, Line(s, o0) + Rise + 0.015f);
            Vector3 b = At(s, corner + inwards * o1, o1, Line(s, o1) + (i == Pieces - 1 ? CrestHeight + 0.01f : Rise));
            Vector3 tone = Tile * (0.95f + 0.08f * random.Next(3));
            Quad(mesh, a, b, b + side - lower, a + side - lower, tone, Vector3.UnitY + side);
            Quad(mesh, a, b, b - side - lower, a - side - lower, tone, Vector3.UnitY - side);
            Tri(mesh, a, a + side - lower, a - side - lower, tone * 0.55f, down);
        }
    }

    // ------------------------------------------------------------ walls

    private static void WallSide(MeshData mesh, Roof roof, RoofSide side, IReadOnlyList<RoofStrip> strips)
    {
        const float W = RoofSlope.Width;
        Rect p = roof.Plan;
        bool alongX = side is RoofSide.North or RoofSide.South;
        float edge = side switch { RoofSide.North => p.Z0, RoofSide.South => p.Z1, RoofSide.West => p.X0, _ => p.X1 };
        var s = new RoofStrip(side, alongX ? p.X0 : p.Z0, alongX ? p.X1 : p.Z1, edge, roof.Top, false, false);
        Vector3 outward = Out(s);
        float eave = roof.Top - RoofSlope.Fall;
        Quad(mesh, At(s, s.Lo, 0f, 0f), At(s, s.Hi, 0f, 0f), At(s, s.Hi, 0f, eave), At(s, s.Lo, 0f, eave), roof.Wall, outward);

        // Above the eaves the wall goes on where no tiles fall: the landing of a plank, a side without tiles.
        var covered = strips.Where(t => t.Side == side).Select(t => (t.Lo, t.Hi)).ToList();
        foreach (RoofStrip t in strips.Where(t => t.AlongX != alongX))
        {
            // The gable of a strip of the next side that ends square on this wall.
            bool ends = side is RoofSide.West or RoofSide.North
                ? !t.HipLo && MathF.Abs(t.Lo - edge) < 1e-3f
                : !t.HipHi && MathF.Abs(t.Hi - edge) < 1e-3f;
            if (ends) covered.Add(t.Side is RoofSide.North or RoofSide.West ? (t.Edge, t.Edge + W) : (t.Edge - W, t.Edge));
        }
        covered.Sort();
        float from = s.Lo;
        foreach (var (lo, hi) in covered.Append((s.Hi, s.Hi)))
        {
            if (lo - from > 1e-3f)
            {
                Quad(mesh, At(s, from, 0f, eave), At(s, lo, 0f, eave), At(s, lo, 0f, roof.Top), At(s, from, 0f, roof.Top), roof.Wall, outward);
                Beam(mesh, s, from, lo, roof.Top - 0.27f, roof.Top - 0.11f, 0.03f);
            }
            from = MathF.Max(from, hi);
        }

        // Eaves board, middle rail, posts every two metres or so, a brace in the last bays.
        float length = s.Hi - s.Lo, rail = roof.Top * 0.5f;
        Beam(mesh, s, s.Lo - WallRelief, s.Hi + WallRelief, eave - 0.19f, eave - 0.03f, WallRelief);
        Beam(mesh, s, s.Lo, s.Hi, rail - 0.07f, rail + 0.07f, 0.03f);
        int bays = Math.Max(3, (int)MathF.Round(length / 2f));
        float step = (length - 0.16f) / bays;
        for (int i = 0; i <= bays; i++)
        {
            float c = s.Lo + 0.08f + step * i;
            Beam(mesh, s, c - 0.08f, c + 0.08f, 0f, eave - 0.1f, 0.04f);
        }
        Brace(mesh, s, s.Lo + 0.12f, s.Lo + 0.08f + step, rail, eave - 0.1f);
        Brace(mesh, s, s.Hi - 0.12f, s.Hi - 0.08f - step, rail, eave - 0.1f);
    }

    /// <summary>A timber on the face of a wall.</summary>
    private static void Beam(MeshData mesh, RoofStrip s, float lo, float hi, float y0, float y1, float relief)
    {
        Vector3 a = At(s, lo, 0f, y0), b = At(s, hi, -relief, y1);
        Cuboid(mesh, Vector3.Min(a, b), Vector3.Max(a, b), Timber, Timber);
    }

    /// <summary>A slanted timber between two posts: only its face, a little behind the rail's.</summary>
    private static void Brace(MeshData mesh, RoofStrip s, float from, float to, float y0, float y1)
    {
        const float Height = 0.18f, Relief = -0.025f;
        Quad(mesh, At(s, from, Relief, y1 - Height), At(s, from, Relief, y1), At(s, to, Relief, y0 + Height), At(s, to, Relief, y0), Timber, Out(s));
    }

    // ------------------------------------------------------------ cover

    /// <summary>
    /// A cover in stone courses inside its collider box (centred on the origin),
    /// with a cap of the same top that sticks out <see cref="CapOverhang"/>.
    /// </summary>
    public static MeshData StoneCover(Vector3 size, int seed)
    {
        var mesh = new MeshData();
        var random = new Random(seed);
        const float Cap = 0.10f;
        float bottom = -size.Y / 2f, top = size.Y / 2f - Cap;
        int rows = Math.Max(2, (int)MathF.Round((top - bottom) / 0.24f));
        float height = (top - bottom) / rows;
        for (int row = 0; row < rows; row++)
        {
            float inset = row % 2 == 0 ? 0f : 0.03f;
            var lo = new Vector3(-size.X / 2f + inset, bottom + row * height, -size.Z / 2f + inset);
            var hi = new Vector3(size.X / 2f - inset, bottom + (row + 1) * height, size.Z / 2f - inset);
            Blocks(mesh, random, lo, hi, Stone, 0.42f, 0.85f, 0.16f, 3);
        }
        var c = new Vector3(size.X / 2f + CapOverhang, size.Y / 2f, size.Z / 2f + CapOverhang);
        Cuboid(mesh, new Vector3(-c.X, top, -c.Z), c, Stone * 1.35f, Stone * 1.1f);
        return mesh;
    }

    /// <summary>The fallen ridge: rows of tiles hung on the faces of its collider box, ridge tiles on top.</summary>
    public static MeshData TileCover(Vector3 size, int seed)
    {
        var mesh = new MeshData();
        var random = new Random(seed);
        const float Ridge = 0.12f;
        float bottom = -size.Y / 2f, top = size.Y / 2f - Ridge;
        int rows = Math.Max(2, (int)MathF.Round((top - bottom) / 0.26f));
        float height = (top - bottom) / rows;
        for (int row = 0; row < rows; row++)
        {
            float inset = row % 2 == 0 ? 0f : 0.035f;
            var lo = new Vector3(-size.X / 2f + inset, bottom + row * height, -size.Z / 2f + inset);
            var hi = new Vector3(size.X / 2f - inset, bottom + (row + 1) * height, size.Z / 2f - inset);
            Blocks(mesh, random, lo, hi, Tile, TileWidth, 0.60f, 0.11f, 5);
        }
        bool alongX = size.X >= size.Z;
        float length = alongX ? size.X : size.Z, half = (alongX ? size.Z : size.X) / 2f + 0.03f;
        int pieces = Math.Max(2, (int)MathF.Round(length / 0.42f));
        for (int i = 0; i < pieces; i++)
        {
            float a = -length / 2f + i * length / pieces, b = a + length / pieces;
            float y = size.Y / 2f - (i % 2 == 0 ? 0f : 0.03f);
            Vector3 lo = alongX ? new Vector3(a, top, -half) : new Vector3(-half, top, a);
            Vector3 hi = alongX ? new Vector3(b, y, half) : new Vector3(half, y, b);
            Vector3 tone = Tile * (0.85f + 0.1f * random.Next(3));
            Cuboid(mesh, lo, hi, tone, tone * 0.7f);
        }
        return mesh;
    }

    /// <summary>One course: a box whose four faces are cut in blocks of slightly different tone.</summary>
    private static void Blocks(MeshData mesh, Random random, Vector3 lo, Vector3 hi, Vector3 color, float width, float tone, float step, int tones)
    {
        Flat(mesh, new Rect(lo.X, lo.Z, hi.X, hi.Z), hi.Y, color * tone * 0.7f, Vector3.UnitY);
        Quad(mesh, new Vector3(lo.X, lo.Y, lo.Z), new Vector3(hi.X, lo.Y, lo.Z), new Vector3(hi.X, lo.Y, hi.Z), new Vector3(lo.X, lo.Y, hi.Z), color * tone * 0.5f, -Vector3.UnitY);
        foreach (bool alongX in new[] { true, false })
            foreach (float outward in new[] { -1f, 1f })
            {
                float a = alongX ? lo.X : lo.Z, end = alongX ? hi.X : hi.Z;
                float across = alongX ? (outward < 0 ? lo.Z : hi.Z) : (outward < 0 ? lo.X : hi.X);
                Vector3 P(float along, float y) => alongX ? new Vector3(along, y, across) : new Vector3(across, y, along);
                bool first = true;
                while (a < end - 1e-3f)
                {
                    float length = width * (first ? Range(random, 0.45f, 1f) : Range(random, 0.85f, 1.15f));
                    first = false;
                    float b = end - (a + length) < width * 0.4f ? end : a + length;
                    Quad(mesh, P(a, lo.Y), P(b, lo.Y), P(b, hi.Y), P(a, hi.Y), color * (tone + step * random.Next(tones)),
                        alongX ? new Vector3(0, 0, outward) : new Vector3(outward, 0, 0));
                    a = b;
                }
            }
    }

    // ------------------------------------------------------------ planks

    /// <summary>
    /// The boards of a plank inside its collider box (centred on the origin),
    /// along its longer side. The vertex colours are greys up to white: the
    /// material of the scene keeps the tint that tells the three kinds apart.
    /// </summary>
    public static MeshData Boards(Vector3 size, BoardState state, int seed)
    {
        var mesh = new MeshData();
        var random = new Random(seed);
        bool alongX = size.X >= size.Z;
        float length = alongX ? size.X : size.Z, width = alongX ? size.Z : size.X;
        int boards = Math.Clamp((int)MathF.Round(width / 0.3f), 3, 4);
        float each = width / boards;
        const float Gap = 0.02f;
        for (int i = 0; i < boards; i++)
        {
            float a = -width / 2f + i * each + (i > 0 ? Gap / 2f : 0f), b = -width / 2f + (i + 1) * each - (i < boards - 1 ? Gap / 2f : 0f);
            float Ragged() => state == BoardState.Rotten ? Range(random, 0f, 0.06f) : 0f;
            float l0 = -length / 2f + Ragged(), l1 = length / 2f - Ragged();
            float top = size.Y / 2f - (i % 2 == 0 ? 0f : 0.012f);
            Vector3 tone = Vector3.One * (i % 2 == 0 ? Range(random, 0.92f, 1f) : Range(random, 0.76f, 0.84f));
            Vector3 lo = alongX ? new Vector3(l0, -size.Y / 2f, a) : new Vector3(a, -size.Y / 2f, l0);
            Vector3 hi = alongX ? new Vector3(l1, top, b) : new Vector3(b, top, l1);
            Cuboid(mesh, lo, hi, tone, tone * 0.6f);
        }
        return mesh;
    }

    // ------------------------------------------------------------ triangles

    private static float Range(Random random, float lo, float hi) => lo + (hi - lo) * random.NextSingle();

    private static void Flat(MeshData mesh, Rect r, float y, Vector3 color, Vector3 normal)
    {
        int first = mesh.Normals.Count;
        Quad(mesh, new Vector3(r.X0, y, r.Z0), new Vector3(r.X1, y, r.Z0), new Vector3(r.X1, y, r.Z1), new Vector3(r.X0, y, r.Z1), color, Vector3.UnitY);
        for (int i = first; i < mesh.Normals.Count; i++) mesh.Normals[i] = normal;
    }

    /// <summary>A closed box: one colour for the top, one for the other faces.</summary>
    private static void Cuboid(MeshData mesh, Vector3 lo, Vector3 hi, Vector3 top, Vector3 sides)
    {
        Vector3 p000 = lo, p100 = new(hi.X, lo.Y, lo.Z), p010 = new(lo.X, hi.Y, lo.Z), p110 = new(hi.X, hi.Y, lo.Z);
        Vector3 p001 = new(lo.X, lo.Y, hi.Z), p101 = new(hi.X, lo.Y, hi.Z), p011 = new(lo.X, hi.Y, hi.Z), p111 = hi;
        Quad(mesh, p000, p001, p011, p010, sides, -Vector3.UnitX);
        Quad(mesh, p100, p110, p111, p101, sides, Vector3.UnitX);
        Quad(mesh, p000, p100, p101, p001, sides, -Vector3.UnitY);
        Quad(mesh, p010, p011, p111, p110, top, Vector3.UnitY);
        Quad(mesh, p000, p010, p110, p100, sides, -Vector3.UnitZ);
        Quad(mesh, p001, p101, p111, p011, sides, Vector3.UnitZ);
    }

    private static void Quad(MeshData mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color, Vector3 outward)
    {
        Tri(mesh, a, b, c, color, outward);
        Tri(mesh, a, c, d, color, outward);
    }

    private static void Tri(MeshData mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 color, Vector3 outward)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        if (n.LengthSquared() < 1e-12f) return;
        // Godot's front faces are clockwise: the cross product points inwards.
        if (Vector3.Dot(n, outward) > 0f) (b, c) = (c, b);
        else n = -n;
        Vector3 normal = Vector3.Normalize(n);
        color = Vector3.Clamp(color, Vector3.Zero, Vector3.One);
        foreach (Vector3 v in new[] { a, b, c })
        {
            mesh.Vertices.Add(v);
            mesh.Normals.Add(normal);
            mesh.Colors.Add(color);
        }
    }
}

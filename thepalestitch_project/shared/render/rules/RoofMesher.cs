using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace ThePaleStitch.Render;

/// <summary>
/// The dressing of the graybox roofs, generated from code (M2.17, CR-068, D-20):
/// sheets of lead (houses) or boards (farm buildings) on the flat top, courses
/// of tiles or shingles falling to the edge ever more steeply, a wall plate on
/// brackets under the eaves, timber framing over a stone ground floor, stone
/// courses on the cover, wooden walkways where the planks rest. It takes boxes and bands measured in the scene and gives flat-shaded
/// triangles with a colour per vertex: one mesh and one material per element.
/// The same seed gives the same mesh.
///
/// Two rules against the defects of the first trial (order §6): the flat part
/// is one plane, sheets and boards told apart by tone and by a hair of tilt in the normal,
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

    /// <summary>A building with a walkable roof: its plan and the height of the roof.</summary>
    public readonly record struct Roof(Rect Plan, float Top);

    /// <summary>
    /// How a building is dressed: a house of the town (lead top, tiled edges,
    /// stone below and timber framing above) or a farm building (boarded top,
    /// shingled edges, weatherboards on a frame).
    /// </summary>
    public enum Style { House, Farm }

    /// <summary>What the boards of a plank look like.</summary>
    public enum BoardState { Sound, Rotten, Yielding }

    // Starting colours of the order (prova.py), sRGB.
    private static readonly Vector3 Tile = new(0.62f, 0.40f, 0.32f);
    private static readonly Vector3 Stone = new(0.27f, 0.255f, 0.24f);
    private static readonly Vector3 Timber = new(0.095f, 0.07f, 0.052f);
    private static readonly Vector3 Lead = new(0.18f, 0.185f, 0.19f);
    private static readonly Vector3 GreyBoard = new(0.185f, 0.165f, 0.145f);
    private static readonly Vector3 Masonry = new(0.20f, 0.19f, 0.175f);
    private static readonly Vector3 Plaster = new(0.25f, 0.235f, 0.21f);
    private static readonly Vector3 Shingle = new(0.45f, 0.38f, 0.30f);
    private static readonly Vector3 Walkway = new(0.30f, 0.23f, 0.15f);

    private const int Courses = 4;
    private const float TileWidth = 0.36f, ShingleWidth = 0.22f;
    /// <summary>Height of the lower end of a tile over the slope line, and of its upper end.</summary>
    private const float TileLow = 0.045f, TileHigh = 0.005f;
    /// <summary>The row of ridge tiles where the slope begins: its width and height over the roof.</summary>
    private const float CrestWidth = 0.10f, CrestHeight = 0.01f;

    /// <summary>Height of the ridge of a lead top over the game's flat, of a roll over the sheets, and of a walkway over the flat, metres.</summary>
    public const float LeadRidge = 0.02f, RollHeight = 0.02f, WalkwayHeight = 0.03f;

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

    /// <summary>
    /// A building, in world coordinates: top, slopes, walls, and a walkway on
    /// each of <paramref name="walkways"/> (where a plank rests on the roof).
    /// </summary>
    public static MeshData Building(Roof roof, IReadOnlyList<Rect> bands, IReadOnlyList<Rect> walkways, Style style, int seed)
    {
        var mesh = new MeshData();
        var random = new Random(seed);
        List<RoofStrip> strips = Strips(roof, bands);
        List<Rect> flats = FlatParts(roof.Plan, bands);
        for (int i = 0; i < flats.Count; i++)
        {
            if (style == Style.House) LeadSheets(mesh, random, flats[i], roof.Top, i == 0 ? LeadRidge : 0f);
            else DeckBoards(mesh, random, flats[i], roof.Top);
        }
        foreach (Rect way in walkways) Boardwalk(mesh, random, way, roof);
        foreach (RoofStrip strip in strips) TileStrip(mesh, random, roof, strip, style);
        foreach (RoofSide side in Enum.GetValues<RoofSide>()) WallSide(mesh, random, roof, side, strips, style);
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

    /// <summary>
    /// Sheets of lead between raised rolls that run down to the two long sides,
    /// from a ridge barely hinted at; a lap every two metres or so.
    /// </summary>
    private static void LeadSheets(MeshData mesh, Random random, Rect r, float top, float ridge)
    {
        const float Half = 0.045f, Bed = 0.03f;
        Flat(mesh, r, top - Bed, Lead * 0.7f, Vector3.UnitY);
        bool ridgeX = r.X1 - r.X0 >= r.Z1 - r.Z0;
        float a0 = ridgeX ? r.X0 : r.Z0, a1 = ridgeX ? r.X1 : r.Z1, c0 = ridgeX ? r.Z0 : r.X0, c1 = ridgeX ? r.Z1 : r.X1;
        Vector3 P(float a, float y, float c) => ridgeX ? new Vector3(a, y, c) : new Vector3(c, y, a);
        float mid = (c0 + c1) / 2f, half = mid - c0;
        int bays = Math.Max(1, (int)MathF.Round((a1 - a0) / 0.8f));
        float width = (a1 - a0) / bays;
        foreach (float d in new[] { -1f, 1f })
        {
            // From the ridge down to one long side. The normal leans more than the sheet: the hint of a ridge is in the light.
            float Y(float down) => top + ridge * (1f - down / half);
            Vector3 lean = P(0f, 0f, d) * (ridge > 0f ? 0.10f : 0f);
            for (int i = 0; i < bays; i++)
            {
                float lo = a0 + i * width, hi = i == bays - 1 ? a1 : lo + width, down = 0f;
                bool first = i % 2 == 1;
                while (down < half - 1e-3f)
                {
                    float length = first ? Range(random, 0.8f, 1.1f) : Range(random, 1.8f, 2.3f);
                    first = false;
                    float end = half - (down + length) < 0.6f ? half : down + length;
                    var normal = Vector3.Normalize(Vector3.UnitY + lean + new Vector3(Range(random, -0.03f, 0.03f), 0f, Range(random, -0.03f, 0.03f)));
                    int from = mesh.Normals.Count;
                    Quad(mesh, P(lo, Y(down), mid + d * down), P(hi, Y(down), mid + d * down), P(hi, Y(end), mid + d * end), P(lo, Y(end), mid + d * end),
                        Lead * (0.90f + 0.07f * random.Next(3)), Vector3.UnitY);
                    for (int k = from; k < mesh.Normals.Count; k++) mesh.Normals[k] = normal;
                    down = end;
                }
                if (i == 0) continue;
                Vector3 bright = Lead * 1.5f, dark = Lead * 0.7f;
                Vector3 T(float side, float down, float up) => P(lo + side * Half, Y(down) + up, mid + d * down);
                Quad(mesh, T(-0.5f, 0f, RollHeight), T(0.5f, 0f, RollHeight), T(0.5f, half, RollHeight), T(-0.5f, half, RollHeight), bright, Vector3.UnitY);
                Quad(mesh, T(-1f, 0f, 0f), T(-0.5f, 0f, RollHeight), T(-0.5f, half, RollHeight), T(-1f, half, 0f), dark, Vector3.UnitY - P(1f, 0f, 0f));
                Quad(mesh, T(1f, 0f, 0f), T(0.5f, 0f, RollHeight), T(0.5f, half, RollHeight), T(1f, half, 0f), dark, Vector3.UnitY + P(1f, 0f, 0f));
                Tri(mesh, T(-1f, half, 0f), T(1f, half, 0f), T(0f, half, RollHeight), dark, P(0f, 0f, d));
            }
        }
        if (ridge <= 0f) return;
        Vector3 q0 = P(a0, top, mid - 0.07f), q1 = P(a1, top + ridge + RollHeight, mid + 0.07f);
        Cuboid(mesh, Vector3.Min(q0, q1), Vector3.Max(q0, q1), Lead * 1.5f, Lead * 0.8f);
    }

    /// <summary>A few boards from the edge inwards, on two bearers: where a plank rests.</summary>
    private static void Boardwalk(MeshData mesh, Random random, Rect r, Roof roof)
    {
        // The boards point out of the roof: across the side they touch.
        bool alongX = MathF.Abs(r.X0 - roof.Plan.X0) < 1e-3f || MathF.Abs(r.X1 - roof.Plan.X1) < 1e-3f;
        float a0 = alongX ? r.X0 : r.Z0, a1 = alongX ? r.X1 : r.Z1, c0 = alongX ? r.Z0 : r.X0, c1 = alongX ? r.Z1 : r.X1;
        Vector3 P(float a, float y, float c) => alongX ? new Vector3(a, y, c) : new Vector3(c, y, a);
        Cuboid(mesh, new Vector3(r.X0, roof.Top, r.Z0), new Vector3(r.X1, roof.Top + 0.012f, r.Z1), Walkway * 0.35f, Walkway * 0.35f);
        int boards = Math.Max(2, (int)MathF.Round((c1 - c0) / 0.26f));
        for (int i = 0; i < boards; i++)
        {
            float lo = c0 + (c1 - c0) * i / boards + 0.012f, hi = c0 + (c1 - c0) * (i + 1) / boards - 0.012f;
            Vector3 tone = Walkway * (0.85f + 0.1f * random.Next(3));
            Cuboid(mesh, P(a0, roof.Top, lo), P(a1, roof.Top + WalkwayHeight, hi), tone, tone * 0.6f);
        }
    }

    /// <summary>Weathered boards along the longer side, on one plane.</summary>
    private static void DeckBoards(MeshData mesh, Random random, Rect r, float top)
    {
        Flat(mesh, r, top - 0.03f, GreyBoard * 0.6f, Vector3.UnitY);
        bool alongX = r.X1 - r.X0 >= r.Z1 - r.Z0;
        float a0 = alongX ? r.X0 : r.Z0, a1 = alongX ? r.X1 : r.Z1, c0 = alongX ? r.Z0 : r.X0, c1 = alongX ? r.Z1 : r.X1;
        int boards = Math.Max(1, (int)MathF.Round((c1 - c0) / 0.26f));
        float width = (c1 - c0) / boards;
        for (int i = 0; i < boards; i++)
        {
            float lo = c0 + i * width, hi = i == boards - 1 ? c1 : lo + width, a = a0;
            bool first = i % 2 == 1;
            while (a < a1 - 1e-3f)
            {
                float length = first ? Range(random, 0.9f, 1.5f) : Range(random, 2.2f, 3.2f);
                first = false;
                float end = a1 - (a + length) < 0.7f ? a1 : a + length;
                Flat(mesh, alongX ? new Rect(a, lo, end, hi) : new Rect(lo, a, hi, end), top, GreyBoard * (0.78f + 0.11f * random.Next(4)), Vector3.UnitY);
                a = end;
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
    private static float Line(RoofStrip s, float fromEdge) => s.Top - RoofSlope.Line(fromEdge);

    private static void TileStrip(MeshData mesh, Random random, Roof roof, RoofStrip s, Style style)
    {
        const float W = RoofSlope.Width;
        const float Over = -0.04f;
        float Lo(float o) => s.Lo + (s.HipLo ? o : 0f);
        float Hi(float o) => s.Hi - (s.HipHi ? o : 0f);
        Vector3 outward = Out(s);
        Vector3 up = Vector3.UnitY + outward * 0.1f;
        bool house = style == Style.House;
        Vector3 cover = house ? Tile : Shingle;
        float tileWidth = house ? TileWidth : ShingleWidth;

        // The closed bed: no hole at a corner or between two tiles.
        const float B = RoofSlope.Break;
        Quad(mesh, At(s, Lo(0f), 0f, Line(s, 0f)), At(s, Hi(0f), 0f, Line(s, 0f)), At(s, Hi(B), B, Line(s, B)), At(s, Lo(B), B, Line(s, B)), cover * 0.4f, up);
        Quad(mesh, At(s, Lo(B), B, Line(s, B)), At(s, Hi(B), B, Line(s, B)), At(s, Hi(W), W, s.Top), At(s, Lo(W), W, s.Top), cover * 0.4f, up);

        for (int course = 0; course < Courses; course++)
        {
            float o0 = course == 0 ? Over : course * W / Courses, o1 = (course + 1) * W / Courses;
            float y0 = Line(s, o0) + TileLow, y1 = Line(s, o1) + TileHigh;
            float foot = course == 0 ? y0 - 0.06f : Line(s, o0) + TileHigh - 0.01f;
            for (float a = s.Lo - (course % 2 == 1 ? tileWidth / 2f : tileWidth); a < s.Hi + tileWidth; a += tileWidth)
            {
                float a0 = MathF.Max(a, Lo(o0)), b0 = MathF.Min(a + tileWidth, Hi(o0));
                float a1 = MathF.Max(a, Lo(o1)), b1 = MathF.Min(a + tileWidth, Hi(o1));
                // Weathered darker below the break: the steeper half tells itself apart in grey too.
                Vector3 tone = cover * (0.80f + 0.11f * random.Next(5)) * (o1 <= RoofSlope.Break + 1e-3f ? 0.68f : 1.08f);
                if (b0 - a0 < 1e-3f) continue;
                if (b1 < a1) a1 = b1 = a1 > Hi(o1) ? Hi(o1) : Lo(o1);
                Quad(mesh, At(s, a0, o0, y0), At(s, b0, o0, y0), At(s, b1, o1, y1), At(s, a1, o1, y1), tone, up);
                Quad(mesh, At(s, a0, o0, foot), At(s, b0, o0, foot), At(s, b0, o0, y0), At(s, a0, o0, y0), tone * 0.55f, outward);
            }
        }
        // The underside of the overhang.
        float under = Line(s, Over) + TileLow - 0.06f;
        Quad(mesh, At(s, Lo(Over), Over, under), At(s, Hi(Over), Over, under), At(s, Hi(0f), 0f, under), At(s, Lo(0f), 0f, under), cover * 0.3f, -Vector3.UnitY);

        // The crest: where the slope begins, readable also from behind. Lead is dressed over the first tiles.
        Vector3 crestColor = house ? Lead * 1.7f : Shingle;
        float inner = W - CrestWidth, crest = s.Top + CrestHeight;
        for (float a = s.Lo; a < s.Hi; a += tileWidth)
        {
            float a0 = MathF.Max(a, Lo(inner)), b0 = MathF.Min(a + tileWidth, Hi(inner));
            float a1 = MathF.Max(a, Lo(W)), b1 = MathF.Min(a + tileWidth, Hi(W));
            if (b0 - a0 < 1e-3f) continue;
            if (b1 < a1) a1 = b1 = a1 > Hi(W) ? Hi(W) : Lo(W);
            Vector3 tone = crestColor * (0.95f + 0.08f * random.Next(3));
            Quad(mesh, At(s, a0, inner, crest), At(s, b0, inner, crest), At(s, b1, W, crest), At(s, a1, W, crest), tone, Vector3.UnitY);
            Quad(mesh, At(s, a0, inner, Line(s, inner)), At(s, b0, inner, Line(s, inner)), At(s, b0, inner, crest), At(s, a0, inner, crest), tone * 0.55f, outward);
            Quad(mesh, At(s, a1, W, s.Top), At(s, b1, W, s.Top), At(s, b1, W, crest), At(s, a1, W, crest), tone * 0.55f, -outward);
        }

        // The hip tiles on the 45° lines; each corner belongs to its north or south strip.
        if (s.AlongX)
        {
            if (s.HipLo) Hip(mesh, random, s, s.Lo, 1f, cover);
            if (s.HipHi) Hip(mesh, random, s, s.Hi, -1f, cover);
        }

        // A square end: against the flat roof (a plank rests there) a cheek, at the end of the roof a gable.
        Rect p = roof.Plan;
        float first = s.AlongX ? p.X0 : p.Z0, last = s.AlongX ? p.X1 : p.Z1;
        if (!s.HipLo) End(mesh, s, s.Lo, MathF.Abs(s.Lo - first) < 1e-3f, -1f, house ? Plaster : GreyBoard);
        if (!s.HipHi) End(mesh, s, s.Hi, MathF.Abs(s.Hi - last) < 1e-3f, 1f, house ? Plaster : GreyBoard);
    }

    private static void End(MeshData mesh, RoofStrip s, float along, bool gable, float outwards, Vector3 wall)
    {
        const float W = RoofSlope.Width, B = RoofSlope.Break;
        Vector3 axis = AlongAxis(s) * outwards;
        Vector3 low = At(s, along, 0f, Line(s, 0f)), knee = At(s, along, B, Line(s, B)), high = At(s, along, W, s.Top);
        if (gable)
        {
            Vector3 foot = At(s, along, W, Line(s, 0f));
            Tri(mesh, low, knee, foot, wall, axis);
            Tri(mesh, knee, high, foot, wall, axis);
        }
        else
        {
            Vector3 corner = At(s, along, 0f, s.Top);
            Tri(mesh, low, knee, corner, Walkway, -axis);
            Tri(mesh, knee, high, corner, Walkway, -axis);
        }
    }

    private static void Hip(MeshData mesh, Random random, RoofStrip s, float corner, float inwards, Vector3 cover)
    {
        const int Pieces = Courses;
        const float Half = 0.07f, Rise = 0.055f, Skirt = 0.02f;
        Vector3 side = Vector3.Normalize(AlongAxis(s) * inwards + Out(s)) * Half;
        Vector3 down = Vector3.Normalize(Out(s) - AlongAxis(s) * inwards);
        var lower = new Vector3(0f, Rise - Skirt, 0f);
        for (int i = 0; i < Pieces; i++)
        {
            float o0 = i * RoofSlope.Width / Pieces - (i == 0 ? 0.03f : 0.02f), o1 = (i + 1) * RoofSlope.Width / Pieces;
            Vector3 a = At(s, corner + inwards * o0, o0, Line(s, o0) + Rise + 0.015f);
            Vector3 b = At(s, corner + inwards * o1, o1, Line(s, o1) + (i == Pieces - 1 ? CrestHeight + 0.01f : Rise));
            Vector3 tone = cover * (0.95f + 0.08f * random.Next(3));
            Quad(mesh, a, b, b + side - lower, a + side - lower, tone, Vector3.UnitY + side);
            Quad(mesh, a, b, b - side - lower, a - side - lower, tone, Vector3.UnitY - side);
            Tri(mesh, a, a + side - lower, a - side - lower, tone * 0.55f, down);
        }
    }

    // ------------------------------------------------------------ walls

    private static void WallSide(MeshData mesh, Random random, Roof roof, RoofSide side, IReadOnlyList<RoofStrip> strips, Style style)
    {
        const float W = RoofSlope.Width;
        Rect p = roof.Plan;
        bool alongX = side is RoofSide.North or RoofSide.South;
        float edge = side switch { RoofSide.North => p.Z0, RoofSide.South => p.Z1, RoofSide.West => p.X0, _ => p.X1 };
        var s = new RoofStrip(side, alongX ? p.X0 : p.Z0, alongX ? p.X1 : p.Z1, edge, roof.Top, false, false);
        Vector3 outward = Out(s);
        float eave = roof.Top - RoofSlope.Fall;
        bool house = style == Style.House;
        Vector3 infill = house ? Plaster : GreyBoard;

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
                Quad(mesh, At(s, from, 0f, eave), At(s, lo, 0f, eave), At(s, lo, 0f, roof.Top), At(s, from, 0f, roof.Top), infill, outward);
                Beam(mesh, s, from, lo, roof.Top - 0.27f, roof.Top - 0.11f, 0.03f, Timber);
            }
            from = MathF.Max(from, hi);
        }

        float length = s.Hi - s.Lo, rail = roof.Top * 0.5f;
        int bays = Math.Max(3, (int)MathF.Round(length / 2f));
        float step = (length - 0.16f) / bays, foot = house ? rail : 0f;
        if (house)
        {
            // The ground floor in stone, the storey above in timber framing.
            Ashlar(mesh, random, s, rail);
            Quad(mesh, At(s, s.Lo, 0f, rail), At(s, s.Hi, 0f, rail), At(s, s.Hi, 0f, eave), At(s, s.Lo, 0f, eave), infill, outward);
        }
        else
        {
            int boards = Math.Max(4, (int)MathF.Round(length / 0.3f));
            for (int i = 0; i < boards; i++)
            {
                float a = s.Lo + length * i / boards, b = s.Lo + length * (i + 1) / boards;
                Quad(mesh, At(s, a, 0f, 0f), At(s, b, 0f, 0f), At(s, b, 0f, eave), At(s, a, 0f, eave), GreyBoard * (0.65f + 0.1f * random.Next(4)), outward);
            }
        }

        // The wall plate that carries the eaves, on the posts and on brackets; the sill of the storey above.
        Beam(mesh, s, s.Lo - WallRelief, s.Hi + WallRelief, eave - 0.21f, eave - 0.03f, WallRelief, Timber * 1.4f);
        Beam(mesh, s, s.Lo - 0.03f, s.Hi + 0.03f, rail - 0.09f, rail + 0.09f, WallRelief, Timber * 1.2f);
        int brackets = bays * 2;
        for (int i = 0; i <= brackets; i++)
        {
            float c = s.Lo + 0.08f + step * i / 2f;
            Beam(mesh, s, c - 0.06f, c + 0.06f, eave - 0.40f, eave - 0.21f, WallRelief, Timber * 1.4f);
        }
        for (int i = 0; i <= bays; i++)
        {
            float c = s.Lo + 0.08f + step * i;
            Beam(mesh, s, c - 0.08f, c + 0.08f, foot, eave - 0.1f, 0.04f, Timber);
        }
        for (int i = 0; i < bays; i++)
        {
            // Wind braces, leaning out from the middle of the wall.
            float a = s.Lo + 0.12f + step * i, b = a + step - 0.08f;
            if (i * 2 < bays - 1) Brace(mesh, s, a, b, rail, eave - 0.2f);
            else if (i * 2 > bays - 1) Brace(mesh, s, b, a, rail, eave - 0.2f);
        }
    }

    /// <summary>Courses of dressed stone on one plane, with lighter quoins at the corners.</summary>
    private static void Ashlar(MeshData mesh, Random random, RoofStrip s, float eave)
    {
        int rows = Math.Max(2, (int)MathF.Round(eave / 0.42f));
        for (int row = 0; row < rows; row++)
        {
            float y0 = eave * row / rows, y1 = eave * (row + 1) / rows, a = s.Lo;
            float quoin = row % 2 == 0 ? 0.55f : 0.32f;
            while (a < s.Hi - 1e-3f)
            {
                bool corner = a == s.Lo, last = a >= s.Hi - quoin - 1e-3f;
                float b = corner ? a + quoin : last ? s.Hi : a + Range(random, 0.6f, 1.05f);
                if (!corner && !last && s.Hi - quoin - b < 0.35f) b = s.Hi - quoin;
                Quad(mesh, At(s, a, 0f, y0), At(s, b, 0f, y0), At(s, b, 0f, y1), At(s, a, 0f, y1),
                    Masonry * (corner || last ? 1.3f : 0.82f + 0.12f * random.Next(4)), Out(s));
                a = b;
            }
        }
    }

    /// <summary>A timber or a course of stone on the face of a wall.</summary>
    private static void Beam(MeshData mesh, RoofStrip s, float lo, float hi, float y0, float y1, float relief, Vector3 color)
    {
        Vector3 a = At(s, lo, 0f, y0), b = At(s, hi, -relief, y1);
        Cuboid(mesh, Vector3.Min(a, b), Vector3.Max(a, b), color, color * 0.9f);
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
    /// along its longer side, under crosspieces flush with its top. The vertex colours are greys up to white: the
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
        const float Gap = 0.02f, Cross = 0.015f;
        for (int i = 0; i < boards; i++)
        {
            float a = -width / 2f + i * each + (i > 0 ? Gap / 2f : 0f), b = -width / 2f + (i + 1) * each - (i < boards - 1 ? Gap / 2f : 0f);
            float Ragged() => state == BoardState.Rotten ? Range(random, 0f, 0.06f) : 0f;
            float l0 = -length / 2f + Ragged(), l1 = length / 2f - Ragged();
            float top = size.Y / 2f - Cross - (i % 2 == 0 ? 0f : 0.01f);
            Vector3 tone = Vector3.One * (i % 2 == 0 ? Range(random, 0.92f, 1f) : Range(random, 0.76f, 0.84f));
            Vector3 lo = alongX ? new Vector3(l0, -size.Y / 2f, a) : new Vector3(a, -size.Y / 2f, l0);
            Vector3 hi = alongX ? new Vector3(l1, top, b) : new Vector3(b, top, l1);
            Cuboid(mesh, lo, hi, tone, tone * 0.6f);
        }
        int crosses = Math.Max(2, (int)MathF.Round(length / 1.4f));
        for (int i = 0; i < crosses; i++)
        {
            float c = -length / 2f + 0.25f + (length - 0.5f) * i / (crosses - 1);
            Vector3 lo = alongX ? new Vector3(c - 0.05f, 0f, -width / 2f + 0.03f) : new Vector3(-width / 2f + 0.03f, 0f, c - 0.05f);
            Vector3 hi = alongX ? new Vector3(c + 0.05f, size.Y / 2f, width / 2f - 0.03f) : new Vector3(width / 2f - 0.03f, size.Y / 2f, c + 0.05f);
            Cuboid(mesh, lo, hi, Vector3.One * 0.62f, Vector3.One * 0.4f);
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

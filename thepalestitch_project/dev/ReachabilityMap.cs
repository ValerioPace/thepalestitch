using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace ThePaleStitch.Dev;

/// <summary>
/// Which ground can the player reach on foot from a start point? Bakes a
/// navigation mesh sized for the player from the static colliders under
/// <c>root</c>, on a private navigation map, and walks a grid over it.
///
/// Used to enforce the level design rule "no shortcut around the challenge"
/// (design doc §5.1, CR-021): every level states the area it expects.
///
/// Since M2.4 the map can be drawn on several floors (declared heights, e.g.
/// 0, 3 and 6 m): one picture and one area per floor. A ground point belongs to
/// the floor whose height it is near (±0.8 m); on the ground floor the rule is
/// the one of before (below 0.8 m), so its area and points do not change.
/// </summary>
public sealed class ReachabilityMap
{
    public const float Cell = 0.5f;

    /// <summary>Reachable area of the ground floor (the first declared floor).</summary>
    public float AreaSquareMetres => Areas.Count > 0 ? Areas[0] : 0f;
    /// <summary>Picture of the ground floor.</summary>
    public Image Picture => Pictures.Count > 0 ? Pictures[0] : null;

    /// <summary>Declared floor heights, ground first.</summary>
    public IReadOnlyList<float> Floors { get; private set; } = new[] { 0f };
    /// <summary>Reachable area of each floor, in the order of <see cref="Floors"/>.</summary>
    public List<float> Areas { get; } = new();
    /// <summary>Picture of each floor, in the order of <see cref="Floors"/>.</summary>
    public List<Image> Pictures { get; } = new();

    private const float FloorTolerance = 0.8f;

    private readonly List<List<Vector2>> _reached = new();

    private Rid _map;
    private Rid _region;

    public async Task Build(Node host, Node3D root, Vector3 start, Rect2 bounds, params float[] floors)
    {
        if (floors != null && floors.Length > 0) Floors = floors;
        var mesh = new NavigationMesh
        {
            GeometryParsedGeometryType = NavigationMesh.ParsedGeometryType.StaticColliders,
            // Slightly thinner than the player (0.35 m): a gap the player can
            // only just squeeze through must still show up.
            AgentRadius = 0.25f,
            AgentHeight = 1.75f,
            AgentMaxClimb = 0.25f,
            CellSize = 0.25f,
            CellHeight = 0.25f,
        };
        var source = new NavigationMeshSourceGeometryData3D();
        NavigationServer3D.ParseSourceGeometryData(mesh, source, root);
        NavigationServer3D.BakeFromSourceGeometryData(mesh, source);

        _map = NavigationServer3D.MapCreate();
        NavigationServer3D.MapSetCellSize(_map, mesh.CellSize);
        NavigationServer3D.MapSetCellHeight(_map, mesh.CellHeight);
        NavigationServer3D.MapSetActive(_map, true);
        _region = NavigationServer3D.RegionCreate();
        NavigationServer3D.RegionSetMap(_region, _map);
        NavigationServer3D.RegionSetNavigationMesh(_region, mesh);
        // The map synchronises on the physics step: wait until the start point is on it.
        for (int i = 0; i < 240 && (NavigationServer3D.MapGetIterationId(_map) == 0 || !OnGround(start, out _)); i++)
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);

        int w = (int)(bounds.Size.X / Cell), h = (int)(bounds.Size.Y / Cell);
        for (int f = 0; f < Floors.Count; f++)
        {
            float y = Floors[f];
            var picture = Image.CreateEmpty(w, h, false, Image.Format.Rgb8);
            int reachable = 0;
            var reached = new List<Vector2>();
            for (int zi = 0; zi < h; zi++)
            for (int xi = 0; xi < w; xi++)
            {
                var p = new Vector3(bounds.Position.X + (xi + 0.5f) * Cell, y, bounds.Position.Y + (zi + 0.5f) * Cell);
                Color colour = new(0.08f, 0.08f, 0.09f);
                if (OnGround(p, out Vector3 q))
                {
                    if (Reaches(start, q)) { colour = new Color(0.85f, 0.8f, 0.6f); reachable++; reached.Add(new Vector2(p.X, p.Z)); }
                    else colour = new Color(0.35f, 0.15f, 0.15f);
                }
                picture.SetPixel(xi, zi, colour);
            }
            if (f == FloorOf(start.Y))
            {
                int sx = (int)((start.X - bounds.Position.X) / Cell), sz = (int)((start.Z - bounds.Position.Y) / Cell);
                for (int dz = -2; dz <= 2; dz++)
                for (int dx = -2; dx <= 2; dx++)
                    picture.SetPixel(Mathf.Clamp(sx + dx, 0, w - 1), Mathf.Clamp(sz + dz, 0, h - 1), new Color(0.2f, 0.6f, 1f));
            }
            picture.Resize(w * 6, h * 6, Image.Interpolation.Nearest);
            Pictures.Add(picture);
            Areas.Add(reachable * Cell * Cell);
            _reached.Add(reached);
        }
    }

    /// <summary>Reachable area of a floor outside (or, with <paramref name="inside"/>, inside) a rectangle in plan (x, z).</summary>
    public float AreaOf(int floor, Rect2 rect, bool inside)
    {
        int n = 0;
        foreach (Vector2 cell in _reached[floor])
            if (rect.HasPoint(cell) == inside) n++;
        return n * Cell * Cell;
    }

    /// <summary>Whether a point is on (or within a cell of) the reached ground of the first floor.</summary>
    public bool Holds(Vector3 point)
    {
        var flat = new Vector2(point.X, point.Z);
        foreach (Vector2 cell in _reached[0])
            if (cell.DistanceTo(flat) <= Cell) return true;
        return false;
    }

    /// <summary>Saves one PNG per floor: <c>&lt;stem&gt;.png</c> for the ground floor, <c>&lt;stem&gt;_floor&lt;n&gt;.png</c> above. Returns the paths.</summary>
    public List<string> SavePictures(string dir, string stem)
    {
        var paths = new List<string>();
        for (int f = 0; f < Pictures.Count; f++)
        {
            string path = dir.PathJoin(f == 0 ? $"{stem}.png" : $"{stem}_floor{f}.png");
            Pictures[f].SavePng(path);
            paths.Add(path);
        }
        return paths;
    }

    /// <summary>Index of the declared floor a height belongs to (the nearest one).</summary>
    public int FloorOf(float y)
    {
        int best = 0;
        for (int f = 1; f < Floors.Count; f++)
            if (Mathf.Abs(y - Floors[f]) < Mathf.Abs(y - Floors[best])) best = f;
        return best;
    }

    /// <summary>Is the ground point <paramref name="p"/> reachable from <paramref name="start"/>?</summary>
    public bool CanReach(Vector3 start, Vector3 p) => OnGround(p, out Vector3 q) && Reaches(start, q);

    public void Free()
    {
        if (_region.IsValid) NavigationServer3D.FreeRid(_region);
        if (_map.IsValid) NavigationServer3D.FreeRid(_map);
    }

    /// <summary>
    /// Is there walkable ground at <paramref name="p"/>, on the floor of <c>p.Y</c>?
    /// On the ground floor: below 0.8 m (the rule before M2.4); above it: within
    /// 0.8 m of the floor's height.
    /// </summary>
    private bool OnGround(Vector3 p, out Vector3 q)
    {
        q = NavigationServer3D.MapGetClosestPoint(_map, p);
        if (new Vector2(q.X - p.X, q.Z - p.Z).Length() >= 0.4f) return false;
        int f = FloorOf(p.Y);
        float y = Floors[f];
        return f == 0 ? q.Y < y + FloorTolerance : Mathf.Abs(q.Y - y) < FloorTolerance;
    }

    private bool Reaches(Vector3 start, Vector3 q)
    {
        Vector3[] path = NavigationServer3D.MapGetPath(_map, start, q, true);
        return path.Length > 0 && path[^1].DistanceTo(q) < 0.3f;
    }
}

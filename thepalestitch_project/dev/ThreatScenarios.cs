using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of what threatens the flight over the roofs (M2.14, CR-064,
/// CR-063, CR-059): the covers, the warning, the wounds, the reuse of the
/// arrows. Heights are read from the colliders, never written here: the shape
/// of the roofs may change.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Each archer, the roof he covers and the cover that answers him there (PM, M2.14: posts chosen by <see cref="SweepPosts"/>).</summary>
    private static readonly (string Archer, string Way, string Cover)[] RoofCovers =
    {
        ("ArcherEast", "G1", "Hoist"),
        ("ArcherNorth", "G2", "Chimney3"),
        ("ArcherMiddle", "G3", "FallenRidge"),
        ("ArcherLane", "G4", "Dovecote"),
    };

    /// <summary>Least ground a cover must protect, m² (order §4, A4).</summary>
    private const float CoverLeast = 4f;

    /// <summary>Side of the squares the roof is measured with, metres.</summary>
    private const float CoverGrid = 0.2f;

    /// <summary>First thing of the world between two points and where, or null (a tool may build queries).</summary>
    private static (Node Body, Vector3 At)? FirstMet(ScenarioContext c, Vector3 from, Vector3 to)
    {
        var query = PhysicsRayQueryParameters3D.Create(from, to, PhysicsLayers.OccluderMask);
        using Godot.Collections.Dictionary hit = ((Node3D)c.Scene).GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count == 0 ? null : ((Node)hit["collider"], hit["position"].AsVector3());
    }

    /// <summary>Whatever stops an arrow of <paramref name="archer"/> before it reaches <paramref name="aim"/>, or null: it arrives.</summary>
    private static Node StopsArrow(ScenarioContext c, ArcherPost archer, Vector3 aim) =>
        StopsArrow(c, archer.Bow, aim, archer.Score.FlightSeconds, Mathf.CeilToInt(archer.Score.FlightSeconds * Engine.PhysicsTicksPerSecond));

    private static Node StopsArrow(ScenarioContext c, Vector3 bow, Vector3 aim, float flight, int steps)
    {
        System.Numerics.Vector3 N(Vector3 v) => new(v.X, v.Y, v.Z);
        var g = new System.Numerics.Vector3(0f, -(float)ProjectSettings.GetSetting("physics/3d/default_gravity"), 0f);
        System.Numerics.Vector3 from = N(bow), launch = ArrowRules.Launch(from, N(aim), g, flight);
        Vector3 before = bow;
        for (int i = 1; i <= steps; i++)
        {
            System.Numerics.Vector3 p = ArrowRules.At(from, launch, g, flight * i / steps);
            var now = new Vector3(p.X, p.Y, p.Z);
            if (FirstMet(c, before, now) is { } met) return met.Body;
            before = now;
        }
        return null;
    }

    /// <summary>
    /// A4. Every cover protects at least 4 m² of its roof from the archer who
    /// covers it: the squares where a man could stand and an arrow aimed at his
    /// chest meets the cover first. The zones of two archers never overlap.
    /// With <c>--negative</c> the arrows fly 2 s: they fall over the covers.
    /// </summary>
    private static async Task RoofsCover(ScenarioContext c)
    {
        RooftopsLevel level = await LoadRoofs(c, GameState.Instance.Profile.TradeId);
        c.Check("the roofs are loaded", level != null);
        if (level == null) return;
        c.Player.InputLocked = true;
        if (OS.GetCmdlineUserArgs().Contains("--sweep")) { SweepPosts(c, level); return; }
        foreach ((string archerName, string way, string coverName) in RoofCovers)
        {
            var archer = level.GetNode<ArcherPost>($"Archers/{archerName}");
            var roof = RoofWays.First(r => r.Name == way);
            float flight = archer.Score.FlightSeconds;
            if (ScenarioContext.Negative) flight = 2f;
            (float reach, float[] area, Vector3[] middle) = Judge(c, archer.Bow, flight, roof, CoverGrid, Mathf.CeilToInt(flight * Engine.PhysicsTicksPerSecond));
            int k = Array.IndexOf(roof.Covers, coverName);
            c.Check(FormattableString.Invariant($"{way}: {coverName} protects at least {CoverLeast:0} m² from {archerName}, within {CoverNear:0} m of the way"), area[k] >= CoverLeast,
                FormattableString.Invariant($"{area[k]:0.0} m² around ({middle[k].X:0.0}; {middle[k].Z:0.0}), flight {flight:0.0} s"));
            c.Check(FormattableString.Invariant($"{way}: {archerName} reaches at least {WayLeast * 100:0} % of the way"), reach >= WayLeast, FormattableString.Invariant($"{reach * 100:0} %"));
            int others = 0;
            foreach (Node child in level.GetNode("Archers").GetChildren())
                if (child is ArcherPost other && other != archer)
                    foreach (Rect2 a in archer.Score.Zones)
                        foreach (Rect2 b in other.Score.Zones)
                            if (a.Intersects(b)) others++;
            c.Check($"{way}: nobody else covers it", others == 0, $"{others} zones overlap");
        }
    }

    /// <summary>The way of the reference run on each roof, on the flat (X, Z), and the covers there.</summary>
    private static readonly (string Name, string Roof, Vector2[] Way, string[] Covers)[] RoofWays =
    {
        ("G1", "World/HouseEast", new Vector2[] { new(14f, -8.5f), new(6.3f, -9.6f), new(5f, -9.6f) }, new[] { "Hoist" }),
        ("G2", "World/HouseMid", new Vector2[] { new(3f, -9.6f), new(-4.2f, -9.6f), new(-4.6f, -5.5f), new(-7f, -5.5f) }, new[] { "Chimney1", "Chimney2", "Chimney3" }),
        ("G3", "World/HouseWest", new Vector2[] { new(-10f, -5.5f), new(-13.5f, -5.5f), new(-17.5f, -4.6f), new(-17.5f, -11f) }, new[] { "FallenRidge" }),
        ("G4", "Roofs/TitheBarn", new Vector2[] { new(-17.5f, -15f), new(-17.5f, -17.3f), new(-15.3f, -18.5f), new(-19f, -18.5f) }, new[] { "Dovecote" }),
    };

    /// <summary>Least share of the way an archer must reach, and how near to it a cover must protect, metres (PM, M2.14).</summary>
    private const float WayLeast = 0.6f, CoverNear = 3f;

    private static float FromWay(Vector2 p, Vector2[] way)
    {
        float best = float.PositiveInfinity;
        for (int i = 1; i < way.Length; i++) best = Mathf.Min(best, p.DistanceTo(Geometry2D.GetClosestPointToSegment(p, way[i - 1], way[i])));
        return best;
    }

    /// <summary>What an archer at <paramref name="bow"/> makes of a roof: the share of the way he reaches, and the m² each cover protects near it.</summary>
    private static (float Reach, float[] Protected, Vector3[] Middle) Judge(ScenarioContext c, Vector3 bow, float flight, (string Name, string Roof, Vector2[] Way, string[] Covers) roof, float grid, int steps)
    {
        RoofTop top = TopOf(c.Scene, roof.Name, roof.Roof);
        float chest = PerceptionRules.Body[PerceptionRules.ChestIndex].Height;
        int reached = 0, samples = 0;
        for (int i = 1; i < roof.Way.Length; i++)
        {
            float length = roof.Way[i - 1].DistanceTo(roof.Way[i]);
            for (float d = 0.125f; d < length; d += 0.25f)
            {
                Vector2 p = roof.Way[i - 1].MoveToward(roof.Way[i], d);
                samples++;
                if (StopsArrow(c, bow, new Vector3(p.X, top.Height + chest, p.Y), flight, steps) == null) reached++;
            }
        }
        var area = new float[roof.Covers.Length];
        var middle = new Vector3[roof.Covers.Length];
        var bodies = new Node[roof.Covers.Length];
        for (int i = 0; i < bodies.Length; i++) bodies[i] = c.Scene.GetNode($"Roofs/Cover/{roof.Covers[i]}");
        Node ground = c.Scene.GetNode(roof.Roof);
        for (float x = top.Plan.Position.X + grid / 2; x < top.Plan.End.X; x += grid)
            for (float z = top.Plan.Position.Y + grid / 2; z < top.Plan.End.Y; z += grid)
            {
                if (FromWay(new Vector2(x, z), roof.Way) > CoverNear) continue;
                if (FirstMet(c, new Vector3(x, top.Height + 4f, z), new Vector3(x, top.Height - 3f, z)) is not { } met || met.Body != ground) continue;
                Node stop = StopsArrow(c, bow, met.At + Vector3.Up * chest, flight, steps);
                int k = Array.IndexOf(bodies, stop);
                if (stop == null || k < 0) continue;
                area[k] += grid * grid;
                middle[k] += met.At * (grid * grid);
            }
        for (int i = 0; i < middle.Length; i++)
            if (area[i] > 0f) middle[i] /= area[i];
        return (samples > 0 ? (float)reached / samples : 0f, area, middle);
    }

    /// <summary>
    /// The tool that chose the posts (M2.14; <c>--sweep</c>, never in the verify):
    /// every free place on the ground north of the houses and the posts of today,
    /// three times of flight, for each roof; it notes the ones that satisfy both rules, and the best others.
    /// </summary>
    private static void SweepPosts(ScenarioContext c, RooftopsLevel level)
    {
        foreach (var roof in RoofWays)
        {
            RoofTop top = TopOf(level, roof.Name, roof.Roof);
            var posts = new List<Vector2>();
            foreach (Node child in level.GetNode("Archers").GetChildren())
                posts.Add(new Vector2(((Node3D)child).GlobalPosition.X, ((Node3D)child).GlobalPosition.Z));
            for (float z = -14f; z >= -18f; z -= 1f)
                for (float x = Mathf.Ceil(top.Plan.Position.X - 4f); x <= top.Plan.End.X + 4f; x += 1f)
                {
                    bool free = true;
                    foreach (Vector2 o in new Vector2[] { new(0.5f, 0f), new(-0.5f, 0f), new(0f, 0.5f), new(0f, -0.5f) })
                        free &= FirstMet(c, new Vector3(x + o.X, 20f, z + o.Y), new Vector3(x + o.X, -1f, z + o.Y)) is { } met && met.At.Y < 0.1f;
                    if (free) posts.Add(new Vector2(x, z));
                }
            var rows = new List<(bool Ok, float Flight, float X, float Reach, float Cover, string Text)>();
            foreach (float flight in new[] { 0.8f, 1.0f, 1.2f })
                foreach (Vector2 p in posts)
                {
                    (float reach, float[] area, _) = Judge(c, new Vector3(p.X, 1.4f, p.Y), flight, roof, 0.4f, 16);
                    float best = area.Max();
                    rows.Add((reach >= WayLeast && best >= CoverLeast, flight, p.X, reach, best, FormattableString.Invariant(
                        $"({p.X:0.#}; {p.Y:0.#}) {flight:0.0} s: way {reach * 100:0} %, {string.Join(" ", roof.Covers.Zip(area, (n, a) => FormattableString.Invariant($"{n} {a:0.0}")))}")));
                }
            c.Note($"{roof.Name}: {rows.Count(r => r.Ok)} of {rows.Count} are good");
            foreach (var r in rows.Where(r => r.Ok).OrderBy(r => r.Flight).ThenByDescending(r => r.X).Take(12)) c.Note($"{roof.Name} good {r.Text}");
            foreach (var r in rows.Where(r => !r.Ok).OrderByDescending(r => Mathf.Min(r.Reach / WayLeast, 1f) + Mathf.Min(r.Cover / CoverLeast, 1f)).Take(5)) c.Note($"{roof.Name} near {r.Text}");
        }
    }

    // ------------------------------------------------ what the street does, seen from outside

    /// <summary>
    /// Watches the archers and the arrows of a scene from their events: for
    /// every arrow when the bow was drawn, when it left and whether its mark was
    /// there for the whole flight (A5). Dispose it before the scene goes.
    /// </summary>
    private sealed class ArrowWatch : IDisposable
    {
        public sealed record Shot(string Archer, double DrawnAt, double LoosedAt, Vector3 Aim, float Flight)
        {
            public double EndedAt = -1;
            public bool Struck;
            public bool MarkAlways = true;
            /// <summary>Where the target was when it left and when it ended (to read a bench).</summary>
            public Vector3 ManAtStart, ManAtEnd;
        }

        public readonly List<Shot> Shots = new();
        public readonly ArrowPool Pool;
        private readonly List<ArcherPost> _archers = new();
        private readonly Dictionary<ArcherPost, double> _drawn = new();
        private readonly Dictionary<int, Shot> _flying = new();
        private readonly Func<double> _now;
        private int _last = -1;

        public ArrowWatch(Node level, Func<double> now)
        {
            _now = now;
            Pool = level.GetNode<ArrowPool>("Arrows");
            Pool.Loosed += OnLoosed;
            Pool.Ended += OnEnded;
            foreach (Node child in level.GetNode("Archers").GetChildren().Concat(level.GetNode("MarketArchers").GetChildren()))
                if (child is ArcherPost archer)
                {
                    archer.Drawn += OnDrawn;
                    archer.Loosed += OnArcherLoosed;
                    _archers.Add(archer);
                }
        }

        private void OnDrawn(ArcherPost archer, bool on) { if (on) _drawn[archer] = _now(); }
        private void OnLoosed(int i) => _last = i;
        private void OnArcherLoosed(ArcherPost archer)
        {
            var shot = new Shot(archer.Name, _drawn.GetValueOrDefault(archer, -1), _now(), Pool.AimOf(_last), archer.Score.FlightSeconds);
            shot.ManAtStart = Pool.Target?.Feet ?? Vector3.Zero;
            Shots.Add(shot);
            _flying[_last] = shot;
        }
        private void OnEnded(int i, bool struck)
        {
            if (!_flying.Remove(i, out Shot shot)) return;
            shot.EndedAt = _now();
            shot.Struck = struck;
            shot.ManAtEnd = Pool.Target?.Feet ?? Vector3.Zero;
        }

        /// <summary>Whether something of the world lies over the mark: shown, but nobody sees it (M2.15, found by looking at the game).</summary>
        private bool Buried(Vector3 mark)
        {
            var query = PhysicsRayQueryParameters3D.Create(mark + Vector3.Up * 0.3f, mark, PhysicsLayers.OccluderMask);
            using Godot.Collections.Dictionary over = Pool.GetWorld3D().DirectSpaceState.IntersectRay(query);
            var inside = PhysicsRayQueryParameters3D.Create(mark, mark + Vector3.Up * 4f, PhysicsLayers.OccluderMask);
            inside.HitBackFaces = true;
            inside.HitFromInside = true;
            using Godot.Collections.Dictionary under = Pool.GetWorld3D().DirectSpaceState.IntersectRay(inside);
            return over.Count > 0 || under.Count > 0;
        }

        /// <summary>Call it after every physics step: the marks of the arrows in flight must be there.</summary>
        public void Tick()
        {
            foreach ((int i, Shot shot) in _flying)
                if (!Pool.MarkShown(i) || !Pool.ArrowShown(i) || Buried(Pool.MarkPosition(i))) shot.MarkAlways = false;
        }

        public void Dispose()
        {
            if (GodotObject.IsInstanceValid(Pool))
            {
                Pool.Loosed -= OnLoosed;
                Pool.Ended -= OnEnded;
            }
            foreach (ArcherPost archer in _archers)
                if (GodotObject.IsInstanceValid(archer))
                {
                    archer.Drawn -= OnDrawn;
                    archer.Loosed -= OnArcherLoosed;
                }
        }
    }

    /// <summary>A point on the roof under the sky at X, Z, read from the colliders, just over it.</summary>
    private static Vector3 OnRoof(ScenarioContext c, float x, float z) =>
        FirstMet(c, new Vector3(x, 30f, z), new Vector3(x, 0f, z)) is { } met ? met.At + Vector3.Up * 0.05f : new Vector3(x, 0f, z);

    /// <summary>The pursuers stay at home: only the archers are under test.</summary>
    private static void HoldPursuit(RooftopsLevel level)
    {
        if (level.GetNodeOrNull("Pursuit") is { } pursuit) pursuit.ProcessMode = Node.ProcessModeEnum.Disabled;
    }

    // ------------------------------------------------ roofs_arrows

    /// <summary>
    /// M2.14 §5, A5. Whoever stands in the open on the drapers' roof is hit by
    /// the first arrow and killed by the second (the third at novice); the first
    /// never leaves before 2 s; every arrow has the bow drawn half a second and
    /// the mark for its whole flight; arrows leave every 2.5 s (3.5 at novice).
    /// Whoever steps aside when the mark appears, a quarter of a second late,
    /// is not hit. With <c>--negative</c> the man in the open steps aside and the
    /// other stands: the checks must fail.
    /// </summary>
    private static async Task RoofsArrows(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach (string grade in new[] { "normal", "novice" })
            {
                DevDifficulty.Set(grade, 0f);
                int kills = grade == "novice" ? 3 : 2;
                double reload = grade == "novice" ? 3.5 : 2.5;
                (RoofBot bot, List<ArrowWatch.Shot> shots, double clock0) = await Shooting(c, "cutpurse", ScenarioContext.Negative, 20.0);
                var struck = shots.Where(s => s.Struck).ToList();
                c.Check($"{grade}: whoever stands in the open dies at arrow {kills}", bot.Fell && struck.Count == kills && bot.Player.HealthValue <= 0f,
                    FormattableString.Invariant($"{struck.Count} of {shots.Count} arrows struck, health {bot.Player.HealthValue:0}, lost at {bot.FellAt:0.00} s"));
                c.Check($"{grade}: the first arrow never leaves before 2 s", shots.Count > 0 && shots[0].LoosedAt + clock0 >= 1.99,
                    shots.Count > 0 ? FormattableString.Invariant($"{shots[0].LoosedAt + clock0:0.00} s of the section") : "none");
                bool rhythm = shots.Count > 1;
                for (int i = 1; i < shots.Count; i++) rhythm &= Math.Abs(shots[i].LoosedAt - shots[i - 1].LoosedAt - reload) < 0.05;
                c.Check($"{grade}: an arrow every {FormattableString.Invariant($"{reload:0.0}")} s", rhythm, string.Join(", ", shots.Select(s => FormattableString.Invariant($"{s.LoosedAt:0.00}"))));
                CheckWarned(c, $"{grade}, standing", shots);
            }
            DevDifficulty.Reset();

            (RoofBot dodger, List<ArrowWatch.Shot> dodged, _) = await Shooting(c, "cutpurse", !ScenarioContext.Negative, 20.0);
            c.Check("whoever steps aside when the mark appears is not hit", !dodger.Fell && dodged.Count >= 4 && dodged.All(s => !s.Struck),
                $"{dodged.Count(s => s.Struck)} of {dodged.Count} arrows struck");
            CheckWarned(c, "stepping aside", dodged);

            // The stagger: no run for half a second, a quarter for the garrotter.
            foreach (string trade in RoofTrades)
            {
                RooftopsLevel level = await LoadRoofs(c, trade);
                var bot = new RoofBot(c, level);
                PutOnRoof(c, OnRoof(c, 8f, -9f));
                var far = new Vector3(13f, 0f, -9f);
                while (bot.Time < 0.5) { bot.Run(true); bot.Steer(far); await bot.Tick(); }
                bool ran = bot.Player.CurrentStance == PlayerController.Stance.Run;
                bot.Player.Wound(1f, level.GetNode<ArrowPool>("Arrows").Arrow.StaggerSeconds);
                double hurt = bot.Time;
                bool moved = true;
                while (bot.Time < hurt + 2.0)
                {
                    bot.Steer(far);
                    await bot.Tick();
                    if (bot.Player.CurrentStance == PlayerController.Stance.Run) break;
                    moved &= bot.Player.GroundSpeed > 1f;
                }
                double held = bot.Time - hurt;
                bot.Stop();
                double expected = trade == "garrotter" ? 0.25 : 0.5;
                c.Check(FormattableString.Invariant($"stagger, {trade}: walks for {expected:0.00} s, then runs"), ran && moved && Math.Abs(held - expected) < 0.04, FormattableString.Invariant($"{held:0.000} s"));
                c.Check($"{trade}: the health seam shows after a wound", c.Hud.HealthVisible);
            }
        }
        finally
        {
            DevDifficulty.Reset();
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    /// <summary>A5: every arrow that struck, and every other one, was announced by the bow and by the mark.</summary>
    private static void CheckWarned(ScenarioContext c, string who, List<ArrowWatch.Shot> shots)
    {
        int silent = shots.Count(s => s.DrawnAt < 0 || s.LoosedAt - s.DrawnAt < 0.48 || !s.MarkAlways);
        c.Check($"{who}: every arrow had the bow drawn 0.5 s and the mark for its whole flight", shots.Count > 0 && silent == 0, $"{silent} of {shots.Count} without warning");
    }

    /// <summary>
    /// A man on the open side of the drapers' roof for <paramref name="limit"/>
    /// seconds or until he dies; with <paramref name="dodges"/> he steps two
    /// metres aside a quarter of a second after each arrow leaves.
    /// </summary>
    private static async Task<(RoofBot, List<ArrowWatch.Shot>, double Clock0)> Shooting(ScenarioContext c, string trade, bool dodges, double limit)
    {
        RooftopsLevel level = await LoadRoofs(c, trade, threats: true);
        HoldPursuit(level);
        double clock0 = 10 * ScenarioContext.Step;   // the steps of the load
        var bot = new RoofBot(c, level);
        using var watch = new ArrowWatch(level, () => bot.Time);
        Vector3 a = OnRoof(c, 10.5f, -5.5f), b = OnRoof(c, 12.5f, -5.5f);
        PutOnRoof(c, a);
        Vector3 spot = a;
        int seen = 0;
        double react = double.PositiveInfinity;
        while (bot.Time < limit && !bot.Over)
        {
            if (watch.Shots.Count > seen) { seen = watch.Shots.Count; react = bot.Time + RoofReaction; }
            if (dodges && bot.Time >= react) { react = double.PositiveInfinity; spot = spot == a ? b : a; }
            if (bot.Near(spot, 0.1f)) bot.Stop(); else bot.Steer(spot);
            await bot.Tick();
            watch.Tick();
        }
        bot.Stop();
        return (bot, watch.Shots, clock0);
    }

    /// <summary>Seconds a person takes to react (order §6, human player).</summary>
    private const double RoofReaction = 0.25;

    // ------------------------------------------------ roofs_pursuit

    /// <summary>
    /// M2.14 §5. The pursuers set out 12 s after the start (16 at novice), run
    /// at 4 m/s while they see him, at 2 m/s with the lanterns up a second after
    /// they lost him, and again at 4 as soon as they see him; within 1.2 m he is
    /// taken and the roofs start again. Whoever stays behind a cover is always
    /// found: they never pass him by; whoever stands in the open on their roof
    /// makes them leave the path and is taken. Their path keeps to the flat tops, on the
    /// tiles only where they jump or take a plank. With <c>--negative</c> the
    /// pursuit is off: the checks must fail.
    /// </summary>
    private static async Task RoofsPursuit(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach (string grade in new[] { "normal", "novice" })
            {
                DevDifficulty.Set(grade, 0f);
                RooftopsLevel level = await LoadRoofs(c, "cutpurse", threats: true);
                QuietArchers(level);
                var pursuit = level.GetNode<RoofPursuit>("Pursuit");
                if (ScenarioContext.Negative) pursuit.ProcessMode = Node.ProcessModeEnum.Disabled;
                level.GetNode<FallZone>("FallZone").ProcessMode = Node.ProcessModeEnum.Disabled;
                c.Player.InputLocked = true;
                double at = 10 * ScenarioContext.Step, setOut = -1;
                pursuit.SetOut += () => setOut = at;
                Vector3 open = OnRoof(c, 0f, -9f), hidden = new(0f, 0.05f, 0f);
                PutOnRoof(c, open);
                double expected = grade == "novice" ? 16.0 : 12.0;
                int fast = 0, slow = 0, wrong = 0, raised = 0;
                double unseen = 0;
                float last = 0f;
                bool chased = false;
                while (at < expected + 9.0 && !level.GetNode<LevelAttempt>("Attempt").Over)
                {
                    // Seen, then in the street under the eaves, then seen again.
                    double since = at - expected;
                    Vector3 spot = since > 2.0 && since < 5.0 ? hidden : open;
                    if (ScenarioContext.Flat(c.Player.GlobalPosition, spot) > 0.5f) PutOnRoof(c, spot);
                    bool lostBefore = pursuit.Lost;
                    await c.Frames(1);
                    at += ScenarioContext.Step;
                    if (!pursuit.Running) continue;
                    float speed = (pursuit.Travelled - last) / (float)ScenarioContext.Step;
                    last = pursuit.Travelled;
                    unseen = pursuit.Sees ? 0 : unseen + ScenarioContext.Step;
                    // While one goes straight for him the path waits: his speed is not the path's.
                    if (since < 0.1 || pursuit.Chasing) { chased = true; continue; }
                    if (chased) { chased = false; continue; }
                    if (Math.Abs(speed - (lostBefore ? 2f : 4f)) > 0.1f) wrong++;
                    if (lostBefore) slow++; else fast++;
                    if (pursuit.Lost != unseen >= 0.99 && Math.Abs(unseen - 1.0) > 0.05) wrong++;
                    if (pursuit.Lost && pursuit.GetNode<LanternBearer>("First").Raised > 0.3f) raised++;
                }
                c.Check(FormattableString.Invariant($"{grade}: they set out after {expected:0} s"), Math.Abs(setOut - expected) < 0.1, FormattableString.Invariant($"{setOut:0.00} s"));
                c.Check($"{grade}: 4 m/s in sight, 2 m/s a second after they lost him, 4 again when they see him", fast > 200 && slow > 60 && wrong == 0, $"{fast} steps fast, {slow} slow, {wrong} wrong");
                c.Check($"{grade}: they raise the lanterns when they have lost him", raised > 0, $"{raised} steps");
            }
            DevDifficulty.Reset();

            // Whoever never moves from a cover is found, on every roof.
            foreach ((string name, Vector2 p) in new[] { ("hoist", BehindHoist), ("chimney", BehindChimney), ("ridge", BehindRidge), ("dovecote", BehindDovecote) })
            {
                RooftopsLevel level = await LoadRoofs(c, "cutpurse", threats: true);
                QuietArchers(level);
                var pursuit = level.GetNode<RoofPursuit>("Pursuit");
                if (ScenarioContext.Negative) pursuit.ProcessMode = Node.ProcessModeEnum.Disabled;
                var bot = new RoofBot(c, level);
                PutOnRoof(c, OnRoof(c, p.X, p.Y));
                while (bot.Time < 60.0 && !bot.Over) await bot.Tick();
                c.Check($"behind the {name} for good: taken", bot.Fell && pursuit.Travelled < pursuit.RouteLength + 0.01f,
                    FormattableString.Invariant($"taken at {bot.FellAt:0.0} s, after {pursuit.Travelled:0.0} of {pursuit.RouteLength:0.0} m"));
            }

            // Whoever stands in the open away from the path is seen, and they go for him.
            foreach ((string name, Vector2 p) in new[] { ("G1, south side", new Vector2(12f, -4.6f)), ("G2, south side", new Vector2(0f, -4.6f)), ("G3, north side", new Vector2(-16f, -9.4f)) })
            {
                RooftopsLevel level = await LoadRoofs(c, "cutpurse", threats: true);
                QuietArchers(level);
                var pursuit = level.GetNode<RoofPursuit>("Pursuit");
                if (ScenarioContext.Negative) pursuit.ProcessMode = Node.ProcessModeEnum.Disabled;
                var bot = new RoofBot(c, level);
                PutOnRoof(c, OnRoof(c, p.X, p.Y));
                bool left = false, trod = false;
                while (bot.Time < 60.0 && !bot.Over)
                {
                    await bot.Tick();
                    left |= pursuit.Chasing;
                    if (pursuit.Chasing && OnTiles(level, pursuit.GetNode<Node3D>("First").GlobalPosition)) trod = true;
                }
                c.Check($"in the open on {name}: they leave the path and take him, off the tiles", bot.Fell && left && !trod,
                    FormattableString.Invariant($"taken at {bot.FellAt:0.0} s, after {pursuit.Travelled:0.0} m of path, left it {left}, on the tiles {trod}"));
            }

            // The path: on the tiles only next to a gap or a plank.
            RooftopsLevel roofs = await LoadRoofs(c, "cutpurse");
            var route = new WrittenRoute(roofs.GetNode<PatrolRoute>("Pursuit/Route").Points);
            var onTiles = new List<bool>();
            var overGap = new List<bool>();
            const float step = 0.1f;
            for (float d = 0f; d <= route.Length; d += step)
            {
                Vector3 p = route.At(d, out _);
                onTiles.Add(OnTiles(roofs, p));
                overGap.Add(FirstMet(c, p + Vector3.Up * 2f, p + Vector3.Down * 1.5f) is not { } met || met.Body is BreakablePlank);
            }
            int stray = 0, reach = Mathf.RoundToInt(1.2f / step);
            for (int i = 0; i < onTiles.Count; i++)
            {
                if (!onTiles[i]) continue;
                bool jump = false;
                for (int k = Math.Max(0, i - reach); k <= Math.Min(onTiles.Count - 1, i + reach); k++) jump |= overGap[k];
                if (!jump) stray++;
            }
            c.Check("their path keeps off the tiles, except where they jump", stray == 0, FormattableString.Invariant($"{stray * step:0.0} m of {route.Length:0.0} on the tiles"));
        }
        finally
        {
            DevDifficulty.Reset();
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    /// <summary>Only the pursuers are under test.</summary>
    private static void QuietArchers(RooftopsLevel level)
    {
        foreach (Node child in level.GetNode("Archers").GetChildren()) ((ArcherPost)child).StandDown();
    }

    /// <summary>Whether a point of the plan is on one of the bands of tiles.</summary>
    private static bool OnTiles(RooftopsLevel level, Vector3 p)
    {
        foreach (Node child in level.GetNode("Roofs/Edges").GetChildren())
        {
            var shape = child.GetNode<CollisionShape3D>("Shape");
            Vector3 half = ((BoxShape3D)shape.Shape).Size / 2f, off = (p - shape.GlobalPosition).Abs();
            if (off.X < half.X && off.Z < half.Z && off.Y < 1.5f) return true;
        }
        return false;
    }

    // ------------------------------------------------ roofs_arrow_reuse

    /// <summary>
    /// A6, CR-059. The set of arrows is fixed: nothing is made or freed however
    /// many are loosed; with every arrow in flight one more is refused without an
    /// error; an arrow used again flies exactly as a new one; no byte is created
    /// per step by the arrows, the archers and the pursuers. The times (mean and
    /// worst step) are noted for this machine: the reference PC is measured apart.
    /// With <c>--negative</c> the set keeps growing and the second flight has
    /// another aim: the checks must fail.
    /// </summary>
    private static async Task RoofsArrowReuse(ScenarioContext c)
    {
        RooftopsLevel level = await LoadRoofs(c, GameState.Instance.Profile.TradeId, threats: true);
        QuietArchers(level);
        c.Player.InputLocked = true;
        var pool = level.GetNode<ArrowPool>("Arrows");
        pool.Target = null;
        var archer = level.GetNode<ArcherPost>("Archers/ArcherEast");
        Vector3 from = archer.Bow, aim = OnRoof(c, 12f, -5f) + Vector3.Up * 1.15f;
        double dt = ScenarioContext.Step;
        int size = pool.Size, children = pool.GetChildCount();

        // The path of the first arrow ever, step by step, and where it ends.
        List<Vector3> Fly(Vector3 at)
        {
            var path = new List<Vector3>();
            int index = -1;
            void Note(int i) => index = i;
            pool.Loosed += Note;
            pool.Loose(from, at, 1f);
            pool.Loosed -= Note;
            while (pool.InFlight(index)) { pool._PhysicsProcess(dt); path.Add(pool.PositionOf(index)); }
            return path;
        }
        List<Vector3> first = Fly(aim);

        // Many volleys: every arrow of the set is used many times.
        int volleys = 40;
        for (int v = 0; v < volleys; v++)
        {
            for (int i = 0; i < size; i++) pool.Loose(from, aim + Vector3.Right * (i * 0.1f), 1f);
            while (pool.Flying > 0) pool._PhysicsProcess(dt);
        }
        if (ScenarioContext.Negative) pool.AddChild(new Node3D());
        c.Check($"{volleys * size + 1} arrows with a set of {size}: nothing made, nothing freed", pool.GetChildCount() == children, $"{children} nodes before, {pool.GetChildCount()} after");
        List<Vector3> again = Fly(ScenarioContext.Negative ? aim + Vector3.Right : aim);
        c.Check("an arrow used again flies as a new one, step by step", first.SequenceEqual(again), $"{first.Count} and {again.Count} steps, ends {first[^1]} and {again[^1]}");

        int refused = pool.RefusedCount;
        for (int i = 0; i < size + 5; i++) pool.Loose(from, aim, 1f);
        c.Check("with every arrow in flight one more is refused, without an error", pool.Flying == size && pool.RefusedCount - refused == 5, $"{pool.Flying} flying, {pool.RefusedCount - refused} refused");
        while (pool.Flying > 0) pool._PhysicsProcess(dt);
        c.Check("then the oldest stuck are taken again", pool.Loose(from, aim, 1f));
        while (pool.Flying > 0) pool._PhysicsProcess(dt);

        // Bytes and times, the steps called by hand: nothing else runs in between.
        const int steps = 3600;
        (long bytes, double mean, double worst) = Measure(steps, i =>
        {
            if (i % 6 == 0) pool.Loose(from, aim, 1f);   // ten a second
            pool._PhysicsProcess(dt);
        });
        c.Check("the arrows create no memory: 10 a second for a minute", bytes == 0, $"{bytes} bytes in {steps} steps");
        c.Note(FormattableString.Invariant($"arrows, 10 a second: mean {mean * 1000:0.0} µs, worst {worst * 1000:0.0} µs per step ({pool.LoosedCount} loosed)"));
        (bytes, mean, worst) = Measure(steps, i =>
        {
            if (pool.Flying < size) pool.Loose(from, aim, 1f);
            pool._PhysicsProcess(dt);
        });
        c.Check($"the arrows create no memory: the set always in flight ({size})", bytes == 0, $"{bytes} bytes in {steps} steps");
        c.Note(FormattableString.Invariant($"arrows, the whole set in flight: mean {mean * 1000:0.0} µs, worst {worst * 1000:0.0} µs per step"));
        while (pool.Flying > 0) pool._PhysicsProcess(dt);

        var pursuit = level.GetNode<RoofPursuit>("Pursuit");
        PutOnRoof(c, OnRoof(c, 12f, -5f));
        await c.Frames(60);   // the light sensor settles: he is seen
        archer.Arm(c.Player, 1f);
        pool.Target = null;
        int loosed = pool.LoosedCount;
        (bytes, mean, worst) = Measure(steps, _ => { archer._PhysicsProcess(dt); pool._PhysicsProcess(dt); });
        archer.StandDown();
        c.Check("an archer creates no memory", bytes == 0 && pool.LoosedCount - loosed >= 15, $"{bytes} bytes in {steps} steps, {pool.LoosedCount - loosed} arrows");
        c.Note(FormattableString.Invariant($"archer and arrows: mean {mean * 1000:0.0} µs, worst {worst * 1000:0.0} µs per step"));
        PutOnRoof(c, new Vector3(-37f, 0.05f, -10f));   // on the ground behind the stalls: out of their reach, or taking him would be measured too
        pursuit.Begin(c.Player, 0f);
        (bytes, mean, worst) = Measure(steps, _ => pursuit._PhysicsProcess(dt));
        c.Check("the pursuers create no memory", bytes == 0 && pursuit.Travelled > 1f, $"{bytes} bytes in {steps} steps");
        c.Note(FormattableString.Invariant($"pursuers: mean {mean * 1000:0.0} µs, worst {worst * 1000:0.0} µs per step"));
        pursuit.Halt();
    }

    /// <summary>Bytes made on this thread and milliseconds per step, mean and worst, of <paramref name="step"/>; the first steps warm the code up.</summary>
    private static (long Bytes, double Mean, double Worst) Measure(int steps, Action<int> step)
    {
        for (int i = 0; i < 300; i++) step(i);
        var watch = new System.Diagnostics.Stopwatch();
        double worst = 0;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < steps; i++)
        {
            long at = watch.ElapsedTicks;
            watch.Start();
            step(i);
            watch.Stop();
            worst = Math.Max(worst, (watch.ElapsedTicks - at) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
        }
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return (bytes, watch.Elapsed.TotalMilliseconds / steps, worst);
    }
}

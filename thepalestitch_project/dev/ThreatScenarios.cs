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
    /// <summary>Each archer with the covers of his ground and the roof they stand on (order §4).</summary>
    private static readonly (string Archer, string Roof, string Cover)[] RoofCovers =
    {
        ("ArcherEast", "World/HouseEast", "Hoist"),
        ("ArcherMiddle", "World/HouseMid", "Chimney1"),
        ("ArcherMiddle", "World/HouseMid", "Chimney2"),
        ("ArcherMiddle", "World/HouseMid", "Chimney3"),
        ("ArcherWest", "World/HouseWest", "FallenRidge"),
        ("ArcherLane", "Roofs/TitheBarn", "Dovecote"),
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
    private static Node StopsArrow(ScenarioContext c, ArcherPost archer, Vector3 aim)
    {
        System.Numerics.Vector3 N(Vector3 v) => new(v.X, v.Y, v.Z);
        float flight = archer.Score.FlightSeconds;
        var g = new System.Numerics.Vector3(0f, -(float)ProjectSettings.GetSetting("physics/3d/default_gravity"), 0f);
        System.Numerics.Vector3 from = N(archer.Bow), launch = ArrowRules.Launch(from, N(aim), g, flight);
        Vector3 before = archer.Bow;
        int steps = Mathf.CeilToInt(flight * Engine.PhysicsTicksPerSecond);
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
        float chest = PerceptionRules.Body[PerceptionRules.ChestIndex].Height;
        foreach ((string archerName, string roofPath, string coverName) in RoofCovers)
        {
            var archer = level.GetNode<ArcherPost>($"Archers/{archerName}");
            var cover = level.GetNode<StaticBody3D>($"Roofs/Cover/{coverName}");
            RoofTop roof = TopOf(level, roofPath, roofPath);
            int covered = 0, open = 0;
            Vector3 middle = Vector3.Zero;
            for (float x = roof.Plan.Position.X + CoverGrid / 2; x < roof.Plan.End.X; x += CoverGrid)
                for (float z = roof.Plan.Position.Y + CoverGrid / 2; z < roof.Plan.End.Y; z += CoverGrid)
                {
                    // Where a man stands: the first thing under the sky must be the roof itself, not a cover.
                    if (FirstMet(c, new Vector3(x, roof.Height + 4f, z), new Vector3(x, roof.Height - 3f, z)) is not { } ground) continue;
                    if (ground.Body != level.GetNode(roofPath)) continue;
                    if (StopsArrow(c, archer, ground.At + Vector3.Up * chest) == cover)
                    {
                        covered++;
                        middle += ground.At;
                    }
                    else open++;
                }
            float area = covered * CoverGrid * CoverGrid;
            if (covered > 0) middle /= covered;
            c.Check($"{coverName} protects at least {CoverLeast:0} m² from {archerName}", area >= CoverLeast,
                FormattableString.Invariant($"{area:0.0} m² around ({middle.X:0.0}; {middle.Z:0.0}), {open * CoverGrid * CoverGrid:0} m² open"));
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
        public sealed record Shot(string Archer, double DrawnAt, double LoosedAt, Vector3 Aim)
        {
            public double EndedAt = -1;
            public bool Struck;
            public bool MarkAlways = true;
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
            foreach (Node child in level.GetNode("Archers").GetChildren())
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
            var shot = new Shot(archer.Name, _drawn.GetValueOrDefault(archer, -1), _now(), Pool.AimOf(_last));
            Shots.Add(shot);
            _flying[_last] = shot;
        }
        private void OnEnded(int i, bool struck)
        {
            if (!_flying.Remove(i, out Shot shot)) return;
            shot.EndedAt = _now();
            shot.Struck = struck;
        }

        /// <summary>Call it after every physics step: the marks of the arrows in flight must be there.</summary>
        public void Tick()
        {
            foreach ((int i, Shot shot) in _flying)
                if (!Pool.MarkShown(i) || !Pool.ArrowShown(i)) shot.MarkAlways = false;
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
    /// never leaves before 3 s; every arrow has the bow drawn half a second and
    /// the mark for its whole flight; arrows leave every 3 s (4 at novice).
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
                double reload = grade == "novice" ? 4.0 : 3.0;
                (RoofBot bot, List<ArrowWatch.Shot> shots, double clock0) = await Shooting(c, "cutpurse", ScenarioContext.Negative, 20.0);
                var struck = shots.Where(s => s.Struck).ToList();
                c.Check($"{grade}: whoever stands in the open dies at arrow {kills}", bot.Fell && struck.Count == kills && bot.Player.HealthValue <= 0f,
                    FormattableString.Invariant($"{struck.Count} of {shots.Count} arrows struck, health {bot.Player.HealthValue:0}, lost at {bot.FellAt:0.00} s"));
                c.Check($"{grade}: the first arrow never leaves before 3 s", shots.Count > 0 && shots[0].LoosedAt + clock0 >= 2.99,
                    shots.Count > 0 ? FormattableString.Invariant($"{shots[0].LoosedAt + clock0:0.00} s of the section") : "none");
                bool rhythm = shots.Count > 1;
                for (int i = 1; i < shots.Count; i++) rhythm &= Math.Abs(shots[i].LoosedAt - shots[i - 1].LoosedAt - reload) < 0.05;
                c.Check($"{grade}: an arrow every {reload:0} s", rhythm, string.Join(", ", shots.Select(s => FormattableString.Invariant($"{s.LoosedAt:0.00}"))));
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
                HoldPursuit(level);
                foreach (Node child in level.GetNode("Archers").GetChildren()) ((ArcherPost)child).StandDown();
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
        RooftopsLevel level = await LoadRoofs(c, trade);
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
}

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the group of guards (M1.7, CR-034), in the test yard
/// <c>dev/scenes/GroupYard.tscn</c>: two crossing rounds, a gate with a sentry
/// post, two dark hiding places. With <c>--negative</c> each one sets up the
/// situation without the behaviour it checks, so its checks must fail (Guide §29.2).
/// </summary>
public static partial class Scenarios
{
    public const string GroupYardScene = "res://dev/scenes/GroupYard.tscn";

    // Yard geometry (see GroupYard.tscn): inside the walls x ∈ [-15, 15], z ∈ [-10, 10].
    private static readonly Vector3 YardStart = new(-13.75f, 0f, -8.5f);
    private static readonly Rect2 YardBounds = new(-20f, -15f, 40f, 30f);
    private const float YardExpectedArea = 594f;
    private const float YardAreaTolerance = 15f;

    /// <summary>All the watchmen of the current scene, in tree order.</summary>
    private static List<Watchman> Watchmen(ScenarioContext c) =>
        c.Tree.GetNodesInGroup(Watchman.Group).OfType<Watchman>().ToList();

    private static async Task GroupYardLoads(ScenarioContext c)
    {
        await c.Load(GroupYardScene);
        c.Check("yard loads", c.Scene is GroupYard && c.Scene.SceneFilePath == GroupYardScene, c.Scene?.SceneFilePath ?? "no scene");
        if (c.Scene is not GroupYard yard) return;

        List<Watchman> guards = Watchmen(c);
        List<Watchman> rounds = guards.Where(g => !g.Sentry).ToList();
        Watchman sentry = guards.FirstOrDefault(g => g.Sentry);
        c.Check("two guards on rounds and one at the post", rounds.Count == 2 && sentry != null,
            $"{rounds.Count} on rounds, {guards.Count - rounds.Count} at a post");
        if (rounds.Count != 2 || sentry == null) return;

        foreach (Watchman g in rounds)
            c.Check($"{g.Name}: round of four points, hiding places known", g.Watch.Round.Count == 4 && g.SearchPoints.Count >= 2,
                $"{g.Watch.Round.Count} round points, {g.SearchPoints.Count} hiding places");

        var starts = rounds.Select(g => g.GlobalPosition).ToArray();
        // Negative: the guards are frozen, so they cannot be seen patrolling.
        if (ScenarioContext.Negative)
            foreach (Watchman g in rounds) g.ProcessMode = Node.ProcessModeEnum.Disabled;
        await c.Wait(3.0);

        for (int i = 0; i < rounds.Count; i++)
        {
            Watchman g = rounds[i];
            float moved = ScenarioContext.Flat(g.GlobalPosition, starts[i]);
            c.Check($"{g.Name} sets off on the round", g.Current == StateKind.Patrol && moved >= 1f,
                $"state {g.Current}, walked {moved:0.0} m in 3 s");
        }
        float off = ScenarioContext.Flat(sentry.GlobalPosition, sentry.PostPosition);
        c.Check("the sentry holds the post", sentry.Current == StateKind.Patrol && off <= 0.5f,
            $"state {sentry.Current}, {off:0.00} m from the post");
        c.Check("no alarm while the player hides in the alley", !yard.Over);

        // Closed perimeter (CR-021): the gate is shut, the walls have no gap.
        if (ScenarioContext.Negative) yard.GetNode("World/Gate").Free();
        var map = new ReachabilityMap();
        await map.Build(c.Scene, yard.GetNode<Node3D>("World"), YardStart, YardBounds);
        c.Check("walkable area as designed", Mathf.Abs(map.AreaSquareMetres - YardExpectedArea) <= YardAreaTolerance,
            $"{map.AreaSquareMetres:0.#} m² (expected {YardExpectedArea} ± {YardAreaTolerance})");
        foreach (var (name, point) in new[]
                 {
                     ("dead end of the alley", new Vector3(-13.75f, 0, -9.5f)),
                     ("behind the crates", new Vector3(-9f, 0, 8f)),
                     ("in front of the gate", new Vector3(14.2f, 0, 0)),
                     ("centre of the yard", Vector3.Zero),
                 })
            c.Check($"{name} reachable", map.CanReach(YardStart, point));
        foreach (Watchman g in guards)
        {
            int lost = g.Watch.Round.Count(p => !map.CanReach(YardStart, p)) + g.SearchPoints.Count(p => !map.CanReach(YardStart, p));
            c.Check($"{g.Name}: every round point and hiding place on the ground", lost == 0, $"{lost} out of reach");
        }
        foreach (var (name, point) in new[]
                 {
                     ("north of the yard", new Vector3(0, 0, -12.5f)),
                     ("south of the yard", new Vector3(0, 0, 12.5f)),
                     ("west of the yard", new Vector3(-17.5f, 0, 0)),
                     ("beyond the gate", new Vector3(17.5f, 0, 0)),
                 })
            c.Check($"no way {name}", !map.CanReach(YardStart, point));

        string png = c.ReportDir.PathJoin("group_yard_reachability.png");
        map.Picture.SavePng(png);
        c.Note($"Map: {png}");
        map.Free();
    }
}

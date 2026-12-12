using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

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
    private const float YardExpectedArea = 593f;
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
        List<Watchman> rounds = guards.Where(g => !g.KeepsPost).ToList();
        Watchman sentry = guards.FirstOrDefault(g => g.KeepsPost);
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
                     ("north-east pocket behind the screen wall", new Vector3(14.6f, 0, -4f)),
                     ("the end of the reference route, by the gate", GateReach),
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

    // ------------------------------------------------------------ the cast of the yard

    /// <summary>Far outside the walls: a player there is out of play and out of every sense.</summary>
    private static readonly Vector3 YardAway = new(60f, 0.05f, 60f);

    /// <summary>The three actors of the yard, by their names in the scene.</summary>
    private sealed record YardCast(GroupYard Yard, Watchman West, Watchman North, Watchman Sentry);

    /// <summary>Loads the yard with <paramref name="seed"/> and takes the player out of play: nothing but the guards happens.</summary>
    private static async Task<YardCast> QuietYard(ScenarioContext c, int seed = ScenarioContext.DefaultSeed)
    {
        await c.Load(GroupYardScene, seed);
        var yard = (GroupYard)c.Scene;
        var player = c.Player;
        player.GlobalPosition = YardAway;
        player.Velocity = Vector3.Zero;
        player.ResetPhysicsInterpolation();
        player.ProcessMode = Node.ProcessModeEnum.Disabled;
        await c.Frames(1);
        return new YardCast(yard, yard.GetNode<Watchman>("GuardWestEast"), yard.GetNode<Watchman>("GuardNorthSouth"), yard.GetNode<Watchman>("Sentry"));
    }

    /// <summary>The actor takes no more steps: a fixed point, a source of noise that does not move.</summary>
    private static void Freeze(Watchman guard) => guard.ProcessMode = Node.ProcessModeEnum.Disabled;

    private static Vector3 Forward(Watchman guard) => Planar.Flat(-guard.GlobalBasis.Z).Normalized();

    /// <summary>Puts <paramref name="guard"/> at <paramref name="where"/> (same height as he was).</summary>
    private static void PlaceAt(Watchman guard, Vector3 where)
    {
        where.Y = guard.GlobalPosition.Y;
        guard.GlobalPosition = where;
        guard.Velocity = Vector3.Zero;
        guard.ResetPhysicsInterpolation();
    }

    // ------------------------------------------------------------ shout_brings_the_ally

    /// <summary>How near to the point of the shout counts as having come to it.</summary>
    private const float ShoutArrivalWithin = 2.0f;

    /// <summary>Seconds the ally has to come to the point of the shout (9 m at 2.4 m/s, ample).</summary>
    private const double ShoutArrivalLimit = 20.0;

    /// <summary>
    /// CR-034, S2, criterion A4. One guard enters the hunt; the other, within the
    /// reach of the shout and with no wall between, becomes at least suspicious
    /// and goes to the <b>point of the shout</b>, not to where the player is
    /// (parked far away: the ally cannot know it). The point of the shout is
    /// 7.5 m or more from the ally's own round. Negative: the caller is not made
    /// to hunt, so nobody shouts.
    /// </summary>
    private static async Task ShoutBringsTheAlly(ScenarioContext c)
    {
        YardCast q = await QuietYard(c);
        Watchman caller = q.West, ally = q.North;
        Freeze(q.Sentry);
        Vector3 playerAt = c.Player.GlobalPosition;
        c.Check("the ally is on his round before the shout", ally.Current == StateKind.Patrol && ally.AlertLevel == AlertLevel.Calm,
            $"{ally.Current}, {ally.AlertLevel}");
        if (!ScenarioContext.Negative) caller.Awareness.ForceLevel(AlertLevel.Hunting);

        float best = float.MaxValue;
        bool investigated = false;
        double at = -1, t = 0;
        while (t < ShoutArrivalLimit)
        {
            await c.Frames(3);
            t += 3 * ScenarioContext.Step;
            investigated |= ally.Current == StateKind.Investigate;
            if (caller.Allies.ShoutsGiven == 0) continue;
            best = Mathf.Min(best, ScenarioContext.Flat(ally.GlobalPosition, caller.Allies.LastShout));
            if (best <= ShoutArrivalWithin) { at = t; break; }
        }
        c.Check("the caller shouts once", caller.Allies.ShoutsGiven == 1, $"{caller.Allies.ShoutsGiven} shouts");
        c.Check("the ally heard it", ally.Allies.ShoutsHeard >= 1 && ally.Allies.LastShoutFrom == caller, $"{ally.Allies.ShoutsHeard} heard");
        if (ally.Allies.ShoutsHeard > 0)
            c.Check("what he heard was the point of the shout", ScenarioContext.Flat(ally.Allies.LastShoutHeard, caller.Allies.LastShout) < 0.01f,
                $"{ScenarioContext.Flat(ally.Allies.LastShoutHeard, caller.Allies.LastShout):0.000} m apart");
        c.Check("the ally went to investigate", investigated);
        c.Check($"the ally is at the point of the shout within {ShoutArrivalWithin:0.#} m in {ShoutArrivalLimit:0} s", at >= 0,
            at >= 0 ? $"after {at:0.0} s" : best < float.MaxValue ? $"closest {best:0.0} m" : "no shout");
        c.Check("the ally is at least suspicious", ally.AlertLevel >= AlertLevel.Suspicious, $"{ally.AlertLevel}");
        float fromPlayer = caller.Allies.ShoutsGiven > 0 ? ScenarioContext.Flat(caller.Allies.LastShout, playerAt) : 0f;
        c.Check("the point of the shout is not where the player is", fromPlayer > 20f, $"{fromPlayer:0} m from the player");
    }

    // ------------------------------------------------------------ shout_behind_walls_is_not_heard

    /// <summary>
    /// CR-034, A4. A shout does not reach beyond its radius (14 m) nor through
    /// three walls (14 × 0.45³ = 1.3 m); the sentry, who would hear it in open
    /// air from 9 m, stays as he was. The control: with the walls gone he hears
    /// the very same shout (so the scenario can tell). Negative: no walls and
    /// the shout comes from 10 m.
    /// </summary>
    private static async Task ShoutBehindWallsIsNotHeard(ScenarioContext c)
    {
        YardCast q = await QuietYard(c);
        Watchman listener = q.Sentry, caller = q.West;
        Freeze(caller); Freeze(q.North);
        float radius = caller.Archetype.ShoutRadius;
        Vector3 post = listener.GlobalPosition;

        // 1. Out of range, open air: 16 m (negative: 10 m).
        float far = ScenarioContext.Negative ? 3f : -3f;
        NoiseBus.Emit(new Vector3(far, 0.05f, 0f), radius, NoiseKind.Voice, caller);
        await c.Wait(3.0);
        float apart = post.X - far;
        c.Check($"a shout {apart:0} m away (radius {radius:0} m) is not heard", listener.Allies.ShoutsHeard == 0 && listener.AlertLevel == AlertLevel.Calm,
            $"{listener.Allies.ShoutsHeard} heard, {listener.AlertLevel}");

        // 2. In range but behind three walls.
        var walls = new List<StaticBody3D>();
        if (!ScenarioContext.Negative)
            foreach (float x in new[] { 6f, 8f, 10f })
            {
                var wall = new StaticBody3D { CollisionLayer = PhysicsLayers.World, Position = new Vector3(x, 1.75f, 0f) };
                wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.3f, 3.5f, 8f) } });
                q.Yard.AddChild(wall);
                walls.Add(wall);
            }
        await c.Frames(2);
        Vector3 origin = new(4.3f, 0.05f, 0f);
        NoiseBus.Emit(origin, radius, NoiseKind.Voice, caller);
        await c.Wait(3.0);
        float near = post.X - origin.X;
        c.Check($"a shout {near:0} m away behind three walls is not heard", listener.Allies.ShoutsHeard == 0 && listener.AlertLevel == AlertLevel.Calm,
            $"{listener.Allies.ShoutsHeard} heard, {listener.AlertLevel}");
        c.Check("the sentry is where he was, at his post", ScenarioContext.Flat(listener.GlobalPosition, post) <= 0.5f && listener.Current == StateKind.Patrol,
            $"{listener.Current}, {ScenarioContext.Flat(listener.GlobalPosition, post):0.00} m from the post");

        // 3. Control: the same shout with the walls gone.
        foreach (StaticBody3D wall in walls) wall.Free();
        await c.Frames(2);
        NoiseBus.Emit(origin, radius, NoiseKind.Voice, caller);
        await c.Frames(6);
        c.Check("control: with the walls gone the same shout is heard", listener.Allies.ShoutsHeard == 1 && listener.Current == StateKind.Investigate,
            $"{listener.Allies.ShoutsHeard} heard, {listener.Current}");
    }

    // ------------------------------------------------------------ ally_footsteps_are_ignored

    /// <summary>
    /// CR-015, CR-034, A5. The footsteps of a companion bring no investigation;
    /// the same footsteps made by the player do. Negative: the first noise
    /// comes from the player.
    /// </summary>
    private static async Task AllyFootstepsAreIgnored(ScenarioContext c)
    {
        YardCast q = await QuietYard(c);
        Watchman listener = q.Sentry, companion = q.West;
        Freeze(companion); Freeze(q.North);
        Vector3 at = listener.GlobalPosition + Forward(listener) * 4f;

        float radius = NoiseBus.Emit(at, 8f, NoiseKind.Footstep, ScenarioContext.Negative ? c.Player : companion);
        await c.Wait(1.0);
        c.Check("the footsteps of a companion bring no investigation", listener.Current == StateKind.Patrol && listener.Awareness.EventUnrest == 0f,
            $"{listener.Current}, events {listener.Awareness.EventUnrest:0.00} (noise of {radius:0} m, 4 m away)");

        NoiseBus.Emit(at, 8f, NoiseKind.Footstep, c.Player);
        await c.Wait(0.5);
        c.Check("the same footsteps of the player do", listener.Current == StateKind.Investigate, $"{listener.Current}");
    }

    // ------------------------------------------------------------ seeing_ally_search_raises_alert

    /// <summary>Metres in front of the sentry where a companion is made to search.</summary>
    private const float SightDistance = 7f;

    /// <summary>
    /// CR-034, S3, criterion A6. A companion who investigates in front of the
    /// sentry, in his focal cone, raises his level by one step, once, and
    /// the level is Restless (the nearer step, not the hunt). A sentry already
    /// suspicious is not raised any more (the ceiling). Negative: the companion
    /// does not search (first part); the sentry is only restless (second).
    /// </summary>
    private static async Task SeeingAllySearchRaisesAlert(ScenarioContext c)
    {
        // One step, once.
        YardCast q = await QuietYard(c);
        Watchman watcher = q.Sentry, companion = q.West;
        Freeze(q.North);
        Vector3 there = watcher.GlobalPosition + Forward(watcher) * SightDistance;
        PlaceAt(companion, there);
        await c.Frames(2);
        c.Check("the sentry is calm and has seen nothing", watcher.AlertLevel == AlertLevel.Calm && watcher.Allies.CompanionsSeen == 0, $"{watcher.AlertLevel}");
        if (!ScenarioContext.Negative) NoiseBus.Emit(there, 3f, NoiseKind.Footstep, c.Player);
        await c.Wait(6.0);
        c.Check("the companion is searching (investigation or search)", companion.Allies.Searching, $"{companion.Current}");
        c.Check("the sentry saw him once", watcher.Allies.CompanionsSeen == 1 && watcher.Allies.LastCompanionSeen == companion, $"{watcher.Allies.CompanionsSeen} seen");
        c.Check("and went up one step, to restless", watcher.AlertLevel == AlertLevel.Restless, $"{watcher.AlertLevel}");
        await c.Wait(8.0);
        c.Check("a long search is the same episode: still once, still restless", watcher.Allies.CompanionsSeen == 1 && watcher.AlertLevel == AlertLevel.Restless,
            $"{watcher.Allies.CompanionsSeen} seen, {watcher.AlertLevel}, companion {companion.Current}");

        // The ceiling: already suspicious, he does not go further.
        q = await QuietYard(c);
        watcher = q.Sentry; companion = q.West;
        Freeze(q.North);
        watcher.Awareness.ForceLevel(ScenarioContext.Negative ? AlertLevel.Restless : GroupRules.SightCeiling);
        there = watcher.GlobalPosition + Forward(watcher) * SightDistance;
        PlaceAt(companion, there);
        await c.Frames(2);
        NoiseBus.Emit(there, 3f, NoiseKind.Footstep, c.Player);
        await c.Wait(6.0);
        c.Check("the companion is searching in front of him", companion.Allies.Searching, $"{companion.Current}");
        c.Check("a sentry already suspicious is not raised by the sight", watcher.Allies.CompanionsSeen == 0 && watcher.AlertLevel == GroupRules.SightCeiling,
            $"{watcher.Allies.CompanionsSeen} seen, {watcher.AlertLevel}, events {watcher.Awareness.EventUnrest:0.00}");
    }

    // ------------------------------------------------------------ sentry_holds_post_and_glances

    /// <summary>Seconds the sentry is watched at his post.</summary>
    private const double PostWatch = 40.0;

    /// <summary>
    /// CR-036. Left alone, the sentry stays at his post, never leaves it, and
    /// looks around now and then (mean 7 s: at least two glances in 40 s).
    /// Negative: the sentry is frozen.
    /// </summary>
    private static async Task SentryHoldsPostAndGlances(ScenarioContext c)
    {
        YardCast q = await QuietYard(c);
        Watchman sentry = q.Sentry;
        Vector3 post = sentry.GlobalPosition;
        if (ScenarioContext.Negative) Freeze(sentry);
        float far = 0f;
        bool patrolling = true;
        for (double t = 0; t < PostWatch; t += 0.5)
        {
            await c.Frames(30);
            far = Mathf.Max(far, ScenarioContext.Flat(sentry.GlobalPosition, post));
            patrolling &= sentry.Current == StateKind.Patrol;
        }
        c.Check("the sentry keeps the post", far <= 0.5f && patrolling && sentry.KeepsPost, $"furthest {far:0.00} m, patrolling {patrolling}");
        c.Check($"he glances around: at least two in {PostWatch:0} s", sentry.Glances >= 2, $"{sentry.Glances} glances");
        c.Check("nobody raised the alarm", !q.Yard.Over && sentry.AlertLevel == AlertLevel.Calm, $"{sentry.AlertLevel}");
    }

    // ------------------------------------------------------------ sentry_is_data_only

    /// <summary>
    /// CR-036, A7. The sentry is a <c>Watchman</c> with a <c>WatchBrain</c>, like
    /// the others: what makes him a sentry is the archetype (<c>Duty = Post</c>,
    /// <c>sentry.tres</c>), not a class and not the flag of the instance.
    /// Negative: the one examined is a guard of the round.
    /// </summary>
    private static async Task SentryIsDataOnly(ScenarioContext c)
    {
        YardCast q = await QuietYard(c);
        Watchman sentry = ScenarioContext.Negative ? q.West : q.Sentry;
        Watchman guard = q.North;
        c.Check("the sentry is a Watchman", sentry.GetType() == typeof(Watchman), sentry.GetType().Name);
        c.Check("his brain is the WatchBrain, no class of his own", sentry.Brain.GetType() == typeof(WatchBrain), sentry.Brain.GetType().Name);
        c.Check("his archetype is sentry.tres", sentry.Archetype.ResourcePath.EndsWith("/sentry.tres"), sentry.Archetype.ResourcePath);
        c.Check("his archetype says Post", sentry.Archetype.Duty == GuardDuty.Post, $"{sentry.Archetype.Duty}");
        c.Check("the flag of the instance is not set", !sentry.Sentry);
        c.Check("and he keeps his post (KeepsPost)", sentry.KeepsPost);
        c.Check("the guard of the round has the same class and brain, another archetype",
            guard.GetType() == typeof(Watchman) && guard.Brain.GetType() == typeof(WatchBrain) && guard.Archetype != sentry.Archetype && !guard.KeepsPost,
            $"{guard.Archetype.ResourcePath}");
        c.Check("his senses differ from the guard's only in the data", sentry.Archetype.Senses.ViewRange > guard.Archetype.Senses.ViewRange
            && sentry.Archetype.Senses.ViewHalfAngleDegrees < guard.Archetype.Senses.ViewHalfAngleDegrees,
            $"{sentry.Archetype.Senses.ViewRange:0} m ±{sentry.Archetype.Senses.ViewHalfAngleDegrees:0}° against {guard.Archetype.Senses.ViewRange:0} m ±{guard.Archetype.Senses.ViewHalfAngleDegrees:0}°");
        c.Check("he carries no lantern", !sentry.Archetype.CarriesLantern && guard.Archetype.CarriesLantern);
    }

    // ------------------------------------------------------------ group_is_deterministic

    /// <summary>Seconds of the story compared.</summary>
    private const double StorySeconds = 30.0;

    /// <summary>
    /// G8, criterion A9. The same seed twice gives the same story of the group:
    /// one guard enters the hunt after 2 s, shouts, the other answers, the
    /// sentry looks on; every half second the position, state and level of the
    /// three, with the counters of the network, to the centimetre. Negative:
    /// the second run uses another seed.
    /// </summary>
    private static async Task GroupIsDeterministic(ScenarioContext c)
    {
        string first = await YardStory(c, ScenarioContext.DefaultSeed);
        string second = await YardStory(c, ScenarioContext.DefaultSeed + (ScenarioContext.Negative ? 1 : 0));
        string[] a = first.Split('\n'), b = second.Split('\n');
        int at = 0;
        while (at < a.Length && at < b.Length && a[at] == b[at]) at++;
        c.Check("the same seed gives the same story", first == second,
            first == second ? $"{a.Length - 1} samples identical" : $"differs at: {(at < a.Length ? a[at] : "")} / {(at < b.Length ? b[at] : "")}");
        c.Check("and the story is not empty: the shout was given and heard", a[^2].Contains("shouts 1") && a[^2].Contains("heard 1"), a[^2]);
    }

    private static async Task<string> YardStory(ScenarioContext c, int seed)
    {
        YardCast q = await QuietYard(c, seed);
        var story = new System.Text.StringBuilder();
        string Sample(Watchman g) =>
            $"{g.Name} {g.GlobalPosition.X:0.00},{g.GlobalPosition.Z:0.00} {g.Current} {g.AlertLevel} shouts {g.Allies.ShoutsGiven} heard {g.Allies.ShoutsHeard} seen {g.Allies.CompanionsSeen}";
        for (int i = 0; i < (int)(StorySeconds / 0.5); i++)
        {
            if (i == 4) q.West.Awareness.ForceLevel(AlertLevel.Hunting);
            await c.Frames(30);
            story.Append($"{i * 0.5:0.0} | {Sample(q.West)} | {Sample(q.North)} | {Sample(q.Sentry)}\n");
        }
        return story.ToString();
    }
}

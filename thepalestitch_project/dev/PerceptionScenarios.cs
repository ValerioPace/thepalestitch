using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Frontend;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Dev;

/// <summary>
/// Perception scenarios of iteration 2 (CR-023, CR-024): the situations of the
/// playtest of 21–28 November 2026 and decision D-05, each in the real prologue.
/// The guard is posted as a sentry so the setup does not drift with his round.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Loads the prologue, posts the guard and places the player.</summary>
    private static async Task<(PlayerController player, Watchman guard)> Stage(ScenarioContext c,
        Vector3 player, Vector3 guardPost, Vector3 guardLooksAt, bool crouch, int seed = ScenarioContext.DefaultSeed)
    {
        await c.Load(Routes.Prologue, seed);
        await c.Wait(0.3);
        var p = c.Player;
        var g = c.Guard;
        if (crouch) await c.Tap(InputActions.Sneak);
        Vector3 look = guardLooksAt - guardPost;
        g.PostAt(guardPost + Vector3.Up * 0.05f, Mathf.Atan2(-look.X, -look.Z));
        p.GlobalPosition = player + Vector3.Up * 0.05f;
        p.Velocity = Vector3.Zero;
        p.ResetPhysicsInterpolation();
        await c.Frames(3);
        return (p, g);
    }

    /// <summary>Seconds until the alarm, or -1 if it did not come within <paramref name="limit"/>.</summary>
    private static async Task<double> TimeToAlarm(ScenarioContext c, Watchman guard, double limit)
    {
        double t = 0;
        while (t < limit)
        {
            if (guard.Current == StateKind.Alert) return t;
            await c.Wait(0.05);
            t += 0.05;
        }
        return guard.Current == StateKind.Alert ? t : -1;
    }

    private static string Parts(Watchman guard, PlayerController player)
    {
        var parts = new List<string>();
        for (int i = 0; i < PerceptionRules.Body.Length; i++)
            parts.Add($"{PerceptionRules.Body[i].Part}:{player.PointSalience(i):0.00}{(guard.PartZones[i] == ViewZone.Focal ? "F" : guard.PartZones[i] == ViewZone.Peripheral ? "p" : "")}");
        return string.Join(" ", parts);
    }

    // Playtest of 21 November: standing, still, about 2 m beside the guard, in his lantern light.
    private static async Task StandingBesideGuardIsCaught(ScenarioContext c)
    {
        var post = new Vector3(6f, 0f, 0.2f);
        var (player, guard) = await Stage(c, post + new Vector3(0.3f, 0f, -1.9f), post, post + Vector3.Left * 5f, crouch: false);
        c.Note($"start: {Parts(guard, player)}");
        double t = await TimeToAlarm(c, guard, 4.0);
        c.Check("standing beside him in his lantern light: caught", t >= 0, t >= 0 ? $"alarm after {t:0.00} s" : $"no alarm, suspicion {guard.Suspicion:0.00}");
        c.Check("after a visible warning, not at once", t >= guard.Gaze.ReactionTime, $"{t:0.00} s ≥ warning {guard.Gaze.ReactionTime:0.00} s");
    }

    // Playtest of 28 November: standing right behind the crate stack, the guard on the other side.
    private static async Task StandingBehindCrateIsCaught(ScenarioContext c)
    {
        var post = new Vector3(1.2f, 0f, -0.5f);
        var (player, guard) = await Stage(c, new Vector3(2.65f, 0f, -2.2f), post, post + Vector3.Left * 5f, crouch: false);
        double t = await TimeToAlarm(c, guard, 4.0);
        c.Check("standing behind the crates within reach: caught", t >= 0,
            t >= 0 ? $"alarm after {t:0.00} s" : $"no alarm, suspicion {guard.Suspicion:0.00}, {Parts(guard, player)}");
    }

    private static async Task CrouchedBehindCrateSurvives(ScenarioContext c)
    {
        var post = new Vector3(1.2f, 0f, -0.5f);
        var (player, guard) = await Stage(c, new Vector3(2.65f, 0f, -2.2f), post, post + Vector3.Left * 5f, crouch: true);
        c.Check("creeping", player.CurrentStance == PlayerController.Stance.Sneak, player.CurrentStance.ToString());
        double t = await TimeToAlarm(c, guard, 30.0);
        c.Check("crouched behind the crates, below their top: not caught in 30 s", t < 0,
            t < 0 ? $"suspicion {guard.Suspicion:0.00}, glances {guard.Glances}, {guard.Current} {guard.Look} at ({guard.GlobalPosition.X:0.0},{guard.GlobalPosition.Z:0.0})" : $"alarm after {t:0.00} s, {Parts(guard, player)}");
        c.Check("he did glance about meanwhile", guard.Glances >= 1, $"{guard.Glances} glances");
    }

    // D-05: torso in the light, in the focal cone, close enough to see the face.
    private static async Task LitTorsoIsInstantAlarm(ScenarioContext c)
    {
        var spot = new Vector3(8f, 0f, -1.6f);   // under the street torch
        var post = spot + Vector3.Right * 7f;
        var (player, guard) = await Stage(c, spot, post, spot, crouch: false);
        double t = await TimeToAlarm(c, guard, 1.0);
        c.Check("lit torso at 7 m in the cone: instant alarm", t >= 0 && t <= 0.2,
            t >= 0 ? $"alarm after {t:0.00} s" : $"no alarm: {guard.LastVerdict}, {Parts(guard, player)}");
    }

    // D-05: only a lit shoulder pokes out of the alley mouth.
    private static async Task LitShoulderIsStrongSuspicion(ScenarioContext c)
    {
        var spot = new Vector3(-7.38f, 0f, -3.35f);
        var post = new Vector3(0f, 0f, 1f);
        var (player, guard) = await Stage(c, spot, post, spot, crouch: false);
        player.Visual.Rotation = Vector3.Zero;   // facing north: left shoulder towards the street
        await c.Wait(0.6);
        string parts = Parts(guard, player);
        c.Note($"at 0.6 s: {guard.LastVerdict}, suspicion {guard.Suspicion:0.00}, {parts}");
        c.Check("only a limb is seen", guard.LastVerdict == Verdict.LitLimb, $"{guard.LastVerdict}, {parts}");
        c.Check("strong suspicion, not the alarm", guard.Suspicion >= PerceptionRules.StrongSuspicion && guard.Current != StateKind.Alert,
            $"suspicion {guard.Suspicion:0.00}, {guard.Current}");
        c.Check("he stops and stares (reaction)", guard.Look != LookPhase.None, guard.Look.ToString());
    }

    // The long cone: a lit glimpse at 16 m unsettles him, he investigates and then searches the hiding places.
    private static async Task FarGlimpseLengthensTheRound(ScenarioContext c)
    {
        var spot = new Vector3(8f, 0f, -1.6f);
        var post = spot + Vector3.Left * 16f;
        var (player, guard) = await Stage(c, spot, post, spot, crouch: false);
        double seen = 0;
        while (seen < 3 && guard.Suspicion < 0.55f)
        {
            await c.Wait(0.05);
            seen += 0.05;
        }
        c.Note($"after {seen:0.00} s in view: {guard.LastVerdict}, suspicion {guard.Suspicion:0.00}");
        c.Check("at 16 m a lit body is not recognised at once", guard.Current != StateKind.Alert, guard.Current.ToString());
        c.Check("but suspicion climbs past the search threshold", guard.Suspicion >= guard.SearchAt, $"{guard.Suspicion:0.00}");

        // The player slips away into the deep alley.
        player.GlobalPosition = new Vector3(-8.5f, 0.05f, -10f);
        player.ResetPhysicsInterpolation();

        bool searched = false;
        float closestSpot = float.MaxValue;
        for (double t = 0; t < 40 && !(searched && guard.Current == StateKind.Patrol); t += 0.1)
        {
            await c.Wait(0.1);
            if (guard.Current == StateKind.Search) searched = true;
            foreach (Vector3 spotPoint in guard.SearchPoints)
                if (guard.Current == StateKind.Search)
                    closestSpot = Mathf.Min(closestSpot, ScenarioContext.Flat(guard.GlobalPosition, spotPoint));
        }
        c.Check("after investigating he searches the hiding places", searched, guard.Current.ToString());
        c.Check("he actually walks to one", closestSpot < 1.2f, $"closest {closestSpot:0.0} m");
        c.Check("then goes back to his post", guard.Current == StateKind.Patrol, guard.Current.ToString());
    }

    // D-06 and D-10: every glance has a warning; the same seed gives the same glances.
    private static async Task GlancesAreWarnedAndSeeded(ScenarioContext c)
    {
        async Task<List<double>> Run(int seed)
        {
            var hide = new Vector3(-8.5f, 0f, -10f);
            var (_, guard) = await Stage(c, hide, new Vector3(6f, 0f, 0.2f), new Vector3(0f, 0f, 0.2f), crouch: false, seed);
            var starts = new List<double>();
            var warnings = new List<double>();
            LookPhase last = guard.Look;
            double warnStart = 0;
            for (double t = 0; t < 40; t += 1.0 / 60)
            {
                await c.Frames(1);
                if (guard.Look != last)
                {
                    if (guard.Look == LookPhase.Warning)
                    {
                        starts.Add(System.Math.Round(t, 1));
                        warnStart = t;
                    }
                    if (last == LookPhase.Warning) warnings.Add(t - warnStart);
                    last = guard.Look;
                }
            }
            c.Check($"seed {seed}: every turn comes after a warning", warnings.Count == starts.Count || warnings.Count == starts.Count - 1,
                $"{starts.Count} warnings started, {warnings.Count} ended");
            if (warnings.Count > 0)
            {
                double min = double.MaxValue;
                foreach (double w in warnings) min = System.Math.Min(min, w);
                c.Check($"seed {seed}: warnings last the D-06 time", min >= guard.Gaze.ReactionTime - 0.03, $"shortest {min:0.00} s");
            }
            return starts;
        }

        var first = await Run(7);
        var again = await Run(7);
        var other = await Run(8);
        c.Note($"seed 7: glances at {string.Join(", ", first)} s; seed 8: {string.Join(", ", other)} s");
        c.Check("in 40 s he glances about (mean 10 s)", first.Count >= 2 && first.Count <= 9, $"{first.Count} glances");
        // Same seed: same glances, to within a couple of frames of scene-loading jitter.
        bool same = first.Count == again.Count;
        for (int i = 0; same && i < first.Count; i++) same = System.Math.Abs(first[i] - again[i]) <= 0.15;
        c.Check("same seed, same glances (D-10)", same, $"{string.Join(",", first)} vs {string.Join(",", again)}");
        bool different = first.Count != other.Count;
        for (int i = 0; !different && i < first.Count; i++) different = System.Math.Abs(first[i] - other[i]) > 0.15;
        c.Check("another seed, other glances", different);
    }

    private static async Task SearchPointsAreReachable(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        var guard = c.Guard;
        var map = new ReachabilityMap();
        await map.Build(c.Scene, c.Scene.GetNode<Node3D>("World"), Start, PrologueBounds);
        c.Check("the guard knows the hiding places", guard.SearchPoints.Count >= 8, $"{guard.SearchPoints.Count}");
        foreach (Vector3 point in guard.SearchPoints)
            c.Check($"hiding place ({point.X:0.0}, {point.Z:0.0}) is on walkable ground", map.CanReach(Start, point));
        map.Free();
    }

    /// <summary>
    /// Every archetype file loads and passes its validation (CR-031, D-17); the
    /// guard of the prologue uses one. Numbers live only in the .tres files (G4),
    /// so a missing or out-of-range value must be caught here, not in a playtest.
    /// </summary>
    private static async Task ArchetypesAreValid(ScenarioContext c)
    {
        int found = 0;
        foreach (string file in DirAccess.GetFilesAt(Archetypes.Folder))
        {
            if (!file.EndsWith(".tres")) continue;
            string path = $"{Archetypes.Folder}/{file}";
            if (ResourceLoader.Load(path) is not ArchetypeDef def) continue;
            found++;
            var errors = def.Validate();
            c.Check($"{file} is valid", errors.Count == 0, string.Join("; ", errors));
        }
        c.Check("there is at least one archetype", found >= 1, $"{found} found");
        // M1.7 (S1): the sentry is a watchman by data only, at a post.
        c.Check("sentry.tres is an archetype at a post",
            ResourceLoader.Load($"{Archetypes.Folder}/sentry.tres") is ArchetypeDef { Duty: GuardDuty.Post });

        // The difficulty profiles (D-22): the multipliers of the base numbers, also only in .tres files (A11).
        var grades = new List<string>();
        foreach (string file in DirAccess.GetFilesAt(DevDifficulty.Folder))
        {
            if (!file.EndsWith(".tres")) continue;
            string path = $"{DevDifficulty.Folder}/{file}";
            if (ResourceLoader.Load(path) is not DifficultyDef profile) continue;
            grades.Add(file);
            var errors = profile.Validate();
            c.Check($"{file} is valid", errors.Count == 0, string.Join("; ", errors));
        }
        bool everyGrade = grades.Count == DevDifficulty.Names.Length;
        foreach (string grade in DevDifficulty.Names) everyGrade &= grades.Contains(DevDifficulty.PathOf(grade).GetFile());
        c.Check("one difficulty profile per grade (novice, normal, hard)", everyGrade, string.Join(", ", grades));
        c.Check("the game runs at normal, in the prologue",
            GameState.Instance.Difficulty?.ResourcePath == DifficultyDef.NormalPath && GameState.Instance.Progression == 0f,
            $"{GameState.Instance.Difficulty?.ResourcePath}, {GameState.Instance.Progression}");

        await c.Load(Routes.Prologue);
        Watchman guard = c.Guard;
        c.Check("the prologue guard is a watchman by archetype",
            guard?.Archetype?.ResourcePath == $"{Archetypes.Folder}/watchman.tres", guard?.Archetype?.ResourcePath ?? "none");
    }

    /// <summary>
    /// The HUD knows neither the player nor the guards (CR-010): eye, stance,
    /// prompt and alert must still follow the game, through GameEvents.
    /// </summary>
    private static async Task HudFollowsGameEvents(ScenarioContext c)
    {
        var spot = new Vector3(8f, 0f, -1.6f);   // under the street torch
        var (player, guard) = await Stage(c, spot, spot + Vector3.Right * 30f, spot + Vector3.Right * 40f, crouch: false);
        await c.Wait(0.3);
        var hud = c.Hud;
        c.Check("the eye shows the player's visibility", Mathf.Abs(hud.EyeValue - player.Visibility) < 0.02f,
            $"eye {hud.EyeValue:0.00}, player {player.Visibility:0.00}");
        c.Check("the stance shows the player's stance", hud.StanceText == "STANCE_WALK", hud.StanceText);
        c.Check("no alert while nobody suspects", hud.AlertText == "", hud.AlertText);

        player.GlobalPosition = new Vector3(22f, 0.05f, -5.9f);   // at the merchant's door
        player.ResetPhysicsInterpolation();
        await c.Wait(0.3);
        c.Check("the prompt shows the door's action", hud.PromptText.Contains(TranslationServer.Translate("PROMPT_PICK_LOCK")),
            $"'{hud.PromptText}'");

        player.GlobalPosition = spot + Vector3.Up * 0.05f;
        player.ResetPhysicsInterpolation();
        guard.PostAt(spot + Vector3.Right * 7f + Vector3.Up * 0.05f, Mathf.Atan2(1f, 0f));
        double t = await TimeToAlarm(c, guard, 1.5);
        await c.Frames(2);
        c.Check("the alarm shows as ! (from GameEvents.AlarmRaised)", t >= 0 && hud.AlertText == "!", $"alarm {t:0.00} s, alert '{hud.AlertText}'");
    }
}

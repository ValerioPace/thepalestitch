using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the checkpoints (M2.6, CR-006 first part, D-12, D-41, ADR-024),
/// in the group yard: two declared sections along the reference way (Middle,
/// East) and their trigger zones under <c>Sections</c>. The player is put in a
/// zone by hand, the alarm is raised as in a game (GameEvents) and the restart
/// is the real one (LevelAttempt → SceneRouter.Restart).
/// </summary>
public static partial class Scenarios
{
    /// <summary>Seconds from the alarm the restart is waited for: 4 s of delay, the fade, a margin.</summary>
    private const double CheckpointRestartWait = 8.0;

    /// <summary>Metres the player may be from the marker after a restart (A6).</summary>
    private const float CheckpointMarkerTolerance = 0.1f;

    /// <summary>Metres a guard may have walked between the load and the first look at him.</summary>
    private const float CheckpointGuardTolerance = 0.3f;

    private static LevelAttempt YardAttempt(ScenarioContext c) => c.Scene?.GetNodeOrNull<LevelAttempt>("Attempt");

    private static Vector3 YardMarker(ScenarioContext c, string name) => c.Scene.GetNode<Node3D>($"Sections/{name}").GlobalPosition;

    /// <summary>Puts the player in a trigger zone and lets the zone see him.</summary>
    private static async Task EnterYardZone(ScenarioContext c, string zone)
    {
        Vector3 at = c.Scene.GetNode<Node3D>($"Sections/{zone}").GlobalPosition;
        c.Player.GlobalPosition = new Vector3(at.X, 0.05f, at.Z);
        c.Player.ResetPhysicsInterpolation();
        await c.Frames(3);
    }

    /// <summary>The guards of the yard by name, with where they are now.</summary>
    private static Dictionary<string, Vector3> YardGuards(ScenarioContext c) =>
        Watchmen(c).ToDictionary(g => g.Name.ToString(), g => g.GlobalPosition);

    /// <summary>Raises the alarm and waits for the real restart: true if the yard was loaded again.</summary>
    private static async Task<bool> CatchAndRestart(ScenarioContext c)
    {
        ulong before = c.Scene.GetInstanceId();
        GameEvents.Alarm(c.Guard);
        double t = 0;
        while (t < CheckpointRestartWait)
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
            if (c.Scene != null && c.Scene.GetInstanceId() != before && c.Scene.IsNodeReady()) break;
        }
        await c.Frames(1);
        return c.Scene != null && c.Scene.GetInstanceId() != before && c.Scene.SceneFilePath == GroupYardScene;
    }

    /// <summary>Waits until the scene at <paramref name="path"/> is loaded and ready, at most 10 s.</summary>
    private static async Task<bool> AwaitScene(ScenarioContext c, string path)
    {
        double t = 0;
        while (t < 10.0 && !(c.Scene != null && c.Scene.SceneFilePath == path && c.Scene.IsNodeReady()))
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
        }
        await c.Frames(1);
        return c.Scene?.SceneFilePath == path;
    }

    /// <summary>Checks the player is on the marker <paramref name="marker"/> (or at the yard's start) after a restart.</summary>
    private static void CheckRestartedAt(ScenarioContext c, string label, Vector3 expected, string section)
    {
        float off = c.Player == null ? float.MaxValue : ScenarioContext.Flat(c.Player.GlobalPosition, expected);
        c.Check($"{label}: player within {CheckpointMarkerTolerance} m of {(section.Length > 0 ? section : "the start")}",
            off <= CheckpointMarkerTolerance, $"{off:0.000} m");
        string now = YardAttempt(c)?.Section;
        c.Check($"{label}: the attempt starts in section '{section}'", now == section, $"'{now}'");
    }

    // ------------------------------------------------ checkpoint_restart_from_reached_point

    /// <summary>
    /// A6. The player reaches the Middle zone, the alarm rings, the attempt restarts
    /// the yard: the player is on the Middle marker, the camera with him, the guards
    /// at their start, and the section started once (the zone did not fire again).
    /// With <c>--negative</c> the zone is never reached: the checks must fail.
    /// </summary>
    private static async Task CheckpointRestartFromReachedPoint(ScenarioContext c)
    {
        await c.Load(GroupYardScene);
        Dictionary<string, Vector3> guardStart = YardGuards(c);
        Vector3 middle = YardMarker(c, "Middle");
        if (!ScenarioContext.Negative) await EnterYardZone(c, "MiddleZone");
        c.Check("the zone records the checkpoint", Checkpoints.For(GroupYardScene) == "middle", $"'{Checkpoints.For(GroupYardScene)}'");

        bool restarted = await CatchAndRestart(c);
        c.Check("the yard restarted after the catch", restarted);
        if (!restarted) { Checkpoints.Clear(); return; }
        CheckRestartedAt(c, "after the catch", middle, "middle");

        var rig = c.Scene.GetNodeOrNull<Node3D>("CameraRig");
        float camera = rig == null ? float.MaxValue : ScenarioContext.Flat(rig.GlobalPosition, middle);
        c.Check("the camera is already on the player", camera <= 0.5f, $"{camera:0.00} m");

        Dictionary<string, Vector3> guardNow = YardGuards(c);
        float worst = guardStart.Max(g => guardNow.TryGetValue(g.Key, out Vector3 p) ? g.Value.DistanceTo(p) : float.MaxValue);
        c.Check($"the guards are at their start (≤ {CheckpointGuardTolerance} m)", worst <= CheckpointGuardTolerance, $"worst {worst:0.00} m");

        var zone = c.Scene.GetNode<Checkpoint>("Sections/MiddleZone");
        await c.Frames(6);
        c.Check("the section started once (the zone does not fire again)", !zone.Fired && YardAttempt(c)?.Section == "middle");
        Checkpoints.Clear();
    }

    // ------------------------------------------------ checkpoint_unreached_restarts_from_start

    /// <summary>
    /// A6. Caught before any zone: the restart is from the start of the yard.
    /// With <c>--negative</c> the Middle zone is reached first: the checks must fail.
    /// </summary>
    private static async Task CheckpointUnreachedRestartsFromStart(ScenarioContext c)
    {
        await c.Load(GroupYardScene);
        Vector3 start = c.Player.GlobalPosition;
        if (ScenarioContext.Negative)
        {
            await EnterYardZone(c, "MiddleZone");
        }
        c.Check("no checkpoint before the zones", Checkpoints.Current == null, $"{Checkpoints.Current}");

        bool restarted = await CatchAndRestart(c);
        c.Check("the yard restarted after the catch", restarted);
        if (restarted) CheckRestartedAt(c, "after the catch", start, "");
        Checkpoints.Clear();
    }

    // ------------------------------------------------ checkpoint_does_not_regress

    /// <summary>
    /// A6. East reached, then the Middle zone again: the restart is from East.
    /// With <c>--negative</c> only Middle is reached: the checks must fail.
    /// </summary>
    private static async Task CheckpointDoesNotRegress(ScenarioContext c)
    {
        await c.Load(GroupYardScene);
        Vector3 east = YardMarker(c, "East");
        if (!ScenarioContext.Negative) await EnterYardZone(c, "EastZone");
        await EnterYardZone(c, "MiddleZone");
        c.Check("back in the Middle zone, the checkpoint stays East", Checkpoints.For(GroupYardScene) == "east", $"'{Checkpoints.For(GroupYardScene)}'");

        bool restarted = await CatchAndRestart(c);
        c.Check("the yard restarted after the catch", restarted);
        if (restarted) CheckRestartedAt(c, "after the catch", east, "east");
        Checkpoints.Clear();
    }

    // ------------------------------------------------ checkpoint_cleared_when_leaving_level

    /// <summary>
    /// A6, D-41. Middle reached, then to the menu and back to the yard, both
    /// through the router as in the game: the yard starts from the beginning.
    /// With <c>--negative</c> the yard is restarted instead (same scene, the
    /// checkpoint is kept): the checks must fail.
    /// </summary>
    private static async Task CheckpointClearedWhenLeavingLevel(ScenarioContext c)
    {
        await c.Load(GroupYardScene);
        Vector3 start = c.Player.GlobalPosition;
        await EnterYardZone(c, "MiddleZone");
        c.Check("the zone records the checkpoint", Checkpoints.For(GroupYardScene) == "middle");

        if (!ScenarioContext.Negative)
        {
            SceneRouter.Instance.GoTo(Frontend.Routes.MainMenu, 0.1f);
            c.Check("the menu is reached", await AwaitScene(c, Frontend.Routes.MainMenu), c.Scene?.SceneFilePath);
            c.Check("leaving the level forgets the checkpoint", Checkpoints.Current == null, $"{Checkpoints.Current}");
            SceneRouter.Instance.GoTo(GroupYardScene, 0.1f);
        }
        else
        {
            SceneRouter.Instance.Restart(0.1f);
            await c.Frames(2);
        }
        ulong menuOrOld = c.Scene?.GetInstanceId() ?? 0;
        double t = 0;
        while (t < 10.0 && !(c.Scene is GroupYard && c.Scene.GetInstanceId() != menuOrOld && c.Scene.IsNodeReady()))
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
        }
        await c.Frames(2);
        c.Check("the yard is loaded again", c.Scene is GroupYard, c.Scene?.SceneFilePath);
        if (c.Scene is GroupYard) CheckRestartedAt(c, "back from the menu", start, "");
        Checkpoints.Clear();
    }

    // ------------------------------------------------ section_start_is_deterministic

    /// <summary>
    /// A7, G-3. Two loads at the Middle section with the same seed: the player,
    /// still, and the guards follow the same traces for 20 simulated seconds.
    /// With <c>--negative</c> the second load is from the start of the yard: the
    /// traces must differ and the checks fail.
    /// </summary>
    private static async Task SectionStartIsDeterministic(ScenarioContext c)
    {
        const int seed = ScenarioContext.DefaultSeed;
        List<string> first = await SectionTrace(c, atSection: true, seed);
        c.Check("loaded at the Middle marker", first.Count > 0 && first[0].StartsWith("player (4.50, -9.00)"), first.FirstOrDefault() ?? "no trace");
        List<string> second = await SectionTrace(c, atSection: !ScenarioContext.Negative, seed);
        int differing = first.Zip(second, (a, b) => a == b ? 0 : 1).Sum() + System.Math.Abs(first.Count - second.Count);
        c.Check("same seed and section, same traces for 20 s", differing == 0,
            differing == 0 ? $"{first.Count} samples identical" : $"{differing} of {first.Count} samples differ");
        Checkpoints.Clear();
    }

    /// <summary>Player and guard positions every 0.5 s for 20 s, from a load at Middle or at the start.</summary>
    private static async Task<List<string>> SectionTrace(ScenarioContext c, bool atSection, int seed)
    {
        if (atSection) await c.LoadAtSection(GroupYardScene, "middle", 0, seed);
        else await c.Load(GroupYardScene, seed);
        var trace = new List<string>();
        List<Watchman> guards = Watchmen(c);
        for (int i = 0; i < 40; i++)
        {
            Vector3 p = c.Player.GlobalPosition;
            trace.Add(FormattableString.Invariant($"player ({p.X:0.00}, {p.Z:0.00}) · ") + string.Join(" · ", guards.Select(g => FormattableString.Invariant($"{g.Name} ({g.GlobalPosition.X:0.000}, {g.GlobalPosition.Z:0.000})"))));
            await c.Frames(30);
        }
        return trace;
    }
}

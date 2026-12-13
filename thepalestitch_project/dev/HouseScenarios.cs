using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of M2.4 (the merchant's house): the contract of the attempt
/// (<see cref="LevelAttempt"/>) and of the interiors (<see cref="InteriorZone"/>,
/// <see cref="InteriorOpening"/>). Step 2 of the order.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Smoke scene of the interiors: two zones one above the other and a stairwell.</summary>
    public const string InteriorSmokeScene = "res://dev/scenes/InteriorSmoke.tscn";

    // ------------------------------------------------ level_attempt_cycle

    /// <summary>
    /// CR-014, C-1, A3. In the prologue and in the group yard an alarm (raised as a
    /// guard raises it, through GameEvents) is one catch: the attempt is over, the
    /// level locks the player, a second alarm adds nothing, and the level restarts
    /// once, after <see cref="LevelAttempt.RestartSeconds"/>, with a new seed.
    /// With <c>--negative</c> the attempt is ended first (<see cref="LevelAttempt.End"/>):
    /// no catch, no restart, and the checks must fail.
    /// </summary>
    private static async Task LevelAttemptCycle(ScenarioContext c)
    {
        foreach (string path in new[] { Routes.Prologue, GroupYardScene })
            await AttemptCycleIn(c, path);
    }

    private static async Task AttemptCycleIn(ScenarioContext c, string path)
    {
        string name = path.GetFile().GetBaseName();
        await c.Load(path);
        await c.Wait(0.5);
        Node level = c.Scene;
        var attempt = level.GetNodeOrNull<LevelAttempt>("Attempt");
        c.Check($"{name}: Attempt is the first child and a LevelAttempt",
            attempt != null && attempt.GetIndex() == 0, attempt == null ? "missing" : $"index {attempt.GetIndex()}");
        if (attempt == null) return;
        c.Check($"{name}: restarts after 4 s", Mathf.IsEqualApprox(attempt.RestartSeconds, 4.0), $"{attempt.RestartSeconds} s");

        int caught = 0;
        attempt.Caught += _ => caught++;
        if (ScenarioContext.Negative) attempt.End();

        // A new seed for the next attempt: free the forced one until the reload.
        int seedBefore = RunSeed.Current;
        RunSeed.Forced = null;
        ulong before = level.GetInstanceId();
        GameEvents.Alarm(c.Guard);
        await c.Frames(1);
        GameEvents.Alarm(c.Guard);   // a second alarm in the same attempt counts for nothing
        await c.Frames(1);
        c.Check($"{name}: one catch for two alarms", caught == 1, $"{caught}");
        c.Check($"{name}: the attempt is over", attempt.Over);
        c.Check($"{name}: the player is locked", c.Player is { InputLocked: true });

        // Watch the scene for seven seconds: exactly one reload, after the delay.
        int reloads = 0;
        double t = 0, firstAt = -1;
        ulong current = before;
        while (t < 7.0)
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
            if (c.Scene != null && c.Scene.GetInstanceId() != current)
            {
                reloads++;
                current = c.Scene.GetInstanceId();
                if (firstAt < 0) firstAt = t;
            }
        }
        RunSeed.Forced = ScenarioContext.DefaultSeed;
        c.Check($"{name}: restarted once", reloads == 1, $"{reloads} reloads");
        c.Check($"{name}: not before the delay", firstAt >= 4.0, $"{firstAt:0.00} s");
        c.Check($"{name}: same level again", c.Scene?.SceneFilePath == path, c.Scene?.SceneFilePath);
        c.Check($"{name}: a new seed for the new attempt", reloads == 1 && RunSeed.Current != seedBefore, $"{seedBefore} → {RunSeed.Current}");
    }

    // ------------------------------------------------ interior_zones_report_the_place

    /// <summary>
    /// CR-014, A4. In InteriorSmoke the player is put in the hall (ground floor),
    /// outside, on the chamber floor (first floor, on the slab) and outside again:
    /// the zones must report, in this order, entered and left with building,
    /// floor and room. Every opening must name rooms that exist in the same
    /// building. With <c>--negative</c> the hall loses its room: the checks must fail.
    /// </summary>
    private static async Task InteriorZonesReportThePlace(ScenarioContext c)
    {
        await c.Load(InteriorSmokeScene);
        await c.Wait(0.3);
        var zones = c.Tree.GetNodesInGroup(InteriorZone.Group).OfType<InteriorZone>().ToList();
        c.Check("two interior zones in the group", zones.Count == 2, $"{zones.Count}");
        if (ScenarioContext.Negative)
            foreach (var z in zones.Where(z => z.Room == "hall")) z.Room = "";

        var log = new List<string>();
        foreach (var z in zones)
        {
            z.Entered += (zone, body) => log.Add($"in {Describe(zone.Place)} ({body.Name})");
            z.Exited += (zone, body) => log.Add($"out {Describe(zone.Place)} ({body.Name})");
        }

        var player = c.Player;
        Vector3 outside = player.GlobalPosition;
        foreach (Vector3 to in new[] { new Vector3(0, 0.05f, 0), outside, new Vector3(0, 3.05f, 0), outside })
        {
            player.GlobalPosition = to;
            player.Velocity = Vector3.Zero;
            await c.Wait(0.3);
        }

        string body = player.Name;
        var expected = new[]
        {
            $"in smoke_house/0/hall ({body})", $"out smoke_house/0/hall ({body})",
            $"in smoke_house/1/chamber ({body})", $"out smoke_house/1/chamber ({body})",
        };
        c.Check("entered and left hall then chamber, in order, with building, floor and room",
            log.SequenceEqual(expected), string.Join("; ", log));

        // The openings name rooms of their own building (A4).
        var rooms = zones.Select(z => (z.Building, z.Room)).ToHashSet();
        var openings = c.Scene.FindChildren("*", nameof(Marker3D), true, false).OfType<InteriorOpening>().ToList();
        c.Check("the smoke scene has an opening", openings.Count > 0, $"{openings.Count}");
        foreach (var o in openings)
        {
            bool a = rooms.Contains((o.Building, o.RoomA));
            bool b = o.ToOutside || rooms.Contains((o.Building, o.RoomB));
            c.Check($"opening {o.Name} names rooms of {o.Building}", a && b, $"{o.RoomA} ↔ {(o.ToOutside ? "outside" : o.RoomB)}");
            c.Check($"opening {o.Name} without a door is open", (o.DoorPath != null && !o.DoorPath.IsEmpty) || o.IsOpen);
        }
    }

    private static string Describe(InteriorPlace p) => $"{p.Building}/{p.Floor}/{p.Room}";
}

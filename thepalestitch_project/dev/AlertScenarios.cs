using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Frontend;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the alert levels and of the reconnaissance (M1.6: CR-025,
/// CR-026, D-22), in the real prologue. Each one runs at the configurations
/// the order asks for and always leaves the game at normal and 0. With
/// <c>--negative</c> each one sets up the situation without the behaviour it
/// checks, to prove that its checks can fail (Guide §29.2).
/// </summary>
public static partial class Scenarios
{
    /// <summary>Behind the merchant's house: walled off, far from the round and from every hiding place.</summary>
    private static readonly Vector3 OutOfReach = new(22f, 0.05f, -20f);

    /// <summary>The player out of reach and out of play: no light, no sound, no presence for the guard.</summary>
    private static void HidePlayer(ScenarioContext c)
    {
        var player = c.Player;
        player.GlobalPosition = OutOfReach;
        player.Velocity = Vector3.Zero;
        player.ResetPhysicsInterpolation();
        player.ProcessMode = Node.ProcessModeEnum.Disabled;
    }

    /// <summary>Loads the prologue at the active configuration and takes the player out of play.</summary>
    private static async Task<Watchman> QuietPrologue(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        HidePlayer(c);
        await c.Frames(1);
        return c.Guard;
    }

    /// <summary>The factors a configuration gives, read from its profile, independently of the guard.</summary>
    private static DifficultyFactors FactorsOf(BenchConfig config) =>
        DevDifficulty.Load(config.Difficulty).Resolve(config.Progression);

    // ---------------------------------------------------------- alert_rises_with_time

    /// <summary>
    /// CR-025, D-22. With nobody about, the guard stays calm through the grace, then
    /// climbs one level every <c>1 / AlertTimeRate</c>, never past the cap of time
    /// alone; grace, rate and cap from the profile of each configuration (ORDINE
    /// M1.6 §4.3.1), within one physics step. Negative: the clock is frozen.
    /// </summary>
    private static async Task AlertRisesWithTime(ScenarioContext c)
    {
        foreach (BenchConfig config in new[]
                 {
                     new BenchConfig("novice", 0f), new BenchConfig("novice", 1f), new BenchConfig(DevDifficulty.Normal, 0f),
                     new BenchConfig("hard", 0f), new BenchConfig("hard", 1f),
                 })
            await At(config, () => AlertRisesAt(c, config));
    }

    private static async Task AlertRisesAt(ScenarioContext c, BenchConfig config)
    {
        Watchman guard = await QuietPrologue(c);
        AwarenessComponent mind = guard.Awareness;
        if (ScenarioContext.Negative) mind.FreezeTime(true);

        DifficultyFactors f = FactorsOf(config);
        double grace = mind.Profile.AlertGrace * f.AlertGraceScale;
        double interval = 1.0 / (mind.Profile.AlertTimeRate * f.AlertTimeRateScale);
        int top = Math.Min((int)AlertLevel.Hunting, (int)Math.Floor(f.TimeUnrestCap));
        // Long enough to see the level after the cap come, if it wrongly did.
        double until = grace + Math.Min(top + 1, (int)AlertLevel.Hunting) * interval + 5.0;
        double step = ScenarioContext.Step;

        var reached = new double[(int)AlertLevel.Hunting + 1];
        Array.Fill(reached, -1.0);
        reached[0] = 0;
        int highest = 0;
        bool quiet = true;
        double huntAt = -1, huntStateAt = -1;
        // Counted in steps, not with the guard's clock: the negative run freezes it.
        for (double wall = mind.Elapsed; wall < until; wall += step)
        {
            await c.Frames(1);
            int level = (int)mind.NaturalLevel;
            if (mind.EventUnrest > 0f) quiet = false;
            for (int k = highest + 1; k <= level; k++) reached[k] = mind.Elapsed;
            highest = Math.Max(highest, level);
            if (level == (int)AlertLevel.Hunting && huntAt < 0) huntAt = mind.Elapsed;
            if (guard.Current == StateKind.Hunt && huntStateAt < 0) huntStateAt = mind.Elapsed;
        }

        string at = config.ToString();
        c.Check($"[{at}] nobody about: no event unrest", quiet, $"events {mind.EventUnrest:0.000}");
        var times = new List<string>();
        bool onTime = true;
        for (int k = 1; k <= top; k++)
        {
            double expected = grace + k * interval;
            bool ok = reached[k] >= 0 && Math.Abs(reached[k] - expected) <= step + 1e-3;
            onTime &= ok;
            times.Add($"{(AlertLevel)k} {(reached[k] >= 0 ? $"{reached[k]:0.000}" : "never")} s (expected {expected:0.000})");
        }
        c.Check($"[{at}] calm for the grace of {grace:0.#} s, then one level every {interval:0.##} s (± one step)", onTime,
            string.Join("; ", times));
        c.Check($"[{at}] time alone never goes past {(AlertLevel)top}", highest <= top,
            $"highest {(AlertLevel)highest} by {mind.Elapsed:0.0} s, cap {f.TimeUnrestCap:0.##}");
        if (top == (int)AlertLevel.Hunting)
            c.Check($"[{at}] hunting: the guard leaves the round for the hunt at once", huntStateAt >= 0 && huntStateAt - huntAt <= step + 1e-3,
                huntStateAt >= 0 ? $"level at {huntAt:0.000} s, Hunt at {huntStateAt:0.000} s" : $"state {guard.Current}");
    }

    // ------------------------------------------------------- alert_fades_after_a_scare

    /// <summary>
    /// CR-025. A glimpse at 16 m makes the guard investigate and search; the end of
    /// an investigation with a peak ≥ <c>SearchAt</c> leaves him suspicious, at novice
    /// too. With the time part frozen he stays suspicious through a whole
    /// <c>1 / EventFade</c> of quiet round, then is restless for another, then calm.
    /// Negative: no glimpse, so no scare.
    /// </summary>
    private static async Task AlertFadesAfterAScare(ScenarioContext c)
    {
        foreach (BenchConfig config in new[] { new BenchConfig("novice", 0f), new BenchConfig(DevDifficulty.Normal, 0f) })
            await At(config, () => AlertFadesAt(c, config));
    }

    private static async Task AlertFadesAt(ScenarioContext c, BenchConfig config)
    {
        string at = config.ToString();
        var spot = new Vector3(8f, 0f, -1.6f);   // under the street torch
        var (_, guard) = await Stage(c, spot, spot + Vector3.Left * 16f, spot, crouch: false);
        AwarenessComponent mind = guard.Awareness;
        mind.FreezeTime(true);
        float frozenAt = mind.Elapsed;

        double seen = 0;
        while (!ScenarioContext.Negative && seen < 6 && guard.Suspicion < 0.55f)
        {
            await c.Wait(0.05);
            seen += 0.05;
        }
        c.Note($"[{at}] after {seen:0.00} s in view: {guard.LastVerdict}, suspicion {guard.Suspicion:0.00}");
        HidePlayer(c);

        // The scare: the investigation ends and the level jumps.
        double t = 0;
        float peak = 0f;
        AlertLevel before = mind.NaturalLevel;
        while (t < 60 && mind.NaturalLevel < AlertLevel.Suspicious)
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
            peak = Mathf.Max(peak, mind.Peak);
        }
        AlertLevel scared = mind.NaturalLevel;
        AlertLevel expected = peak >= mind.Profile.HuntAt ? AlertLevel.Hunting : AlertLevel.Suspicious;
        c.Check($"[{at}] an investigation with peak ≥ SearchAt leaves him suspicious (or hunting above HuntAt)",
            scared >= AlertLevel.Suspicious && scared == expected && peak >= guard.SearchAt,
            $"peak {peak:0.00} (SearchAt {guard.SearchAt:0.00}, HuntAt {mind.Profile.HuntAt:0.00}), level {before} → {scared} after {t:0.0} s");
        if (scared < AlertLevel.Suspicious) return;

        // The fade: only quiet steps of the round lower the event part.
        double fade = 1.0 / mind.EventFade;
        // Seconds of quiet round: the steps in which the event part went down.
        double quiet = 0, wall = 0, toRestless = -1, toCalm = -1;
        float last = mind.EventUnrest;
        while (wall < 3 * fade + 60 && mind.NaturalLevel > AlertLevel.Calm)
        {
            await c.Frames(1);
            wall += ScenarioContext.Step;
            if (mind.EventUnrest < last) quiet += ScenarioContext.Step;
            last = mind.EventUnrest;
            AlertLevel level = mind.NaturalLevel;
            if (level == AlertLevel.Restless && toRestless < 0) toRestless = quiet;
            if (level == AlertLevel.Calm && toCalm < 0) toCalm = quiet;
        }

        const double tolerance = 0.5;   // seconds, as AwarenessRulesTests: float sums over thousands of steps
        double firstDrop = scared == AlertLevel.Suspicious ? fade : 2 * fade;
        c.Check($"[{at}] time part frozen meanwhile", mind.Elapsed == frozenAt && mind.TimeUnrest == 0f,
            $"elapsed {mind.Elapsed:0.00} s, time part {mind.TimeUnrest:0.000}");
        c.Check($"[{at}] suspicious through 1/EventFade = {fade:0.0} s of quiet round, then restless",
            toRestless >= 0 && Math.Abs(toRestless - firstDrop) <= tolerance,
            toRestless >= 0 ? $"restless after {toRestless:0.00} s of quiet ({wall:0.0} s in all)" : $"still {mind.NaturalLevel} after {wall:0.0} s");
        c.Check($"[{at}] restless for another 1/EventFade, then calm",
            toCalm >= 0 && toRestless >= 0 && Math.Abs(toCalm - toRestless - fade) <= tolerance,
            toCalm >= 0 ? $"calm after {toCalm:0.00} s of quiet" : $"still {mind.NaturalLevel}");
    }

    // ------------------------------------------------ reaction_time_follows_difficulty

    /// <summary>
    /// D-22. The warning before a sharp turn caused by something perceived (a noise
    /// behind him) lasts <c>ReactionTime × ReactionTimeScale</c> of the configuration,
    /// within one physics step: the three grades, progression 0 and 1. Negative: the
    /// grade is chosen after the level is loaded, so the guard keeps the old one.
    /// </summary>
    private static async Task ReactionTimeFollowsDifficulty(ScenarioContext c)
    {
        foreach (string grade in DevDifficulty.Names)
        foreach (float progression in new[] { 0f, 1f })
        {
            var config = new BenchConfig(grade, progression);
            try
            {
                if (!ScenarioContext.Negative) DevDifficulty.Set(grade, progression);
                var post = new Vector3(6f, 0f, 0.2f);
                var (_, guard) = await Stage(c, post + Vector3.Right * 30f, post, post + Vector3.Left * 5f, crouch: false);
                if (ScenarioContext.Negative) DevDifficulty.Set(grade, progression);
                HidePlayer(c);
                await ReactionAt(c, config, guard);
            }
            finally
            {
                DevDifficulty.Reset();
            }
        }
    }

    private static async Task ReactionAt(ScenarioContext c, BenchConfig config, Watchman guard)
    {
        string at = config.ToString();
        double step = ScenarioContext.Step;
        double expected = guard.Gaze.Profile.ReactionTime * FactorsOf(config).ReactionTimeScale;
        double measured = -1;
        for (int attempt = 0; attempt < 3 && measured < 0; attempt++)
        {
            double waited = 0;
            while (guard.Look != LookPhase.None && waited < 10)
            {
                await c.Frames(1);
                waited += step;
            }
            Vector3 forward = Planar.Flat(-guard.GlobalBasis.Z).Normalized();
            NoiseBus.Emit(guard.GlobalPosition - forward * 2.5f, 10f, NoiseKind.Footstep, c.Player);
            if (guard.Look != LookPhase.Warning) continue;   // not heard (the bell): try again
            int steps = 0;
            while (guard.Look == LookPhase.Warning && steps < 600)
            {
                await c.Frames(1);
                steps++;
            }
            measured = steps * step;
        }
        c.Check($"[{at}] the warning before a turn is {expected:0.000} s (0.6 × ReactionTimeScale, ± one step)",
            measured >= 0 && Math.Abs(measured - expected) <= step + 1e-4,
            measured >= 0 ? $"measured {measured:0.000} s, the guard's {guard.Gaze.ReactionTime:0.000} s" : "no turn");
    }

    // ------------------------------------------------------ calm_guard_never_enters_alley

    /// <summary>The alley as a rectangle on the ground: across the mud, from the end wall to the street.</summary>
    private static Rect2 Alley(ScenarioContext c)
    {
        static Aabb Box(Node scene, string path)
        {
            var shape = scene.GetNode<CollisionShape3D>(path);
            var box = (BoxShape3D)shape.Shape;
            return shape.GlobalTransform * new Aabb(-box.Size / 2, box.Size);
        }
        Aabb mud = Box(c.Scene, "Surfaces/AlleyMud/Shape");
        Aabb end = Box(c.Scene, "World/AlleyEnd/Shape");
        float deep = end.End.Z;   // the face of the end wall towards the street
        return new Rect2(mud.Position.X, deep, mud.Size.X, mud.End.Z - deep);
    }

    private static bool Inside(Rect2 r, Vector3 p) => p.X >= r.Position.X && p.X <= r.End.X && p.Z >= r.Position.Y && p.Z <= r.End.Y;

    /// <summary>
    /// CR-026. Forced calm for 300 s with nobody about: the guard never sets foot in
    /// the alley. Negative: forced hunting instead.
    /// </summary>
    private static async Task CalmGuardNeverEntersAlley(ScenarioContext c)
    {
        Watchman guard = await QuietPrologue(c);
        guard.Awareness.ForceLevel(ScenarioContext.Negative ? AlertLevel.Hunting : AlertLevel.Calm);
        Rect2 alley = Alley(c);
        double t = 0, inside = -1;
        Vector3 entered = Vector3.Zero;
        float closest = float.MaxValue;
        Vector2 centre = alley.GetCenter();
        while (t < 300)
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
            Vector3 p = guard.GlobalPosition;
            if (inside < 0 && Inside(alley, p))
            {
                inside = t;
                entered = p;
            }
            closest = Mathf.Min(closest, new Vector2(Mathf.Max(0, Mathf.Max(alley.Position.X - p.X, p.X - alley.End.X)),
                Mathf.Max(0, Mathf.Max(alley.Position.Y - p.Z, p.Z - alley.End.Y))).Length());
        }
        c.Check("forced calm, 300 s: never inside the alley", inside < 0,
            inside < 0
                ? $"closest {closest:0.00} m from the alley (x {alley.Position.X:0.0}..{alley.End.X:0.0}, z {alley.Position.Y:0.0}..{alley.End.Y:0.0}); {guard.Watch.RoundLaps} laps, {guard.Watch.HidingPlacesSwept} hiding places swept"
                : $"inside after {inside:0.0} s at ({entered.X:0.0}, {entered.Z:0.0})");
        c.Note($"alley centre ({centre.X:0.0}, {centre.Y:0.0}); state {guard.Current}");
    }

    // ------------------------------------------------ hunting_guard_walks_alley_to_the_end

    /// <summary>Threshold of light at the bottom of the alley, and the reach to it (ORDINE M1.6 §4.6.2; 0.85 m since revision 3: the guard stops within 0.8 m by construction).</summary>
    private const float AlleyLitAt = 0.08f;
    private const float AlleyDeepReach = 0.85f;

    /// <summary>
    /// CR-026. Forced hunting: within one cycle of the hiding places the guard comes
    /// within 0.85 m of <c>AlleyDeep</c>, and his lantern lights the bottom of the alley
    /// (light measured there &gt; 0.08, dark without him). At novice in the prologue,
    /// the softest case, as the order asks; at normal and hard too (A8: every grade).
    /// Negative: forced calm instead.
    /// </summary>
    private static async Task HuntingGuardWalksAlleyToTheEnd(ScenarioContext c)
    {
        foreach (BenchConfig config in new[] { new BenchConfig("novice", 0f), new BenchConfig(DevDifficulty.Normal, 0f), new BenchConfig("hard", 0f) })
            await At(config, () => HuntAt(c, config));
    }

    private static async Task HuntAt(ScenarioContext c, BenchConfig config)
    {
        string at = config.ToString();
        Watchman guard = await QuietPrologue(c);
        Vector3 deep = c.Scene.GetNode<Node3D>("SearchPoints/AlleyDeep").GlobalPosition;

        // A light probe at the bottom of the alley: the sensor of the player, on three heights.
        var probe = new Node3D { Name = "AlleyDeepProbe" };
        c.Scene.AddChild(probe);
        probe.GlobalPosition = deep;
        var sensor = new LightSensor { Name = "LightSensor" };
        probe.AddChild(sensor);
        await c.Wait(0.5);
        float dark = sensor.Exposure;

        guard.Awareness.ForceLevel(ScenarioContext.Negative ? AlertLevel.Calm : AlertLevel.Hunting);
        // The physics frame signal comes before the step of the nodes: two signals, one step of the guard.
        await c.Frames(2);
        StateKind first = guard.Current;

        double t = 0, closestAt = -1;
        float closest = float.MaxValue, light = 0f;
        while (t < 240 && guard.Watch.HuntLaps < 1)
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
            float d = ScenarioContext.Flat(guard.GlobalPosition, deep);
            if (d < closest)
            {
                closest = d;
                closestAt = t;
            }
            light = Mathf.Max(light, sensor.Exposure);
        }
        probe.QueueFree();

        c.Check($"[{at}] forced hunting: the hunt begins at the first step", first == StateKind.Hunt, first.ToString());
        c.Check($"[{at}] within one cycle he comes within {AlleyDeepReach} m of AlleyDeep", closest < AlleyDeepReach,
            $"closest {closest:0.000} m at {closestAt:0.0} s (margin {AlleyDeepReach - closest:0.000} m); cycles {guard.Watch.HuntLaps} in {t:0.0} s");
        c.Check($"[{at}] the bottom of the alley is dark without him", dark <= AlleyLitAt, $"light {dark:0.000}");
        c.Check($"[{at}] his lantern lights the bottom of the alley (> {AlleyLitAt})", light > AlleyLitAt, $"light up to {light:0.000}");
    }

    // ------------------------------------------------ suspicious_round_has_extra_stops

    /// <summary>
    /// CR-026, D-22. Forced suspicious for two laps of the round with nobody about.
    /// At normal (prologue) at least one extra stop per lap, always within the radius;
    /// at novice in the prologue none; on hard at the end of the game up to two per
    /// point, and two are made. Negative: forced restless instead.
    /// </summary>
    private static async Task SuspiciousRoundHasExtraStops(ScenarioContext c)
    {
        foreach (BenchConfig config in new[] { new BenchConfig(DevDifficulty.Normal, 0f), new BenchConfig("novice", 0f), new BenchConfig("hard", 1f) })
            await At(config, () => ExtraStopsAt(c, config));
    }

    private static async Task ExtraStopsAt(ScenarioContext c, BenchConfig config)
    {
        string at = config.ToString();
        Watchman guard = await QuietPrologue(c);
        WatchBrain watch = guard.Watch;
        guard.Awareness.ForceLevel(ScenarioContext.Negative ? AlertLevel.Restless : AlertLevel.Suspicious);

        DifficultyFactors f = FactorsOf(config);
        float radius = guard.Archetype.ExtraStopRadius * f.ExtraStopRadiusScale;
        int perPoint = f.ExtraStopsPerPoint;

        const int laps = 2;
        double t = 0;
        int stops = 0, maxAtPoint = 0, lapsSeen = 0;
        float farthest = 0f;
        var perLap = new List<int>();
        while (t < 400 && watch.RoundLaps < laps)
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
            if (watch.ExtraStops > stops)
            {
                stops = watch.ExtraStops;
                farthest = Mathf.Max(farthest, ScenarioContext.Flat(watch.LastHidingPlace, watch.LastExtraStopFrom));
            }
            maxAtPoint = Math.Max(maxAtPoint, watch.ExtraStopsAtPoint);
            if (watch.RoundLaps > lapsSeen)
            {
                lapsSeen = watch.RoundLaps;
                perLap.Add(watch.ExtraStopsLastLap);
            }
        }

        string detail = $"{stops} stops in {lapsSeen} laps ({string.Join(", ", perLap)} per lap), up to {maxAtPoint} at a point, " +
                        $"farthest {farthest:0.00} m from its point; radius {radius:0.##} m, {perPoint} per point; {t:0} s";
        c.Check($"[{at}] two laps of the round", lapsSeen >= laps, detail);
        if (perPoint == 0)
        {
            c.Check($"[{at}] no extra stops", stops == 0, detail);
            return;
        }
        c.Check($"[{at}] at least one extra stop every lap", perLap.Count >= laps && perLap.TrueForAll(n => n >= 1), detail);
        c.Check($"[{at}] every stop within {radius:0.##} m of its point of the round", stops > 0 && farthest <= radius + 1e-3f, detail);
        c.Check($"[{at}] up to {perPoint} per point, and {perPoint} made", maxAtPoint == perPoint, detail);
    }
}

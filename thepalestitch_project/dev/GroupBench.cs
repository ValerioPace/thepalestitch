using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// Playability bench of the group yard (M1.7, G3, criterion A8): the same
/// contract as the prologue's (D-09), for the sentry and the two rounds that
/// cross. An automatic player gets from the dead end of the alley to the gate,
/// behind the sentry; the reference route, played carefully, must succeed in at
/// least 80 % of the attempts, the careless ones in at most 10 %, with the seeds
/// of the bench (1000 + i × 7919) and <c>--runs</c> (10 in the verify run, 50 for
/// the D-09 sample). At normal, 0 only; the reference games are
/// <c>dev/golden/&lt;platform&gt;/group_*.json</c> (D-21).
/// </summary>
public static partial class Scenarios
{
    /// <summary>Where the gate is reached: in the dark corner behind the sentry, 1.9 m from him, outside the 1 m of presence of a crouched player.</summary>
    private static readonly Vector3 GateReach = new(14.6f, 0f, -1.3f);

    /// <summary>Seconds a careless route stands still before it counts as having gone unseen.</summary>
    private const double YardStandFor = 60.0;

    private static async Task GroupPlayabilityReference(ScenarioContext c) =>
        await Measure(c, "group_reference", "yard reference route", YardReferenceRoute, expectSuccess: true);

    private static async Task GroupPlayabilityStandingInTheGateLight(ScenarioContext c) =>
        await Measure(c, "group_careless_gate", "yard careless: standing in the light of the gate", YardStandInGateLight, expectSuccess: false);

    private static async Task GroupPlayabilityCrossingTheCentre(ScenarioContext c) =>
        await Measure(c, "group_careless_crossing", "yard careless: across the centre while the rounds cross", YardCrossTheCentre, expectSuccess: false);

    // ------------------------------------------------------------------ bot

    /// <summary>A minimal player of the yard: the real input, and an eye on every guard.</summary>
    private sealed class YardBot
    {
        public readonly ScenarioContext C;
        public readonly GroupYard Yard;
        public readonly PlayerController Player;
        public readonly List<Watchman> Guards;
        public double Time;
        public string Phase = "start";
        private readonly List<string> _story = new();

        public YardBot(ScenarioContext c)
        {
            C = c;
            Yard = (GroupYard)c.Scene;
            Player = c.Player;
            Guards = Watchmen(c);
        }

        public bool Caught => Yard.Over;
        public bool Reached => ScenarioContext.Flat(Player.GlobalPosition, GateReach) <= 0.5f;

        public void Log(string what) => _story.Add($"{Time:0}s {what}");

        /// <summary>Three physics steps (0.05 s): the bot thinks in simulated time, not in drawn frames.</summary>
        public async Task Tick()
        {
            await C.Frames(3);
            Time += 0.05;
        }

        public bool Near(Vector3 point, float within = 0.45f) => ScenarioContext.Flat(Player.GlobalPosition, point) <= within;

        public void Steer(Vector3 point)
        {
            Vector3 to = point - Player.GlobalPosition;
            to.Y = 0;
            if (to.Length() < 0.2f) ReleaseMovement();
            else PressTowards(to.Normalized());
        }

        /// <summary>
        /// Where a guard of the round will be, <paramref name="after"/> seconds from now, and the way
        /// he will face: along his round at his pace, from the point he is walking to (waits and
        /// glances are not counted, so the real man is somewhat behind). Any other state is carried on
        /// in a straight line at the present speed.
        /// </summary>
        private static (Vector3 At, Vector3 Face) Foresee(Watchman g, double after)
        {
            Vector3 at = Planar.Flat(g.GlobalPosition);
            Vector3 face = Planar.Flat(g.Velocity);
            var round = g.Watch.Round;
            if (g.KeepsPost || g.Current != StateKind.Patrol || round.Count == 0)
            {
                if (face.Length() < 0.3f) face = g.Look != LookPhase.None ? Planar.Flat(g.LookPoint - g.GlobalPosition) : Forward(g);
                return (at + Planar.Flat(g.Velocity) * (float)Math.Min(after, Horizon), face);
            }
            int index = g.Watch.RoundPoint;
            float left = (float)after * g.Archetype.PatrolSpeed;
            Vector3 heading = face.Length() > 0.3f ? face.Normalized() : Forward(g);
            for (int guard = 0; guard < 16 && left > 0f; guard++)
            {
                Vector3 target = Planar.Flat(round[index % round.Count]);
                float distance = at.DistanceTo(target);
                if (distance > 0.01f) heading = (target - at) / distance;
                if (distance > left) { at += heading * left; left = 0f; break; }
                at = target;
                left -= distance;
                index++;
            }
            return (at, heading);
        }

        /// <summary>
        /// A man at <paramref name="point"/>, <paramref name="after"/> seconds from now, could be
        /// seen by a guard: a guard of the round within <see cref="NearRisk"/> metres, or any
        /// guard whose view (or glance) has the point within its range and its cone plus a
        /// margin, or its periphery. The guards are looked at as they will be a little before and
        /// a little after (<see cref="Spread"/> s), since waits and glances shift them.
        /// </summary>
        /// <summary>Why the last <see cref="Risky"/> said yes (for <c>--yard-debug</c>).</summary>
        public string Why;
        public bool Risky(Vector3 point, double after)
        {
            foreach (Watchman g in Guards)
                for (int k = -1; k <= 1; k++)
                {
                    (Vector3 at, Vector3 face) = Foresee(g, Math.Max(0.0, after + k * Spread));
                    float distance = ScenarioContext.Flat(at, point);
                    if (!g.KeepsPost && distance < NearRisk) { Why = $"{g.Name} near {distance:0.0} at ({point.X:0.0},{point.Z:0.0}) t{after:0.0}"; return true; }
                    if (distance > (g.Archetype.Senses.RecognizeRange + RecognizeMargin)) continue;
                    Vector3 to = Planar.Flat(point) - at;
                    if (face.Length() < 0.01f || to.Length() < 0.01f) return true;
                    float angle = Mathf.RadToDeg(face.AngleTo(to));
                    if (angle < g.Archetype.Senses.ViewHalfAngleDegrees + ConeMargin) { Why = $"{g.Name} cone {angle:0} deg {distance:0.0} m at ({point.X:0.0},{point.Z:0.0}) t{after:0.0}"; return true; }
                    if (distance < g.Archetype.Senses.PeripheralRange + 1f && angle < g.Archetype.Senses.PeripheralHalfAngleDegrees + ConeMargin) return true;
                }
            return false;
        }

        /// <summary>The whole way from here through <paramref name="points"/>[from..to] is free of risk at the time we would be there.</summary>
        private bool Clear(IReadOnlyList<Vector3> points, int from, int to)
        {
            Vector3 at = Player.GlobalPosition;
            float walked = 0f;
            for (int i = from; i <= to; i++)
            {
                Vector3 way = points[i] - at;
                way.Y = 0;
                float length = way.Length();
                if (length < 0.01f) continue;
                Vector3 dir = way / length;
                for (float d = 1f; d <= length + 0.01f; d += 1f)
                    if (Risky(at + dir * d, (walked + d) / CreepSpeed)) return false;
                walked += length;
                at = points[i];
            }
            return true;
        }

        /// <summary>
        /// Walks the points in order, and rests only at the stops (the indices in <paramref name="stops"/>, and
        /// the start): at a stop it waits, still, until the whole way to the next stop is <see cref="Clear"/>,
        /// then goes without looking again, a man committed to a dash. False if caught or out of time.
        /// </summary>
        public async Task<bool> Walk(IReadOnlyList<Vector3> points, ISet<int> stops, double limit, bool prudent = true)
        {
            for (int i = 0; i < points.Count; i++)
            {
                if (prudent && (i == 0 || stops.Contains(i - 1)))
                {
                    int last = i;
                    while (last < points.Count - 1 && !stops.Contains(last)) last++;
                    while (!Clear(points, i, last))
                    {
                        if (Debug && (int)(Time * 20) % 100 == 0) Log($"wait at ({Player.GlobalPosition.X:0.0},{Player.GlobalPosition.Z:0.0}) for {i}..{last}: {Why}");
                        ReleaseMovement();
                        if (Caught || Time > limit) return false;
                        await Tick();
                    }
                }
                while (!Near(points[i]))
                {
                    if (Caught || Time > limit) return false;
                    Steer(points[i]);
                    await Tick();
                }
            }
            ReleaseMovement();
            return !Caught;
        }

        public Task<bool> Walk(IEnumerable<Vector3> way, double limit, bool prudent = true) =>
            Walk(way.ToList(), new HashSet<int>(), limit, prudent: false);

        public async Task<bool> WaitUntil(Func<bool> condition, double limit)
        {
            ReleaseMovement();
            while (!condition())
            {
                if (Caught || Time > limit) return false;
                await Tick();
            }
            return !Caught;
        }

        public async Task SetCreeping(bool creeping)
        {
            if (Player.SneakToggled != creeping) await C.Tap(InputActions.Sneak);
        }

        public Attempt Result(int seed, bool succeeded)
        {
            string guards = string.Join(", ", Guards.Select(g => $"{g.Name} ({g.GlobalPosition.X:0.0}, {g.GlobalPosition.Z:0.0}) {g.Current}"));
            string story = string.Join(" → ", _story);
            return new Attempt(seed, succeeded, Time, succeeded ? story :
                $"{story} ✗ {(Caught ? "preso" : "tempo scaduto")} in {Phase} a ({Player.GlobalPosition.X:0.0}, {Player.GlobalPosition.Z:0.0}); {guards}");
        }
    }

    /// <summary>A guard of the round this close, in metres, is a risk whatever way he looks (periphery 6 m).</summary>
    private const float NearRisk = 6.5f;

    /// <summary>Degrees added to the cone of a guard when judging a risk.</summary>
    private const float ConeMargin = 17f;

    /// <summary>Metres beyond the recognition range of a guard at which a man is still taken for a risk.</summary>
    private const float RecognizeMargin = 1.5f;

    /// <summary>Seconds a guard is carried on in a straight line when judging a risk ahead.</summary>
    private const double Horizon = 6.0;

    /// <summary>Seconds before and after the foreseen moment at which a guard is looked at as well.</summary>
    private const double Spread = 1.5;

    /// <summary>Metres of the way ahead the bot checks before taking a step, and the creeping speed (PlayerController.SneakSpeed) it assumes.</summary>
    private const float LookAhead = 10f;
    private const double CreepSpeed = 1.6;
    private static readonly bool Debug = OS.GetCmdlineUserArgs().Contains("--yard-debug");

    /// <summary>
    /// <c>--seed-base=N</c> plays the seeds N + i × 7919 instead of 1000 + i × 7919, to tune the bot away from
    /// the seeds of the measure. Without it nothing changes (the bench seeds, the reference games).
    /// </summary>
    private static readonly int YardSeedShift = SeedBase() - 1000;

    private static int SeedBase()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--seed-base=") && int.TryParse(arg["--seed-base=".Length..], out int n)) return n;
        return 1000;
    }

    private static async Task<YardBot> BeginYard(ScenarioContext c, int seed)
    {
        await c.Load(GroupYardScene, seed + YardSeedShift);
        await c.Frames(12);
        return new YardBot(c);
    }

    // ------------------------------------------------------- the reference

    /// <summary>
    /// The way round the north: out of the alley mouth, up the west side and along the north wall
    /// (in the shade of the wall), then down the east wall to the gate. The sentry's glances at the
    /// gate marker sweep the south of the yard, not this side (his view is a narrow cone).
    /// </summary>
    private static readonly Vector3[] YardNorthWay =
    {
        new(-13.5f, 0f, -2.4f), new(-11.4f, 0f, -2.6f), new(-11.2f, 0f, -8.9f),          // 2: the north-west corner
        new(-4.8f, 0f, -9f),                                                               // 3: west of the corridor of the north-south round
        new(1f, 0f, -9f), new(4.5f, 0f, -9f),                                              // 5: east of it
        new(12f, 0f, -9f), new(14.5f, 0f, -8.0f), new(14.6f, 0f, -4.0f),                   // 7: the east wall, far from the east end of the round
    };

    /// <summary>The points of <see cref="YardNorthWay"/> at which the bot rests (it also rests at the start).</summary>
    private static readonly HashSet<int> YardNorthStops = new() { 2, 3, 5, 7 };

    /// <summary>
    /// Out of the dead end of the alley, creeping, round by the north: waiting
    /// still whenever a guard could see the way two metres ahead; the last
    /// steps, behind the sentry, to the gate.
    /// </summary>
    private static async Task<Attempt> YardReferenceRoute(ScenarioContext c, int seed)
    {
        YardBot b = await BeginYard(c, seed);
        const double limit = 240;
        await b.SetCreeping(true);

        b.Phase = "the north way";
        if (!await b.Walk(YardNorthWay.Append(GateReach).ToList(), YardNorthStops, limit)) return b.Result(seed, false);
        b.Log("al cancello");
        ReleaseMovement();
        return b.Result(seed, b.Reached && !b.Caught);
    }

    // -------------------------------------------------------- the careless

    /// <summary>The light of the gate torch, in front of the sentry.</summary>
    private static readonly Vector3 GateLight = new(10.5f, 0f, -1.8f);

    /// <summary>
    /// The reference way to the east wall, creeping and prudent; then upright, into the light of the gate
    /// torch in front of the sentry, and standing there for a minute: success is never being caught.
    /// </summary>
    private static async Task<Attempt> YardStandInGateLight(ScenarioContext c, int seed)
    {
        YardBot b = await BeginYard(c, seed);
        const double limit = 240;
        await b.SetCreeping(true);
        b.Phase = "the north way";
        if (await b.Walk(YardNorthWay, YardNorthStops, limit))
        {
            await b.SetCreeping(false);
            b.Phase = "walking into the gate light";
            if (await b.Walk(new[] { GateLight }, limit, prudent: false))
            {
                b.Phase = "standing in the light";
                double until = b.Time + YardStandFor;
                await b.WaitUntil(() => b.Time >= until, until + 1);
            }
        }
        return b.Result(seed, !b.Caught && b.Time < limit);
    }

    /// <summary>Straight through the middle of the yard, walking, to the gate: success is reaching it.</summary>
    private static async Task<Attempt> YardCrossTheCentre(ScenarioContext c, int seed)
    {
        YardBot b = await BeginYard(c, seed);
        b.Phase = "crossing the centre";
        bool ok = await b.Walk(new[] { new Vector3(-13.5f, 0f, -2.4f), new Vector3(-6f, 0f, -1f), Vector3.Zero, new Vector3(8f, 0f, 0.5f), new Vector3(13f, 0f, -3f), GateReach }, 90, prudent: false);
        ReleaseMovement();
        return b.Result(seed, ok && b.Reached && !b.Caught);
    }
}

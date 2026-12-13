using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Cost of one physics step of the actors and of the player's light sensor
/// (CR-035, base measure of M1.7). A dev tool: it lives under the root, takes
/// over the physics step of every <see cref="Actor"/> and of the player's
/// <see cref="LightSensor"/>, and runs them itself between stopwatches.
///
/// shared/ is not touched, so the raycasts are counted from outside:
/// <list type="bullet">
///   <item>perception: one ray per body point inside the view zones and the vertical band, plus the presence and
///   bump rays when in range and in the band (the same tests as <c>PerceptionComponent.Sense</c>, M2.9), counted
///   before the actor's step;</item>
///   <item>hearing: for every noise, the rays <c>NoiseBus.CanHear</c> casts towards each guard that can listen:
///   none beyond the radius of the noise (M2.9), otherwise walls crossed + 1, at most 3; recomputed here with
///   the meter's own probe;</item>
///   <item>light sensor: the rays it records in <see cref="LightSensor.Rays"/> on the steps it measures.</item>
/// </list>
/// The milliseconds of perception come from one extra <c>Sense()</c> per actor and step, timed apart and
/// not used by the game; brain + locomotion + presenters are the actor's step minus that. The navigation
/// server is read from <see cref="Performance.Monitor.TimeNavigationProcess"/>.
///
/// Allocations (M2.9, C-2, CR-059): <see cref="GC.GetAllocatedBytesForCurrentThread"/> around the actors' steps and
/// the sensor, around the meter's replica of the hearing check (the same calls as the game's, per noise and guard),
/// and for the rest of the main thread between two steps (player, engine callbacks, the scenario itself), the
/// meter's own allocations left out. Reported, never checked.
///
/// Measurement disturbs the run (extra rays, a different processing order): never use it in a golden run.
/// </summary>
public partial class StepMeter : Node
{
    /// <summary>Per-step totals, one entry per measured physics step.</summary>
    public sealed class Sample
    {
        public int Actors;
        public int PerceptionRays;
        public int HearingRays;
        public int SensorRays;
        public double ActorMs;
        public double PerceptionMs;
        public double SensorMs;
        public double NavigationMs;
        public double PhysicsMs;

        /// <summary>Bytes allocated on the main thread in the actors' steps (perception, brain, locomotion, presenters).</summary>
        public long ActorBytes;
        /// <summary>Bytes allocated by the light sensor's step.</summary>
        public long SensorBytes;
        /// <summary>Bytes allocated by the meter's replica of the hearing check, for the noises of the step (as many calls as the game's).</summary>
        public long HearingBytes;
        /// <summary>Bytes allocated on the main thread since the previous step outside the actors, the sensor and the meter (player, hearing of the guards, scenario).</summary>
        public long OtherBytes;

        /// <summary>Per actor, in the order of <see cref="StepMeter.Roster"/>: perception rays, hearing rays and the ms of the actor's whole step.</summary>
        public int[] ActorPerceptionRays = Array.Empty<int>();
        public int[] ActorHearingRays = Array.Empty<int>();
        public double[] ActorStepMs = Array.Empty<double>();
    }

    public readonly List<Sample> Samples = new();

    private readonly List<Actor> _actors = new();
    private LightSensor _sensor;
    private readonly Stopwatch _watch = new();
    private int _hearingRays;
    private int[] _hearingByActor = Array.Empty<int>();
    private long _hearingBytes;
    /// <summary>Main-thread allocation counter at the end of the previous step, and the meter's own bytes since then.</summary>
    private long _mark = -1, _ownSinceMark;
    /// <summary>The meter's own probe for its replica of hearing, as a guard has his (M2.9).</summary>
    private readonly HearingProbe _probe = new();

    /// <summary>The actors the meter runs, in the order of the per-actor arrays of <see cref="Sample"/>.</summary>
    public IReadOnlyList<Actor> Roster => _actors;

    /// <summary>Adds a meter under the root; it follows scene changes until freed.</summary>
    public static StepMeter Attach(SceneTree tree)
    {
        var meter = new StepMeter { Name = "StepMeter", ProcessPhysicsPriority = -100 };
        tree.Root.AddChild(meter);
        return meter;
    }

    public override void _EnterTree() => NoiseBus.Emitted += OnNoise;
    public override void _ExitTree() => NoiseBus.Emitted -= OnNoise;

    public override void _PhysicsProcess(double delta)
    {
        long begin = GC.GetAllocatedBytesForCurrentThread();
        long other = _mark < 0 ? 0 : begin - _mark - _ownSinceMark;
        long hearingBytes = _hearingBytes;
        _hearingBytes = 0;
        TakeOver();
        float dt = (float)delta;
        var s = new Sample { NavigationMs = Performance.GetMonitor(Performance.Monitor.TimeNavigationProcess) * 1000.0,
                             PhysicsMs = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0,
                             HearingRays = _hearingRays, HearingBytes = hearingBytes, OtherBytes = other };
        _hearingRays = 0;
        s.ActorPerceptionRays = new int[_actors.Count];
        s.ActorStepMs = new double[_actors.Count];
        s.ActorHearingRays = _hearingByActor.Length == _actors.Count ? _hearingByActor : new int[_actors.Count];
        _hearingByActor = new int[_actors.Count];

        for (int i = 0; i < _actors.Count; i++)
        {
            Actor actor = _actors[i];
            if (!IsInstanceValid(actor) || !actor.IsInsideTree()) continue;
            s.Actors++;
            if (actor.Perception != null && !actor.Brain.Alarmed)
            {
                actor.Perception.Acquire();
                s.ActorPerceptionRays[i] = PerceptionRays(actor);
                s.PerceptionRays += s.ActorPerceptionRays[i];
                _watch.Restart();
                actor.Perception.Sense();
                _watch.Stop();
                s.PerceptionMs += _watch.Elapsed.TotalMilliseconds;
            }
            long before = GC.GetAllocatedBytesForCurrentThread(), ownBefore = _ownSinceMark;
            _watch.Restart();
            actor._PhysicsProcess(delta);
            _watch.Stop();
            // A shout in the step runs the meter's replica of hearing: those bytes are the meter's, not the actor's.
            s.ActorBytes += GC.GetAllocatedBytesForCurrentThread() - before - (_ownSinceMark - ownBefore);
            s.ActorMs += _watch.Elapsed.TotalMilliseconds;
            s.ActorStepMs[i] = _watch.Elapsed.TotalMilliseconds;
        }

        if (_sensor != null && IsInstanceValid(_sensor) && _sensor.IsInsideTree())
        {
            _sensor.Rays.Clear();
            long before = GC.GetAllocatedBytesForCurrentThread();
            _watch.Restart();
            _sensor._PhysicsProcess(delta);
            _watch.Stop();
            s.SensorBytes = GC.GetAllocatedBytesForCurrentThread() - before;
            s.SensorMs = _watch.Elapsed.TotalMilliseconds;
            s.SensorRays = _sensor.Rays.Count;
        }
        Samples.Add(s);
        _mark = GC.GetAllocatedBytesForCurrentThread();
        _ownSinceMark = 0;
    }

    /// <summary>The actors and the sensor of a newly loaded scene stop running by themselves: the meter runs them.</summary>
    private void TakeOver()
    {
        _actors.RemoveAll(a => !IsInstanceValid(a));
        foreach (Node node in GetTree().GetNodesInGroup(Watchman.Group))
            if (node is Actor actor && !_actors.Contains(actor))
            {
                actor.SetPhysicsProcess(false);
                _actors.Add(actor);
            }
        if ((_sensor == null || !IsInstanceValid(_sensor)) && GetTree().GetFirstNodeInGroup(PlayerController.Group) is PlayerController player && player.Sensor != null)
        {
            _sensor = player.Sensor;
            _sensor.SetPhysicsProcess(false);
            _sensor.RecordRays = true;
        }
    }

    /// <summary>The rays <c>PerceptionComponent.Sense</c> casts in the actor's present state.</summary>
    private static int PerceptionRays(Actor actor)
    {
        PerceptionComponent perception = actor.Perception;
        IPerceivable target = perception.Target;
        if (target == null) return 0;
        SenseProfile sense = perception.Profile;
        Vector3 eyes = perception.Eyes;
        Vector3 forward = Planar.Flat(-actor.GlobalBasis.Z).Normalized();
        int rays = 0;
        int points = Mathf.Min(target.BodyPointCount, perception.PartZones.Length);
        for (int i = 0; i < points; i++)
        {
            Vector3 to = target.BodyPointWorld(i) - eyes;
            float angle = Mathf.RadToDeg(forward.AngleTo(Planar.Flat(to).Normalized()));
            ViewZone zone = PerceptionRules.Zone(angle, to.Length(), perception.ViewHalfAngleDegrees, sense.ViewRange,
                sense.PeripheralHalfAngleDegrees, sense.PeripheralRange);
            if (zone != ViewZone.Outside && perception.InBand(eyes + to)) rays++;
        }
        float flat = Planar.Flat(target.GlobalPosition - actor.GlobalPosition).Length();
        if (flat <= PerceptionRules.PresenceRadius(target.Crouched) && perception.InBand(target.BodyPointWorld(PerceptionRules.HeadIndex))) rays++;
        if (flat < sense.BumpDistance && perception.InBand(target.BodyPointWorld(PerceptionRules.ChestIndex))) rays++;
        return rays;
    }

    /// <summary>Rays cast towards each listening guard for this noise (NoiseBus.AudibleRadius: walls + 1, at most 3).</summary>
    private void OnNoise(NoiseEvent noise)
    {
        long begin = GC.GetAllocatedBytesForCurrentThread();
        CountHearing(noise);
        _ownSinceMark += GC.GetAllocatedBytesForCurrentThread() - begin;
    }

    private void CountHearing(NoiseEvent noise)
    {
        if (_hearingByActor.Length != _actors.Count) _hearingByActor = new int[_actors.Count];
        for (int i = 0; i < _actors.Count; i++)
        {
            Actor actor = _actors[i];
            if (!IsInstanceValid(actor) || !actor.IsInsideTree() || actor.Perception == null) continue;
            if (noise.Source == actor || actor.Brain.Alarmed) continue;
            PhysicsDirectSpaceState3D space = actor.Perception.Space;
            Vector3 ears = actor.Perception.Eyes;
            // M2.9 (G-2): beyond the radius of the noise no ray is cast.
            if (noise.Origin.DistanceTo(ears) > noise.Radius) continue;
            long before = GC.GetAllocatedBytesForCurrentThread();
            float audible = NoiseBus.AudibleRadius(space, noise, ears, _probe);
            _hearingBytes += GC.GetAllocatedBytesForCurrentThread() - before;
            int walls = audible >= noise.Radius ? 0 : (int)Math.Round(Math.Log(audible / noise.Radius) / Math.Log(StealthRules.WallDamping));
            int rays = Math.Min(walls + 1, 3);
            _hearingRays += rays;
            _hearingByActor[i] += rays;
        }
    }
}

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
///   <item>perception: one ray per body point inside the view zones, plus the presence and bump rays when in range
///   (the same tests as <c>PerceptionComponent.Sense</c>), counted before the actor's step;</item>
///   <item>hearing: for every noise, the rays <c>NoiseBus.AudibleRadius</c> casts towards each guard that can listen
///   (walls crossed + 1, at most 3), recomputed here;</item>
///   <item>light sensor: the rays it records in <see cref="LightSensor.Rays"/> on the steps it measures.</item>
/// </list>
/// The milliseconds of perception come from one extra <c>Sense()</c> per actor and step, timed apart and
/// not used by the game; brain + locomotion + presenters are the actor's step minus that. The navigation
/// server is read from <see cref="Performance.Monitor.TimeNavigationProcess"/>.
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
        TakeOver();
        float dt = (float)delta;
        var s = new Sample { NavigationMs = Performance.GetMonitor(Performance.Monitor.TimeNavigationProcess) * 1000.0,
                             PhysicsMs = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0,
                             HearingRays = _hearingRays };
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
            _watch.Restart();
            actor._PhysicsProcess(delta);
            _watch.Stop();
            s.ActorMs += _watch.Elapsed.TotalMilliseconds;
            s.ActorStepMs[i] = _watch.Elapsed.TotalMilliseconds;
        }

        if (_sensor != null && IsInstanceValid(_sensor) && _sensor.IsInsideTree())
        {
            _sensor.Rays.Clear();
            _watch.Restart();
            _sensor._PhysicsProcess(delta);
            _watch.Stop();
            s.SensorMs = _watch.Elapsed.TotalMilliseconds;
            s.SensorRays = _sensor.Rays.Count;
        }
        Samples.Add(s);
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
            if (zone != ViewZone.Outside) rays++;
        }
        float flat = Planar.Flat(target.GlobalPosition - actor.GlobalPosition).Length();
        if (flat <= PerceptionRules.PresenceRadius(target.Crouched)) rays++;
        if (flat < sense.BumpDistance) rays++;
        return rays;
    }

    /// <summary>Rays cast towards each listening guard for this noise (NoiseBus.AudibleRadius: walls + 1, at most 3).</summary>
    private void OnNoise(NoiseEvent noise)
    {
        if (_hearingByActor.Length != _actors.Count) _hearingByActor = new int[_actors.Count];
        for (int i = 0; i < _actors.Count; i++)
        {
            Actor actor = _actors[i];
            if (!IsInstanceValid(actor) || !actor.IsInsideTree() || actor.Perception == null) continue;
            if (noise.Source == actor || actor.Brain.Alarmed) continue;
            float audible = NoiseBus.AudibleRadius(actor.GetWorld3D().DirectSpaceState, noise, actor.Perception.Eyes);
            int walls = audible >= noise.Radius ? 0 : (int)Math.Round(Math.Log(audible / noise.Radius) / Math.Log(StealthRules.WallDamping));
            int rays = Math.Min(walls + 1, 3);
            _hearingRays += rays;
            _hearingByActor[i] += rays;
        }
    }
}

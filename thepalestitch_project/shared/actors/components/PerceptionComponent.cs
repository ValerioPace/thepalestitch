using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Actors;

/// <summary>
/// What an actor's senses report in one physics step (Architecture §13.3).
/// Only facts: how much of the intruder stands out and where; what to make of
/// it is the brain's business.
/// </summary>
public struct Percepts
{
    /// <summary>False when there is no one to perceive: the brain skips its appraisal.</summary>
    public bool Valid;

    /// <summary>What the focal eyes concluded, part by part (D-05).</summary>
    public Verdict Verdict;
    public float Torso;
    public float Limb;
    /// <summary>0.25..1, from the edge of the focal cone to right in front.</summary>
    public float Nearness;
    /// <summary>The most salient part seen in the focal cone.</summary>
    public Vector3 BestPoint;

    /// <summary>Something lit, or moving, at the edge of the eye.</summary>
    public bool Peripheral;
    public Vector3 PeripheralPoint;

    /// <summary>Within reach (presence radius), from any side, no wall between.</summary>
    public bool Felt;
    /// <summary>Close enough to bump into.</summary>
    public bool Bumped;
    public float FlatDistance;
    public float PresenceRadius;

    /// <summary>The intruder moves faster than the eye can ignore.</summary>
    public bool Moving;
    /// <summary>Where the intruder stands, and the chest (what a turn aims at).</summary>
    public Vector3 TargetPosition;
    public Vector3 TargetChest;

    /// <summary>Anything at all came to the senses this step.</summary>
    public readonly bool Perceived => Verdict != Verdict.Nothing || Peripheral || Felt || Bumped;
}

/// <summary>
/// Sight by body part in the focal cone and in the periphery, presence and
/// bump, hearing through the <see cref="NoiseBus"/> (CR-023, CR-024). The
/// numbers are the formulas of <see cref="PerceptionRules"/>; this component
/// only gathers the inputs from the scene with raycasts.
/// </summary>
public partial class PerceptionComponent : Node, IActorComponent
{
    /// <summary>The numbers of the senses, from the archetype (read live: tunable while playing).</summary>
    public SenseProfile Profile => _actor.Archetype.Senses;

    /// <summary>
    /// Half-angle of the focal cone now, degrees: the base one plus the bonus
    /// of the alert level (CR-025, scaled by <c>LevelEffectScale</c>).
    /// </summary>
    public float ViewHalfAngleDegrees => Profile.ViewHalfAngleDegrees + (_actor.Awareness?.ViewHalfAngleBonus ?? 0f);

    /// <summary>Per body point, the zone it fell in during the last step (Outside if hidden by a wall).</summary>
    public ViewZone[] PartZones { get; } = new ViewZone[PerceptionRules.Body.Length];

    /// <summary>Where the actor sees and hears from.</summary>
    public Vector3 Eyes => _eyes.GlobalPosition;

    /// <summary>The physics space of his world, taken once when attached (valid for the life of the scene).</summary>
    internal PhysicsDirectSpaceState3D Space => _space;

    /// <summary>What the senses look for (CR-010): anything perceivable, never a class of the game.</summary>
    public IPerceivable Target { get; private set; }

    /// <summary>
    /// The gaze is raised (D-43): the upper edge of the vertical band is
    /// <see cref="RaisedAbove"/> instead of <c>VerticalBand</c>. Only the state
    /// that raises the lantern towards the roofs sets it (M2.7), with the number
    /// of its own resource; no state does in M2.9.
    /// </summary>
    public bool GazeRaised { get; private set; }

    /// <summary>Metres above the eyes the raised gaze reaches (valid while <see cref="GazeRaised"/>).</summary>
    public float RaisedAbove { get; private set; }

    /// <summary>Metres below the eyes within the band now.</summary>
    public float BandBelow => Profile.VerticalBand;

    /// <summary>Metres above the eyes within the band now: the profile's band, or the raised gaze.</summary>
    public float BandAbove => GazeRaised ? RaisedAbove : Profile.VerticalBand;

    /// <summary>The reusable query of his ears (M2.9): made once here, used for every noise and every shout he hears.</summary>
    internal HearingProbe Ears { get; private set; }

    /// <summary>A noise reached the ears: origin and distance from them.</summary>
    public event Action<NoiseEvent, float> Heard;

    private Actor _actor;
    private AlliesComponent _allies;
    private Node3D _eyes;
    /// <summary>One reusable query: up to nine rays per step, no garbage.</summary>
    private PhysicsRayQueryParameters3D _ray;
    /// <summary>The physics space of his world, taken once: it lives as long as the scene, and so does he.</summary>
    private PhysicsDirectSpaceState3D _space;

    public void Attach(Actor actor)
    {
        _actor = actor;
        _allies = actor.Get<AlliesComponent>();
        _eyes = actor.GetNode<Node3D>("Eyes");
        _space = actor.GetWorld3D().DirectSpaceState;
        Ears = new HearingProbe();
    }

    public override void _EnterTree() => NoiseBus.Emitted += OnNoise;
    public override void _ExitTree() => NoiseBus.Emitted -= OnNoise;

    /// <summary>
    /// Raise the gaze (D-43): sight, presence and bump reach up to
    /// <paramref name="above"/> metres over the eyes; the lower edge stays
    /// <c>VerticalBand</c>. The number comes from the caller's resource.
    /// </summary>
    public void RaiseGaze(float above)
    {
        GazeRaised = true;
        RaisedAbove = above;
    }

    /// <summary>Back to the band of the profile.</summary>
    public void LowerGaze()
    {
        GazeRaised = false;
        RaisedAbove = 0f;
    }

    /// <summary><paramref name="point"/> is within the vertical band around the eyes now (D-43).</summary>
    public bool InBand(Vector3 point) => InBand(point.Y - _eyes.GlobalPosition.Y);

    private bool InBand(float dy) => PerceptionRules.InBand(dy, BandBelow, BandAbove);

    /// <summary>Find what to perceive, once (today the one intruder of the scene).</summary>
    public void Acquire() =>
        Target ??= GetTree().GetFirstNodeInGroup(Perceivables.Group) as IPerceivable;

    public Percepts Sense()
    {
        var p = new Percepts();
        IPerceivable target = Target;
        if (target == null) return p;
        p.Valid = true;

        PhysicsDirectSpaceState3D space = _space;
        Vector3 eyes = _eyes.GlobalPosition;
        Vector3 forward = Planar.Flat(-_actor.GlobalBasis.Z).Normalized();

        float torso = 0f, limb = 0f, torsoDistance = float.MaxValue, bestDistance = 0f;
        Vector3 bestPoint = Vector3.Zero, peripheralPoint = Vector3.Zero;
        bool peripheral = false;
        SenseProfile sense = Profile;
        bool moving = target.GroundSpeed > sense.MovementCatchesEye;
        float focalHalfAngle = ViewHalfAngleDegrees;
        float below = BandBelow, above = BandAbove;

        int points = Mathf.Min(target.BodyPointCount, PartZones.Length);
        for (int i = 0; i < points; i++)
        {
            PartZones[i] = ViewZone.Outside;
            Vector3 point = target.BodyPointWorld(i);
            Vector3 to = point - eyes;
            float distance = to.Length();
            float angle = Mathf.RadToDeg(forward.AngleTo(Planar.Flat(to).Normalized()));
            ViewZone zone = PerceptionRules.Zone(angle, distance, focalHalfAngle, sense.ViewRange,
                sense.PeripheralHalfAngleDegrees, sense.PeripheralRange);
            // D-43: out of the band is out of sight, before the ray (one ray less, never one more).
            if (zone == ViewZone.Outside || !PerceptionRules.InBand(to.Y, below, above) || Blocked(space, eyes, point)) continue;
            PartZones[i] = zone;

            float salience = target.PointSalience(i);
            if (zone == ViewZone.Focal)
            {
                bool torsoPart = target.IsTorso(i);
                if (torsoPart && salience > torso)
                {
                    torso = salience;
                    torsoDistance = distance;
                }
                if (!torsoPart && salience > limb) limb = salience;
                if (salience >= Mathf.Max(torso, limb))
                {
                    bestPoint = point;
                    bestDistance = distance;
                }
            }
            else if (salience >= PerceptionRules.LitAt || (moving && salience >= PerceptionRules.MinSalience))
            {
                peripheral = true;
                peripheralPoint = point;
            }
        }

        p.Verdict = PerceptionRules.Judge(torso, limb, torsoDistance, sense.RecognizeRange);
        p.Torso = torso;
        p.Limb = limb;
        p.BestPoint = bestPoint;
        p.Nearness = p.Verdict != Verdict.Nothing ? PerceptionRules.Nearness(bestDistance, sense.ViewRange) : 0f;
        p.Peripheral = peripheral;
        p.PeripheralPoint = peripheralPoint;
        p.Moving = moving;
        p.TargetPosition = target.GlobalPosition;
        p.TargetChest = target.BodyPointWorld(PerceptionRules.ChestIndex);

        p.FlatDistance = Planar.Flat(target.GlobalPosition - _actor.GlobalPosition).Length();
        p.PresenceRadius = PerceptionRules.PresenceRadius(target.Crouched);
        // D-43: presence needs the head in the band, the bump the chest; both before the ray.
        Vector3 head = target.BodyPointWorld(PerceptionRules.HeadIndex);
        p.Felt = p.FlatDistance <= p.PresenceRadius && PerceptionRules.InBand(head.Y - eyes.Y, below, above) && !Blocked(space, eyes, head);
        p.Bumped = p.FlatDistance < sense.BumpDistance && PerceptionRules.InBand(p.TargetChest.Y - eyes.Y, below, above) && !Blocked(space, eyes, p.TargetChest);
        return p;
    }

    /// <summary>
    /// <paramref name="point"/> is in the focal cone now (angle and range of the
    /// current level), within the vertical band (D-43: a companion on another
    /// floor is not seen searching) and no wall stands between it and the eyes: one ray, with
    /// the reusable query (CR-034: a companion seen searching).
    /// </summary>
    public bool SeesInFocus(Vector3 point)
    {
        Vector3 eyes = _eyes.GlobalPosition;
        Vector3 to = point - eyes;
        Vector3 forward = Planar.Flat(-_actor.GlobalBasis.Z).Normalized();
        float angle = Mathf.RadToDeg(forward.AngleTo(Planar.Flat(to).Normalized()));
        SenseProfile sense = Profile;
        ViewZone zone = PerceptionRules.Zone(angle, to.Length(), ViewHalfAngleDegrees, sense.ViewRange,
            sense.PeripheralHalfAngleDegrees, sense.PeripheralRange);
        return zone == ViewZone.Focal && InBand(to.Y) && !Blocked(_space, eyes, point);
    }

    private bool Blocked(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 to)
    {
        if (_ray == null)
        {
            var exclude = new Godot.Collections.Array<Rid> { _actor.GetRid() };
            if (Target != null) exclude.Add(Target.GetRid());
            _ray = PhysicsRayQueryParameters3D.Create(from, to, PhysicsLayers.OccluderMask, exclude);
        }
        _ray.From = from;
        _ray.To = to;
        // The result is a fresh dictionary owned here: released now, not left to the finalizer.
        using Godot.Collections.Dictionary hit = space.IntersectRay(_ray);
        return hit.Count > 0;
    }

    private void OnNoise(NoiseEvent noise)
    {
        if (_actor == null || !_actor.Attentive || noise.Source == _actor || _actor.Brain.Alarmed || !_actor.IsInsideTree()) return;
        if (AlertNetwork.AreCompanions(_actor, noise.Source))
        {
            // CR-015, CR-034: a companion's footsteps are no news; his shout is a call, kept for the next step (G8).
            if (GroupRules.Ignores(noise.Kind == NoiseKind.Footstep, true)) return;
            if (_allies != null && noise.Kind == NoiseKind.Voice)
            {
                _allies.Receive(noise);
                return;
            }
        }
        // Sharper ears hear the same noise from further away (M2.8): × 1 for the watch, exactly as before.
        noise = noise with { Radius = noise.Radius * Profile.HearingScale };
        Vector3 ears = _eyes.GlobalPosition;
        if (!NoiseBus.CanHear(_space, noise, ears, Ears)) return;
        Heard?.Invoke(noise, noise.Origin.DistanceTo(ears));
    }
}

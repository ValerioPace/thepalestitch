using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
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
    [Export] public float ViewRange = 20f;
    [Export] public float ViewHalfAngleDegrees = 38f;
    [Export] public float PeripheralRange = 6f;
    [Export] public float PeripheralHalfAngleDegrees = 90f;
    /// <summary>Within this distance a lit torso is recognised: instant alarm (D-05).</summary>
    [Export] public float RecognizeRange = PerceptionRules.RecognizeRange;
    /// <summary>Above this ground speed (m/s) a dim shape in the periphery catches the eye.</summary>
    [Export] public float MovementCatchesEye = 0.6f;
    [Export] public float BumpDistance = 1.3f;

    /// <summary>Per body point, the zone it fell in during the last step (Outside if hidden by a wall).</summary>
    public ViewZone[] PartZones { get; } = new ViewZone[PerceptionRules.Body.Length];

    /// <summary>Where the actor sees and hears from.</summary>
    public Vector3 Eyes => _eyes.GlobalPosition;

    /// <summary>The intruder the senses look for (until CR-010 brings IPerceivable).</summary>
    public PlayerController Target { get; private set; }

    /// <summary>A noise reached the ears: origin and distance from them.</summary>
    public event Action<NoiseEvent, float> Heard;

    private Actor _actor;
    private Node3D _eyes;
    /// <summary>One reusable query: up to nine rays per step, no garbage.</summary>
    private PhysicsRayQueryParameters3D _ray;

    public void Attach(Actor actor)
    {
        _actor = actor;
        _eyes = actor.GetNode<Node3D>("Eyes");
    }

    public override void _EnterTree() => NoiseBus.Emitted += OnNoise;
    public override void _ExitTree() => NoiseBus.Emitted -= OnNoise;

    /// <summary>Find the intruder, once.</summary>
    public void Acquire() =>
        Target ??= GetTree().GetFirstNodeInGroup(PlayerController.Group) as PlayerController;

    public Percepts Sense()
    {
        var p = new Percepts();
        PlayerController player = Target;
        if (player == null) return p;
        p.Valid = true;

        var space = _actor.GetWorld3D().DirectSpaceState;
        Vector3 eyes = _eyes.GlobalPosition;
        Vector3 forward = Planar.Flat(-_actor.GlobalBasis.Z).Normalized();

        float torso = 0f, limb = 0f, torsoDistance = float.MaxValue, bestDistance = 0f;
        Vector3 bestPoint = Vector3.Zero, peripheralPoint = Vector3.Zero;
        bool peripheral = false;
        bool moving = player.GroundSpeed > MovementCatchesEye;

        for (int i = 0; i < PerceptionRules.Body.Length; i++)
        {
            PartZones[i] = ViewZone.Outside;
            Vector3 point = player.BodyPointWorld(i);
            Vector3 to = point - eyes;
            float distance = to.Length();
            float angle = Mathf.RadToDeg(forward.AngleTo(Planar.Flat(to).Normalized()));
            ViewZone zone = PerceptionRules.Zone(angle, distance, ViewHalfAngleDegrees, ViewRange,
                PeripheralHalfAngleDegrees, PeripheralRange);
            if (zone == ViewZone.Outside || Blocked(space, eyes, point)) continue;
            PartZones[i] = zone;

            float salience = player.PointSalience(i);
            if (zone == ViewZone.Focal)
            {
                bool torsoPart = PerceptionRules.Body[i].Torso;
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

        p.Verdict = PerceptionRules.Judge(torso, limb, torsoDistance, RecognizeRange);
        p.Torso = torso;
        p.Limb = limb;
        p.BestPoint = bestPoint;
        p.Nearness = p.Verdict != Verdict.Nothing ? PerceptionRules.Nearness(bestDistance, ViewRange) : 0f;
        p.Peripheral = peripheral;
        p.PeripheralPoint = peripheralPoint;
        p.Moving = moving;
        p.TargetPosition = player.GlobalPosition;
        p.TargetChest = player.BodyPointWorld(1);

        p.FlatDistance = Planar.Flat(player.GlobalPosition - _actor.GlobalPosition).Length();
        p.PresenceRadius = PerceptionRules.PresenceRadius(player.Crouched);
        p.Felt = p.FlatDistance <= p.PresenceRadius && !Blocked(space, eyes, player.BodyPointWorld(0));
        p.Bumped = p.FlatDistance < BumpDistance && !Blocked(space, eyes, player.BodyPointWorld(1));
        return p;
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
        return space.IntersectRay(_ray).Count > 0;
    }

    private void OnNoise(NoiseEvent noise)
    {
        if (_actor == null || noise.Source == _actor || _actor.Brain.Alarmed || !_actor.IsInsideTree()) return;
        Vector3 ears = _eyes.GlobalPosition;
        if (!NoiseBus.CanHear(_actor.GetWorld3D().DirectSpaceState, noise, ears)) return;
        Heard?.Invoke(noise, noise.Origin.DistanceTo(ears));
    }
}

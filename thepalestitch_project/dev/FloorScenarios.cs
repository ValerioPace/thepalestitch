using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Senses on two floors (M2.9, D-43, G-1, S2), in <c>dev/scenes/FloorsSmoke.tscn</c>:
/// sight, presence and bump stop at the vertical band around the eyes, while on
/// one storey and half-way up the ramp nothing changes; a guard who hears a
/// noise on the gallery climbs to it. Fixed seed. Each scenario has a
/// <c>--negative</c> that must fail: the ones that "do not perceive" raise the
/// gaze to 100 m (no band above), the ones that "see" close the band.
/// Also <c>hearing_is_unchanged</c>: the hearing with the early exit and the
/// probe against the hearing of before, in the yard.
/// </summary>
public static partial class Scenarios
{
    public const string FloorsScene = "res://dev/scenes/FloorsSmoke.tscn";

    /// <summary>Walking surface of the gallery (D-24).</summary>
    private const float GalleryY = 3f;

    /// <summary>The gaze raised by the negatives of the "does not perceive" scenarios: no upper edge.</summary>
    private const float NoBandAbove = 100f;

    /// <summary>The upper edge that closes the band (below its lower edge): the negatives of the "sees" scenarios.</summary>
    private const float ClosedBand = -3f;

    /// <summary>Loads the scene, posts the guard at <paramref name="guardPost"/> looking at <paramref name="guardLooksAt"/>, places the player.</summary>
    private static async Task<(PlayerController player, Watchman guard)> StageFloors(ScenarioContext c,
        Vector3 player, Vector3 guardPost, Vector3 guardLooksAt, bool crouch = false)
    {
        await c.Load(FloorsScene);
        await c.Wait(0.3);
        var p = c.Player;
        var g = c.Guard;
        if (crouch) await c.Tap(InputActions.Sneak);
        Vector3 look = guardLooksAt - guardPost;
        g.PostAt(guardPost + Vector3.Up * 0.05f, Mathf.Atan2(-look.X, -look.Z));
        p.GlobalPosition = player + Vector3.Up * 0.05f;
        p.Velocity = Vector3.Zero;
        p.ResetPhysicsInterpolation();
        await c.Frames(6);
        return (p, g);
    }

    /// <summary>The line from the guard's eyes to the point is free of walls and slabs (the precondition of the scenarios).</summary>
    private static bool LineFree(Watchman guard, PlayerController player, Vector3 point)
    {
        var exclude = new Godot.Collections.Array<Rid> { guard.GetRid(), player.GetRid() };
        var query = PhysicsRayQueryParameters3D.Create(guard.EyesPosition, point, PhysicsLayers.OccluderMask, exclude);
        using Godot.Collections.Dictionary hit = guard.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count == 0;
    }

    private static string Band(Watchman guard, PlayerController player) =>
        $"head dy {player.BodyPointWorld(PerceptionRules.HeadIndex).Y - guard.EyesPosition.Y:0.00} m, chest dy {player.BodyPointWorld(PerceptionRules.ChestIndex).Y - guard.EyesPosition.Y:0.00} m";

    /// <summary>
    /// The guard on the ground under the well, facing away; the player standing on
    /// the gallery 1.8 m away in plan, the line to his head free through the well:
    /// within the presence radius (2.5 m) but 3 m above, so not felt.
    /// </summary>
    private static async Task FloorBelowDoesNotFeelAbove(ScenarioContext c)
    {
        var post = new Vector3(0f, 0f, -3f);
        var (player, guard) = await StageFloors(c, new Vector3(0f, GalleryY, -1.2f), post, post + Vector3.Forward * 5f);
        if (ScenarioContext.Negative) guard.Perception.RaiseGaze(NoBandAbove);
        Vector3 head = player.BodyPointWorld(PerceptionRules.HeadIndex);
        c.Check("precondition: within the presence radius in plan, the line to the head free through the well",
            ScenarioContext.Flat(guard.GlobalPosition, player.GlobalPosition) <= PerceptionRules.PresenceRadius(false) && LineFree(guard, player, head),
            $"{ScenarioContext.Flat(guard.GlobalPosition, player.GlobalPosition):0.00} m in plan, {Band(guard, player)}");

        bool felt = false;
        float peak = 0f;
        for (double t = 0; t < 5.0; t += 0.1)
        {
            felt |= guard.Perception.Sense().Felt;
            peak = Mathf.Max(peak, guard.Suspicion);
            await c.Wait(0.1);
        }
        c.Check("the guard below does not feel the man above him in 5 s", !felt, felt ? "felt" : "never felt");
        c.Check("no suspicion from presence", peak < 0.01f, $"peak suspicion {peak:0.000}");
    }

    /// <summary>
    /// The guard on the ground under the well, facing the player who stands lit on
    /// the gallery 2.8 m away; the line to his head free through the well, his knees
    /// behind the edge of the slab: nothing seen.
    /// </summary>
    private static async Task FloorBelowDoesNotSeeAbove(ScenarioContext c)
    {
        var post = new Vector3(0f, 0f, -3.6f);
        var (player, guard) = await StageFloors(c, new Vector3(0f, GalleryY, -0.8f), post, post + Vector3.Back * 5f);
        if (ScenarioContext.Negative) guard.Perception.RaiseGaze(NoBandAbove);
        await SeesNothingAbove(c, player, guard);
    }

    private static async Task SeesNothingAbove(ScenarioContext c, PlayerController player, Watchman guard)
    {
        Vector3 head = player.BodyPointWorld(PerceptionRules.HeadIndex);
        bool free = LineFree(guard, player, head);
        Verdict worst = Verdict.Nothing;
        bool peripheral = false;
        float peak = 0f, torso = 0f;
        for (double t = 0; t < 3.0; t += 0.1)
        {
            // The light on the body is measured every few steps: the brightest torso over the run.
            torso = Mathf.Max(torso, Mathf.Max(player.PointSalience(PerceptionRules.HeadIndex), player.PointSalience(PerceptionRules.ChestIndex)));
            Percepts p = guard.Perception.Sense();
            if (p.Verdict > worst) worst = p.Verdict;
            peripheral |= p.Peripheral;
            peak = Mathf.Max(peak, guard.Suspicion);
            await c.Wait(0.1);
        }
        c.Check("precondition: torso lit in the focal cone, the line to the head free through the well",
            torso >= PerceptionRules.LitAt && free, $"torso salience up to {torso:0.00}, line free {free}, {Band(guard, player)}");
        c.Check("the guard below sees nothing of the man lit above him", worst == Verdict.Nothing && !peripheral,
            $"verdict {worst}, periphery {peripheral}");
        c.Check("no suspicion, no alarm", peak < 0.01f && guard.Current != StateKind.Alert, $"peak suspicion {peak:0.000}, state {guard.Current}");
    }

    /// <summary>Guard and player both on the gallery, the player lit 4 m in front of him: the alarm as on the ground (the band follows the eyes).</summary>
    private static async Task FloorSameStoreySees(ScenarioContext c)
    {
        var post = new Vector3(4f, GalleryY, -1f);
        var (player, guard) = await StageFloors(c, new Vector3(0f, GalleryY, -1f), post, post + Vector3.Left * 5f);
        if (ScenarioContext.Negative) guard.Perception.RaiseGaze(ClosedBand);
        c.Note($"guard eyes at {guard.EyesPosition.Y:0.00} m, {Band(guard, player)}");
        double t = await TimeToAlarm(c, guard, 3.0);
        c.Check("on the same storey, lit in front of him: the alarm", t >= 0, t >= 0 ? $"alarm after {t:0.00} s" : $"no alarm, suspicion {guard.Suspicion:0.00}");
    }

    /// <summary>The player lit half-way up the ramp (1.5 m), the guard on the ground at its foot looking up it: seen, the alarm.</summary>
    private static async Task FloorStairsWithinBandSees(ScenarioContext c)
    {
        var post = new Vector3(7f, 0f, 5f);
        var (player, guard) = await StageFloors(c, new Vector3(7f, 1.5f, 1.8f), post, post + Vector3.Forward * 5f);
        if (ScenarioContext.Negative) guard.Perception.RaiseGaze(ClosedBand);
        c.Note($"player feet at {player.GlobalPosition.Y:0.00} m, {Band(guard, player)}");
        double t = await TimeToAlarm(c, guard, 3.0);
        c.Check("half-way up the ramp, lit in front of him: the alarm", t >= 0, t >= 0 ? $"alarm after {t:0.00} s" : $"no alarm, suspicion {guard.Suspicion:0.00}");
    }

    /// <summary>
    /// Bump only on one storey: the player on the gallery 0.85 m from the guard in
    /// plan (within the bump distance, 1.3 m), the line to his chest free through
    /// the well: no bump. Then on the ground beside him: bumped.
    /// </summary>
    private static async Task FloorBumpSameStoreyOnly(ScenarioContext c)
    {
        var post = new Vector3(0f, 0f, -2.6f);
        var (player, guard) = await StageFloors(c, new Vector3(0f, GalleryY, -1.75f), post, post + Vector3.Forward * 5f);
        if (ScenarioContext.Negative) guard.Perception.RaiseGaze(NoBandAbove);
        Vector3 chest = player.BodyPointWorld(PerceptionRules.ChestIndex);
        c.Check("precondition: within the bump distance in plan, the line to the chest free through the well",
            ScenarioContext.Flat(guard.GlobalPosition, player.GlobalPosition) < guard.Archetype.Senses.BumpDistance && LineFree(guard, player, chest),
            $"{ScenarioContext.Flat(guard.GlobalPosition, player.GlobalPosition):0.00} m in plan, {Band(guard, player)}");
        bool bumped = false;
        for (double t = 0; t < 2.0; t += 0.1)
        {
            bumped |= guard.Perception.Sense().Bumped;
            await c.Wait(0.1);
        }
        c.Check("above him, within the bump distance in plan: no bump", !bumped && guard.Suspicion < 0.01f, $"bumped {bumped}, suspicion {guard.Suspicion:0.000}");

        player.GlobalPosition = new Vector3(0f, 0.05f, -1.6f);
        player.Velocity = Vector3.Zero;
        player.ResetPhysicsInterpolation();
        await c.Frames(3);
        bool below = false;
        for (double t = 0; t < 1.0 && !below; t += 0.1)
        {
            below = guard.Perception.Sense().Bumped;
            await c.Wait(0.1);
        }
        c.Check("beside him on his storey: bumped", below && guard.Suspicion > 0f, $"bumped {below}, suspicion {guard.Suspicion:0.000}");
    }

    /// <summary>
    /// The set-up of <c>floor_below_does_not_see_above</c> with the gaze raised to
    /// 8 m (the contract of M2.7, here called by the scenario): seen; lowered: not
    /// seen; raised again: the alarm. Negative: the gaze is never raised.
    /// </summary>
    private static async Task FloorRaisedGazeSeesAbove(ScenarioContext c)
    {
        var post = new Vector3(0f, 0f, -3.6f);
        var (player, guard) = await StageFloors(c, new Vector3(0f, GalleryY, -0.8f), post, post + Vector3.Back * 5f);
        bool raise = !ScenarioContext.Negative;
        if (raise) guard.Perception.RaiseGaze(8f);
        c.Check("the gaze is raised to 8 m", guard.Perception.GazeRaised == raise && guard.Perception.BandAbove == (raise ? 8f : guard.Archetype.Senses.VerticalBand),
            $"raised {guard.Perception.GazeRaised}, upper edge {guard.Perception.BandAbove:0.0} m");
        // The light on the body is measured every few steps: the best verdict over half a second.
        Verdict raised = Verdict.Nothing;
        for (int i = 0; i < 10; i++)
        {
            Verdict v = guard.Perception.Sense().Verdict;
            if (v > raised) raised = v;
            await c.Wait(0.05);
        }
        c.Check("gaze raised to 8 m: the lit man above is seen", raised >= Verdict.LitTorsoFar, $"verdict {raised}, {Band(guard, player)}");
        if (raise) guard.Perception.LowerGaze();
        Verdict lowered = guard.Perception.Sense().Verdict;
        c.Check("gaze lowered: nothing again", lowered == Verdict.Nothing, $"verdict {lowered}");
        if (raise) guard.Perception.RaiseGaze(8f);
        double t = await TimeToAlarm(c, guard, 3.0);
        c.Check("gaze raised: the alarm", t >= 0, t >= 0 ? $"alarm after {t:0.00} s" : $"no alarm, suspicion {guard.Suspicion:0.00}");
    }

    /// <summary>
    /// S2: a noise on the gallery, right over the way the guard takes on the
    /// ground floor to the foot of the ramp (0.8 m from it in plan). He goes to
    /// look at it by the ramp, and the first look about is up there (at least
    /// 2.5 m), not under the point as he passes beneath it. Negative: a storey tolerance
    /// of 100 m (the arrival in plan of before M2.9).
    /// </summary>
    private static async Task FloorGuardClimbsToANoise(ScenarioContext c)
    {
        var post = new Vector3(-6f, 0f, -5f);
        var (player, guard) = await StageFloors(c, new Vector3(-8f, 0f, 5f), post, post + Vector3.Back * 5f, crouch: true);
        if (ScenarioContext.Negative)
        {
            // A copy of the archetype: the shared one stays as it is for the scenarios after this.
            var def = (ArchetypeDef)guard.Archetype.Duplicate();
            def.StoreyTolerance = 100f;
            guard.Archetype = def;
        }
        var noise = new Vector3(0f, GalleryY, -1.5f);
        // Loud enough to be heard through the slab (one wall: × WallDamping).
        NoiseBus.Emit(noise, 20f, NoiseKind.Footstep, player);
        await c.Frames(2);
        c.Check("he heard the noise and goes to look", guard.Current == StateKind.Investigate, $"state {guard.Current}");

        float lookAround = guard.Archetype.LookAroundTime;
        float highest = 0f;
        double at = -1;
        for (double t = 0; t < 25.0; t += 0.05)
        {
            highest = Mathf.Max(highest, guard.GlobalPosition.Y);
            if (guard.Current == StateKind.Investigate && guard.Watch.Investigating.Wait < lookAround - 0.01f)
            {
                at = t;
                break;
            }
            await c.Wait(0.05);
        }
        float y = guard.GlobalPosition.Y;
        if (at < 0 || y < 2.5f)
        {
            var agent = guard.GetNode<NavigationAgent3D>("NavAgent");
            c.Note($"path to {agent.TargetPosition}: {string.Join(" ", agent.GetCurrentNavigationPath())}");
        }
        c.Check("he looks about within 25 s", at >= 0, at >= 0 ? $"after {at:0.0} s" : $"state {guard.Current}, at {guard.GlobalPosition}");
        c.Check("at the first look about he is up on the gallery (≥ 2.5 m)", at >= 0 && y >= 2.5f,
            $"height {y:0.00} m, {ScenarioContext.Flat(guard.GlobalPosition, noise):0.00} m in plan from the noise, highest {highest:0.00} m");
    }

    /// <summary>Noise radii of <c>hearing_is_unchanged</c>: from a creeping step to a shout.</summary>
    private static readonly float[] HearingRadii = { 1.5f, 3f, 5f, 8f, 11f, 14f };

    /// <summary>Ears of <c>hearing_is_unchanged</c>, at the height of a guard's eyes: open yard, by the walls, by the gate inside and outside.</summary>
    private static readonly Vector3[] HearingEars =
    {
        new(-12f, 1.62f, -8f), new(0f, 1.62f, 0f), new(12f, 1.62f, 6f), new(14f, 1.62f, 0f),
        new(17f, 1.62f, 0f), new(-12.5f, 1.62f, 8f), new(4.5f, 1.62f, -9f),
    };

    /// <summary>
    /// M2.9 §4.5, A7: in the yard (gate, walls), on a grid of noise origins, for
    /// every ear and radius from 1.5 to 14 m, plus one pair per origin and ear
    /// at a radius exactly equal to the distance (the edge of the strict
    /// comparison): the hearing of today, with the early exit and the probe,
    /// hears exactly what the hearing of before heard, with the same radius
    /// after the walls; the rays saved are reported. Negative: a non-strict
    /// early exit, which must differ on the edge pairs.
    /// </summary>
    private static async Task HearingIsUnchanged(ScenarioContext c)
    {
        await c.Load(GroupYardScene);
        await c.Wait(0.3);
        PhysicsDirectSpaceState3D space = c.Guard.GetWorld3D().DirectSpaceState;
        var probe = new HearingProbe();
        int pairs = 0, heard = 0, differences = 0, radiusDifferences = 0, beyond = 0, raysToday = 0, raysSaved = 0;
        string first = null;
        HearingReference.Rays = 0;
        for (float x = -14f; x <= 18f; x += 2f)
            for (float z = -9f; z <= 9f; z += 3f)
                foreach (Vector3 ears in HearingEars)
                {
                    var origin = new Vector3(x, 0f, z);
                    float distance = origin.DistanceTo(ears);
                    float edge = distance >= HearingRadii[0] && distance <= HearingRadii[^1] ? distance : -1f;
                    for (int r = 0; r <= HearingRadii.Length; r++)
                    {
                        float radius = r < HearingRadii.Length ? HearingRadii[r] : edge;
                        if (radius <= 0f) continue;
                        var noise = new NoiseEvent(origin, radius, NoiseKind.Footstep, null);
                        int raysBefore = HearingReference.Rays;
                        bool was = HearingReference.CanHear(space, noise, ears);
                        int rays = HearingReference.Rays - raysBefore;
                        bool now = ScenarioContext.Negative
                            ? HearingReference.LooseCanHear(space, noise, ears, probe)
                            : NoiseBus.CanHear(space, noise, ears, probe);
                        pairs++;
                        if (was) heard++;
                        if (distance > radius)
                        {
                            beyond++;
                            raysSaved += rays;
                        }
                        else
                        {
                            raysToday += rays;
                            if (NoiseBus.AudibleRadius(space, noise, ears, probe) != HearingReference.AudibleRadius(space, noise, ears))
                                radiusDifferences++;
                        }
                        if (was != now)
                        {
                            differences++;
                            first ??= $"origin {origin}, ears {ears}, radius {radius:0.###}, distance {distance:0.###}: before {was}, now {now}";
                        }
                    }
                }
        c.Note($"{pairs} pairs ({heard} heard before), {beyond} beyond the radius of the noise");
        c.Note($"hearing rays: {raysToday + raysSaved} before, {raysToday} now, {raysSaved} saved ({100.0 * raysSaved / System.Math.Max(1, raysToday + raysSaved):0}%)");
        c.Check("at least 1000 pairs, through the gate and the walls", pairs >= 1000, $"{pairs} pairs");
        c.Check("the same hearing as before, pair by pair (zero differences)", differences == 0, first ?? "none");
        c.Check("within the radius, the same radius after the walls", radiusDifferences == 0, $"{radiusDifferences} differ");
    }
}

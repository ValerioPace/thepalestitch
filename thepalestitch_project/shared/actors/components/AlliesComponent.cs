using System.Collections.Generic;
using Godot;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Actors;

/// <summary>
/// The actor's place in the alert network of his faction (CR-034, ORDINE M1.7
/// §4.3, Architecture §13.7). He shouts when he enters the hunt or raises the
/// alarm (S2): a <see cref="NoiseKind.Voice"/> noise of the <see cref="NoiseBus"/>,
/// from where he stands, as far as <c>ShoutRadius</c>, damped by the walls. The
/// shouts of his companions that reach his ears wait here for his next step.
/// He also shows his companions whether he is searching (investigation, search
/// or hunt: lantern up and the sign above the head), and a companion who sees
/// him so in his focal cone becomes one step more alert, at most suspicious (S3).
///
/// Determinism (G8): what comes from a companion is used in the brain's
/// <c>Perceive</c> of the next physics step, never in the step it arrives in,
/// so the order in which the actors take their step does not matter. No
/// process callback of its own: the actor calls <see cref="AfterStep"/> after
/// its brain, the brain asks for the news. No random number.
/// </summary>
public partial class AlliesComponent : Node, IActorComponent
{
    private Actor _actor;
    private Faction _joined = Faction.Unset;

    /// <summary>Shouts of companions heard, with the physics step they arrived in (consumed on a later step).</summary>
    private readonly List<(NoiseEvent Noise, ulong Frame)> _inbox = new();

    private AlertLevel _lastLevel = AlertLevel.Calm;
    private bool _wasAlarmed;

    /// <summary>What a companion can see of him: where his eyes are, whether he is searching, which episode of searching.</summary>
    private readonly record struct Bearing(Vector3 Eyes, bool Searching, int Episode);

    // Two bearings: the one of this step and the one of the step before, so
    // that a companion always reads the step before, whatever the order (G8).
    private Bearing _now;
    private Bearing _before;
    private ulong _published = ulong.MaxValue;
    private int _episode;
    private bool _wasSearching;

    /// <summary>Per companion, the episode of searching already counted (once per companion and per episode, S3).</summary>
    private readonly Dictionary<AlliesComponent, int> _counted = new();

    /// <summary>His faction, from the archetype.</summary>
    public Faction Faction => _actor.Archetype.Faction;

    /// <summary>The actor this component belongs to.</summary>
    public Actor Body => _actor;

    // ------------------------------------------------ what the scenarios and the overlay read

    /// <summary>Shouts given so far.</summary>
    public int ShoutsGiven { get; private set; }

    /// <summary>Where he stood at his last shout (valid once <see cref="ShoutsGiven"/> &gt; 0).</summary>
    public Vector3 LastShout { get; private set; }

    /// <summary>Shouts of companions heard and acted upon so far.</summary>
    public int ShoutsHeard { get; private set; }

    /// <summary>Where the last shout he acted upon came from (valid once <see cref="ShoutsHeard"/> &gt; 0).</summary>
    public Vector3 LastShoutHeard { get; private set; }

    /// <summary>Who gave the last shout he acted upon.</summary>
    public Node3D LastShoutFrom { get; private set; }

    /// <summary>Companions seen searching that raised his level, so far (once per companion and episode).</summary>
    public int CompanionsSeen { get; private set; }

    /// <summary>The last companion seen searching that raised his level.</summary>
    public Node3D LastCompanionSeen { get; private set; }

    /// <summary>He is searching now (investigation, search or hunt): what his companions can see.</summary>
    public bool Searching => _now.Searching;

    // ------------------------------------------------------------ lifecycle

    public override void _EnterTree()
    {
        if (GetParent() is not Actor { Archetype: { } archetype } actor) return;
        _actor = actor;
        _joined = archetype.Faction;
        AlertNetwork.Join(_joined, this);
    }

    public override void _ExitTree()
    {
        AlertNetwork.Leave(_joined, this);
        _joined = Faction.Unset;
        _inbox.Clear();
    }

    public void Attach(Actor actor)
    {
        _actor = actor;
        // Not searching until his first step: where his eyes are does not matter yet.
        _now = _before = new Bearing(Vector3.Zero, false, 0);
    }

    private static ulong Step => Engine.GetPhysicsFrames();

    // ------------------------------------------------------------ shouting

    /// <summary>
    /// Called by the actor after its brain and its movement, once per physics
    /// step: a shout when the level has just entered the hunt or the alarm has
    /// just been raised (<see cref="GroupRules.Shouts"/>).
    /// </summary>
    public void AfterStep()
    {
        Publish();
        AlertLevel level = _actor.Awareness.Level;
        bool alarmed = _actor.Brain.Alarmed;
        if (GroupRules.Shouts(_lastLevel, level, _wasAlarmed, alarmed)) Shout();
        _lastLevel = level;
        _wasAlarmed = alarmed;
    }

    /// <summary>The bearing of this step; the one of the step before is kept for the companions who take their step after him.</summary>
    private void Publish()
    {
        ulong now = Step;
        bool searching = _actor.Brain.CurrentKind is StateKind.Investigate or StateKind.Search or StateKind.Hunt;
        if (searching && !_wasSearching) _episode++;
        _wasSearching = searching;
        if (_published != now) _before = _now;
        _now = new Bearing(_actor.Perception.Eyes, searching, _episode);
        _published = now;
    }

    /// <summary>His bearing at the end of the step before <paramref name="now"/>, whoever asks and whenever in the step.</summary>
    private Bearing SeenAt(ulong now) => _published == now ? _before : _now;

    private void Shout()
    {
        Vector3 where = _actor.GlobalPosition;
        ShoutsGiven++;
        LastShout = where;
        // His own ears skip it (PerceptionComponent: the source is himself).
        NoiseBus.Emit(where, _actor.Archetype.ShoutRadius, NoiseKind.Voice, _actor);
    }

    // ------------------------------------------------------------ hearing companions

    /// <summary>A companion's shout came to the bus in this step: kept for the next one (G8).</summary>
    internal void Receive(in NoiseEvent shout) => _inbox.Add((shout, Step));

    /// <summary>
    /// The nearest shout of a companion that reached him before this step and
    /// that his ears can hear from where he stands now (walls damp it as any
    /// noise); false when there is none. Every shout older than this step is
    /// consumed, heard or not.
    /// </summary>
    public bool TakeShout(out NoiseEvent heard)
    {
        heard = default;
        if (_inbox.Count == 0) return false;
        ulong now = Step;
        Vector3 ears = _actor.Perception.Eyes;
        float best = float.MaxValue;
        int kept = 0;
        for (int i = 0; i < _inbox.Count; i++)
        {
            var (noise, frame) = _inbox[i];
            if (frame >= now)
            {
                _inbox[kept++] = _inbox[i];
                continue;
            }
            float distance = noise.Origin.DistanceTo(ears);
            if (distance < best && NoiseBus.CanHear(_actor.Perception.Space, noise, ears, _actor.Perception.Ears))
            {
                best = distance;
                heard = noise;
            }
        }
        _inbox.RemoveRange(kept, _inbox.Count - kept);
        if (best == float.MaxValue) return false;
        ShoutsHeard++;
        LastShoutHeard = heard.Origin;
        LastShoutFrom = heard.Source;
        return true;
    }

    /// <summary>
    /// Whether a companion who shares the work (<c>CoversTheWay</c>) stands nearer to <paramref name="where"/>
    /// than he does. Asked while a noise is being heard: nobody moves meanwhile, so the order does not matter (G8).
    /// </summary>
    public bool CompanionNearer(Vector3 where)
    {
        float mine = _actor.GlobalPosition.DistanceSquaredTo(where);
        foreach (AlliesComponent other in AlertNetwork.Of(_joined))
            if (other != this && other._actor is { Archetype.CoversTheWay: true } companion && companion.GlobalPosition.DistanceSquaredTo(where) < mine) return true;
        return false;
    }

    // ------------------------------------------------------------ seeing companions

    /// <summary>
    /// The companions he sees searching, in his focal cone with a free line of
    /// sight, as they were at the end of the step before (G8): how many raise
    /// his level now, each once per episode of searching (S3). Nothing to look
    /// for, and no ray, once he is suspicious or more: the sight cannot raise
    /// him further. One ray per companion searching in the cone and not yet
    /// counted, with the reusable query of the senses.
    /// </summary>
    public int SpotSearchingCompanions()
    {
        if (_actor.Awareness.Level >= GroupRules.SightCeiling) return 0;
        ulong now = Step;
        int seen = 0;
        foreach (AlliesComponent other in AlertNetwork.Of(_joined))
        {
            if (other == this || other._actor == null) continue;
            Bearing bearing = other.SeenAt(now);
            if (!bearing.Searching) continue;
            if (_counted.TryGetValue(other, out int episode) && episode == bearing.Episode) continue;
            if (!_actor.Perception.SeesInFocus(bearing.Eyes)) continue;
            _counted[other] = bearing.Episode;
            seen++;
            CompanionsSeen++;
            LastCompanionSeen = other._actor;
        }
        return seen;
    }
}

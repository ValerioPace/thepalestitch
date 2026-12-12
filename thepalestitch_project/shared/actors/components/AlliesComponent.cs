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

    public void Attach(Actor actor) => _actor = actor;

    private static ulong Step => Engine.GetPhysicsFrames();

    // ------------------------------------------------------------ shouting

    /// <summary>
    /// Called by the actor after its brain and its movement, once per physics
    /// step: a shout when the level has just entered the hunt or the alarm has
    /// just been raised (<see cref="GroupRules.Shouts"/>).
    /// </summary>
    public void AfterStep()
    {
        AlertLevel level = _actor.Awareness.Level;
        bool alarmed = _actor.Brain.Alarmed;
        if (GroupRules.Shouts(_lastLevel, level, _wasAlarmed, alarmed)) Shout();
        _lastLevel = level;
        _wasAlarmed = alarmed;
    }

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
        PhysicsDirectSpaceState3D space = null;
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
            space ??= _actor.GetWorld3D().DirectSpaceState;
            float distance = noise.Origin.DistanceTo(ears);
            if (distance < best && NoiseBus.CanHear(space, noise, ears))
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
}

using System.Collections.Generic;
using Godot;

namespace ThePaleStitch.Actors;

/// <summary>
/// The register of the companions, one list per <see cref="Faction"/> (CR-034,
/// Architecture §13.7). Each <see cref="AlliesComponent"/> joins in
/// <c>_EnterTree</c> and leaves in <c>_ExitTree</c>, so the register never
/// outlives the scene. It holds no position of the intruder and draws no
/// random number: everything that passes between companions goes through the
/// senses (a shout is a noise of the <c>NoiseBus</c>, a companion searching is
/// something seen), and is used one physics step later (G8).
/// </summary>
public static class AlertNetwork
{
    private static readonly Dictionary<Faction, List<AlliesComponent>> Members = new();
    private static readonly List<AlliesComponent> None = new();

    /// <summary>The members of <paramref name="faction"/>, in the order they entered the tree (read only, never modify).</summary>
    public static List<AlliesComponent> Of(Faction faction) =>
        Members.TryGetValue(faction, out List<AlliesComponent> list) ? list : None;

    /// <summary>How many actors of <paramref name="faction"/> are in the scene.</summary>
    public static int Count(Faction faction) => Of(faction).Count;

    internal static void Join(Faction faction, AlliesComponent member)
    {
        if (!Members.TryGetValue(faction, out List<AlliesComponent> list))
        {
            list = new List<AlliesComponent>();
            Members[faction] = list;
        }
        if (!list.Contains(member)) list.Add(member);
    }

    internal static void Leave(Faction faction, AlliesComponent member)
    {
        if (Members.TryGetValue(faction, out List<AlliesComponent> list)) list.Remove(member);
    }

    /// <summary>
    /// <paramref name="source"/> is another actor of the same faction as
    /// <paramref name="actor"/>: whose footsteps are ignored and whose shouts are
    /// calls. A faction not set is nobody's companion.
    /// </summary>
    public static bool AreCompanions(Actor actor, Node source) =>
        source is Actor other && other != actor
        && actor.Archetype != null && other.Archetype != null
        && actor.Archetype.Faction != Faction.Unset
        && other.Archetype.Faction == actor.Archetype.Faction;
}

using System;
using System.Numerics;

namespace ThePaleStitch.Rules;

/// <summary>
/// Pure geometry and counting of the reconnaissance of a guard (CR-026, D-08,
/// D-22; Technical Guide §22.6): which hiding places he checks, in what order,
/// and how many. Points are on the ground plane (<see cref="Vector2"/> X, Z).
/// No Godot types, no state, no allocation: the callers own the buffers,
/// allocated once when the brain is set up. Covered by unit tests.
/// </summary>
public static class ReconRules
{
    /// <summary>
    /// A place <paramref name="dy"/> metres above (negative: below) is on the same
    /// storey: <c>|dy| ≤ tolerance</c>, edges included (ORDINE M2.9, S2). The
    /// distances of arrivals and searches are on the ground plane; this is the
    /// height that goes with them, so that a guard below a gallery does not
    /// "arrive" at a hiding place over his head.
    /// </summary>
    public static bool SameStorey(float dy, float tolerance) => MathF.Abs(dy) <= tolerance;

    /// <summary>
    /// A count of the archetype scaled by a difficulty factor, rounded half up:
    /// <c>floor(count × scale + 0.5)</c>, never below 0 (ORDINE M1.6 §4.3, §4.5).
    /// </summary>
    public static int ScaleCount(int count, float scale) =>
        Math.Max(0, (int)MathF.Floor(count * scale + 0.5f));

    /// <summary>
    /// Writes into <paramref name="into"/> the indices of the <paramref name="places"/>
    /// within <paramref name="radius"/> of <paramref name="around"/> (inclusive),
    /// nearest first; equal distances keep the order of the places. Returns how many.
    /// <paramref name="into"/> must be at least as long as <paramref name="places"/>.
    /// </summary>
    public static int NearestWithin(ReadOnlySpan<Vector2> places, Vector2 around, float radius, Span<int> into)
    {
        float r2 = radius * radius;
        int count = 0;
        for (int i = 0; i < places.Length; i++)
        {
            float d2 = Vector2.DistanceSquared(places[i], around);
            if (!(d2 <= r2)) continue;
            // Insertion, stable: a later place goes after every one at the same distance.
            int at = count;
            while (at > 0 && Vector2.DistanceSquared(places[into[at - 1]], around) > d2)
            {
                into[at] = into[at - 1];
                at--;
            }
            into[at] = i;
            count++;
        }
        return count;
    }

    /// <summary>Index of the point nearest to <paramref name="from"/> (the first one on a tie); −1 when there is none.</summary>
    public static int Nearest(ReadOnlySpan<Vector2> points, Vector2 from)
    {
        int best = -1;
        float bestD2 = float.PositiveInfinity;
        for (int i = 0; i < points.Length; i++)
        {
            float d2 = Vector2.DistanceSquared(points[i], from);
            if (d2 < bestD2)
            {
                bestD2 = d2;
                best = i;
            }
        }
        return best;
    }

    /// <summary>
    /// Extra stops at a point of the round when suspicious: <paramref name="perPoint"/>
    /// (<c>ExtraStopsPerPoint</c>), but no more than the <paramref name="candidates"/>
    /// within the radius. Zero stops per point means no stops at all.
    /// </summary>
    public static int ExtraStops(int perPoint, int candidates) =>
        Math.Max(0, Math.Min(perPoint, candidates));

    /// <summary>
    /// The <paramref name="k"/>-th stop of a visit (0 = first) among <paramref name="candidates"/>
    /// sorted nearest first, when the visit begins at <paramref name="start"/>: the stops
    /// rotate, so each visit begins with the hiding places left out by the previous one.
    /// </summary>
    public static int RotatedStop(int start, int k, int candidates) =>
        candidates <= 0 ? -1 : (start + k) % candidates;

    /// <summary>Where the next visit begins once <paramref name="done"/> stops of this one are swept.</summary>
    public static int NextStart(int start, int done, int candidates) =>
        candidates <= 0 ? 0 : (start + done) % candidates;

    /// <summary>
    /// The cycle of the hunt (CR-026): every place once, beginning with the one
    /// nearest to <paramref name="from"/>, then always the nearest not yet in the
    /// cycle (ties: the first in order). Writes the indices into <paramref name="order"/>
    /// using <paramref name="used"/> as scratch; both at least as long as
    /// <paramref name="places"/>. Returns how many (all of them).
    /// </summary>
    public static int HuntCycle(ReadOnlySpan<Vector2> places, Vector2 from, Span<int> order, Span<bool> used)
    {
        int n = places.Length;
        for (int i = 0; i < n; i++) used[i] = false;
        Vector2 at = from;
        for (int k = 0; k < n; k++)
        {
            int best = -1;
            float bestD2 = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                if (used[i]) continue;
                float d2 = Vector2.DistanceSquared(places[i], at);
                if (d2 < bestD2 || best < 0)
                {
                    bestD2 = d2;
                    best = i;
                }
            }
            used[best] = true;
            order[k] = best;
            at = places[best];
        }
        return n;
    }

    /// <summary>
    /// The cycle of the hunt with ties broken by chance (M2.5, revision 3, only
    /// where the instance asks for it): as <see cref="HuntCycle"/>, but at each
    /// step every place not yet in the cycle whose distance is within
    /// <paramref name="tie"/> metres of the nearest is a candidate, and
    /// <paramref name="random"/> picks one of them, in their order. With
    /// <paramref name="tie"/> 0 only equal distances tie. One draw per step;
    /// no allocation.
    /// </summary>
    public static int HuntCycle(ReadOnlySpan<Vector2> places, Vector2 from, Span<int> order, Span<bool> used, float tie, Random random)
    {
        int n = places.Length;
        for (int i = 0; i < n; i++) used[i] = false;
        Vector2 at = from;
        for (int k = 0; k < n; k++)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
                if (!used[i]) best = MathF.Min(best, Vector2.Distance(places[i], at));
            float within = best + MathF.Max(0f, tie);
            int count = 0;
            for (int i = 0; i < n; i++)
                if (!used[i] && Vector2.Distance(places[i], at) <= within) count++;
            int pick = random.Next(count);
            int chosen = -1;
            for (int i = 0; i < n && chosen < 0; i++)
                if (!used[i] && Vector2.Distance(places[i], at) <= within && pick-- == 0) chosen = i;
            used[chosen] = true;
            order[k] = chosen;
            at = places[chosen];
        }
        return n;
    }

    /// <summary>
    /// The cycle of a search that has an order (M2.24, D-64: first where the dead man is, then
    /// room by room): the places as they are listed. Two neighbours in the list
    /// closer than <paramref name="tie"/> metres are the same corner of the house:
    /// <paramref name="random"/> tells which of the two comes first, never the first place of all.
    /// No allocation.
    /// </summary>
    public static int ListedCycle(ReadOnlySpan<Vector2> places, Span<int> order, float tie, Random random)
    {
        int n = places.Length;
        for (int i = 0; i < n; i++) order[i] = i;
        for (int i = 1; i + 1 < n; i++)
        {
            if (Vector2.Distance(places[i], places[i + 1]) > tie || random.Next(2) == 0) continue;
            (order[i], order[i + 1]) = (order[i + 1], order[i]);
            i++;
        }
        return n;
    }
}

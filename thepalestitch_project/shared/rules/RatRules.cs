using System;
using System.Numerics;

namespace ThePaleStitch.Rules;

/// <summary>
/// What a rat notices and when it loses who it is after (M2.16, revision 4 §3).
/// Seen from above, like <see cref="MeleeRules"/>. The numbers are in the
/// <c>.tres</c> of the rats. No Godot types, no state; covered by unit tests.
/// </summary>
public static class RatRules
{
    /// <summary>
    /// Whether it notices somebody nothing hides: at a touch always; farther, only ahead of it,
    /// within <paramref name="seeMetres"/>, and only if he stands in the light.
    /// </summary>
    public static bool Notices(Vector2 facing, Vector2 to, bool lit, float touchMetres, float seeMetres, float halfDegrees)
    {
        float far = to.Length();
        if (far <= touchMetres) return true;
        return lit && far <= seeMetres && MeleeRules.Degrees(facing, to) <= halfDegrees;
    }

    /// <summary>Whether it hears a noise that carries <paramref name="audible"/> metres its way, with ears <paramref name="scale"/> times a man's; 0 = deaf.</summary>
    public static bool Hears(float metres, float audible, float scale) => scale > 0f && metres <= audible * scale;

    /// <summary>
    /// Whether the scent is lost: he has put <paramref name="cornersNeeded"/> corners between them and
    /// nobody has seen or heard him for <paramref name="silenceNeeded"/> seconds.
    /// </summary>
    public static bool Lost(int corners, float silence, int cornersNeeded, float silenceNeeded) =>
        corners >= cornersNeeded && silence >= silenceNeeded;

    /// <summary>
    /// Counts the corners of a trail, step by step: true if the way from the last crumb turns more than
    /// <paramref name="degrees"/> from the way held, which then becomes the new one.
    /// </summary>
    public static bool Turns(ref Vector2 held, Vector2 step, float degrees)
    {
        if (step.LengthSquared() < 1e-6f) return false;
        if (held.LengthSquared() < 1e-6f)
        {
            held = step;
            return false;
        }
        if (MeleeRules.Degrees(held, step) <= degrees) return false;
        held = step;
        return true;
    }

    /// <summary>The share of his pace left to whoever has so many rats upon him.</summary>
    public static float Pace(int upon, int swarm, float swarmPace) => swarm > 0 && upon >= swarm ? swarmPace : 1f;
}

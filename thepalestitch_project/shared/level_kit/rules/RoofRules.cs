using System;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Pure rules of the roofs (M2.7, CR-050): the drift of a <c>SlipEdge</c> and
/// the hold of a <c>BreakablePlank</c>. No Godot types, so the unit tests
/// compile it in. The speed of the drift and the clock of the plank
/// are summed in the physics step by their component, the step's time added
/// before the rule is asked (G8).
/// </summary>
public static class RoofRules
{
    /// <summary>
    /// Pull of the tiles, m/s², at <paramref name="depth"/> metres from the
    /// inner side of a band <paramref name="width"/> metres wide (M2.14, step 1c:
    /// a roof is steeper the nearer the edge): linear from
    /// <paramref name="inner"/> to <paramref name="outer"/>, held outside the
    /// band. A band of no width pulls as its edge.
    /// </summary>
    public static float SlipAcceleration(float depth, float width, float inner, float outer)
    {
        float share = width > 0f ? Math.Clamp(depth / width, 0f, 1f) : 1f;
        return inner + (outer - inner) * share;
    }

    /// <summary>
    /// Speed of the drift after a step: it gathers <paramref name="acceleration"/>
    /// over <paramref name="dt"/> seconds, never past <paramref name="maxSpeed"/>
    /// (a negative top speed counts as 0) and never backwards.
    /// </summary>
    public static float SlipSpeed(float speed, float acceleration, float maxSpeed, float dt) =>
        Math.Clamp(speed + Math.Max(0f, acceleration) * dt, 0f, Math.Max(0f, maxSpeed));

    /// <summary>True if a plank with this hold ever gives: a negative <paramref name="holdSeconds"/> is a sound plank.</summary>
    public static bool CanBreak(float holdSeconds) => holdSeconds >= 0f;

    /// <summary>
    /// True when a plank gives: it can break, it has been touched, and
    /// <paramref name="sinceContact"/> (seconds since the first contact,
    /// including the step being run) has reached <paramref name="holdSeconds"/>.
    /// With a hold of 0 (a rotten plank) it gives in the first physics step after the contact.
    /// </summary>
    public static bool Breaks(float holdSeconds, bool touched, double sinceContact) =>
        CanBreak(holdSeconds) && touched && sinceContact >= holdSeconds;
}

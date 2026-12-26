using System;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Pure rules of the roofs (M2.7, CR-050): the drift of a <c>SlipEdge</c> and
/// the hold of a <c>BreakablePlank</c>. No Godot types, so the unit tests
/// compile it in. Both clocks are summed in the physics step by their
/// component, the step's time added before the rule is asked (G8).
/// </summary>
public static class RoofRules
{
    /// <summary>
    /// Speed of the drift, m/s, after <paramref name="seconds"/> on the tiles:
    /// it grows linearly from 0 to <paramref name="maxSpeed"/> over
    /// <paramref name="rampSeconds"/>, then holds. A ramp of 0 or less gives the
    /// full speed at once; a negative top speed counts as 0, as does a negative time.
    /// </summary>
    public static float SlipSpeed(double seconds, float maxSpeed, float rampSeconds)
    {
        float top = Math.Max(0f, maxSpeed);
        if (rampSeconds <= 0f) return top;
        double t = Math.Clamp(seconds, 0.0, rampSeconds);
        return (float)(top * t / rampSeconds);
    }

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

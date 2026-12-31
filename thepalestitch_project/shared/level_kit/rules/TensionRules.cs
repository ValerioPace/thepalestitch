using System;

namespace ThePaleStitch.LevelKit;

/// <summary>What came of letting go of the rope.</summary>
public enum PullEnd
{
    /// <summary>Too short: the rope has not run.</summary>
    Nothing,
    /// <summary>A length of rope has run out.</summary>
    Eased,
}

/// <summary>
/// Pure rules of the taut rope that holds a dam (M2.19, CR-065, D-62; ORDINE
/// M2.19 §4). While it runs the strain on the boards grows by a second every
/// second; let go, it goes down. Past the limit the rope is lost, as if cut. So
/// a pull too long loses it, and so does one begun while the boards still
/// groan. No Godot types; the numbers are in <c>shared/level_kit/dam/tension.tres</c>.
/// </summary>
public static class TensionRules
{
    /// <summary>Strain after a step, seconds of rope: up while held, down while not.</summary>
    public static float Strain(float strain, bool held, float easeRate, float dt) =>
        held ? strain + dt : MathF.Max(0f, strain - easeRate * dt);

    /// <summary>Whether the rope is lost.</summary>
    public static bool Lost(float strain, float limit) => strain > limit;

    /// <summary>Whether the boards still groan: a new pull would start with that much strain.</summary>
    public static bool Groans(float strain) => strain > 0f;

    /// <summary>What a pull of <paramref name="held"/> seconds is worth once let go.</summary>
    public static PullEnd LetGo(float held, float pullSeconds) => held >= pullSeconds ? PullEnd.Eased : PullEnd.Nothing;

    /// <summary>Share of the present pull that has run, 0..1.</summary>
    public static float Share(float held, float pullSeconds) => pullSeconds > 0f ? Math.Clamp(held / pullSeconds, 0f, 1f) : 1f;
}

/// <summary>
/// What the water does when the rope no longer holds the dam (ORDINE M2.19
/// §2): it depends on how much of it has been let out first.
/// </summary>
public static class DamRules
{
    /// <summary>
    /// Health lost. With no drain open the water kills however the rope went;
    /// with all of them open, only who lost the rope is hurt; in between, he is
    /// hurt, less if he is holding on when the rope was eased.
    /// </summary>
    public static float Damage(int open, int drains, bool cut, bool holdsOn,
        float lethal, float partEased, float partEasedHeld, float partCut, float allCut)
    {
        if (open <= 0) return lethal;
        if (open >= drains) return cut ? allCut : 0f;
        return cut ? partCut : holdsOn ? partEasedHeld : partEased;
    }

    /// <summary>Share of the water still behind the boards for so many open drains.</summary>
    public static float Level(int open, int drains, float dry) =>
        drains <= 0 ? 1f : 1f - (1f - dry) * Math.Clamp((float)open / drains, 0f, 1f);
}

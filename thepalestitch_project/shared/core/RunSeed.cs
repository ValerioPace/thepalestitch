using Godot;

namespace ThePaleStitch.Core;

/// <summary>
/// The seed of the current attempt at a level (decision D-10): a new one at
/// every attempt, printed to the output and shown in the F3 overlay, so any
/// game can be replayed exactly by forcing the same seed.
/// </summary>
public static class RunSeed
{
    /// <summary>When set, every attempt uses this seed instead of a new one (tests, bug reports).</summary>
    public static int? Forced { get; set; }

    /// <summary>Seed of the attempt in progress.</summary>
    public static int Current { get; private set; }

    /// <summary>Starts an attempt: picks the seed and logs it. Call it from the level's _EnterTree.</summary>
    public static int Begin()
    {
        Current = Forced ?? (int)(GD.Randi() & 0x7fffffff);
        GD.Print($"[run] seed {Current}");
        return Current;
    }

    /// <summary>A generator for one actor, stable for a given seed and actor name.</summary>
    public static System.Random For(string actor)
    {
        int hash = 17;
        foreach (char ch in actor) hash = unchecked(hash * 31 + ch);
        return new System.Random(unchecked(Current ^ hash));
    }
}

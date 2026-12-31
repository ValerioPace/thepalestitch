using System;
using System.Collections.Generic;

namespace ThePaleStitch.Core;

/// <summary>
/// The hints already given in this game (M2.23, D-56): a hint teaches once, then
/// it is only noise, at every toll of the bell and at every new attempt. It
/// outlives the scenes; a new game forgets it, and so does closing the program.
/// Translation keys only (ADR-022). Pure C#: the tests compile it in.
/// </summary>
public static class HintMemory
{
    /// <summary>What the keys of the hints begin with; everything else (a shout, a page, a refusal) may be said again.</summary>
    public const string Prefix = "HINT_";

    private static readonly HashSet<string> Given = new();

    /// <summary>Whether to show this line: always, unless it is a hint already given. Asking gives it.</summary>
    public static bool Tell(string key) =>
        string.IsNullOrEmpty(key) || !key.StartsWith(Prefix, StringComparison.Ordinal) || Given.Add(key);

    /// <summary>A new game: every hint may be given again.</summary>
    public static void Clear() => Given.Clear();
}

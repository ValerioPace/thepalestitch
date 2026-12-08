using System;
using System.Globalization;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.Dev;

/// <summary>
/// Development access to the difficulty and the progression (D-22) for the
/// F3 panel and the scenarios. The profiles are the three files of
/// <c>shared/core/difficulty/</c>; the game itself only ever loads
/// <see cref="DifficultyDef.NormalPath"/> until the menu of NTH-003 exists.
/// A change takes effect from the next attempt (the actors resolve it once).
/// </summary>
public static class DevDifficulty
{
    /// <summary>Folder of the difficulty profiles.</summary>
    public const string Folder = "res://shared/core/difficulty";

    /// <summary>The grades, easiest first; the file of each is <c>difficulty_&lt;name&gt;.tres</c>.</summary>
    public static readonly string[] Names = { "novice", "normal", "hard" };

    /// <summary>The grade the game runs at, and the one every scenario leaves behind.</summary>
    public const string Normal = "normal";

    /// <summary>Progressions the F3 panel cycles through: prologue, middle, end of the game.</summary>
    public static readonly float[] Steps = { 0f, 0.5f, 1f };

    public static string PathOf(string name) => $"{Folder}/difficulty_{name}.tres";

    public static bool IsKnown(string name) => Array.IndexOf(Names, name) >= 0;

    public static DifficultyDef Load(string name) => GD.Load<DifficultyDef>(PathOf(name));

    /// <summary>Name of the active grade ("normal"), or the file name of an unknown profile.</summary>
    public static string Active
    {
        get
        {
            string path = GameState.Instance?.Difficulty?.ResourcePath ?? "";
            foreach (string name in Names)
                if (path == PathOf(name)) return name;
            return path.GetFile();
        }
    }

    /// <summary>The active progression, 0..1.</summary>
    public static float Progression => GameState.Instance?.Progression ?? 0f;

    /// <summary>Selects grade and progression, effective from the next attempt.</summary>
    public static void Set(string name, float progression)
    {
        GameState.Instance.SetDifficulty(Load(name));
        GameState.Instance.SetProgression(progression);
    }

    /// <summary>Back to the game's default: normal, prologue.</summary>
    public static void Reset() => Set(Normal, 0f);

    /// <summary>"normal, 0", "hard, 1": how the scenarios and the panel name a configuration.</summary>
    public static string Describe(string name, float progression) =>
        $"{name}, {progression.ToString("0.##", CultureInfo.InvariantCulture)}";
}

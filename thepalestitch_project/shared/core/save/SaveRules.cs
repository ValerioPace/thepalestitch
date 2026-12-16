using System;
using System.Text.Json;

namespace ThePaleStitch.Core;

/// <summary>
/// Pure rules of the save file (D-46): writing a <see cref="SaveGame"/> as JSON
/// and reading it back tolerantly. A missing, truncated, foreign or stale file
/// is "no save", never an exception. No Godot types, so the tests compile it in.
/// </summary>
public static class SaveRules
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Serializes <paramref name="save"/> as JSON (invariant culture, SavedAt in UTC).</summary>
    public static string Write(SaveGame save) =>
        JsonSerializer.Serialize(save with { SavedAt = save.SavedAt.ToUniversalTime() }, Options);

    /// <summary>
    /// Reads a save from <paramref name="json"/>. Returns false, with a null
    /// <paramref name="save"/>, for null or empty text, unreadable or truncated
    /// JSON, another <see cref="SaveGame.Version"/>, empty required fields, a
    /// negative order, or when <paramref name="isKnown"/> (the caller's check of
    /// the profile ids and of the difficulty path) rejects it. Never throws.
    /// </summary>
    public static bool TryRead(string json, Func<SaveGame, bool> isKnown, out SaveGame save)
    {
        save = null;
        if (string.IsNullOrWhiteSpace(json))
            return false;
        try
        {
            SaveGame read = JsonSerializer.Deserialize<SaveGame>(json);
            if (read == null || !IsValid(read))
                return false;
            if (isKnown != null && !isKnown(read))
                return false;
            save = read;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>True if the version matches and every required field is filled and sane.</summary>
    public static bool IsValid(SaveGame save) =>
        save != null
        && save.Version == SaveGame.CurrentVersion
        && save.Order >= 0
        && !string.IsNullOrEmpty(save.ScenePath)
        && !string.IsNullOrEmpty(save.SectionId)
        && !string.IsNullOrEmpty(save.TradeId)
        && !string.IsNullOrEmpty(save.CostumeId)
        && !string.IsNullOrEmpty(save.DyeId)
        && !string.IsNullOrEmpty(save.VisageId)
        && !string.IsNullOrEmpty(save.DifficultyPath)
        && float.IsFinite(save.Progression);

    /// <summary>The section start described by <paramref name="save"/>.</summary>
    public static SectionStart ToSectionStart(SaveGame save) =>
        new(save.ScenePath, save.SectionId, save.Order);
}

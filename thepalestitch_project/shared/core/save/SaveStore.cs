using System;
using System.IO;
using System.Linq;
using System.Text;
using Godot;
using ThePaleStitch.Character;

namespace ThePaleStitch.Core;

/// <summary>
/// The save on disk (D-46): one slot, written when the player reaches a
/// <b>new</b> section start (<see cref="Checkpoints.Reached"/>), read by the
/// menu's "Resume", deleted when the level it belongs to is finished (S2).
/// No free saving (D-12), no writing per tick, no write on a restart from the
/// same section: <see cref="Checkpoints"/> raises the event only for a new start.
///
/// Not an autoload: <see cref="GameState"/> attaches it once, in its
/// <c>_EnterTree</c>. The record written holds plain values only (ADR-022).
/// The writing is atomic: a temporary file in the same folder, then a rename
/// over the slot. Any I/O problem is printed and swallowed; a missing,
/// unreadable, stale or foreign file reads as "no save", without a line of
/// error or warning in the log (the verify fails on those).
///
/// The scenario bench points <see cref="Folder"/> elsewhere and turns
/// <see cref="WritingEnabled"/> off, so it never touches the player's save.
/// </summary>
public static class SaveStore
{
    /// <summary>The folder of the player's save.</summary>
    public const string DefaultFolder = "user://saves/";

    /// <summary>The name of the only slot.</summary>
    public const string SlotFile = "slot1.json";

    /// <summary>Suffix of the temporary file written before the rename.</summary>
    public const string TempSuffix = ".tmp";

    /// <summary>Folder of the slot (<c>user://</c> path). The scenario runner sets its own.</summary>
    public static string Folder { get; set; } = DefaultFolder;

    /// <summary>
    /// When false the store neither writes nor deletes anything (reading still
    /// works). The scenario runner turns it off before every scenario.
    /// </summary>
    public static bool WritingEnabled { get; set; } = true;

    /// <summary>The <c>user://</c> path of the slot in <see cref="Folder"/>.</summary>
    public static string SlotPath => Folder.PathJoin(SlotFile);

    /// <summary>Files written since the program started (for the scenarios: a restart must not add one).</summary>
    public static int Writes { get; private set; }

    private static bool _attached;

    /// <summary>Listens to <see cref="Checkpoints.Reached"/>; calling it again does nothing.</summary>
    public static void Attach()
    {
        if (_attached) return;
        Checkpoints.Reached += OnReached;
        _attached = true;
    }

    /// <summary>Stops listening to <see cref="Checkpoints.Reached"/>.</summary>
    public static void Detach()
    {
        if (!_attached) return;
        Checkpoints.Reached -= OnReached;
        _attached = false;
    }

    /// <summary>A new section start: the game state at that moment goes to the slot.</summary>
    private static void OnReached(SectionStart start)
    {
        if (!WritingEnabled || GameState.Instance is not { } state) return;
        Write(Build(start, state));
    }

    /// <summary>The save of <paramref name="state"/> at <paramref name="start"/>: profile, difficulty, progression. No seed (D-10).</summary>
    public static SaveGame Build(SectionStart start, GameState state)
    {
        CharacterProfile profile = state.Profile;
        return new SaveGame
        {
            GameVersion = ProjectSettings.GetSetting("application/config/version", "").AsString(),
            SavedAt = DateTime.UtcNow,
            ScenePath = start.ScenePath,
            SectionId = start.SectionId,
            Order = start.Order,
            TradeId = profile.TradeId ?? "",
            CostumeId = profile.CostumeId ?? "",
            DyeId = profile.DyeId ?? "",
            VisageId = profile.VisageId ?? "",
            Alias = profile.Alias ?? "",
            DifficultyPath = state.Difficulty?.ResourcePath ?? "",
            Progression = state.Progression,
        };
    }

    /// <summary>
    /// Writes <paramref name="save"/> to the slot atomically (temporary file,
    /// then rename). True if written; false if writing is off or the disk said no.
    /// </summary>
    public static bool Write(SaveGame save)
    {
        if (!WritingEnabled || save == null) return false;
        try
        {
            string folder = ProjectSettings.GlobalizePath(Folder);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, SlotFile);
            string temp = path + TempSuffix;
            File.WriteAllText(temp, SaveRules.Write(save), new UTF8Encoding(false));
            File.Move(temp, path, overwrite: true);
            Writes++;
            return true;
        }
        catch (Exception e)
        {
            GD.Print($"SaveStore: the save could not be written to {SlotPath} ({e.GetType().Name}: {e.Message}).");
            return false;
        }
    }

    /// <summary>
    /// Reads the slot. False, with a null <paramref name="save"/>, when there is
    /// no file or it is unreadable, of another version, or names a profile, a
    /// difficulty or a scene this build does not have. Never throws, logs nothing.
    /// </summary>
    public static bool TryLoad(out SaveGame save)
    {
        save = null;
        string json;
        try
        {
            string path = ProjectSettings.GlobalizePath(SlotPath);
            if (!File.Exists(path)) return false;
            json = File.ReadAllText(path);
        }
        catch (Exception)
        {
            return false;
        }
        return SaveRules.TryRead(json, IsKnown, out save);
    }

    /// <summary>
    /// True if every id of the profile exists in the catalogue (the dye in its
    /// costume), the difficulty is a <see cref="DifficultyDef"/> file of the
    /// difficulty folder and the scene exists. The catalogue's lookups fall back to the first entry, so
    /// the ids are checked explicitly.
    /// </summary>
    public static bool IsKnown(SaveGame save)
    {
        if (save == null) return false;
        if (!CharacterCatalog.Trades.Any(t => t.Id == save.TradeId)) return false;
        if (CharacterCatalog.Costumes.FirstOrDefault(c => c.Id == save.CostumeId) is not { } costume) return false;
        if (!costume.Dyes.Any(d => d.Id == save.DyeId)) return false;
        if (!CharacterCatalog.Visages.Any(v => v.Id == save.VisageId)) return false;
        if (!IsResourceFile(save.ScenePath, ".tscn")) return false;
        if (!IsResourceFile(save.DifficultyPath, ".tres")) return false;
        if (save.DifficultyPath.GetBaseDir() != DifficultyDef.NormalPath.GetBaseDir()) return false;
        return ResourceLoader.Load(save.DifficultyPath) is DifficultyDef;
    }

    /// <summary>A <c>res://</c> path with this extension that the loader can find.</summary>
    private static bool IsResourceFile(string path, string extension) =>
        !string.IsNullOrEmpty(path)
        && path.StartsWith("res://", StringComparison.Ordinal)
        && path.EndsWith(extension, StringComparison.Ordinal)
        && ResourceLoader.Exists(path);

    /// <summary>
    /// The level of <paramref name="scenePath"/> is finished (S2): its save is
    /// deleted. A save of another scene, or an unreadable file, is left alone.
    /// </summary>
    public static void LevelFinished(string scenePath)
    {
        if (!WritingEnabled || string.IsNullOrEmpty(scenePath)) return;
        string json;
        try
        {
            string path = ProjectSettings.GlobalizePath(SlotPath);
            if (!File.Exists(path)) return;
            json = File.ReadAllText(path);
        }
        catch (Exception)
        {
            return;
        }
        if (SaveRules.TryRead(json, null, out SaveGame save) && save.ScenePath == scenePath)
            Delete();
    }

    /// <summary>Deletes the slot (and a temporary file left by a crash), if writing is on.</summary>
    public static void Delete()
    {
        if (!WritingEnabled) return;
        try
        {
            string path = ProjectSettings.GlobalizePath(SlotPath);
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + TempSuffix)) File.Delete(path + TempSuffix);
        }
        catch (Exception e)
        {
            GD.Print($"SaveStore: the save {SlotPath} could not be deleted ({e.GetType().Name}: {e.Message}).");
        }
    }
}

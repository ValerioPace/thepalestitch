using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the save on disk (M2.12, CR-006 second part, D-12, D-46): the
/// slot written at a new checkpoint and never at a restart, "Resume" from the
/// menu at the house and at the trap, the invalid files ignored, the save
/// deleted at the end of the prologue, and the player's own save never touched
/// by the bench. Every scenario that turns the writing on works only in the
/// scenarios' folder (<see cref="ScenarioRunner.SaveFolder"/>), turns it off
/// again and leaves that folder empty.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Seconds the lock may take at most (the picking itself lasts a few).</summary>
    private const double SaveLockTimeout = 30.0;

    /// <summary>Seconds from the alarm the restart is waited for: 4 s of delay, the fade, a margin.</summary>
    private const double SaveRestartWait = 8.0;

    /// <summary>Metres the player may be from a section marker after "Resume".</summary>
    private const float SaveMarkerTolerance = 0.1f;

    /// <summary>Seconds from the end of the prologue (the title in the cell, M2.21) to the menu: 6 s of banner, the fade of 1.2 s, a margin.</summary>
    private const double SaveEndToMenu = 8.5;

    /// <summary>Seconds the cell may take at most from its start to the title (about 19).</summary>
    private const double SaveCellTimeout = 30.0;

    /// <summary>Where the merchant's door is picked (as in the prologue's wiring scenario).</summary>
    private static readonly Vector3 SaveAtMerchantDoor = new(22f, 0.05f, -6.6f);

    /// <summary>
    /// The player's save folder as it was when the scenario list was first read,
    /// before any scenario of this run (the type initializer runs at the first use
    /// of <see cref="All"/>). Read only: names, sizes, times and hashes.
    /// </summary>
    private static readonly string PlayerSavesAtStart = DescribeFolder(SaveStore.DefaultFolder);

    /// <summary>The profile, difficulty and progression a save scenario must put back.</summary>
    private sealed record SavedGameState(Character.CharacterProfile Profile, DifficultyDef Difficulty, float Progression);

    /// <summary>The absolute path of the slot in the current folder.</summary>
    private static string SlotOnDisk => ProjectSettings.GlobalizePath(SaveStore.SlotPath);

    /// <summary>
    /// Turns the writing on, in the scenarios' folder only, with the slot empty.
    /// False (and a failed check) if the store points anywhere else: then the
    /// scenario must not touch the disk at all.
    /// </summary>
    private static bool BeginSaveScenario(ScenarioContext c, out SavedGameState state)
    {
        state = new SavedGameState(GameState.Instance.Profile.Clone(), GameState.Instance.Difficulty, GameState.Instance.Progression);
        bool isolated = SaveStore.Folder == ScenarioRunner.SaveFolder && SaveStore.Folder != SaveStore.DefaultFolder;
        c.Check("the saves point at the scenarios' folder", isolated, SaveStore.Folder);
        if (!isolated) return false;
        SaveStore.WritingEnabled = true;
        SaveStore.Delete();
        return true;
    }

    /// <summary>Empties the scenarios' slot, turns the writing off and puts back the game state.</summary>
    private static void EndSaveScenario(SavedGameState state)
    {
        if (SaveStore.Folder == ScenarioRunner.SaveFolder)
        {
            SaveStore.WritingEnabled = true;
            SaveStore.Delete();
        }
        SaveStore.WritingEnabled = false;
        Checkpoints.Clear();
        LevelAttempt.RequestedSection = null;
        if (state == null) return;
        GameState.Instance.CommitProfile(state.Profile);
        GameState.Instance.SetDifficulty(state.Difficulty);
        GameState.Instance.SetProgression(state.Progression);
    }

    /// <summary>A valid save of the prologue at <paramref name="section"/>, with a profile, a difficulty and a progression that are not the defaults.</summary>
    private static SaveGame PrologueSave(string section, int order) => new()
    {
        GameVersion = "scenario",
        SavedAt = DateTime.UtcNow,
        ScenePath = Routes.Prologue,
        SectionId = section,
        Order = order,
        TradeId = "roofrat",
        CostumeId = "friar",
        DyeId = "friar_wine",
        VisageId = "hollow",
        Alias = "wick",
        DifficultyPath = DifficultyDef.NormalPath.GetBaseDir().PathJoin("difficulty_hard.tres"),
        Progression = 0.25f,
    };

    /// <summary>Stops every guard of the scene, so that picking the lock is never interrupted.</summary>
    private static void FreezeGuards(ScenarioContext c)
    {
        foreach (Node guard in c.Tree.GetNodesInGroup(Watchman.Group)) guard.ProcessMode = Node.ProcessModeEnum.Disabled;
    }

    /// <summary>Picks the merchant's door as a player would (interact, then hold the key): true if it opened.</summary>
    private static async Task<bool> PickMerchantDoor(ScenarioContext c)
    {
        var door = c.Scene.GetNode<LockInteraction>("MerchantDoor");
        c.Player.GlobalPosition = SaveAtMerchantDoor;
        c.Player.Velocity = Vector3.Zero;
        c.Player.ResetPhysicsInterpolation();
        await c.Frames(3);
        door.Interact(c.Player);
        double t = 0;
        try
        {
            Input.ActionPress(InputActions.Interact);
            while (t < SaveLockTimeout && !door.IsOpen)
            {
                await c.Frames(1);
                t += ScenarioContext.Step;
            }
        }
        finally
        {
            Input.ActionRelease(InputActions.Interact);
        }
        await c.Frames(3);
        return door.IsOpen;
    }

    /// <summary>Raises the alarm in the prologue and waits for the real restart: true if the prologue was loaded again.</summary>
    private static async Task<bool> CatchAndRestartPrologue(ScenarioContext c)
    {
        ulong before = c.Scene.GetInstanceId();
        GameEvents.Alarm(c.Guard);
        double t = 0;
        while (t < SaveRestartWait)
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
            if (c.Scene != null && c.Scene.GetInstanceId() != before && c.Scene.IsNodeReady()) break;
        }
        await c.Frames(6);
        return c.Scene != null && c.Scene.GetInstanceId() != before && c.Scene.SceneFilePath == Routes.Prologue;
    }

    /// <summary>Loads the main menu and waits for a new instance of it (the old one may linger a few frames).</summary>
    private static async Task<Control> LoadMenu(ScenarioContext c)
    {
        ulong before = c.Scene?.GetInstanceId() ?? 0;
        await c.Load(Routes.MainMenu);
        double t = 0;
        while (t < 10.0 && !(c.Scene != null && c.Scene.GetInstanceId() != before && c.Scene.SceneFilePath == Routes.MainMenu && c.Scene.IsNodeReady()))
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
        }
        await c.Frames(2);
        return c.Scene?.SceneFilePath == Routes.MainMenu ? c.Scene as Control : null;
    }

    /// <summary>The translation of <paramref name="key"/> in <paramref name="locale"/>, leaving the locale as it was (the settings file is not touched).</summary>
    private static string TranslateIn(string locale, string key)
    {
        string was = TranslationServer.GetLocale();
        TranslationServer.SetLocale(locale);
        string text = TranslationServer.Translate(key);
        TranslationServer.SetLocale(was);
        return text;
    }

    /// <summary>Writes <paramref name="text"/> as the slot of the scenarios' folder, bypassing the store (to plant a broken file).</summary>
    private static void PlantSlot(string text)
    {
        string path = SlotOnDisk;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>Names, sizes, last-write times and SHA-256 of the files of a <c>user://</c> folder, or "absent". Reads only.</summary>
    private static string DescribeFolder(string userFolder)
    {
        try
        {
            string folder = ProjectSettings.GlobalizePath(userFolder);
            if (!Directory.Exists(folder)) return "absent";
            var lines = new List<string>();
            foreach (string file in Directory.GetFiles(folder).OrderBy(f => f, StringComparer.Ordinal))
            {
                var info = new FileInfo(file);
                string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
                lines.Add(FormattableString.Invariant($"{info.Name} {info.Length} {info.LastWriteTimeUtc.Ticks} {hash}"));
            }
            return lines.Count == 0 ? "empty" : string.Join("; ", lines);
        }
        catch (Exception e)
        {
            return $"unreadable ({e.GetType().Name})";
        }
    }

    // ------------------------------------------------ save_written_at_checkpoint

    /// <summary>
    /// A4. Prologue with the writing on: nothing is written at the load; the lock
    /// gives, the "house" section starts and the slot is written once, naming the
    /// house, without a seed and without a temporary file left; a second of play
    /// adds no write (no writing per tick); a catch and the restart from the house
    /// do not write it again (same bytes, same count). With <c>--negative</c> the
    /// lock is never picked: no checkpoint, no file, and the checks must fail.
    /// </summary>
    private static async Task SaveWrittenAtCheckpoint(ScenarioContext c)
    {
        if (!BeginSaveScenario(c, out SavedGameState state)) return;
        try
        {
            int writes = SaveStore.Writes;
            await c.Load(Routes.Prologue);
            await c.Frames(6);
            c.Check("nothing is written at the load", SaveStore.Writes == writes && !File.Exists(SlotOnDisk), $"{SaveStore.Writes - writes} writes");
            FreezeGuards(c);

            bool opened = !ScenarioContext.Negative && await PickMerchantDoor(c);
            if (ScenarioContext.Negative) await c.Wait(1.0);
            var attempt = c.Scene.GetNode<LevelAttempt>("Attempt");
            c.Check("the lock gives and the house section starts", opened && attempt.Section == "house", $"open {opened}, section '{attempt.Section}'");
            c.Check("one write for the new checkpoint", SaveStore.Writes == writes + 1, $"{SaveStore.Writes - writes} writes");
            bool exists = File.Exists(SlotOnDisk);
            c.Check("the slot exists", exists, SlotOnDisk);
            c.Check("no temporary file is left", !File.Exists(SlotOnDisk + SaveStore.TempSuffix));
            string json = exists ? File.ReadAllText(SlotOnDisk) : "";
            bool read = SaveRules.TryRead(json, SaveStore.IsKnown, out SaveGame save);
            c.Check("the slot names the prologue's house", read && save.ScenePath == Routes.Prologue && save.SectionId == "house" && save.Order == 0,
                read ? $"{save.ScenePath} · {save.SectionId} · {save.Order}" : "unreadable");
            c.Check("the slot holds no seed (D-10)", exists && !json.Contains("seed", StringComparison.OrdinalIgnoreCase));
            c.Check("the slot holds the profile in play", read && save.TradeId == GameState.Instance.Profile.TradeId && save.Alias == GameState.Instance.Profile.Alias
                && save.DifficultyPath == GameState.Instance.Difficulty.ResourcePath, read ? $"{save.TradeId}, {save.Alias}, {save.DifficultyPath}" : "");

            await c.Wait(1.0);
            c.Check("a second of play writes nothing (no writing per tick)", SaveStore.Writes == writes + 1, $"{SaveStore.Writes - writes} writes");

            DateTime stamp = exists ? File.GetLastWriteTimeUtc(SlotOnDisk) : default;
            bool restarted = await CatchAndRestartPrologue(c);
            c.Check("the prologue restarted after the catch", restarted, c.Scene?.SceneFilePath);
            string section = c.Scene?.GetNodeOrNull<LevelAttempt>("Attempt")?.Section;
            c.Check("the restart is from the house", section == "house", $"'{section}'");
            c.Check("the restart does not write the slot again", SaveStore.Writes == writes + 1
                && exists && File.Exists(SlotOnDisk) && File.ReadAllText(SlotOnDisk) == json && File.GetLastWriteTimeUtc(SlotOnDisk) == stamp,
                $"{SaveStore.Writes - writes} writes");
        }
        finally
        {
            EndSaveScenario(state);
        }
    }

    // ------------------------------------------------ save_resume_from_menu

    /// <summary>
    /// A2. A save of the prologue's house (written with the store) with another
    /// trade, costume, dye, visage, alias, the hard difficulty and a progression of
    /// 0.25: in the menu "Resume" is lit, has the focus and names "the merchant's
    /// house · entrance"; pressed, it loads the prologue at the house section with
    /// the player on its marker, the saved profile, difficulty and progression, and
    /// writes nothing. With <c>--negative</c> no save is written: "Resume" stays
    /// dark and the checks must fail.
    /// </summary>
    private static Task SaveResumeFromMenu(ScenarioContext c) => ResumeFrom(c, "house", 0, "Sections/House", "SAVE_PLACE_HOUSE");

    // ------------------------------------------------ save_resume_trap

    /// <summary>
    /// A3. As <see cref="SaveResumeFromMenu"/> with a save at the trap: the prologue
    /// starts from the "trap" section, on its marker, with the dormer open (M2.5 is
    /// not in the milestone yet: no guards of the trap are checked). With
    /// <c>--negative</c> the save names the house: the checks must fail.
    /// </summary>
    private static Task SaveResumeTrap(ScenarioContext c) =>
        ResumeFrom(c, "trap", 1, "Sections/Trap", "SAVE_PLACE_TRAP", negativeSection: "house", negativeOrder: 0);

    private static async Task ResumeFrom(ScenarioContext c, string section, int order, string marker, string placeKey,
        string negativeSection = null, int negativeOrder = 0)
    {
        if (!BeginSaveScenario(c, out SavedGameState state)) return;
        try
        {
            SaveGame save = PrologueSave(section, order);
            if (ScenarioContext.Negative && negativeSection != null) save = PrologueSave(negativeSection, negativeOrder);
            bool written = !(ScenarioContext.Negative && negativeSection == null) && SaveStore.Write(save);
            if (written) c.Note($"save written at '{save.SectionId}'");

            Control menu = await LoadMenu(c);
            c.Check("the menu is loaded", menu != null, c.Scene?.SceneFilePath);
            if (menu == null) return;
            var resume = menu.GetNode<Button>("%Continue");
            var place = menu.GetNode<Label>("%ContinuePlace");
            c.Check("\"Resume\" is lit", !resume.Disabled);
            c.Check("\"Resume\" has the focus", resume.HasFocus());
            c.Check($"the line below names the place ({placeKey})", place.Visible && place.Text == placeKey, $"visible {place.Visible}, '{place.Text}'");
            string it = TranslateIn("it", placeKey), en = TranslateIn("en", placeKey);
            c.Check("the place is translated in Italian and English", it != placeKey && en != placeKey && it != en, $"it '{it}', en '{en}'");
            if (section == "house")
                c.Check("in Italian the place reads «Casa del mercante · ingresso»", it == "Casa del mercante · ingresso", it);

            int writes = SaveStore.Writes;
            if (!resume.Disabled) resume.EmitSignal(BaseButton.SignalName.Pressed);
            bool loaded = await AwaitScene(c, Routes.Prologue);
            c.Check("\"Resume\" loads the prologue", loaded, c.Scene?.SceneFilePath);
            if (!loaded) return;
            await c.Frames(6);

            var attempt = c.Scene.GetNode<LevelAttempt>("Attempt");
            c.Check($"the attempt starts in section '{section}'", attempt.Section == section, $"'{attempt.Section}'");
            c.Check($"the checkpoint held is '{section}'", Checkpoints.For(Routes.Prologue) == section, $"'{Checkpoints.For(Routes.Prologue)}'");
            Vector3 at = c.Scene.GetNode<Node3D>(marker).GlobalPosition;
            float off = ScenarioContext.Flat(c.Player.GlobalPosition, at);
            float rise = Mathf.Abs(c.Player.GlobalPosition.Y - at.Y);
            c.Check($"the player is on the {section} marker", off <= SaveMarkerTolerance && rise <= 0.5f, $"{off:0.000} m apart, {rise:0.00} m of height");
            if (section == "trap")
                c.Check("the trap's state: the dormer shutter can be forced",
                    c.Scene.GetNode<LockInteraction>("House/DormerForce").Enabled);   // M2.5, revision 4: force first, then the dormer

            var profile = GameState.Instance.Profile;
            c.Check("the saved profile is back", profile.TradeId == "roofrat" && profile.CostumeId == "friar" && profile.DyeId == "friar_wine"
                && profile.VisageId == "hollow" && profile.Alias == "wick",
                $"{profile.TradeId}, {profile.CostumeId}, {profile.DyeId}, {profile.VisageId}, {profile.Alias}");
            c.Check("the saved difficulty is back", GameState.Instance.Difficulty?.ResourcePath == save.DifficultyPath, GameState.Instance.Difficulty?.ResourcePath);
            c.Check("the saved progression is back", Mathf.IsEqualApprox(GameState.Instance.Progression, 0.25f), $"{GameState.Instance.Progression:0.000}");
            c.Check("resuming writes nothing", SaveStore.Writes == writes, $"{SaveStore.Writes - writes} writes");
        }
        finally
        {
            EndSaveScenario(state);
        }
    }

    // ------------------------------------------------ save_ignored_when_invalid

    /// <summary>
    /// A5. A valid save lights "Resume" (the control); then a broken file, a
    /// truncated one, an empty one, one of another version, one with an unknown
    /// trade, one with a dye of another costume, one with an unknown scene and one
    /// with a difficulty outside its folder: each leaves "Resume" dark and the line
    /// hidden, without an exception (the verify fails on any ERROR or WARNING line
    /// of the log). With <c>--negative</c> a valid save is planted every time: the
    /// checks must fail.
    /// </summary>
    private static async Task SaveIgnoredWhenInvalid(ScenarioContext c)
    {
        if (!BeginSaveScenario(c, out SavedGameState state)) return;
        try
        {
            string valid = SaveRules.Write(PrologueSave("house", 0));
            PlantSlot(valid);
            Control menu = await LoadMenu(c);
            c.Check("control: a valid save lights \"Resume\"", menu != null && !menu.GetNode<Button>("%Continue").Disabled);

            var cases = new (string Name, string Text)[]
            {
                ("broken", "{ broken"),
                ("truncated", valid[..(valid.Length / 2)]),
                ("empty", ""),
                ("another version", SaveRules.Write(PrologueSave("house", 0) with { Version = SaveGame.CurrentVersion + 1 })),
                ("unknown trade", SaveRules.Write(PrologueSave("house", 0) with { TradeId = "nobody" })),
                ("dye of another costume", SaveRules.Write(PrologueSave("house", 0) with { DyeId = "tanner_tar" })),
                ("unknown scene", SaveRules.Write(PrologueSave("house", 0) with { ScenePath = "res://levels/nowhere/nowhere.tscn" })),
                ("difficulty outside its folder", SaveRules.Write(PrologueSave("house", 0) with { DifficultyPath = "res://shared/actors/archetypes/nowhere.tres" })),
            };
            foreach ((string name, string text) in cases)
            {
                PlantSlot(ScenarioContext.Negative ? valid : text);
                bool threw = false;
                bool loaded = false;
                try { loaded = SaveStore.TryLoad(out _); }
                catch (Exception) { threw = true; }
                c.Check($"{name}: read as no save, without an exception", !loaded && !threw, $"loaded {loaded}, threw {threw}");
                menu = await LoadMenu(c);
                bool dark = menu != null && menu.GetNode<Button>("%Continue").Disabled && !menu.GetNode<Label>("%ContinuePlace").Visible;
                c.Check($"{name}: \"Resume\" is dark and the line hidden", dark);
            }
        }
        finally
        {
            EndSaveScenario(state);
        }
    }

    // ------------------------------------------------ save_cleared_at_end

    /// <summary>
    /// A6 (S2), with the end of M2.21: the prologue ends in the cell (the dormer,
    /// the drain and the dam keep the slot: <c>roofs_resume</c>, <c>canal_dam</c>, <c>drain_to_cell</c>).
    /// Opening the dam does not delete the channel's save: it stays until the river bank
    /// writes its own over it. In the cell, with a save of another scene in the slot, the end leaves
    /// it alone; with the cell's own save (written when it enters its section),
    /// the end deletes it, with no temporary file, the banner of chapter one shows, the player is locked,
    /// and at the menu "Resume" is dark. With <c>--negative</c> the cell ends with
    /// the writing off (as in every other scenario): the file stays and the checks must fail.
    /// </summary>
    private static async Task SaveClearedAtEnd(ScenarioContext c)
    {
        if (!BeginSaveScenario(c, out SavedGameState state)) return;
        try
        {
            // The dam is not the end: the channel's save lives until the bank's.
            await c.Load(CanalLevel.ScenePath);
            await c.Frames(6);
            var canal = c.Scene as CanalLevel;
            c.Check("the channel is loaded", canal != null, c.Scene?.SceneFilePath);
            if (canal == null) return;
            bool read = SaveStore.TryLoad(out SaveGame own);
            c.Check("the channel wrote its save when it entered its section", read && own.ScenePath == CanalLevel.ScenePath && own.SectionId == CanalLevel.SectionCanal,
                read ? $"{own.ScenePath} · {own.SectionId}" : "none");
            PutInCanal(c, CanalNode("the dam"));
            await c.Frames(4);
            await OpenDam(c);
            c.Check("the dam ends the channel", canal.Escaped && canal.GetNode<LevelAttempt>("Attempt").Over);
            read = SaveStore.TryLoad(out own);
            c.Check("the dam does not delete the save", read && own.ScenePath == CanalLevel.ScenePath, read ? $"{own.ScenePath} · {own.SectionId}" : "none");
            bool onBank = await AwaitScene(c, RiversideLevel.ScenePath);
            await SettleRouter(c);
            read = SaveStore.TryLoad(out own);
            c.Check("it passes to the river bank", onBank && read && own.ScenePath == RiversideLevel.ScenePath && own.SectionId == RiversideLevel.SectionRiverside,
                read ? $"{own.ScenePath} · {own.SectionId}" : "none");

            // A save of another scene stays (the load itself writes nothing: writing off meanwhile).
            SaveStore.WritingEnabled = false;
            await c.Load(CellLevel.ScenePath);
            await c.Frames(6);
            var cell = c.Scene as CellLevel;
            c.Check("the cell is loaded", cell != null, c.Scene?.SceneFilePath);
            if (cell == null) return;
            SaveStore.WritingEnabled = true;
            SaveGame yard = PrologueSave("middle", 0) with { ScenePath = GroupYardScene };
            SaveStore.Write(yard);
            string yardJson = File.Exists(SlotOnDisk) ? File.ReadAllText(SlotOnDisk) : "";
            await Pass(c, () => cell.Ended, SaveCellTimeout);
            c.Check("the cell ends the prologue", cell.Ended && cell.GetNode<LevelAttempt>("Attempt").Over);
            c.Check("a save of another scene stays", yardJson.Length > 0 && File.Exists(SlotOnDisk) && File.ReadAllText(SlotOnDisk) == yardJson);

            // The cell's own save goes.
            SaveStore.Delete();
            await c.Load(CellLevel.ScenePath);
            await c.Frames(6);
            cell = c.Scene as CellLevel;
            read = SaveStore.TryLoad(out own);
            c.Check("the cell wrote its save when it entered its section", read && own.ScenePath == CellLevel.ScenePath && own.SectionId == CellLevel.SectionCell,
                read ? $"{own.ScenePath} · {own.SectionId}" : "none");
            if (cell == null) return;
            if (ScenarioContext.Negative) SaveStore.WritingEnabled = false;
            await Pass(c, () => cell.Ended, SaveCellTimeout);
            SaveStore.WritingEnabled = true;
            c.Check("the cell ends the prologue again", cell.Ended && cell.GetNode<LevelAttempt>("Attempt").Over);
            c.Check("the cell's save is gone", !File.Exists(SlotOnDisk));
            c.Check("no temporary file is left", !File.Exists(SlotOnDisk + SaveStore.TempSuffix));
            c.Check("the end banner shows", c.Hud != null && c.Hud.GetNode<Control>("%Banner").Visible
                && c.Hud.GetNode<Label>("%BannerTitle").Text == "CHAPTER_ONE_TITLE");
            c.Check("the player is locked", c.Player.InputLocked);

            await c.Wait(SaveEndToMenu);
            bool atMenu = c.Scene?.SceneFilePath == Routes.MainMenu;
            c.Check("back to the menu after the end", atMenu, c.Scene?.SceneFilePath);
            c.Check("at the menu \"Resume\" is dark", atMenu && c.Scene.GetNode<Button>("%Continue").Disabled);
        }
        finally
        {
            await SettleRouter(c);
            EndSaveScenario(state);
        }
    }

    // ------------------------------------------------ scenarios_never_touch_player_save

    /// <summary>
    /// A7. The bench never touches the player's save. The store points at the
    /// scenarios' folder and the writing is off when a scenario starts; playing
    /// the prologue up to the house and through a catch reaches a checkpoint but
    /// writes nothing anywhere; and the player's folder (<c>user://saves/</c>) has
    /// the same files, sizes, times and SHA-256 as before the first scenario of
    /// this run. The player's folder is only read, never created nor written.
    /// With <c>--negative</c> the writing is turned on (in the scenarios' folder):
    /// the checks on the writes must fail.
    /// </summary>
    private static async Task ScenariosNeverTouchPlayerSave(ScenarioContext c)
    {
        c.Check("the store points at the scenarios' folder, not the player's",
            SaveStore.Folder == ScenarioRunner.SaveFolder && SaveStore.Folder != SaveStore.DefaultFolder, SaveStore.Folder);
        c.Check("the writing is off when a scenario starts", !SaveStore.WritingEnabled);
        if (SaveStore.Folder == SaveStore.DefaultFolder) return;   // never play on with the player's folder

        string scenariosBefore = DescribeFolder(ScenarioRunner.SaveFolder);
        int writes = SaveStore.Writes;
        try
        {
            if (ScenarioContext.Negative) SaveStore.WritingEnabled = true;
            await c.Load(Routes.Prologue);
            await c.Frames(6);
            FreezeGuards(c);
            bool opened = await PickMerchantDoor(c);
            c.Check("a checkpoint is reached (the house)", opened && Checkpoints.For(Routes.Prologue) == "house", $"'{Checkpoints.For(Routes.Prologue)}'");
            bool restarted = await CatchAndRestartPrologue(c);
            c.Check("the prologue restarted after the catch", restarted);

            c.Check("no write at all", SaveStore.Writes == writes, $"{SaveStore.Writes - writes} writes");
            string scenariosAfter = DescribeFolder(ScenarioRunner.SaveFolder);
            c.Check("no file appears in the scenarios' folder", scenariosAfter == scenariosBefore, $"{scenariosBefore} → {scenariosAfter}");
            string player = DescribeFolder(SaveStore.DefaultFolder);
            c.Check("the player's folder is as before the first scenario of this run", player == PlayerSavesAtStart,
                player == PlayerSavesAtStart ? player : $"{PlayerSavesAtStart} → {player}");
        }
        finally
        {
            if (ScenarioContext.Negative)
            {
                SaveStore.Delete();
                SaveStore.WritingEnabled = false;
            }
            Checkpoints.Clear();
        }
    }
}

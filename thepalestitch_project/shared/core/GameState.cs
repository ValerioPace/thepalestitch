using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Core;

/// <summary>
/// Autoload. Holds what must survive a scene change: the character the player
/// built, the chosen language, whether the opening film was already shown, and
/// the difficulty and progression of the game (D-22).
/// </summary>
public partial class GameState : Node
{
    private const string SettingsPath = "user://settings.cfg";

    public static GameState Instance { get; private set; }

    /// <summary>The character built in the creation screen (a sensible default until then).</summary>
    public CharacterProfile Profile { get; private set; } = CharacterProfile.Default();

    public bool IntroSeen { get; private set; }

    public string Locale { get; private set; } = "en";

    /// <summary>
    /// The active difficulty profile (D-22). Loaded at start-up from
    /// <see cref="DifficultyDef.NormalPath"/>; the actors read it once per
    /// attempt, so a change takes effect from the next attempt.
    /// </summary>
    public DifficultyDef Difficulty { get; private set; }

    /// <summary>Progression through the game, 0 (prologue) to 1 (end); 0 at the start of a game (D-22).</summary>
    public float Progression { get; private set; }

    public override void _EnterTree()
    {
        Instance = this;
        LoadSettings();
        SetDifficulty(GD.Load<DifficultyDef>(DifficultyDef.NormalPath));
        SetProgression(0f);
        SaveStore.Attach();
    }

    public override void _ExitTree() => SaveStore.Detach();

    /// <summary>
    /// Puts back the profile, the difficulty and the progression of a save read
    /// by <see cref="SaveStore.TryLoad"/> (D-46, "Resume"). The checkpoint and
    /// the scene change are the caller's.
    /// </summary>
    public void ApplySave(SaveGame save)
    {
        CommitProfile(new CharacterProfile
        {
            TradeId = save.TradeId,
            CostumeId = save.CostumeId,
            DyeId = save.DyeId,
            VisageId = save.VisageId,
            Alias = save.Alias,
        });
        SetDifficulty(GD.Load<DifficultyDef>(save.DifficultyPath));
        SetProgression(save.Progression);
    }

    /// <summary>Choose the difficulty profile (F3 panel, scenarios; the menu of NTH-003). Effective from the next attempt.</summary>
    public void SetDifficulty(DifficultyDef difficulty)
    {
        if (difficulty == null)
        {
            GD.PushError("GameState: no difficulty profile");
            return;
        }
        foreach (string error in difficulty.Validate()) GD.PushError($"GameState: {error}");
        Difficulty = difficulty;
    }

    /// <summary>Set the progression through the game, clamped to 0..1 (F3 panel, scenarios; the campaign from M2). Effective from the next attempt.</summary>
    public void SetProgression(float progression)
    {
        Progression = DifficultyRules.Progression(progression);
    }

    public void CommitProfile(CharacterProfile profile)
    {
        Profile = profile;
    }

    public void SetLocale(string locale)
    {
        Locale = locale;
        TranslationServer.SetLocale(locale);
        SaveSettings();
    }

    public void MarkIntroSeen()
    {
        if (IntroSeen) return;
        IntroSeen = true;
        SaveSettings();
    }

    private void LoadSettings()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(SettingsPath) == Error.Ok)
        {
            Locale = cfg.GetValue("game", "locale", DefaultLocale()).AsString();
            IntroSeen = cfg.GetValue("game", "intro_seen", false).AsBool();
        }
        else
        {
            Locale = DefaultLocale();
        }
        TranslationServer.SetLocale(Locale);
    }

    private void SaveSettings()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("game", "locale", Locale);
        cfg.SetValue("game", "intro_seen", IntroSeen);
        cfg.Save(SettingsPath);
    }

    private static string DefaultLocale() =>
        OS.GetLocaleLanguage() == "it" ? "it" : "en";
}

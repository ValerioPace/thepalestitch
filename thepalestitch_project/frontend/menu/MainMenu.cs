using Godot;
using ThePaleStitch.UI;
using ThePaleStitch.Core;

namespace ThePaleStitch.Frontend;

/// <summary>Title screen.</summary>
public partial class MainMenu : Control
{
    public override void _Ready()
    {
        var newGame = GetNode<Button>("%NewGame");
        newGame.Pressed += () =>
        {
            HintMemory.Clear();   // somebody else may be playing
            SceneRouter.Instance.GoTo(Routes.CharacterCreation);
        };
        GetNode<Button>("%WatchIntro").Pressed += () => SceneRouter.Instance.GoTo(Routes.Intro);
        GetNode<Button>("%Language").Pressed += ToggleLanguage;
        GetNode<Button>("%Quit").Pressed += () => GetTree().Quit();

        // "Resume" (D-46): lit only by a valid save; the line below names the place.
        var resume = GetNode<Button>("%Continue");
        var place = GetNode<Label>("%ContinuePlace");
        bool saved = SaveStore.TryLoad(out SaveGame save);
        resume.Disabled = !saved;
        place.Visible = false;
        if (saved)
        {
            resume.Pressed += () => Resume(save);
            string placeKey = PlaceKey(save.SectionId);
            place.Text = placeKey;
            place.Visible = TranslationServer.Translate(placeKey) != placeKey;
        }

        GetNode<Label>("%Version").Text =
            "v" + ProjectSettings.GetSetting("application/config/version", "0.0.1").AsString();

        // With a save the focus goes to "Resume", otherwise to "New Contract".
        if (saved) resume.GrabFocus();
        else newGame.GrabFocus();
    }

    /// <summary>
    /// The translation key of the place of a section (S3): <c>SAVE_PLACE_</c>
    /// and the section id in capitals. The menu knows no level (G5): a section
    /// without a translated place simply shows no line.
    /// </summary>
    public static string PlaceKey(string sectionId) => "SAVE_PLACE_" + (sectionId ?? "").ToUpperInvariant();

    /// <summary>
    /// Puts back the saved character, difficulty and progression, holds the
    /// saved section start and loads its scene: the level starts from that
    /// section as after a capture (LevelAttempt reads the checkpoint). "New
    /// Contract" does not delete the save: the first new start replaces it (S1).
    /// </summary>
    private void Resume(SaveGame save)
    {
        GetNode<Button>("%Continue").Disabled = true;
        GameState.Instance.ApplySave(save);
        Checkpoints.Clear();
        Checkpoints.Restore(SaveRules.ToSectionStart(save));
        SceneRouter.Instance.GoTo(save.ScenePath);
    }

    private static void ToggleLanguage() =>
        GameState.Instance.SetLocale(GameState.Instance.Locale == "it" ? "en" : "it");
}

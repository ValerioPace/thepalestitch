namespace ThePaleStitch.Frontend;

/// <summary>
/// The screens and levels of the game. Only the front end (and the dev tools)
/// know these paths: the shared code goes home through
/// <see cref="Core.SceneRouter.GoHome"/> (guardrail G5).
/// </summary>
public static class Routes
{
    public const string Boot = "res://frontend/boot/Boot.tscn";
    public const string Intro = "res://frontend/intro/IntroCinematic.tscn";
    public const string MainMenu = "res://frontend/menu/MainMenu.tscn";
    public const string CharacterCreation = "res://frontend/character/CharacterCreation.tscn";
    public const string Prologue = "res://levels/prologue/thepalestitch_prologue.tscn";
}

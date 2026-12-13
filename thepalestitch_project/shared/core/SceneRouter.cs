using System;
using Godot;

namespace ThePaleStitch.Core;

/// <summary>
/// Autoload. Changes scene through a fade to black so every transition in the
/// game has the same slow, heavy cut.
/// </summary>
public partial class SceneRouter : CanvasLayer
{
    /// <summary>
    /// Scene the game returns to when a level ends or the player quits it. Set
    /// by the front end at start-up (<c>Frontend.Routes</c>); the shared code
    /// never names a screen or a level itself (guardrail G5). If nobody set
    /// it (a level launched alone with F6) the main scene is used.
    /// </summary>
    public static string HomeScene { get; set; } = "";

    /// <summary>Back to <see cref="HomeScene"/>.</summary>
    public void GoHome(float fadeSeconds = 0.7f) =>
        GoTo(string.IsNullOrEmpty(HomeScene) ? (string)ProjectSettings.GetSetting("application/run/main_scene") : HomeScene, fadeSeconds);

    /// <summary>Start the current scene again from the beginning.</summary>
    public void Restart(float fadeSeconds = 0.7f) => GoTo(GetTree().CurrentScene.SceneFilePath, fadeSeconds);

    public static SceneRouter Instance { get; private set; }

    /// <summary>
    /// Changes scene once the finalizers of the managed wrappers already
    /// collected have run. Every scene change of the game and of the scenario
    /// bench goes through here (FIX in M1.7, step 3b).
    ///
    /// Why: a resource with a C# script (an archetype, a profile) is freed
    /// through its managed wrapper. When the last scene that used it is freed,
    /// only that wrapper still holds it and the engine leaves it to the garbage
    /// collector. If the collector has taken the wrapper but its finalizer has
    /// not run yet, the native resource is still in the resource cache: a scene
    /// loaded in that window takes it from the cache without its script
    /// instance (an actor finds a null archetype), and the late finalizer then
    /// crashes the engine (<c>gchandle.is_released()</c> in
    /// <c>mono_object_disposed_baseref</c>). Draining first frees those
    /// resources, so the new scene loads them fresh. The resources the old scene
    /// shares with the new one are still held by the old scene during the load,
    /// so they never enter the window. One collection per scene change, under
    /// the fade to black.
    /// </summary>
    public static Error ChangeScene(SceneTree tree, string scenePath)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        Checkpoints.SceneChanging(scenePath);
        return tree.ChangeSceneToFile(scenePath);
    }

    private ColorRect _fade;
    private bool _busy;
    private string _queuedPath;
    private float _queuedFade;

    /// <summary>True while a transition is running (used by the tests).</summary>
    public bool Busy => _busy;

    public override void _EnterTree() => Instance = this;

    public override void _Ready()
    {
        Layer = 100;
        ProcessMode = ProcessModeEnum.Always;

        _fade = new ColorRect
        {
            Name = "Fade",
            Color = Colors.Black,
            Modulate = new Color(1, 1, 1, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _fade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_fade);
    }

    /// <summary>
    /// Fade out, load <paramref name="scenePath"/>, fade back in. A request made
    /// during a transition is not lost: the last one is run when the current
    /// transition ends (FIX-008).
    /// </summary>
    public async void GoTo(string scenePath, float fadeSeconds = 0.7f)
    {
        if (_busy)
        {
            _queuedPath = scenePath;
            _queuedFade = fadeSeconds;
            return;
        }
        _busy = true;
        _fade.MouseFilter = Control.MouseFilterEnum.Stop;

        try
        {
            var fadeOut = CreateTween();
            fadeOut.TweenProperty(_fade, "modulate:a", 1.0f, fadeSeconds);
            await ToSignal(fadeOut, Tween.SignalName.Finished);

            GetTree().Paused = false;
            Mouse.SetMode(Input.MouseModeEnum.Visible);
            var error = ChangeScene(GetTree(), scenePath);
            if (error != Error.Ok)
                GD.PushError($"SceneRouter: cannot load '{scenePath}' ({error}).");

            // Let the new scene run its _Ready before it becomes visible.
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            var fadeIn = CreateTween();
            fadeIn.TweenProperty(_fade, "modulate:a", 0.0f, fadeSeconds);
            await ToSignal(fadeIn, Tween.SignalName.Finished);
        }
        catch (Exception e)
        {
            // async void: nobody else would ever see this exception.
            GD.PushError($"SceneRouter: transition to '{scenePath}' failed: {e}");
            _fade.Modulate = new Color(1, 1, 1, 0);
        }
        finally
        {
            _fade.MouseFilter = Control.MouseFilterEnum.Ignore;
            _busy = false;
        }

        if (_queuedPath != null)
        {
            string next = _queuedPath;
            _queuedPath = null;
            GoTo(next, _queuedFade);
        }
    }
}

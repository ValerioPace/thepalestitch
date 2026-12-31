using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Player;
using ThePaleStitch.UI;

namespace ThePaleStitch.Dev;

/// <summary>One check made by a scenario.</summary>
public sealed record ScenarioCheck(string Name, bool Passed, string Detail);

/// <summary>
/// What a scenario can do: load a scene, let simulated time pass, press
/// actions, find the actors, record checks and measurements.
/// </summary>
public sealed class ScenarioContext
{
    private readonly Node _host;

    public ScenarioContext(Node host, string reportDir)
    {
        _host = host;
        ReportDir = reportDir;
    }

    public string ReportDir { get; }
    public List<ScenarioCheck> Checks { get; } = new();
    public List<string> Notes { get; } = new();

    public SceneTree Tree => _host.GetTree();
    public Node Scene => Tree.CurrentScene;
    public PlayerController Player => Tree.GetFirstNodeInGroup(PlayerController.Group) as PlayerController;
    public Watchman Guard => Tree.GetFirstNodeInGroup(Watchman.Group) as Watchman;
    public Hud Hud => Scene?.GetNodeOrNull<Hud>("Hud");

    /// <summary>Seed every attempt uses unless a scenario sets another (D-10: reproducible runs).</summary>
    public const int DefaultSeed = 20261128;

    /// <summary>
    /// <c>--negative</c> on the command line: the scenarios that support it set up the
    /// situation without the behaviour they check (Guide §29.2), so their checks must
    /// fail. It proves that a scenario can fail; never used by the verify run.
    /// </summary>
    public static bool Negative => System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--negative") >= 0;

    /// <summary>Seconds of one physics step.</summary>
    public static double Step => 1.0 / Engine.PhysicsTicksPerSecond;

    /// <summary>
    /// Loads <paramref name="path"/> from its start: the checkpoint memory is
    /// cleared first, so every game of the bench starts from the beginning even
    /// if the one before reached a checkpoint (M2.6).
    /// </summary>
    public async Task Load(string path, int seed = DefaultSeed)
    {
        await SettleRouter();
        Core.Checkpoints.Clear();
        Core.HintMemory.Clear();
        await LoadScene(path, seed);
    }

    /// <summary>
    /// Loads <paramref name="path"/> at the start of section <paramref name="sectionId"/>
    /// (the <paramref name="order"/>-th child of its <c>Sections</c>), with
    /// <paramref name="seed"/>: the pair (seed, section) replays an attempt (M2.6,
    /// G-3). The section is recorded as the checkpoint, so a restart after a
    /// capture starts from it too. The start of the bench by sections (M2.5).
    /// </summary>
    public async Task LoadAtSection(string path, string sectionId, int order, int seed = DefaultSeed)
    {
        await SettleRouter();
        Core.Checkpoints.Clear();
        Core.HintMemory.Clear();
        Core.Checkpoints.Reach(path, sectionId, order);
        LevelKit.LevelAttempt.RequestedSection = sectionId;
        await LoadScene(path, seed);
    }

    /// <summary>
    /// Waits for the router's fade to end. A level that leaves through
    /// <c>LevelAttempt.LeaveTo</c> (the dormer, M2.7) starts a transition that outlives
    /// the level: a direct load now would be overtaken by the router, which frees
    /// the bench's scene when the fade ends. Called before the checkpoint and the
    /// section request are set, not in <c>LoadScene</c>: the level the router loads
    /// meanwhile would consume the section request.
    /// </summary>
    private async Task SettleRouter()
    {
        while (Core.SceneRouter.Instance is { Busy: true })
            await _host.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
    }

    private async Task LoadScene(string path, int seed)
    {
        Core.RunSeed.Forced = seed;
        Input.ActionRelease("sneak");
        foreach (StringName action in InputMap.GetActions()) Input.ActionRelease(action);
        Tree.Paused = false;
        // At --fixed-fps 144 and 60 physics steps per second, drawn frames and
        // physics steps line up every 12 frames. Loading always at the same
        // point of that cycle makes a game depend only on its seed, not on
        // what ran before it (CR-028).
        while (Engine.GetProcessFrames() % 12 != 0)
            await _host.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
        Core.SceneRouter.ChangeScene(Tree, path);
        await Frames(4);
    }

    /// <summary>Let <paramref name="seconds"/> of game time pass.</summary>
    public async Task Wait(double seconds) =>
        await _host.ToSignal(Tree.CreateTimer(seconds, processAlways: true), SceneTreeTimer.SignalName.Timeout);

    public async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
            await _host.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
    }

    /// <summary>Press and release an action as a single key stroke, through the input pipeline.</summary>
    public async Task Tap(StringName action)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
        await Frames(2);
    }

    public void Check(string name, bool passed, string detail = "") => Checks.Add(new ScenarioCheck(name, passed, detail));

    public void Note(string text) => Notes.Add(text);

    public static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
}

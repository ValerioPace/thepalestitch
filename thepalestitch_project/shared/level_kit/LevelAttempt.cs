using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The cycle of one attempt at a level (M2.4, CR-014 part two, C-1, ADR-023):
/// a new seed when the level enters the tree, the navigation mesh baked once
/// every node is ready, the alarm that ends the attempt and restarts the level,
/// and the sections the level declares (G-3).
///
/// It knows no player, HUD or actor: the level script listens to
/// <see cref="Caught"/> and <see cref="SectionStarted"/> and does the rest
/// (first person closed, input locked, banner, player on the section marker).
///
/// Place it as the <b>first child</b> of the level root: its <c>_EnterTree</c>
/// then runs before any actor's, as the level's own did before M2.4. The noise
/// reset and the bake run on the root's <c>ready</c> signal, after every
/// <c>_Ready</c> of the scene, root included. Scene changes go through
/// <see cref="SceneRouter"/> only (ADR-022).
/// </summary>
[GlobalClass]
public partial class LevelAttempt : Node
{
    /// <summary>Navigation region baked at load (CR-056); empty = none.</summary>
    [Export] public NodePath NavRegionPath;
    /// <summary>Node3D whose <see cref="LevelSection"/> children are the sections, in order of play; empty = no sections.</summary>
    [Export] public NodePath SectionsPath;
    /// <summary>Seconds from the alarm to the restart of the level.</summary>
    [Export] public double RestartSeconds = 4.0;
    /// <summary>
    /// Seconds of each half of the fade of the restart (M2.7): out to black, and
    /// back in. The default is the fade <see cref="SceneRouter.Restart"/> has always had.
    /// </summary>
    [Export] public float RestartFade = 0.7f;

    /// <summary>
    /// Section the next attempt starts from. A plain value (ADR-022): read and
    /// cleared when a level enters the tree; "" or null = start of the level.
    /// Setting it alone (scenarios, benches) asks it of whatever level loads
    /// next, as before M2.7: it forgets <see cref="RequestedScene"/>.
    /// </summary>
    public static string RequestedSection
    {
        get => _requestedSection;
        set
        {
            _requestedSection = value;
            RequestedScene = null;
        }
    }

    /// <summary>
    /// Scene <see cref="RequestedSection"/> is meant for (M2.7, revision 1.2),
    /// set by <see cref="LeaveTo"/>: a level loaded from another scene ignores
    /// the request. Null = any scene. Cleared with the request.
    /// </summary>
    public static string RequestedScene { get; private set; }

    private static string _requestedSection;

    /// <summary>Section in progress; "" = start of the level.</summary>
    public string Section { get; private set; } = "";

    /// <summary>True once the attempt is over (caught, failed, ended or left): catches no longer count.</summary>
    public bool Over { get; private set; }

    /// <summary>
    /// The attempt is lost: an actor raised the alarm (GameEvents), with that
    /// actor, or the level called <see cref="Fail"/>, with <c>null</c> (M2.7).
    /// Raised once per attempt, before the restart timer starts.
    /// </summary>
    public event Action<Node> Caught;

    /// <summary>A section starts: by <see cref="EnterSection"/>, or after load from <see cref="RequestedSection"/>.</summary>
    public event Action<string> SectionStarted;

    private string _startSection = "";

    /// <summary>A new seed for every attempt (D-10), before any actor is in the tree.</summary>
    public override void _EnterTree()
    {
        RunSeed.Begin();
        GameEvents.AlarmRaised += OnAlarm;
        string scene = GetParent()?.SceneFilePath;
        _startSection = SectionRules.StartSection(RequestedSection, RequestedScene, scene, Checkpoints.For(scene));
        RequestedSection = null;
        if (GetParent() is { } root)
            root.Connect(Node.SignalName.Ready, Callable.From(OnLevelReady), (uint)ConnectFlags.OneShot);
    }

    public override void _ExitTree()
    {
        GameEvents.AlarmRaised -= OnAlarm;
        NoiseBus.Reset();
    }

    /// <summary>Every node of the level is ready, the root included.</summary>
    private void OnLevelReady()
    {
        NoiseBus.Reset();

        // The navigation mesh is baked from the level's static bodies at load:
        // move a wall in the editor and the watch walks round it, no manual bake.
        if (!NavRegionPath.IsEmpty && GetNodeOrNull<NavigationRegion3D>(NavRegionPath) is { } region)
            region.BakeNavigationMesh(false);

        if (_startSection.Length > 0)
        {
            if (FindSection(_startSection) == null)
                GD.PushError($"LevelAttempt: no section '{_startSection}' under {SectionsPath}");
            else
                EnterSection(_startSection);
        }
    }

    /// <summary>The level declares that a section starts (the state of its start is the level's to apply).</summary>
    public void EnterSection(string id)
    {
        Section = id ?? "";
        if (FindSection(Section) is { } reached) Checkpoints.Reach(GetParent()?.SceneFilePath, Section, reached.GetIndex());
        SectionStarted?.Invoke(Section);
    }

    /// <summary>The attempt ends without a restart (the level is won): from now on an alarm does nothing.</summary>
    public void End() { Over = true; SaveStore.LevelFinished(GetParent()?.SceneFilePath); }

    /// <summary>
    /// The attempt is lost without an actor (M2.7: a fall from the roofs): the
    /// same as an alarm, <see cref="Caught"/> raised with <c>null</c> and the
    /// level restarted after <see cref="RestartSeconds"/> with <see cref="RestartFade"/>,
    /// from the checkpoint held. Once the attempt is over it does nothing.
    /// </summary>
    public void Fail() => Lose(null);

    /// <summary>
    /// The attempt ends by going on to another scene of the same game (M2.7:
    /// from the dormer to the roofs), which starts from section
    /// <paramref name="sectionId"/> (<see cref="RequestedSection"/>; "" = its
    /// start; the request holds for that scene only, <see cref="RequestedScene"/>), through <see cref="SceneRouter.GoTo"/> with
    /// <paramref name="fadeSeconds"/>. Unlike <see cref="End"/> the save on disk
    /// is <b>not</b> deleted: it holds the last checkpoint of this scene until
    /// the next scene enters its section, which is a new section start
    /// (<see cref="Checkpoints.Reached"/>) and overwrites the slot. From now on
    /// an alarm does nothing. Once the attempt is over it does nothing: false.
    /// </summary>
    public bool LeaveTo(string scenePath, string sectionId, float fadeSeconds)
    {
        if (Over || string.IsNullOrEmpty(scenePath)) return false;
        Over = true;
        RequestedSection = sectionId ?? "";
        RequestedScene = scenePath;
        if (SceneRouter.Instance is { } router)
        {
            router.GoTo(scenePath, fadeSeconds);
            return true;
        }
        GD.PushError($"LevelAttempt: no SceneRouter to go to '{scenePath}'.");
        return false;
    }

    /// <summary>The section with this id among the children of <see cref="SectionsPath"/>, or null.</summary>
    public LevelSection FindSection(string id)
    {
        if (SectionsPath == null || SectionsPath.IsEmpty || GetNodeOrNull(SectionsPath) is not { } sections) return null;
        int n = sections.GetChildCount();
        for (int i = 0; i < n; i++)
            if (sections.GetChild(i) is LevelSection s && s.Id == id) return s;
        return null;
    }

    /// <summary>Any actor of the scene raised the alarm (GameEvents).</summary>
    private void OnAlarm(Node actor) => Lose(actor);

    /// <summary>The common end of an alarm and of <see cref="Fail"/>: once, then the restart.</summary>
    private void Lose(Node actor)
    {
        if (Over) return;
        Over = true;
        Caught?.Invoke(actor);
        After(RestartSeconds, () => SceneRouter.Instance?.Restart(RestartFade));
    }

    /// <summary>
    /// Runs <paramref name="action"/> later, unless the level is gone by then
    /// (FIX-014, ADR-014): the timer is a child of this node, so it dies with the
    /// level. Leaving to the menu during the "caught" banner must not reload the
    /// level a few seconds later.
    /// </summary>
    private void After(double seconds, Action action)
    {
        var timer = new Timer { WaitTime = seconds, OneShot = true, ProcessMode = ProcessModeEnum.Always };
        timer.Timeout += action;
        AddChild(timer);
        timer.Start();
    }
}

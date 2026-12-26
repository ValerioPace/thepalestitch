using System;
using Godot;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// The roofs of Woolgate, moment G of the prologue in graybox (M2.7, CR-050,
/// Design n. 6 and n. 7): from the dormer of the merchant's house (G0) to the
/// chandler's shop (G5), with no guards. The city under the roofs is the
/// street's, with the same names, positions and sizes (HarrowmereMapTests).
///
/// Like <see cref="PrologueLevel"/> it holds no mechanics of its own: tiles
/// (<see cref="SlipEdge"/>), planks (<see cref="BreakablePlank"/>) and the fall
/// (<see cref="FallZone"/>) are kit components configured in the scene, and
/// the cycle of the attempt is the <see cref="LevelAttempt"/> node <c>Attempt</c>
/// (ADR-023). This class only wires them:
/// <list type="bullet">
/// <item>the roofs declare their section <c>roofs</c> as soon as they are
/// loaded, so that "Continue" always finds them (Design n. 6 §7.5), and put
/// the player on its marker;</item>
/// <item><c>Fallen</c> of the fall zone ends the attempt with
/// <see cref="LevelAttempt.Fail"/>;</item>
/// <item>the rotten plank of G0 is brought down <see cref="CatSeconds"/> after
/// the start of the section, at every attempt, counted in the physics step
/// (revision 1.1 of the order): a cat runs across it;</item>
/// <item>a plank that gives hides its mesh of the same name in the visual
/// scene (ADR-021);</item>
/// <item>reaching G5 raises <see cref="Finished"/> once: the provisional end of
/// the graybox, wired by the level's next step to its banner and the menu.</item>
/// </list>
/// The jump is not switched on here: that is the next step's.
/// </summary>
public partial class RooftopsLevel : Node3D
{
    [Export] public NodePath PlayerPath;
    [Export] public NodePath RigPath;
    /// <summary>The HUD (wired by the next step: objective, hints, end banner).</summary>
    [Export] public NodePath HudPath;
    [Export] public NodePath AttemptPath;
    /// <summary>The <see cref="FallZone"/> under the roofs.</summary>
    [Export] public NodePath FallZonePath;
    /// <summary>Node whose <see cref="BreakablePlank"/> children are the planks of the roofs.</summary>
    [Export] public NodePath PlanksPath;
    /// <summary>Node of the visual scene whose children are the planks' meshes, with the same names.</summary>
    [Export] public NodePath VisualPlanksPath;
    /// <summary>The rotten plank of G0 the cat brings down.</summary>
    [Export] public NodePath CatPlankPath;
    /// <summary>Seconds from the start of the section to the fall of the cat's plank, counted in the physics step.</summary>
    [Export] public double CatSeconds = 1.0;
    /// <summary>The <see cref="Area3D"/> on G5 that ends the graybox.</summary>
    [Export] public NodePath FinishPath;

    private const string SectionRoofs = "roofs";

    private PlayerController _player;
    private CameraRig _rig;
    private LevelAttempt _attempt;
    private FallZone _fall;
    private Node _planks;
    private Node _visualPlanks;
    private BreakablePlank _catPlank;
    private Area3D _finish;

    private bool _loading;
    private bool _catArmed;
    private double _catClock;
    private bool _finishEntered;

    /// <summary>Raised once, in the physics step after the player enters the finish on G5.</summary>
    public event Action Finished;

    /// <summary>True once <see cref="Finished"/> has been raised.</summary>
    public bool Reached { get; private set; }

    /// <summary>The cat's plank of G0 (for the scenarios).</summary>
    public BreakablePlank CatPlank => _catPlank;

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        _attempt = GetNode<LevelAttempt>(AttemptPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _rig = GetNodeOrNull<CameraRig>(RigPath);
        _fall = GetNode<FallZone>(FallZonePath);
        _planks = GetNode(PlanksPath);
        _visualPlanks = GetNodeOrNull(VisualPlanksPath);
        _catPlank = GetNodeOrNull<BreakablePlank>(CatPlankPath);
        _finish = GetNode<Area3D>(FinishPath);

        _attempt.Caught += OnCaught;
        _attempt.SectionStarted += OnSectionStarted;
        _fall.Fallen += OnFallen;
        _finish.BodyEntered += OnFinishEntered;
        ForEachPlank(p => p.Broke += OnPlankBroke);

        // LevelAttempt connected to the root's ready in its _EnterTree, before
        // this: at our turn it has already started the section it was asked for.
        _loading = true;
        Connect(Node.SignalName.Ready, Callable.From(OnLevelReady), (uint)ConnectFlags.OneShot);
    }

    public override void _ExitTree()
    {
        if (_attempt != null)
        {
            _attempt.Caught -= OnCaught;
            _attempt.SectionStarted -= OnSectionStarted;
        }
        if (_fall != null) _fall.Fallen -= OnFallen;
        if (_finish != null) _finish.BodyEntered -= OnFinishEntered;
        if (_planks != null) ForEachPlank(p => p.Broke -= OnPlankBroke);
    }

    private void ForEachPlank(Action<BreakablePlank> action)
    {
        foreach (Node child in _planks.GetChildren())
            if (child is BreakablePlank plank) action(plank);
    }

    /// <summary>Every node is ready: with no section asked for, the roofs start their own (a new checkpoint).</summary>
    private void OnLevelReady()
    {
        if (_attempt.Section.Length == 0) _attempt.EnterSection(SectionRoofs);
        _loading = false;
    }

    /// <summary>A section starts: at load the player goes to its marker, the camera with him.</summary>
    private void OnSectionStarted(string id)
    {
        if (_loading && _attempt.FindSection(id) is { } marker)
        {
            _player.GlobalPosition = marker.GlobalPosition + Vector3.Up * 0.05f;
            _player.Velocity = Vector3.Zero;
            _player.ResetPhysicsInterpolation();
            if (_rig != null) _rig.GlobalPosition = marker.GlobalPosition;
        }
        if (id == SectionRoofs && !_catArmed && _catPlank != null)
        {
            _catArmed = true;
            _catClock = 0.0;
            SetPhysicsProcess(true);
        }
    }

    /// <summary>The cat's clock and the finish, in the physics step (G8).</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (_catArmed)
        {
            _catClock += delta;
            if (_catClock >= CatSeconds)
            {
                _catArmed = false;
                _catPlank.Break();
            }
        }
        if (_finishEntered)
        {
            _finishEntered = false;
            Reached = true;
            Finished?.Invoke();
        }
        if (!_catArmed && !_finishEntered) SetPhysicsProcess(false);
    }

    /// <summary>The player went below the roofs: the attempt is lost, the roofs start again.</summary>
    private void OnFallen(Node3D body) => _attempt.Fail();

    /// <summary>The attempt is over (a fall): the legs stop; LevelAttempt restarts the roofs.</summary>
    private void OnCaught(Node actor)
    {
        if (_rig is { FirstPerson: true }) _rig.ExitFirstPerson();
        _player.InputLocked = true;
    }

    /// <summary>The player reached G5: noted here, raised in the physics step.</summary>
    private void OnFinishEntered(Node3D body)
    {
        if (body != _player || Reached || _finishEntered || _attempt.Over) return;
        _finishEntered = true;
        SetPhysicsProcess(true);
    }

    /// <summary>A plank gave: its mesh in the visual scene goes with it.</summary>
    private void OnPlankBroke(BreakablePlank plank)
    {
        if (_visualPlanks?.GetNodeOrNull<Node3D>(plank.Name.ToString()) is { } mesh) mesh.Visible = false;
    }
}

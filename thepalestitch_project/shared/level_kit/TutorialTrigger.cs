using System;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// An area that shows one tutorial line, once, when the player is inside it
/// (CR-014). It knows neither the HUD nor the player: the level connects
/// <see cref="Triggered"/> to the HUD. The area sits on the interactables layer
/// and its mask is the player layer.
/// </summary>
[GlobalClass]
public partial class TutorialTrigger : Area3D
{
    /// <summary>Translation key of the line (a key of strings.csv).</summary>
    [Export] public string Key = "";
    /// <summary>How long the line stays on screen, in seconds.</summary>
    [Export] public float Seconds = 8f;
    /// <summary>Seconds after the trigger enters the tree before it may fire.</summary>
    [Export] public float NotBefore = 1f;

    /// <summary>While true the trigger does not fire (the level sets it during lock-picking).</summary>
    public bool Paused { get; set; }

    /// <summary>True once the line has been shown.</summary>
    public bool Shown { get; private set; }

    /// <summary>Raised once with the key and the seconds to show it.</summary>
    public event Action<string, float> Triggered;

    private int _inside;
    private float _clock;

    public override void _EnterTree()
    {
        CollisionLayer = PhysicsLayers.Interactables;
        CollisionMask = PhysicsLayers.Player;
        Monitoring = true;
        Monitorable = false;
        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;
    }

    public override void _ExitTree()
    {
        BodyEntered -= OnBodyEntered;
        BodyExited -= OnBodyExited;
    }

    private void OnBodyEntered(Node3D body) => _inside++;

    private void OnBodyExited(Node3D body) => _inside = TutorialRules.Leave(_inside);

    /// <summary>Game time runs in the physics step (G8): the delay and the check live here.</summary>
    public override void _PhysicsProcess(double delta)
    {
        _clock += (float)delta;
        if (!TutorialRules.ShouldShow(Shown, Paused, _inside > 0, _clock, NotBefore)) return;
        Shown = true;
        Triggered?.Invoke(Key, TutorialRules.SafeSeconds(Seconds));
    }

    /// <summary>Pauses or resumes every trigger that is a direct child of <paramref name="container"/>.</summary>
    public static void SetPaused(Node container, bool paused)
    {
        int n = container.GetChildCount();
        for (int i = 0; i < n; i++)
            if (container.GetChild(i) is TutorialTrigger t) t.Paused = paused;
    }
}

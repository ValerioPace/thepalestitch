using System;
using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The dam the robbers put across the drain (M2.19, CR-065, D-62; Design n. 9
/// §5): boards and sacks, all the water behind them, and a rope that holds it. It
/// counts the open drains and says what the water does when the rope is gone
/// (<see cref="Gave"/>). How many drains there are, and where, is up to the scene.
/// The water goes down in sight: it is the only explanation.
///
/// The level wounds the player, moves the bodies and lets him pass.
/// </summary>
[GlobalClass]
public partial class Dam : Node3D
{
    /// <summary>The numbers: <c>dam.tres</c>.</summary>
    [Export] public DamDef Def { get; set; }
    /// <summary>The sluices (<see cref="GrooveLock"/>) and the rope.</summary>
    [Export] public Godot.Collections.Array<NodePath> DrainPaths { get; set; } = new();
    [Export] public NodePath LinePath;

    /// <summary>Whether he is holding on to something when the water comes: the level says it.</summary>
    public Func<bool> HoldsOn { get; set; }

    /// <summary>A drain has opened: how many are.</summary>
    public event Action<int> Drained;
    /// <summary>The rope no longer holds: the boards are going. Whether it was lost.</summary>
    public event Action<bool> Giving;
    /// <summary>The dam has given, once: the health it takes, and whether the rope was lost.</summary>
    public event Action<float, bool> Gave;

    private GrooveLock[] _drains = Array.Empty<GrooveLock>();
    private TensionLine _line;
    private float _giveIn = -1f;
    private bool _lost;

    /// <summary>The sluices and the rope, for who shows or plays them.</summary>
    public System.Collections.Generic.IReadOnlyList<GrooveLock> Sluices => _drains;
    public TensionLine Line => _line;
    /// <summary>Drains, and those open.</summary>
    public int Drains => _drains.Length;
    public int Open { get; private set; }
    /// <summary>Share of the water behind the boards now, 1 = full.</summary>
    public float Level { get; private set; } = 1f;
    public bool HasGiven { get; private set; }

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        _drains = new GrooveLock[DrainPaths.Count];
        for (int i = 0; i < _drains.Length; i++) _drains[i] = GetNodeOrNull<GrooveLock>(DrainPaths[i]);
        _line = GetNodeOrNull<TensionLine>(LinePath);
        if (Def == null || _line == null || _drains.Length == 0 || Array.IndexOf(_drains, null) >= 0)
        {
            GD.PushError($"Dam {Name}: Def, LinePath and DrainPaths are needed.");
            return;
        }
        foreach (GrooveLock drain in _drains) drain.Opened += OnDrain;
        _line.Gone += OnGone;
    }

    public override void _ExitTree()
    {
        foreach (GrooveLock drain in _drains)
            if (drain != null && IsInstanceValid(drain)) drain.Opened -= OnDrain;
        if (_line != null && IsInstanceValid(_line)) _line.Gone -= OnGone;
    }

    private void OnDrain()
    {
        Open++;
        SetPhysicsProcess(true);
        Drained?.Invoke(Open);
    }

    private void OnGone(bool lost)
    {
        foreach (GrooveLock drain in _drains) drain.Stop();
        _lost = lost;
        _giveIn = Def.GiveSeconds;
        SetPhysicsProcess(true);
        Giving?.Invoke(lost);
    }

    public override void _PhysicsProcess(double delta)
    {
        float to = DamRules.Level(Open, Drains, Def.DryLevel);
        Level = Mathf.MoveToward(Level, to, (1f - Def.DryLevel) / Def.DrainSeconds * (float)delta);
        if (_giveIn >= 0f && (_giveIn -= (float)delta) < 0f) Give();
        if (Level == to && _giveIn < 0f) SetPhysicsProcess(false);
    }

    private void Give()
    {
        HasGiven = true;
        Gave?.Invoke(DamRules.Damage(Open, Drains, _lost, HoldsOn?.Invoke() ?? false,
            Def.Lethal, Def.PartEased, Def.PartEasedHeld, Def.PartCut, Def.AllCut), _lost);
    }
}

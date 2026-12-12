using System;
using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// Holds the key of the current objective and tells whoever listens when it
/// changes (CR-014). The level connects <see cref="Changed"/> to the HUD.
/// </summary>
[GlobalClass]
public partial class ObjectiveTracker : Node
{
    /// <summary>Objective at the start (a key of strings.csv); empty for none.</summary>
    [Export] public string InitialKey = "";

    /// <summary>The key of the current objective.</summary>
    public string Current { get; private set; } = "";

    /// <summary>Raised with the new key whenever the objective changes.</summary>
    public event Action<string> Changed;

    public override void _Ready() => Set(InitialKey);

    /// <summary>Sets the objective; does nothing when it is already the current one.</summary>
    public void Set(string key)
    {
        key ??= "";
        if (key == Current) return;
        Current = key;
        Changed?.Invoke(key);
    }
}

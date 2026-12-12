using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// The load test yard (M1.7, CR-035): 60 x 40 m, twelve actors, a walled graybox.
/// It is a stage for a measure, not for a game: a seed per attempt and the
/// navigation mesh baked at load, as in <see cref="GroupYard"/>, but the alarm
/// ends nothing: it is only counted, so the 60 seconds of the measure always
/// run to the end. It knows no level (Architecture §13): it uses shared/ only.
/// </summary>
public partial class LoadYard : Node3D
{
    [Export] public NodePath NavRegionPath;

    /// <summary>Alarms raised by the actors of the yard since it was loaded.</summary>
    public int Alarms { get; private set; }

    /// <summary>Who raised the first alarm and at which physics frame since the load, for the report.</summary>
    public string FirstAlarm { get; private set; } = "";

    public override void _EnterTree()
    {
        RunSeed.Begin();
        GameEvents.AlarmRaised += OnAlarm;
    }

    public override void _Ready()
    {
        NoiseBus.Reset();
        _loadedAt = Engine.GetPhysicsFrames();
        if (GetNodeOrNull<NavigationRegion3D>(NavRegionPath) is { } region)
            region.BakeNavigationMesh(false);
    }

    public override void _ExitTree()
    {
        GameEvents.AlarmRaised -= OnAlarm;
        NoiseBus.Reset();
    }

    private void OnAlarm(Node actor)
    {
        if (Alarms++ == 0) FirstAlarm = $"{actor.Name} at physics frame {Engine.GetPhysicsFrames() - _loadedAt}";
    }

    private ulong _loadedAt;
}

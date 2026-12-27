using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// The staff leaning in a niche (M2.20, CR-070; Design n. 9 §3): a
/// <see cref="PickupItem"/> that puts itself in the hands of whoever takes it
/// (<see cref="IStaffBearer"/>) and hides its look. The level has nothing to
/// wire; <see cref="PickupItem.Taken"/> is there if it wants to know.
/// </summary>
[GlobalClass]
public partial class StaffPickup : PickupItem
{
    /// <summary>The fight whose foes the staff can strike.</summary>
    [Export] public NodePath RingPath;
    /// <summary>What it looks like, hidden once taken; empty = nothing to hide.</summary>
    [Export] public NodePath LookPath;

    private IStaffBearer _hand;

    public override void _EnterTree()
    {
        // Before the base: with a hold of 0 s it is taken inside the base's own answer.
        Interacted += OnTouched;
        base._EnterTree();
        Taken += OnTaken;
    }

    public override void _ExitTree()
    {
        Interacted -= OnTouched;
        base._ExitTree();
        Taken -= OnTaken;
    }

    private void OnTouched(Node3D who) => _hand = who as IStaffBearer;

    private void OnTaken()
    {
        if (LookPath is { IsEmpty: false } && GetNodeOrNull<Node3D>(LookPath) is { } look) look.Visible = false;
        if (GetNodeOrNull<MeleeRing>(RingPath) is { } ring) _hand?.TakeStaff(ring);
        else GD.PushError($"StaffPickup {Name}: RingPath is needed.");
    }
}

using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// What the roofs see of whoever walks on them (M2.7, CR-050): the tiles at an
/// edge push it outwards, the planks and the fall zones only need to recognise
/// it. The level kit never knows the concrete character (G5), as with
/// <see cref="ISurfaceWalker"/> and <see cref="ILockpicker"/>: the body that
/// enters the areas implements it.
/// </summary>
public interface IRoofWalker
{
    /// <summary>
    /// The outside velocity the walker adds to its own in its physics step, in
    /// m/s, world axes (the drift of the tiles). <c>Vector3.Zero</c> = none.
    /// The last value set holds until the next call: a <see cref="SlipEdge"/>
    /// sets it in every physics step while the walker is inside, and sets zero
    /// when it leaves.
    /// </summary>
    void SetSlip(Vector3 velocity);

    /// <summary>
    /// × the hold of a giving plank this walker touches first (D-54: the trade
    /// is felt on the roofs). 1 = as written in the scene. Sound and rotten
    /// planks (<c>HoldSeconds</c> ≤ 0) ignore it.
    /// </summary>
    float PlankHoldFactor { get; }
}

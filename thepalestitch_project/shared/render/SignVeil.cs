using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Player;

namespace ThePaleStitch.Render;

/// <summary>
/// The signs above the heads (<c>?</c>, <c>!</c>) are drawn over everything, so
/// that a guard behind a corner still tells what he thinks. Inside a house that
/// says too much (M2.23): the sign of whoever is on another storey, or in a
/// house seen from the street, hung in the air of the room one was looking at.
///
/// A sign shows only if the storey of who wears it does: he is outside every
/// storey of a house, or on the one where the player is. The storeys are those of
/// the <see cref="RoofReveal"/>s, which decide what is seen of a house. Looks
/// only: nobody's thoughts change.
/// </summary>
[GlobalClass]
public partial class SignVeil : Node
{
    private Node3D _player;

    public override void _Process(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup(PlayerController.Group) as Node3D;
        if (_player == null) return;
        foreach (Node node in GetTree().GetNodesInGroup(MarkComponent.SignGroup))
            if (node is Node3D sign && sign.GetParent() is Node3D bearer)
                sign.Visible = RoofReveal.SameStorey(bearer.GlobalPosition, _player.GlobalPosition);
    }
}

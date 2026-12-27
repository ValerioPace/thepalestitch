using Godot;

namespace ThePaleStitch.UI;

/// <summary>
/// The staff in hand on the play screen (M2.20, CR-070): a leaning staff in
/// pale thread, shown only while he holds one. It says nothing else: how the
/// fight goes is read from the bodies.
/// </summary>
public partial class StaffMark : Control
{
    [Export] public Color Wood = new("d9d2c0");
    [Export] public float Thickness = 5f;

    public override void _Draw()
    {
        var foot = new Vector2(Size.X * 0.25f, Size.Y);
        var head = new Vector2(Size.X * 0.75f, 0f);
        Vector2 way = (head - foot).Normalized(), across = way.Orthogonal() * Thickness * 1.4f;
        DrawLine(foot, head, Wood, Thickness, true);
        // The iron ferrule: two short bands near the head.
        for (int i = 1; i <= 2; i++)
        {
            Vector2 at = head - way * (Thickness * 2.2f * i);
            DrawLine(at - across, at + across, Wood, Thickness * 0.5f, true);
        }
    }
}

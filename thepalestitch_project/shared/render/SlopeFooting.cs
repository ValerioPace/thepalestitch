using Godot;
using ThePaleStitch.Player;

namespace ThePaleStitch.Render;

/// <summary>
/// Feet on the slope of the tiles (M2.17 §5, CR-068). The ground of the game is
/// flat up to the edge of a roof while the tiles are drawn falling: this node
/// lowers the drawn body (<see cref="PlayerController.Visual"/>, its height
/// only) and the landing shadow to the drawn tiles, by the rules of
/// <see cref="RoofSlope"/>. In the air the lowering fades with the height.
///
/// Rendering only (R4, R5): it reads the position of the player and writes two
/// drawn nodes. The body, its velocity, the sensors, the body points the guards
/// look at and the head stay where the game puts them.
///
/// It runs in the physics step, after the player: both nodes are drawn by the
/// physics interpolation, and <see cref="PlayerController"/> puts the shadow
/// back on the flat roof at every step. Written in <c>_Process</c>, the shadow
/// would jump between the two heights when a frame holds several steps.
/// The strips are written by the generator (<c>dev/kitgen/RoofKitGen</c>).
/// </summary>
public partial class SlopeFooting : Node
{
    /// <summary>The strips of tiles, <see cref="RoofSlope.Pack"/>.</summary>
    [Export] public float[] Strips { get; set; } = System.Array.Empty<float>();

    /// <summary>After every body and component of the game (Guide §23.3).</summary>
    private const int AfterEverything = 1000;

    /// <summary>Fastest change of height of the drawn body, m/s: only the square ends of a strip reach it.</summary>
    private const float MaxSpeed = 6f;

    /// <summary>Lift of the landing shadow over the slope line, metres: just over the highest tile.</summary>
    private const float ShadowLift = 0.06f;

    /// <summary>How much lower than the game's the body is drawn now, metres (for the scenarios).</summary>
    public float Lowered { get; private set; }

    private RoofStrip[] _strips = System.Array.Empty<RoofStrip>();
    private Basis[] _tilts = System.Array.Empty<Basis>();
    private PlayerController _player;
    private Node3D _shadow;
    private bool _tilted;

    public override void _Ready()
    {
        ProcessPhysicsPriority = AfterEverything;
        _strips = RoofSlope.Unpack(Strips);
        _tilts = new Basis[_strips.Length];
        float angle = Mathf.Atan2(RoofSlope.Fall, RoofSlope.Width);
        for (int i = 0; i < _strips.Length; i++)
        {
            RoofStrip s = _strips[i];
            // Falling towards +Z is a turn around +X; towards +X, around −Z.
            _tilts[i] = s.AlongX ? new Basis(Vector3.Right, angle * s.Outward) : new Basis(Vector3.Back, -angle * s.Outward);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_player == null || !IsInstanceValid(_player) || !_player.IsInsideTree())
        {
            _player = GetTree().GetFirstNodeInGroup(PlayerController.Group) as PlayerController;
            _shadow = _player?.GetNodeOrNull<Node3D>("LandingShadow");
            Lowered = 0f;
            _tilted = false;
            if (_player == null) return;
        }
        Vector3 feet = _player.GlobalPosition;
        LowerBody(RoofSlope.Sink(_strips, feet.X, feet.Y, feet.Z), (float)delta);
        LowerShadow();
    }

    private void LowerBody(float wanted, float dt)
    {
        float lowered = Mathf.MoveToward(Lowered, wanted, MaxSpeed * dt);
        if (lowered == Lowered) return;
        Lowered = lowered;
        Vector3 at = _player.Visual.Position;
        at.Y = -lowered;
        _player.Visual.Position = at;
    }

    /// <summary>The shadow of this step, which the player has just put on the flat roof, goes down on the tiles.</summary>
    private void LowerShadow()
    {
        if (_shadow == null || !_shadow.Visible) return;
        Vector3 at = _shadow.GlobalPosition;
        float drop = RoofSlope.DropAt(_strips, at.X, at.Z, at.Y, out int strip);
        if (strip < 0)
        {
            if (_tilted) _shadow.GlobalBasis = Basis.Identity;
            _tilted = false;
            return;
        }
        at.Y = _strips[strip].Top - drop + ShadowLift;
        _shadow.GlobalTransform = new Transform3D(_tilts[strip], at);
        _tilted = true;
    }
}

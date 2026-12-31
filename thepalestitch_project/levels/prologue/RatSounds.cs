using Godot;
using ThePaleStitch.Audio;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// What the player hears of the rats (M2.16, revision 4), with the grammar of the maid (M2.22): paws and a
/// low squeak go round, two stretches away already, and say on which side; when something troubles them
/// <b>all of it stops at once</b>, half a second of nothing; then the shriek, and they come.
///
/// Only for the ear of the player: nothing here is a noise of the game.
/// </summary>
public partial class RatSounds : Node
{
    /// <summary>Node whose <see cref="RatNest"/> children are heard.</summary>
    [Export] public NodePath RatsPath;
    [Export] public NodePath BoardPath;
    [Export] public NodePath PlayerPath;
    /// <summary>Within this distance they are at their own volume, metres; beyond, softer by <see cref="FallDb"/> each time it doubles.</summary>
    [Export] public float NearMetres;
    [Export] public float FallDb;
    /// <summary>So many metres to one side of the view and they come from that side only.</summary>
    [Export] public float SideMetres;
    /// <summary>Seconds between two pattering steps: on their round, running, rummaging where they sleep.</summary>
    [Export] public float RoundStep;
    [Export] public float RunStep;
    [Export] public float RestStep;

    public const string PawsKey = "rat_paws", SqueakKey = "rat_squeak", ShriekKey = "rat_shriek";

    private SoundBoard _board;
    private PlayerController _player;
    private HearingProbe _probe;
    private readonly System.Collections.Generic.List<(RatNest Nest, System.Action Still, System.Action Shriek)> _nests = new();
    private float _next;
    private bool _sniffed;

    public override void _Ready()
    {
        _board = GetNode<SoundBoard>(BoardPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _probe = new HearingProbe();
        foreach (Node child in GetNode(RatsPath).GetChildren())
        {
            if (child is not RatNest nest) continue;
            System.Action still = OnStill, shriek = () => Say(ShriekKey, nest, 0f);
            nest.WentStill += still;
            nest.Shrieked += shriek;
            _nests.Add((nest, still, shriek));
        }
    }

    public override void _ExitTree()
    {
        foreach ((RatNest nest, System.Action still, System.Action shriek) in _nests)
        {
            if (!IsInstanceValid(nest)) continue;
            nest.WentStill -= still;
            nest.Shrieked -= shriek;
        }
    }

    /// <summary>The silence is the alarm.</summary>
    private void OnStill()
    {
        _board.Hush(PawsKey);
        _board.Hush(SqueakKey);
    }

    public override void _Process(double delta)
    {
        _next -= (float)delta;
        if (Nearest() is not { } nest || nest.Hushed) return;
        Rat first = First(nest);
        bool sniffs = first.Now == Rat.Mood.Roaming && nest.Sniffing;
        if (sniffs && !_sniffed) Say(SqueakKey, nest, 0f);
        _sniffed = sniffs;
        if (_next > 0f || sniffs) return;
        bool runs = first.Roused;
        _next = runs ? RunStep : first.Now == Rat.Mood.Asleep ? RestStep : RoundStep;
        Say(PawsKey, nest, first.Now == Rat.Mood.Asleep ? -6f : 0f);
    }

    /// <summary>How much softer than its own volume a nest reaches the player, dB: distance, and half of what the walls take from a noise.</summary>
    public float GainDb(RatNest nest)
    {
        Vector3 from = First(nest).GlobalPosition, ear = _player.Head.GlobalPosition;
        var patter = new NoiseEvent(from, 1f, NoiseKind.Footstep, nest);
        float walls = NoiseBus.AudibleRadius(_player.GetWorld3D().DirectSpaceState, patter, ear, _probe);
        float doublings = Mathf.Log(Mathf.Max(1f, from.DistanceTo(ear) / NearMetres)) / Mathf.Log(2f);
        return 10f * Mathf.Log(walls) / Mathf.Log(10f) - FallDb * doublings;
    }

    private void Say(string key, RatNest nest, float gainDb)
    {
        Vector3 right = GetViewport().GetCamera3D()?.GlobalBasis.X ?? Vector3.Right;
        float side = (First(nest).GlobalPosition - _player.GlobalPosition).Dot(right) / SideMetres;
        _board.CueFrom(key, GainDb(nest) + gainDb, side);
    }

    /// <summary>The one of a nest that is nearest the player and stands.</summary>
    private Rat First(RatNest nest)
    {
        Rat first = nest.Rats[0];
        foreach (Rat rat in nest.Rats)
            if (rat.Standing && (!first.Standing || Off(rat) < Off(first))) first = rat;
        return first;
    }

    private RatNest Nearest()
    {
        RatNest near = null;
        foreach ((RatNest nest, _, _) in _nests)
            if (nest.Left > 0 && nest.CanProcess() && (near == null || Off(First(nest)) < Off(First(near)))) near = nest;
        return near;
    }

    private float Off(Rat rat) => rat.GlobalPosition.DistanceSquaredTo(_player.GlobalPosition);
}

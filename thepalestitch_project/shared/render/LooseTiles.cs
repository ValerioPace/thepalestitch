using System;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Player;

namespace ThePaleStitch.Render;

/// <summary>
/// Tiles that come loose under whoever slides on the edge of a roof and roll down
/// into the street (M2.25, CR-072): one as soon as the slope takes him, then one at
/// every <see cref="Every"/> seconds. Looks only: no body, no noise of the game; the
/// sound of the level listens to <see cref="Loosened"/>.
///
/// A fixed set of meshes made once, moved in the physics step after the player,
/// scattered by a generator of its own from the seed of the attempt (G8).
/// </summary>
public partial class LooseTiles : Node3D
{
    /// <summary>Seconds between one tile and the next while he slides.</summary>
    [Export] public float Every;
    /// <summary>Seconds a tile is seen before it is gone.</summary>
    [Export] public float Seconds;

    /// <summary>A tile has come loose, there.</summary>
    public event Action<Vector3> Loosened;

    private const int Count = 6;
    /// <summary>After every body of the game (Guide §23.3).</summary>
    private const int AfterEverything = 1001;
    /// <summary>How it leaves: along the slope and up, m/s, how far aside of his feet, metres, and its tumble, radians/s.</summary>
    private const float Away = 1.7f, Up = 0.7f, Aside = 0.45f, Tumble = 9f, Gravity = 9.8f;

    private struct Piece
    {
        public Vector3 Speed, Spin;
        public float Left;
    }

    private readonly MeshInstance3D[] _looks = new MeshInstance3D[Count];
    private readonly Piece[] _pieces = new Piece[Count];
    private PlayerController _player;
    private Random _random;
    private float _clock;
    private int _next;

    /// <summary>Tiles that have come loose in this attempt (scenarios).</summary>
    public int Loosed { get; private set; }

    public override void _Ready()
    {
        ProcessPhysicsPriority = AfterEverything;
        _random = RunSeed.For("LooseTiles");
        var mesh = new BoxMesh { Size = new Vector3(0.24f, 0.05f, 0.32f) };
        mesh.Material = new StandardMaterial3D { AlbedoColor = new Color(0.52f, 0.27f, 0.18f), Roughness = 0.9f };
        for (int i = 0; i < Count; i++)
        {
            _looks[i] = new MeshInstance3D { Name = $"Tile{i}", Mesh = mesh, TopLevel = true, Visible = false };
            AddChild(_looks[i]);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        for (int i = 0; i < Count; i++)
            if (_looks[i].Visible) Fall(i, dt);
        if (_player == null || !IsInstanceValid(_player) || !_player.IsInsideTree())
        {
            _player = GetTree().GetFirstNodeInGroup(PlayerController.Group) as PlayerController;
            if (_player == null) return;
        }
        if (!_player.Sliding || !_player.IsOnFloor())
        {
            _clock = 0f;
            return;
        }
        if (_clock <= 0f) Loosen();
        _clock += dt;
        if (_clock >= Every) _clock = 0f;
    }

    private void Loosen()
    {
        int i = _next;
        _next = (_next + 1) % Count;
        Vector3 way = _player.Drift.Normalized(), aside = way.Cross(Vector3.Up);
        Vector3 at = _player.Visual.GlobalPosition + aside * (Aside * Spread()) + Vector3.Up * 0.08f;
        _pieces[i] = new Piece
        {
            Speed = way * (Away * (1f + 0.3f * Spread())) + aside * (0.3f * Spread()) + Vector3.Up * Up,
            Spin = new Vector3(Spread(), 0.4f * Spread(), Spread()) * Tumble,
            Left = Seconds,
        };
        _looks[i].GlobalPosition = at;
        _looks[i].Visible = true;
        _looks[i].ResetPhysicsInterpolation();
        Loosed++;
        Loosened?.Invoke(at);
    }

    private void Fall(int i, float dt)
    {
        ref Piece piece = ref _pieces[i];
        piece.Left -= dt;
        if (piece.Left <= 0f)
        {
            _looks[i].Visible = false;
            return;
        }
        piece.Speed += Vector3.Down * (Gravity * dt);
        _looks[i].GlobalPosition += piece.Speed * dt;
        _looks[i].Rotation += piece.Spin * dt;
    }

    private float Spread() => 2f * _random.NextSingle() - 1f;
}

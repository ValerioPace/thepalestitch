using System;
using Godot;
using ThePaleStitch.Audio;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Render;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Levels.Prologue;

/// <summary>
/// What the player hears on the roofs and in the market (M2.25, CR-069): the lead
/// and the tiles underfoot, the landing, a tile that comes loose, a plank that
/// creaks and gives, the bow that is drawn, the arrow that leaves, passes and
/// sticks, the wound, the shouts, the gutter, the drain. The sound says where they
/// are and what they are about to do.
///
/// It only listens to what already happens, like <see cref="MaidSounds"/>: nothing
/// here is a noise of the game, nobody hears it, no random number is drawn. The
/// footsteps and the drain are the board's own (<see cref="SoundBoard"/>).
/// </summary>
public partial class RoofSounds : Node
{
    [Export] public NodePath BoardPath;
    [Export] public NodePath PlayerPath;
    [Export] public NodePath PlanksPath;
    [Export] public NodePath FallZonePath;
    [Export] public NodePath ArrowsPath;
    /// <summary>The nodes whose <see cref="ArcherPost"/> children draw their bows.</summary>
    [Export] public Godot.Collections.Array<NodePath> ArcherPaths = new();
    /// <summary>The <see cref="RoofPursuit"/> nodes whose men shout.</summary>
    [Export] public Godot.Collections.Array<NodePath> PursuitPaths = new();
    [Export] public NodePath GutterPath;
    /// <summary>The loose tiles of the visual scene.</summary>
    [Export] public NodePath TilesPath;
    /// <summary>An arrow nearer than this to his head is heard passing, metres.</summary>
    [Export] public float PassMetres;

    private const string LeadStep = "step_lead", Landing = "landing", TileLoose = "tile_loose", PlankCreak = "plank_creak", PlankBreak = "plank_break",
        BowDraw = "bow_draw", ArrowLoose = "arrow_loose", ArrowPass = "arrow_pass", ArrowStick = "arrow_stick",
        WoundCry = "wound", FallCry = "fall_cry", Gutter = "gutter";

    /// <summary>One group of pursuers, and whether they had lost him.</summary>
    private sealed class Chase
    {
        public RoofPursuit Men;
        public Action Shouts;
        public bool Lost;
    }

    private SoundBoard _board;
    private PlayerController _player;
    private Node _planks;
    private FallZone _fall;
    private ArrowPool _arrows;
    private ArcherPost[] _archers = Array.Empty<ArcherPost>();
    private Chase[] _chases = Array.Empty<Chase>();
    private SlideDescent _gutter;
    private LooseTiles _tiles;
    private bool[] _passed = Array.Empty<bool>();
    private float _health = float.PositiveInfinity;

    public override void _Ready()
    {
        _board = GetNode<SoundBoard>(BoardPath);
        _player = GetNode<PlayerController>(PlayerPath);
        _planks = GetNode(PlanksPath);
        foreach (Node child in _planks.GetChildren())
            if (child is BreakablePlank plank)
            {
                plank.Stepped += OnPlankStepped;
                plank.Broke += OnPlankBroke;
            }
        _fall = GetNode<FallZone>(FallZonePath);
        _fall.Fallen += OnFallen;
        _arrows = GetNode<ArrowPool>(ArrowsPath);
        _passed = new bool[_arrows.Size];
        _arrows.Loosed += OnLoosed;
        _arrows.Ended += OnArrowEnded;
        var archers = new System.Collections.Generic.List<ArcherPost>();
        foreach (NodePath path in ArcherPaths)
            foreach (Node child in GetNode(path).GetChildren())
                if (child is ArcherPost archer)
                {
                    archer.Drawn += OnDrawn;
                    archers.Add(archer);
                }
        _archers = archers.ToArray();
        _chases = new Chase[PursuitPaths.Count];
        for (int i = 0; i < _chases.Length; i++)
        {
            var chase = new Chase { Men = GetNode<RoofPursuit>(PursuitPaths[i]) };
            chase.Shouts = () => Shout(chase.Men);
            chase.Men.SetOut += chase.Shouts;
            chase.Men.AtTheEnd += chase.Shouts;
            _chases[i] = chase;
        }
        _gutter = GetNode<SlideDescent>(GutterPath);
        _gutter.Started += OnGutter;
        _gutter.Landed += OnGutterLeft;
        _tiles = GetNodeOrNull<LooseTiles>(TilesPath);
        if (_tiles != null) _tiles.Loosened += OnTileLoose;
        NoiseBus.Emitted += OnNoise;
        GameEvents.HealthChanged += OnHealth;
    }

    public override void _ExitTree()
    {
        NoiseBus.Emitted -= OnNoise;
        GameEvents.HealthChanged -= OnHealth;
        if (_planks != null && IsInstanceValid(_planks))
            foreach (Node child in _planks.GetChildren())
                if (child is BreakablePlank plank)
                {
                    plank.Stepped -= OnPlankStepped;
                    plank.Broke -= OnPlankBroke;
                }
        if (_fall != null && IsInstanceValid(_fall)) _fall.Fallen -= OnFallen;
        if (_arrows != null && IsInstanceValid(_arrows))
        {
            _arrows.Loosed -= OnLoosed;
            _arrows.Ended -= OnArrowEnded;
        }
        foreach (ArcherPost archer in _archers)
            if (IsInstanceValid(archer)) archer.Drawn -= OnDrawn;
        foreach (Chase chase in _chases)
        {
            if (chase == null || !IsInstanceValid(chase.Men)) continue;
            chase.Men.SetOut -= chase.Shouts;
            chase.Men.AtTheEnd -= chase.Shouts;
        }
        if (_gutter != null && IsInstanceValid(_gutter))
        {
            _gutter.Started -= OnGutter;
            _gutter.Landed -= OnGutterLeft;
        }
        if (_tiles != null && IsInstanceValid(_tiles)) _tiles.Loosened -= OnTileLoose;
    }

    /// <summary>The ground underfoot, the arrows that pass near, the men who find him again.</summary>
    public override void _Process(double delta)
    {
        _board.StepsAs(_player.CurrentSurface == SurfaceType.Tiles && !_player.Sliding ? LeadStep : null);
        Vector3 head = _player.Head.GlobalPosition;
        for (int i = 0; i < _passed.Length; i++)
        {
            if (_passed[i] || !_arrows.InFlight(i)) continue;
            Vector3 at = _arrows.PositionOf(i);
            if (at.DistanceTo(head) > PassMetres) continue;
            _passed[i] = true;
            _board.CueAt(ArrowPass, at);
        }
        foreach (Chase chase in _chases)
        {
            if (chase.Lost && chase.Men.Sees) Shout(chase.Men);
            chase.Lost = chase.Men.Lost;
        }
    }

    private void OnNoise(NoiseEvent noise)
    {
        if (noise.Kind == NoiseKind.Impact && noise.Source == _player) _board.Cue(Landing);
    }

    private void OnTileLoose(Vector3 at) => _board.Cue(TileLoose);

    private void OnPlankStepped(BreakablePlank plank) => _board.Cue(PlankCreak);

    private void OnPlankBroke(BreakablePlank plank)
    {
        _board.Hush(PlankCreak);
        _board.Cue(PlankBreak);
    }

    private void OnDrawn(ArcherPost archer, bool on)
    {
        if (on) _board.CueAt(BowDraw, archer.Bow);
    }

    private void OnLoosed(int arrow)
    {
        _passed[arrow] = false;
        _board.CueAt(ArrowLoose, _arrows.FromOf(arrow));
    }

    private void OnArrowEnded(int arrow, bool struck)
    {
        if (!struck && _arrows.ArrowShown(arrow)) _board.CueAt(ArrowStick, _arrows.PositionOf(arrow));
    }

    /// <summary>He cries out when health goes; the first value of an attempt is no wound.</summary>
    private void OnHealth(float value, float max)
    {
        if (value < Mathf.Min(_health, max)) _board.Cue(WoundCry);
        _health = value;
    }

    private void OnFallen(Node3D body) => _board.Cue(FallCry);

    private void OnGutter(CharacterBody3D body) => _board.Cue(Gutter);

    private void OnGutterLeft(CharacterBody3D body)
    {
        _board.Hush(Gutter);
        _board.Cue(Landing);
    }

    private void Shout(RoofPursuit men) => _board.CueAt(SoundBoard.ShoutKey, men.FirstFeet);
}

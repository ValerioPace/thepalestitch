using System.Collections.Generic;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;
using ThePaleStitch.LevelKit;

namespace ThePaleStitch.Player;

/// <summary>
/// The cutthroat. Moves relative to the isometric camera, makes noise with
/// every step according to stance, floor and garb, and knows how visible he is.
///
/// Stance: creeping is a toggle (press the sneak key once to start, once to
/// stop); running is held, and on release the chosen stance comes back. While
/// the legs are locked by an action (a lock, first person) the stance is
/// <see cref="Stance.Busy"/>, which does not touch the chosen one.
///
/// Jump and breath (M2.7, CR-050, CR-063): the jump is off unless the level
/// turns on <see cref="JumpEnabled"/> (the roofs); the breath holds everywhere
/// and only matters at zero, when the held run walks until it is back to the
/// threshold. Their numbers are in <c>jump.tres</c> and <c>stamina.tres</c>.
///
/// Health (M2.14, CR-063): whole at the start of every attempt, only wounds
/// take it away (<see cref="Wound"/>). After a wound he staggers for a moment:
/// he can still walk, creep and jump, but not run. Whoever runs the attempt
/// listens to <see cref="GameEvents.HealthChanged"/>: at zero he is dead.
///
/// Staff (M2.20, CR-070): none until someone puts it in his hands
/// (<see cref="TakeStaff"/>). Without it there is no <see cref="StaffArm"/>, the
/// strike key is not read, Space does nothing on the ground, and every step is
/// exactly as before.
/// </summary>
public partial class PlayerController : CharacterBody3D, IPerceivable, ISurfaceWalker, ILockpicker, IRoofWalker, IArrowTarget, IMeleeTarget, IStaffBearer
{
    public const string Group = "player";

    public enum Stance
    {
        Sneak,
        Walk,
        Run,
        /// <summary>Legs locked by an action in progress (lock, first person).</summary>
        Busy,
    }

    [ExportGroup("Speed (m/s)")]
    [Export] public float SneakSpeed = 1.6f;
    [Export] public float WalkSpeed = 3.2f;
    [Export] public float RunSpeed = 5.6f;
    [Export] public float Acceleration = 14f;

    [ExportGroup("Footstep noise radius (m)")]
    [Export] public float SneakNoise = 1.5f;
    [Export] public float WalkNoise = 4.5f;
    [Export] public float RunNoise = 9.0f;

    [ExportGroup("Visibility by stance")]
    [Export] public float SneakVisibility = 0.75f;
    [Export] public float WalkVisibility = 1.0f;
    [Export] public float RunVisibility = 1.15f;
    /// <summary>During an action in first person. Neutral by decision D-03.</summary>
    [Export] public float BusyVisibility = 1.0f;

    [ExportGroup("Seconds between footsteps")]
    [Export] public float SneakStep = 0.62f;
    [Export] public float WalkStep = 0.45f;
    [Export] public float RunStep = 0.30f;

    [ExportGroup("Jump and breath (M2.7)")]
    /// <summary>The numbers of the jump: <c>shared/player/jump.tres</c>.</summary>
    [Export] public JumpDef Jump { get; set; }
    /// <summary>The numbers of the breath: <c>shared/player/stamina.tres</c>.</summary>
    [Export] public StaminaDef Stamina { get; set; }
    /// <summary>What the trade changes on the roofs (D-54): <c>shared/player/trade_traits.tres</c>.</summary>
    [Export] public TradeTraitsDef Traits { get; set; }

    /// <summary>The numbers of the health: <c>shared/player/health.tres</c>.</summary>
    [Export] public HealthDef Health { get; set; }

    /// <summary>The numbers of the staff: <c>shared/player/staff.tres</c> (M2.20).</summary>
    [Export] public StaffDef Staff { get; set; }
    /// <summary>What the staff looks like in his hands: held at the origin, pointing up.</summary>
    [Export] public PackedScene StaffVisual { get; set; }

    /// <summary>
    /// Whether Space jumps. Off unless the level turns it on (the roofs, M2.7):
    /// in the street a jump would open shortcuts. Off, the jump key is not even
    /// read and the landing shadow is hidden.
    /// </summary>
    public bool JumpEnabled { get; set; }

    /// <summary>Breath now, points (0..<see cref="StaminaMax"/>).</summary>
    public float StaminaValue { get; private set; }

    /// <summary>Most breath of this character: 85 + 5 × Sinew (D-48).</summary>
    public float StaminaMax { get; private set; }

    /// <summary>Out of breath: from zero until the breath is back to the threshold, Shift only walks.</summary>
    public bool Exhausted { get; private set; }

    /// <summary>True once the second wind of the trade has been taken in this attempt (D-54).</summary>
    public bool SecondWindUsed { get; private set; }

    /// <summary>Health now, points (0..<see cref="HealthMax"/>).</summary>
    public float HealthValue { get; private set; }

    /// <summary>Health at the start of the attempt.</summary>
    public float HealthMax { get; private set; }

    /// <summary>Seconds of stagger left after a wound: until zero, a held Shift only walks.</summary>
    public float StaggerLeft { get; private set; }

    /// <summary>What the rats upon him leave of his pace (M2.16, revision 4).</summary>
    public float PaceShare { get; private set; } = 1f;

    /// <summary>He gets his breath back at once, up to this share of all he has; never less than what he has now.</summary>
    public void CatchBreath(float share)
    {
        StaminaValue = Mathf.Max(StaminaValue, StaminaMax * share);
        Exhausted = StaminaRules.Exhausted(Exhausted, StaminaValue, Stamina.RecoverAt);
    }

    /// <summary>Breath he loses under water, points per second, whatever he does; 0 = he is not (M2.16, revision 4 §4).</summary>
    public float Drain { get; set; }

    public void Hamper(float paceShare) => PaceShare = paceShare;

    /// <summary>Wounds taken in this attempt (scenarios).</summary>
    public int WoundCount { get; private set; }

    /// <summary>Jumps taken since the scene started (scenarios).</summary>
    public int JumpCount { get; private set; }

    /// <summary>True between a take-off and the landing.</summary>
    public bool Airborne => _jump != JumpPhase.None;

    /// <summary>Set by cutscenes and first-person actions to freeze the legs.</summary>
    public bool InputLocked { get; set; }

    public Stance CurrentStance { get; private set; } = Stance.Walk;

    /// <summary>The creeping toggle chosen by the player. Survives runs and actions.</summary>
    public bool SneakToggled { get; private set; }

    /// <summary>0 = unseen, 1 = fully lit. Light, garb, trade and stance together (HUD eye: mean of the body).</summary>
    public float Visibility { get; private set; }

    /// <summary>Visibility factor of the current stance (0.75 creeping … 1.15 running).</summary>
    public float StanceVisibility { get; private set; } = 1f;

    /// <summary>Horizontal speed, m/s: movement catches the eye.</summary>
    public float GroundSpeed => new Vector2(Velocity.X, Velocity.Z).Length();

    /// <summary>True while creeping: the body points and the felt presence shrink.</summary>
    public bool Crouched => CurrentStance == Stance.Sneak;

    public int BodyPointCount => PerceptionRules.Body.Length;

    /// <summary>World position of body point <paramref name="index"/> (CR-023), following posture and facing.</summary>
    public Vector3 BodyPointWorld(int index)
    {
        BodyPoint point = PerceptionRules.Body[index];
        Vector3 right = Visual != null ? Visual.GlobalBasis.X.Normalized() : Vector3.Right;
        return GlobalPosition + Vector3.Up * PerceptionRules.PointHeight(point, Crouched) + right * point.Side;
    }

    public PerceivableKind Kind => PerceivableKind.Intruder;

    public bool IsTorso(int index) => PerceptionRules.Body[index].Torso;

    /// <summary>How bright body point <paramref name="index"/> looks to a guard, 0..1 (D-05).</summary>
    public float PointSalience(int index) =>
        PerceptionRules.Salience(_sensor.PointLight(index), Profile.VisibilityMultiplier, StanceVisibility);

    /// <summary>0..1, how loud the last footsteps were. Decays; drives the HUD.</summary>
    public float NoiseLevel { get; private set; }

    public SurfaceType CurrentSurface => _surfaces.Count > 0 ? TopSurface().Surface : SurfaceType.Cobble;

    /// <summary>Radius of the last footstep as emitted (after the ambient mask), metres.</summary>
    public float LastNoiseRadius { get; private set; }

    public LightSensor Sensor => _sensor;

    /// <summary>The interactable in reach, or null.</summary>
    public Interactable Focus { get; private set; }

    public CharacterProfile Profile { get; private set; }

    // ILockpicker (CR-014): the lock reads the profile of the character, as the prologue did.
    float ILockpicker.LockpickSeconds => Profile.LockpickSeconds;
    float ILockpicker.NoiseMultiplier => Profile.NoiseMultiplier;
    Node3D ILockpicker.NoiseSource => this;

    public Node3D Head { get; private set; }
    public Camera3D FirstPersonCamera { get; private set; }
    public Node3D Visual { get; private set; }

    private const float NoiseForFullMeter = 12f;
    /// <summary>Lift of the landing shadow over the surface it lies on, metres: no z-fighting.</summary>
    private const float ShadowLift = 0.02f;
    /// <summary>How far he sways while he staggers, radians, and how fast (presentation).</summary>
    private const float SwayAngle = 0.35f, SwayRate = 22f;

    /// <summary>How fast the body turns into a swing, 1/s (presentation).</summary>
    private const float SwingTurnRate = 25f;
    /// <summary>The staff in hand (presentation): where it is held, how it leans when carried, raised and brought down (radians), and the share of the rise after which it comes down.</summary>
    private static readonly Vector3 StaffHand = new(0.34f, 0.95f, -0.18f);
    private const float StaffCarried = -0.25f, StaffRaised = 0.9f, StaffDown = -1.75f, DownFrom = 0.72f;

    private enum JumpPhase { None, TakingOff, InAir }

    private readonly List<SurfaceZone> _surfaces = new();
    private LightSensor _sensor;
    private Area3D _probe;
    private float _bodyHeight;
    private float _stepTimer;
    private float _gravity;

    private float _sinceGround = JumpRules.Never;
    private float _sincePress = JumpRules.Never;
    private JumpPhase _jump;
    private Vector3 _slip;
    private float _slipScale;
    private float _landingScale;
    private float _secondWind;
    private float _staggerScale;
    private float _jumpCostScale;
    private float _roofRestScale;
    private float _sentStamina = float.NaN;
    private float _sentStaminaMax = float.NaN;
    private RayCast3D _groundRay;
    private Node3D _shadow;
    private StaffArm _arm;
    private Node3D _staffLook;

    public override void _Ready()
    {
        AddToGroup(Group);
        AddToGroup(Perceivables.Group);
        Head = GetNode<Node3D>("Head");
        _bodyHeight = GetNode<CollisionShape3D>("Collision").Shape is CapsuleShape3D capsule ? capsule.Height : 0f;
        // The head turns with the mouse, between physics steps: no interpolation lag.
        Head.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        FirstPersonCamera = GetNode<Camera3D>("Head/FirstPersonCamera");
        Visual = GetNode<Node3D>("Visual");
        _sensor = GetNode<LightSensor>("LightSensor");
        _probe = GetNode<Area3D>("InteractProbe");
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

        Profile = GameState.Instance?.Profile ?? CharacterProfile.Default();
        if (Visual is Mannequin mannequin)
            mannequin.Apply(Profile.Dye);

        _groundRay = GetNode<RayCast3D>("GroundRay");
        _shadow = GetNode<Node3D>("LandingShadow");
        _shadow.Visible = false;
        if (Jump == null) GD.PushError($"{Name}: no JumpDef (shared/player/jump.tres) in Jump.");
        if (Stamina == null) GD.PushError($"{Name}: no StaminaDef (shared/player/stamina.tres) in Stamina.");
        StaminaMax = Stamina == null ? 0f : StaminaRules.Max(Stamina.BaseMax, Stamina.MaxPerSinew, Profile.Sinew);
        StaminaValue = StaminaMax;

        if (Traits == null) GD.PushError($"{Name}: no TradeTraitsDef (shared/player/trade_traits.tres) in Traits.");
        string trade = Profile.TradeId;
        if (Health == null) GD.PushError($"{Name}: no HealthDef (shared/player/health.tres) in Health.");
        HealthMax = Health?.Max ?? 0f;
        HealthValue = HealthMax;
        _staggerScale = Traits?.Of(Traits.StaggerScale, trade, 1f) ?? 1f;
        _jumpCostScale = Traits?.Of(Traits.JumpCostScale, trade, 1f) ?? 1f;
        _roofRestScale = Traits?.Of(Traits.RoofRestScale, trade, 1f) ?? 1f;
        _slipScale = Traits?.Of(Traits.SlipScale, trade, 1f) ?? 1f;
        PlankHoldFactor = Traits?.Of(Traits.PlankHoldScale, trade, 1f) ?? 1f;
        _landingScale = Traits?.Of(Traits.LandingNoiseScale, trade, 1f) ?? 1f;
        _secondWind = Traits?.Of(Traits.SecondWind, trade, 0f) ?? 0f;
        BiteScale = Traits?.Of(Traits.BiteScale, trade, 1f) ?? 1f;
        if (Staff == null) GD.PushError($"{Name}: no StaffDef (shared/player/staff.tres) in Staff.");
    }

    // IMeleeTarget, IStaffBearer (M2.20).
    public bool Alive => !HealthRules.Dead(HealthValue);
    public float BiteScale { get; private set; } = 1f;

    /// <summary>Whether he holds a staff: only then he can strike and step back.</summary>
    public bool HasStaff => _arm != null;
    public bool Armed => HasStaff;

    /// <summary>The staff in his hands, or null.</summary>
    public StaffArm Arm => _arm;

    /// <summary>
    /// Puts a staff in his hands: a new one if he has one already. The pickup
    /// calls it, and the level that starts him with the staff.
    /// </summary>
    public void TakeStaff(MeleeRing ring)
    {
        if (Staff == null || Traits == null || ring == null) return;
        string trade = Profile.TradeId;
        _arm = new StaffArm(Staff, ring, Traits.Of(Traits.StaffRecoverScale, trade, 1f),
            Traits.Of(Traits.StepCostScale, trade, 1f),
            new StaffBlow(Traits.Of(Traits.ManBlowWeight, trade, 1f), Traits.Of(Traits.OpenBlowWeight, trade, 1f)));
        if (_staffLook == null && StaffVisual != null)
        {
            _staffLook = StaffVisual.Instantiate<Node3D>();
            _staffLook.Position = StaffHand;
            Visual.AddChild(_staffLook);
        }
        if (_staffLook != null) _staffLook.Visible = true;
        PoseStaff();
        GameEvents.Staff(true);
    }

    /// <summary>The staff leaves his hands: broken, or laid down.</summary>
    public void DropStaff()
    {
        if (_arm == null) return;
        _arm = null;
        if (_staffLook != null) _staffLook.Visible = false;
        GameEvents.Staff(false);
    }

    /// <summary>× the hold of a giving plank touched first (IRoofWalker, D-54), from the trade.</summary>
    public float PlankHoldFactor { get; private set; } = 1f;

    /// <summary>The drift of the tiles (IRoofWalker): only its horizontal part counts, × the trade's factor (D-54).</summary>
    public void SetSlip(Vector3 velocity) => _slip = new Vector3(velocity.X, 0f, velocity.Z) * _slipScale;

    /// <summary>The drift he stands in now, m/s, on the flat; zero off the tiles (presentation, M2.25).</summary>
    public Vector3 Drift => _slip;

    /// <summary>Whether the tiles carry him.</summary>
    public bool Sliding => _slip != Vector3.Zero;

    // IArrowTarget (M2.14): what an archer sees, and what an arrow does.
    public Vector3 Feet => GlobalPosition;
    public Vector3 Crown => GlobalPosition + Vector3.Up * (_bodyHeight * (Crouched ? PerceptionRules.CrouchScale : 1f));
    public Vector3 Chest => BodyPointWorld(PerceptionRules.ChestIndex);
    public Vector3 Motion => Velocity;
    public bool InAir => Airborne;
    /// <summary>The light on the chest alone decides, not garb or stance: in shadow is a place (Design n. 6 §4).</summary>
    public bool InShadow => _sensor.PointLight(PerceptionRules.ChestIndex) < PerceptionRules.LitAt;

    /// <summary>A wound: health goes and he staggers. Dead, nothing more happens to him.</summary>
    public void Wound(float damage, float staggerSeconds)
    {
        if (HealthRules.Dead(HealthValue)) return;
        HealthValue = HealthRules.Wound(HealthValue, damage);
        StaggerLeft = Mathf.Max(StaggerLeft, HealthRules.Stagger(staggerSeconds, _staggerScale));
        WoundCount++;
        if (staggerSeconds > 0f) _arm?.Falter();
        GameEvents.Health(HealthValue, HealthMax);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        Vector2 input = InputLocked
            ? Vector2.Zero
            : Input.GetVector(InputActions.MoveLeft, InputActions.MoveRight, InputActions.MoveForward, InputActions.MoveBack);
        float yaw = CameraRig.Current?.Yaw ?? Mathf.DegToRad(45f);
        Vector3 direction = new Vector3(input.X, 0f, input.Y).Rotated(Vector3.Up, yaw);

        bool grounded = IsOnFloor();
        // With a staff in hand (M2.20): the swing or the step he is in, before anything moves.
        if (_arm != null) TickStaff(direction, grounded, dt);
        bool swinging = _arm is { Swinging: true };

        // Out of breath, a held Shift walks (D-48); staggering too (M2.14), and swinging (M2.20).
        CurrentStance = InputLocked ? Stance.Busy
            : Input.IsActionPressed(InputActions.Run) ? (StaminaRules.CanRun(Exhausted) && StaggerLeft <= 0f && !swinging ? Stance.Run : Stance.Walk)
            : SneakToggled ? Stance.Sneak
            : Stance.Walk;

        Vector3 wanted = direction * SpeedOf(CurrentStance);
        if (swinging) wanted *= Staff.StrikeMoveScale;
        wanted *= PaceShare;
        Vector3 velocity = Velocity;
        velocity.X = Mathf.MoveToward(velocity.X, wanted.X, Acceleration * dt);
        velocity.Z = Mathf.MoveToward(velocity.Z, wanted.Z, Acceleration * dt);
        if (_arm is { Stepping: true }) velocity = _arm.StepVelocity;
        else if (_arm is { StepOver: true }) velocity = wanted;
        velocity.Y = grounded ? 0f : Velocity.Y - _gravity * dt;
        bool jumped = TakesJump(grounded, dt);
        if (jumped)
        {
            velocity.Y = JumpRules.TakeOff(Jump.Push);
            _jump = JumpPhase.TakingOff;
            JumpCount++;
            StaminaValue = StaminaRules.Spend(StaminaValue, StaminaRules.JumpCost(Stamina.JumpCost, _jumpCostScale));
            TakeSecondWind();
        }
        Move(velocity);
        UpdateLanding();

        bool moving = new Vector2(Velocity.X, Velocity.Z).Length() > 0.3f;
        if (swinging)
            Visual.Rotation = new Vector3(0f, Mathf.LerpAngle(Visual.Rotation.Y, _arm.AimYaw, 1f - Mathf.Exp(-SwingTurnRate * dt)), 0f);
        else if (moving && _arm is not { Stepping: true })
        {
            float facing = Mathf.Atan2(-Velocity.X, -Velocity.Z);
            Visual.Rotation = new Vector3(0f, Mathf.LerpAngle(Visual.Rotation.Y, facing, 1f - Mathf.Exp(-12f * dt)), 0f);
        }
        Sway(dt);
        float crouch = CurrentStance == Stance.Sneak ? 0.82f : 1f;
        Visual.Scale = Visual.Scale.Lerp(new Vector3(1f, crouch, 1f), 1f - Mathf.Exp(-10f * dt));

        if (_arm != null) PoseStaff();
        UpdateFootsteps(moving, dt);
        UpdateStamina(moving, dt);
        UpdateVisibility();
        UpdateFocus();
        UpdateShadow();

        GameEvents.Player(new GameEvents.PlayerStatus(Visibility, NoiseLevel,
            StanceKeys[(int)CurrentStance], SurfaceZone.NameKey(CurrentSurface),
            Focus != null && !InputLocked ? Focus.PromptKey : ""));
    }

    /// <summary>
    /// A step of the staff in hand (M2.20): the keys are read here and nowhere
    /// else. Space steps back only where it does not jump.
    /// </summary>
    private void TickStaff(Vector3 direction, bool grounded, float dt)
    {
        bool strike = !InputLocked && Input.IsActionJustPressed(InputActions.Attack);
        bool step = !InputLocked && !JumpEnabled && Input.IsActionJustPressed(InputActions.Jump);
        _arm.Tick(GlobalPosition, Visual.Rotation.Y, direction, strike, step, grounded && !JumpEnabled, Exhausted, dt);
        if (_arm.Spent > 0f)
        {
            StaminaValue = StaminaRules.Spend(StaminaValue, _arm.Spent);
            TakeSecondWind();
        }
        if (!_arm.Blew) return;
        float heard = NoiseBus.Emit(GlobalPosition, _arm.StruckNow > 0 ? Staff.HitNoise : Staff.SwingNoise, NoiseKind.Impact, this);
        LastNoiseRadius = heard;
        NoiseLevel = Mathf.Max(NoiseLevel, Mathf.Clamp(heard / NoiseForFullMeter, 0f, 1f));
        if (!_arm.Broken) return;
        MeleeRing ring = _arm.Ring;
        DropStaff();
        ring.BreakStaff();
    }

    /// <summary>The staff follows the swing: back over the shoulder, then down in front (presentation).</summary>
    private void PoseStaff()
    {
        if (_staffLook == null) return;
        float pitch = _arm.Now switch
        {
            StaffArm.Phase.Rising when _arm.Share < DownFrom => Mathf.Lerp(StaffCarried, StaffRaised, Mathf.SmoothStep(0f, 1f, _arm.Share / DownFrom)),
            StaffArm.Phase.Rising => Mathf.Lerp(StaffRaised, StaffDown, (_arm.Share - DownFrom) / (1f - DownFrom)),
            StaffArm.Phase.Recovering => Mathf.Lerp(StaffDown, StaffCarried, Mathf.SmoothStep(0.5f, 1f, _arm.Share)),
            _ => StaffCarried,
        };
        _staffLook.Rotation = new Vector3(pitch, 0f, 0f);
    }

    /// <summary>The stagger of a wound runs out, and the body sways with it: nothing to do without one.</summary>
    private void Sway(float dt)
    {
        if (StaggerLeft <= 0f) return;
        StaggerLeft = HealthRules.Recover(StaggerLeft, dt);
        float tilt = StaggerLeft > 0f ? SwayAngle * Mathf.Sin(StaggerLeft * SwayRate) : 0f;
        Visual.Rotation = new Vector3(0f, Visual.Rotation.Y, tilt);
    }

    /// <summary>Translation keys by stance, built once (sent to the HUD every step).</summary>
    private static readonly string[] StanceKeys = System.Array.ConvertAll(
        System.Enum.GetValues<Stance>(), s => $"STANCE_{s.ToString().ToUpperInvariant()}");

    public override void _UnhandledInput(InputEvent @event)
    {
        if (InputLocked) return;
        if (@event.IsActionPressed(InputActions.Sneak))
        {
            SneakToggled = !SneakToggled;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Focus != null && @event.IsActionPressed(InputActions.Interact))
        {
            Focus.Interact(this);
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// Advances the two helps of the jump and says whether it starts now. Off,
    /// the key is not read and both timers stay unstarted.
    /// </summary>
    private bool TakesJump(bool grounded, float dt)
    {
        if (!JumpEnabled || Jump == null)
        {
            _sinceGround = JumpRules.Never;
            _sincePress = JumpRules.Never;
            return false;
        }
        bool pressed = !InputLocked && Input.IsActionJustPressed(InputActions.Jump);
        _sinceGround = JumpRules.SinceGround(_sinceGround, grounded, dt);
        _sincePress = JumpRules.SincePress(_sincePress, pressed, dt);
        if (!JumpRules.Takes(JumpEnabled, InputLocked, _sinceGround, _sincePress, Jump.CoyoteSeconds, Jump.BufferSeconds))
            return false;
        // One press, one jump; and no second jump from the coyote time.
        _sinceGround = JumpRules.Never;
        _sincePress = JumpRules.Never;
        return true;
    }

    /// <summary>
    /// Moves the body with its own velocity plus the drift of the tiles. The
    /// drift is not integrated into the velocity that accelerates and brakes:
    /// without a drift the step is exactly as before M2.7.
    /// </summary>
    private void Move(Vector3 velocity)
    {
        if (_slip == Vector3.Zero)
        {
            Velocity = velocity;
            MoveAndSlide();
            return;
        }
        Velocity = velocity + _slip;
        MoveAndSlide();
        Velocity = WithoutSlip(Velocity, _slip, IsOnWall());
    }

    /// <summary>
    /// The own velocity after a move with drift. With nothing in the way the
    /// drift comes out whole; against a wall only the part of it that survived
    /// the slide is taken away, so a body pressed on a wall does not keep a
    /// ghost speed away from it.
    /// </summary>
    private static Vector3 WithoutSlip(Vector3 slid, Vector3 slip, bool onWall)
    {
        if (!onWall) return new Vector3(slid.X - slip.X, slid.Y, slid.Z - slip.Z);
        float speed = slip.Length();
        Vector3 along = slip / speed;
        float kept = Mathf.Clamp(slid.X * along.X + slid.Z * along.Z, 0f, speed);
        return new Vector3(slid.X - along.X * kept, slid.Y, slid.Z - along.Z * kept);
    }

    /// <summary>After the move: a jump that left the ground and touches it again lands with a thud.</summary>
    private void UpdateLanding()
    {
        if (_jump == JumpPhase.None) return;
        bool onFloor = IsOnFloor();
        if (_jump == JumpPhase.TakingOff)
        {
            // A take-off that never left the ground (a low ceiling) makes no landing.
            _jump = onFloor ? JumpPhase.None : JumpPhase.InAir;
            return;
        }
        if (!onFloor) return;
        _jump = JumpPhase.None;
        float heard = NoiseBus.Emit(GlobalPosition, Jump.LandingNoise * _landingScale, NoiseKind.Impact, this);
        LastNoiseRadius = heard;
        NoiseLevel = Mathf.Max(NoiseLevel, Mathf.Clamp(heard / NoiseForFullMeter, 0f, 1f));
    }

    /// <summary>Breath of the step (D-48), and the event when it changes.</summary>
    private void UpdateStamina(bool moving, float dt)
    {
        if (Stamina == null) return;
        Effort effort = StaminaRules.EffortOf(CurrentStance == Stance.Run, CurrentStance == Stance.Walk, moving);
        float rate = StaminaRules.Rate(effort, Stamina.RunCostPerSecond, Stamina.WalkGainPerSecond,
            StaminaRules.RestGain(Stamina.RestGainPerSecond, _roofRestScale, JumpEnabled));
        // Nobody gets his breath back while he swings or springs away (M2.20).
        if (_arm is { Now: not StaffArm.Phase.Ready }) rate = Mathf.Min(rate, 0f);
        if (Drain > 0f) rate = -Drain;
        StaminaValue = StaminaRules.Advance(StaminaValue, StaminaMax, rate, dt);
        TakeSecondWind();
        Exhausted = StaminaRules.Exhausted(Exhausted, StaminaValue, Stamina.RecoverAt);
        if (StaminaValue == _sentStamina && StaminaMax == _sentStaminaMax) return;
        _sentStamina = StaminaValue;
        _sentStaminaMax = StaminaMax;
        GameEvents.Stamina(StaminaValue, StaminaMax);
    }

    /// <summary>At the first zero of the attempt a trade with a second wind gets its breath back (D-54).</summary>
    private void TakeSecondWind()
    {
        if (!StaminaRules.TakesSecondWind(StaminaValue, _secondWind, SecondWindUsed)) return;
        StaminaValue = Mathf.Min(_secondWind, StaminaMax);
        SecondWindUsed = true;
    }

    /// <summary>
    /// The disc on the first body under the feet, only with the jump on
    /// (presentation: it changes nothing of the game). The ray is a child node,
    /// updated here: no query is built and nothing is allocated.
    /// </summary>
    private void UpdateShadow()
    {
        if (!JumpEnabled)
        {
            if (_shadow.Visible) _shadow.Visible = false;
            return;
        }
        _groundRay.ForceRaycastUpdate();
        if (!_groundRay.IsColliding())
        {
            if (_shadow.Visible) _shadow.Visible = false;
            return;
        }
        _shadow.GlobalPosition = _groundRay.GetCollisionPoint() + _groundRay.GetCollisionNormal() * ShadowLift;
        if (_shadow.Visible) return;
        _shadow.Visible = true;
        _shadow.ResetPhysicsInterpolation();
    }

    public void EnterSurface(SurfaceZone zone)
    {
        if (!_surfaces.Contains(zone)) _surfaces.Add(zone);
    }

    public void ExitSurface(SurfaceZone zone) => _surfaces.Remove(zone);

    /// <summary>Radius of a footstep right now, before the ambient mask.</summary>
    public float FootstepRadius()
    {
        float surface = _surfaces.Count > 0 ? TopSurface().NoiseMultiplier : SurfaceZone.Loudness(SurfaceType.Cobble);
        return NoiseOf(CurrentStance) * surface * Profile.NoiseMultiplier;
    }

    private void UpdateFootsteps(bool moving, float dt)
    {
        NoiseLevel = Mathf.MoveToward(NoiseLevel, 0f, dt * 1.2f);
        if (!moving || !IsOnFloor())
        {
            _stepTimer = 0f;
            return;
        }

        _stepTimer -= dt;
        if (_stepTimer > 0f) return;
        _stepTimer = StepOf(CurrentStance);

        float heard = NoiseBus.Emit(GlobalPosition, FootstepRadius(), NoiseKind.Footstep, this);
        LastNoiseRadius = heard;
        NoiseLevel = Mathf.Max(NoiseLevel, Mathf.Clamp(heard / NoiseForFullMeter, 0f, 1f));
    }

    private void UpdateVisibility()
    {
        StanceVisibility = CurrentStance switch
        {
            Stance.Sneak => SneakVisibility,
            Stance.Run => RunVisibility,
            Stance.Busy => BusyVisibility,
            _ => WalkVisibility,
        };
        Visibility = Mathf.Clamp(_sensor.Exposure * Profile.VisibilityMultiplier * StanceVisibility, 0f, 1f);
    }

    private void UpdateFocus()
    {
        Interactable best = null;
        float bestDistance = float.MaxValue;
        foreach (Area3D area in _probe.GetOverlappingAreas())
        {
            if (area is not Interactable { Enabled: true } candidate) continue;
            float distance = candidate.GlobalPosition.DistanceSquaredTo(GlobalPosition);
            if (distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }
        Focus = best;
    }

    private SurfaceZone TopSurface()
    {
        SurfaceZone top = _surfaces[0];
        foreach (SurfaceZone zone in _surfaces)
            if (zone.Priority > top.Priority) top = zone;
        return top;
    }

    private float SpeedOf(Stance stance) => stance switch
    {
        Stance.Sneak => SneakSpeed,
        Stance.Run => RunSpeed,
        _ => WalkSpeed,
    };

    private float NoiseOf(Stance stance) => stance switch
    {
        Stance.Sneak => SneakNoise,
        Stance.Run => RunNoise,
        _ => WalkNoise,
    };

    private float StepOf(Stance stance) => stance switch
    {
        Stance.Sneak => SneakStep,
        Stance.Run => RunStep,
        _ => WalkStep,
    };
}

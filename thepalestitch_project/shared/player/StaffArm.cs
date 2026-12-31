using Godot;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Rules;
using Flat = System.Numerics.Vector2;

namespace ThePaleStitch.Player;

/// <summary>
/// The staff in the hands of the player (M2.20, CR-070; ORDINE M2.20 §2): the
/// swing, the step back, whom a blow meets. It exists only while he holds a
/// staff, so without one nothing of this runs and no key is read.
///
/// It is no node and has no step of its own: <see cref="PlayerController"/>
/// advances it at the start of his physics step (G8) and applies what it says.
/// One thing at a time: a swing cannot be taken back, and no step starts before
/// it is over. That is when he is open.
/// </summary>
public sealed class StaffArm
{
    public enum Phase
    {
        Ready,
        /// <summary>The staff goes up: the blow has not landed yet.</summary>
        Rising,
        /// <summary>After the blow: open.</summary>
        Recovering,
        Stepping,
    }

    /// <summary>Two feet this far apart in height do not meet, metres.</summary>
    private const float HeightSlack = 1.2f;
    /// <summary>A time is over within this much, seconds: 21 steps are 0.35 s.</summary>
    private const float Tick0 = 1e-4f;

    private readonly StaffDef _def;
    private readonly float _recoverScale, _stepCostScale;
    private readonly StaffBlow _blow;
    private float _left, _total;
    private float _sinceStrike = JumpRules.Never, _sinceStep = JumpRules.Never;
    private Flat _aim = new(0f, -1f);
    /// <summary>Whom the swing was aimed at, if he was open when it began (D-63).</summary>
    private IMeleeFoe _open;

    /// <param name="def">The numbers of the staff.</param>
    /// <param name="ring">The fight whose foes it can strike.</param>
    /// <param name="recoverScale">× the seconds after the blow, from the trade.</param>
    /// <param name="stepCostScale">× the breath of a step, from the trade.</param>
    /// <param name="blow">What a blow of his counts for on a man, from the trade.</param>
    public StaffArm(StaffDef def, MeleeRing ring, float recoverScale, float stepCostScale, StaffBlow blow)
    {
        _def = def;
        Ring = ring;
        _recoverScale = recoverScale;
        _stepCostScale = stepCostScale;
        _blow = blow;
    }

    public MeleeRing Ring { get; }
    public Phase Now { get; private set; }
    public bool Swinging => Now is Phase.Rising or Phase.Recovering;
    public bool Stepping => Now == Phase.Stepping;
    /// <summary>The first step of physics after a step back: he keeps none of its speed.</summary>
    public bool StepOver { get; private set; }

    /// <summary>How far the present phase is, 0..1.</summary>
    public float Share => _total > 0f ? Mathf.Clamp(1f - _left / _total, 0f, 1f) : 1f;

    /// <summary>Where the swing goes, as the yaw of the body.</summary>
    public float AimYaw => Mathf.Atan2(-_aim.X, -_aim.Y);
    /// <summary>Velocity of the step, m/s.</summary>
    public Vector3 StepVelocity { get; private set; }

    /// <summary>Breath spent in this step of physics.</summary>
    public float Spent { get; private set; }
    /// <summary>A blow has landed or cut the air in this step of physics, and how many it struck.</summary>
    public bool Blew { get; private set; }
    public int StruckNow { get; private set; }
    /// <summary>The staff broke with the blow of this step of physics.</summary>
    public bool Broken { get; private set; }

    /// <summary>Swings, blows landed, steps and men felled with this staff.</summary>
    public int Swings { get; private set; }
    public int Hits { get; private set; }
    public int Steps { get; private set; }
    public int MenFelled { get; private set; }

    /// <summary>One step of physics.</summary>
    /// <param name="feet">Where he stands.</param>
    /// <param name="yaw">Where his body looks.</param>
    /// <param name="keys">Where the movement keys point in the world, length 0..1.</param>
    /// <param name="strike">The strike key went down.</param>
    /// <param name="step">The step key went down.</param>
    /// <param name="mayStep">He stands on the ground, where nobody jumps.</param>
    /// <param name="winded">Out of breath: the swing is slow, and there is no step.</param>
    public void Tick(Vector3 feet, float yaw, Vector3 keys, bool strike, bool step, bool mayStep, bool winded, float dt)
    {
        Spent = 0f;
        Blew = StepOver = false;
        StruckNow = 0;
        _sinceStrike = JumpRules.SincePress(_sinceStrike, strike, dt);
        _sinceStep = JumpRules.SincePress(_sinceStep, step, dt);
        var facing = new Flat(-Mathf.Sin(yaw), -Mathf.Cos(yaw));

        if (Now != Phase.Ready)
        {
            _left -= dt;
            if (_left > Tick0) return;
            switch (Now)
            {
                case Phase.Rising:
                    Land(feet);
                    Begin(Phase.Recovering, MeleeRules.Seconds(_def.RecoverSeconds, winded, _def.WindedScale) * _recoverScale);
                    return;
                case Phase.Stepping:
                    StepVelocity = Vector3.Zero;
                    StepOver = true;
                    break;
            }
            Now = Phase.Ready;
        }

        // A step first: whoever pressed both wanted to be away.
        if (_sinceStep <= _def.BufferSeconds && mayStep && !winded)
        {
            _sinceStep = _sinceStrike = JumpRules.Never;
            Flat way = MeleeRules.StepWay(new Flat(keys.X, keys.Z), facing);
            StepVelocity = new Vector3(way.X, 0f, way.Y) * (_def.StepMetres / _def.StepSeconds);
            Spent = _def.StepCost * _stepCostScale;
            Steps++;
            Begin(Phase.Stepping, _def.StepSeconds);
        }
        else if (_sinceStrike <= _def.BufferSeconds)
        {
            _sinceStrike = _sinceStep = JumpRules.Never;
            _aim = Aim(feet, facing);
            Spent = _def.StrikeCost;
            Swings++;
            Begin(Phase.Rising, MeleeRules.Seconds(_def.StrikeSeconds, winded, _def.WindedScale));
        }
    }

    /// <summary>
    /// A wound that makes him stagger: the swing he had begun is lost, and the
    /// breath with it. He is as open as after a blow.
    /// </summary>
    public void Falter()
    {
        if (Now == Phase.Rising) Begin(Phase.Recovering, _def.RecoverSeconds * _recoverScale);
        _sinceStrike = JumpRules.Never;
    }

    private void Begin(Phase phase, float seconds)
    {
        Now = phase;
        _left = _total = seconds;
    }

    /// <summary>Where the body looks, or the nearest foe if he is near enough to that.</summary>
    private Flat Aim(Vector3 feet, Flat facing)
    {
        Flat from = ToFlat(feet), best = facing;
        IMeleeFoe mark = null;
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < Ring.Foes.Count; i++)
        {
            IMeleeFoe foe = Ring.Foes[i];
            if (!foe.Standing || Mathf.Abs(foe.Place.Y - feet.Y) > HeightSlack) continue;
            Flat to = ToFlat(foe.Place);
            float far = Flat.Distance(from, to);
            if (far >= nearest || far < 0.01f || !MeleeRules.Sweeps(from, facing, to, _def.AimHelpMetres, 2f * _def.AimHelpDegrees)) continue;
            nearest = far;
            mark = foe;
            best = (to - from) / far;
        }
        _open = mark != null && mark.OpenTo(feet) ? mark : null;
        return best;
    }

    /// <summary>The blow: every man in the sweep with no wall in between, and of the animals the nearest; the others draw back (M2.16, revision 4).</summary>
    private void Land(Vector3 feet)
    {
        Blew = true;
        Flat from = ToFlat(feet);
        IMeleeFoe prey = null;
        for (int i = 0; i < Ring.Foes.Count; i++)
        {
            IMeleeFoe foe = Ring.Foes[i];
            if (!foe.IsMan && Meets(foe, feet, from) && (prey == null || foe.Place.DistanceSquaredTo(feet) < prey.Place.DistanceSquaredTo(feet))) prey = foe;
        }
        for (int i = 0; i < Ring.Foes.Count; i++)
        {
            IMeleeFoe foe = Ring.Foes[i];
            if (!Meets(foe, feet, from)) continue;
            if (!foe.IsMan && foe != prey)
            {
                foe.Flinch(feet);
                continue;
            }
            StruckNow++;
            Hits++;
            if (!foe.Struck(feet, _blow with { Chosen = ReferenceEquals(foe, _open) }) || !foe.IsMan) continue;
            MenFelled++;
            if (MeleeRules.Breaks(MenFelled, _def.MenPerStaff))
            {
                Broken = true;
                return;
            }
        }
    }

    private bool Meets(IMeleeFoe foe, Vector3 feet, Flat from) =>
        foe.Standing && Mathf.Abs(foe.Place.Y - feet.Y) <= HeightSlack
        && MeleeRules.Sweeps(from, _aim, ToFlat(foe.Place), _def.Reach, _def.ArcDegrees) && Ring.Clear(feet, foe.Place);

    private static Flat ToFlat(Vector3 v) => new(v.X, v.Z);
}

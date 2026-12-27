using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the roofs of Woolgate (M2.7, CR-050, D-54): a reference run
/// G0–G5 for every trade, the careless ones that must fall, the trades on the
/// tiles, the plank and the breath, no shortcut between the roofs, the restart
/// after a fall, "Resume" from the roofs, and the jump switched off outside
/// them. The bot drives the real input (move, run, jump) one physics step at a
/// time; coordinates are those of <c>levels/prologue/rooftops.tscn</c>
/// (briefing of step 3).
/// </summary>
public static partial class Scenarios
{
    /// <summary>The four trades of the catalogue, in the order of revision 2 of the order.</summary>
    private static readonly string[] RoofTrades = { "roofrat", "cutpurse", "garrotter", "poisoner" };

    /// <summary>Height under which the fall zone takes the player (order §4.3).</summary>
    private const float RoofFallTop = 4.2f;

    /// <summary>Seconds a run of the roofs may last at most.</summary>
    private const double RoofRunLimit = 60.0;

    /// <summary>Seconds a careless try is given to fall.</summary>
    private const double RoofFallLimit = 6.0;

    /// <summary>Delay of the reaction on the tiles (revision 2: 0.70 s for every trade).</summary>
    private const double RoofTileDelay = 0.70;

    /// <summary>Metres from the open edge where the player stands on the tiles in <c>roofs_trades</c>, inside the 0.8 m band.</summary>
    private const float RoofTileStand = 0.55f;

    /// <summary>The nearer standing point of <c>roofs_trades</c>, metres from the edge (M2.18): here the Roof-rat falls too; with slip × 0.6 he was saved.</summary>
    private const float RoofTileNearer = 0.45f;

    /// <summary>Breath under which the bot rests before a long run-up.</summary>
    private const float RoofRestBelow = 0.999f;

    // Landmarks of the roofs (rooftops.tscn; briefing of step 3).
    private static readonly Vector3 RoofG0Inside = new(14f, 4.45f, -14.5f);
    private static readonly Vector3 RoofG1Landing = new(14f, 5.05f, -8.5f);
    private static readonly Vector3 RoofSoundFoot = new(6.3f, 5.05f, -9.6f);
    private static readonly Vector3 RoofSoundTop = new(1.5f, 6.05f, -9.6f);
    private static readonly Vector3 RoofG2Turn = new(-4.2f, 6.05f, -9.6f);
    private static readonly Vector3 RoofG2RunUp = new(-4.6f, 6.05f, -5.5f);
    private static readonly Vector3 RoofG3Landing = new(-13.5f, 5.05f, -5.5f);
    private static readonly Vector3 RoofG3RunUp = new(-17.5f, 5.05f, -4.6f);
    private static readonly Vector3 RoofG4Landing = new(-17.5f, 5.05f, -17.3f);
    private static readonly Vector3 RoofG4RunUp = new(-15.3f, 5.05f, -18.5f);
    private static readonly Vector3 RoofG5Inside = new(-31f, 5.05f, -18.5f);
    private static readonly Vector3 RoofRottenFoot = new(6.5f, 5.05f, -4.3f);
    private static readonly Vector3 RoofRottenTop = new(1.5f, 6.05f, -4.3f);

    /// <summary>One try on the roofs: how it ended, and what the bot saw.</summary>
    private sealed record RoofOutcome(string Trade, int Seed, bool Reached, bool Fell, double Seconds, string Story,
        double PlankContact, float PlankHold, float BreathLeft, int Jumps);

    // ------------------------------------------------------------------ bot

    /// <summary>
    /// A player of the roofs: steers with the real move actions, holds Shift to
    /// run, taps Space to jump, one physics step at a time. It knows the fall
    /// (<see cref="LevelAttempt.Caught"/> with no actor) and the finish
    /// (<see cref="RooftopsLevel.Reached"/>).
    /// </summary>
    private sealed class RoofBot
    {
        public readonly ScenarioContext C;
        public readonly RooftopsLevel Level;
        public readonly LevelAttempt Attempt;
        public readonly PlayerController Player;
        public bool Fell;
        public double Time;
        public double FellAt = -1;
        private readonly List<string> _story = new();
        private int _jumpRelease;

        public RoofBot(ScenarioContext c, RooftopsLevel level)
        {
            C = c;
            Level = level;
            Attempt = level.GetNode<LevelAttempt>("Attempt");
            Player = c.Player;
            Attempt.Caught += _ =>
            {
                if (Fell) return;
                Fell = true;
                FellAt = Time;
            };
        }

        /// <summary>He goes on after the chandler's roof, to the drain (M2.15).</summary>
        public bool ToTheDrain;

        public bool Over => Fell || (ToTheDrain ? Level.Escaped : Level.Reached);

        /// <summary>Presses or lets go the interact key, through the input pipeline.</summary>
        public static void Interact(bool on) => Input.ParseInputEvent(new InputEventAction { Action = InputActions.Interact, Pressed = on });
        public string Story => string.Join(" → ", _story);

        public void Log(string what) =>
            _story.Add(FormattableString.Invariant($"{Time:0.00}s {what} ({Player.GlobalPosition.X:0.00}; {Player.GlobalPosition.Y:0.00}; {Player.GlobalPosition.Z:0.00})"));

        public bool Near(Vector3 point, float within = 0.3f) => ScenarioContext.Flat(Player.GlobalPosition, point) <= within;

        /// <summary>One physics step; a jump pressed in the step before is released.</summary>
        public async Task Tick()
        {
            await C.Frames(1);
            Time += ScenarioContext.Step;
            if (_jumpRelease > 0 && --_jumpRelease == 0) Input.ActionRelease(InputActions.Jump);
        }

        public void Run(bool on)
        {
            if (on) Input.ActionPress(InputActions.Run); else Input.ActionRelease(InputActions.Run);
        }

        public void PressJump()
        {
            Input.ActionPress(InputActions.Jump);
            _jumpRelease = 3;
        }

        public void Steer(Vector3 point)
        {
            Vector3 to = point - Player.GlobalPosition;
            to.Y = 0;
            if (to.Length() < 0.05f) ReleaseMovement();
            else PressTowards(to.Normalized());
        }

        public void Stop()
        {
            ReleaseMovement();
            Run(false);
        }

        /// <summary>
        /// Goes to <paramref name="point"/>, running or walking; with
        /// <paramref name="jumpWhen"/> it jumps once, the first step the
        /// condition holds, and arrives only after landing. False on a fall,
        /// on the finish, or out of time.
        /// </summary>
        public async Task<bool> Go(Vector3 point, bool run, double limit, Func<PlayerController, bool> jumpWhen = null, float within = 0.3f)
        {
            bool jumped = jumpWhen == null;
            while (true)
            {
                if (Over || Time > limit) { Stop(); return false; }
                bool landed = jumped && !Player.Airborne && Player.IsOnFloor();
                if (landed && Near(point, within)) break;
                Run(run);
                Steer(point);
                if (!jumped && jumpWhen(Player))
                {
                    jumped = true;
                    PressJump();
                    Log("jump");
                }
                await Tick();
            }
            Stop();
            return true;
        }

        /// <summary>Stands still for <paramref name="seconds"/>, or until a fall.</summary>
        public async Task Stand(double seconds)
        {
            Stop();
            double until = Time + seconds;
            while (Time < until && !Over) await Tick();
        }

        /// <summary>Stands still until the breath is full again (a prudent player before a long run-up).</summary>
        public async Task Rest(double limit)
        {
            Stop();
            while (!Over && Time < limit && Player.StaminaValue < Player.StaminaMax * RoofRestBelow) await Tick();
        }

        /// <summary>Waits up to <paramref name="seconds"/> for the fall (or the finish).</summary>
        public async Task AwaitEnd(double seconds)
        {
            double until = Time + seconds;
            while (Time < until && !Over) await Tick();
            Stop();
        }
    }

    /// <summary>Puts the profile's trade to <paramref name="trade"/> (the player reads it at its _Ready).</summary>
    private static void SetRoofTrade(string trade)
    {
        CharacterProfile profile = GameState.Instance.Profile.Clone();
        profile.TradeId = trade;
        GameState.Instance.CommitProfile(profile);
    }

    /// <summary>
    /// Waits for any scene change of the router to end: a restart after a fall
    /// or a passage from the dormer must not replace a scene the scenario loads
    /// itself (the scenarios load scenes directly, outside the router's queue).
    /// </summary>
    private static async Task SettleRouter(ScenarioContext c)
    {
        for (int i = 0; i < 20 * Engine.PhysicsTicksPerSecond && SceneRouter.Instance is { Busy: true }; i++) await c.Frames(1);
    }

    /// <summary>
    /// Loads the roofs from their start with <paramref name="trade"/>; the level, or null.
    /// Without <paramref name="threats"/> the archers and the pursuers stay quiet (M2.14): the bare route of M2.7.
    /// </summary>
    private static async Task<RooftopsLevel> LoadRoofs(ScenarioContext c, string trade, int seed = ScenarioContext.DefaultSeed, bool threats = false)
    {
        SetRoofTrade(trade);
        await SettleRouter(c);
        await c.Load(RooftopsLevel.ScenePath, seed);
        await c.Frames(6);
        var level = c.Scene as RooftopsLevel;
        if (!threats) level?.CalmTheStreet();
        return level;
    }

    /// <summary>Puts the player at <paramref name="at"/>, still, with the camera on him.</summary>
    private static void PutOnRoof(ScenarioContext c, Vector3 at)
    {
        c.Player.GlobalPosition = at;
        c.Player.Velocity = Vector3.Zero;
        c.Player.ResetPhysicsInterpolation();
    }

    /// <summary>The plank under <c>Roofs/Planks</c> with this name.</summary>
    private static BreakablePlank RoofPlank(RooftopsLevel level, string name) => level.GetNode<BreakablePlank>($"Roofs/Planks/{name}");

    /// <summary>
    /// The reference route G0–G5 (Design n. 6): the jump G0 → G1, the sound
    /// plank G1 → G2, the alley G2 → G3, the run-up G3 → G4, the giving plank
    /// G4 → G5 at a run. It walks between the jumps and rests before the two
    /// long run-ups, as a prudent player does. With <paramref name="walkTheLastPlank"/>
    /// the giving plank is walked (the negative of <c>roofs_reference</c>).
    /// </summary>
    private static async Task<RoofOutcome> RoofReferenceRun(ScenarioContext c, string trade, int seed, bool walkTheLastPlank)
    {
        RooftopsLevel level = await LoadRoofs(c, trade, seed);
        if (level == null) return new RoofOutcome(trade, seed, false, false, 0, "no roofs", 0, 0, 0, 0);
        var bot = new RoofBot(c, level);
        BreakablePlank yielding = RoofPlank(level, "YieldingPlank");
        var sensor = yielding.GetNode<Area3D>("Sensor");
        double touched = -1, left = -1;
        void OnEnter(Node3D body) { if (body == bot.Player && touched < 0) touched = bot.Time; }
        void OnExit(Node3D body) { if (body == bot.Player && touched >= 0 && left < 0) left = bot.Time; }
        sensor.BodyEntered += OnEnter;
        sensor.BodyExited += OnExit;
        try
        {
            double limit = RoofRunLimit;
            bool ok = await bot.Go(RoofG0Inside, false, limit);
            bot.Log("G0");
            ok = ok && await bot.Go(RoofG1Landing, true, limit, p => p.GlobalPosition.Z >= -12.6f, within: 0.6f);
            bot.Log("G1");
            ok = ok && await bot.Go(RoofSoundFoot, false, limit);
            ok = ok && await bot.Go(RoofSoundTop, false, limit);
            bot.Log("G2 by the sound plank");
            ok = ok && await bot.Go(RoofG2Turn, false, limit);
            ok = ok && await bot.Go(RoofG2RunUp, false, limit);
            ok = ok && await bot.Go(RoofG3Landing, true, limit, p => p.GlobalPosition.X <= -6.6f, within: 1.2f);
            bot.Log("G3 over the alley");
            ok = ok && await bot.Go(RoofG3RunUp, false, limit);
            if (ok) await bot.Rest(limit);
            ok = ok && await bot.Go(RoofG4Landing, true, limit, p => p.GlobalPosition.Z <= -10.8f, within: 1.2f);
            bot.Log("G4 after the run-up");
            ok = ok && await bot.Go(RoofG4RunUp, false, limit);
            if (ok) await bot.Rest(limit);
            bot.Log("on the giving plank");
            if (ok) await bot.Go(RoofG5Inside, !walkTheLastPlank, limit);
            await bot.AwaitEnd(1.0);
            bot.Log(level.Reached ? "G5, the chandler's shop" : bot.Fell ? "fell" : "stopped");
        }
        finally
        {
            bot.Stop();
            if (GodotObject.IsInstanceValid(sensor))
            {
                sensor.BodyEntered -= OnEnter;
                sensor.BodyExited -= OnExit;
            }
        }
        double contact = touched < 0 ? -1 : (left < 0 ? bot.Time : left) - touched;
        return new RoofOutcome(trade, seed, level.Reached && !bot.Fell, bot.Fell, bot.Time, bot.Story,
            contact, yielding.Hold, bot.Player.StaminaValue, bot.Player.JumpCount);
    }

    // ------------------------------------------------ roofs_reference

    /// <summary>
    /// A3 with revision 2. The reference route G0–G5, 10 seeds (<c>--runs</c>)
    /// for each of the four trades: every run reaches the chandler's shop with
    /// no fall. It also measures how long the player stands on the giving plank
    /// G4 → G5 against its hold (the margin, briefing of step 3). With
    /// <c>--negative</c> the giving plank is walked: every run falls and the
    /// checks must fail.
    /// </summary>
    private static async Task RoofsReference(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        int runs = Runs();
        try
        {
            foreach (string trade in RoofTrades)
            {
                var outcomes = new List<RoofOutcome>();
                for (int i = 0; i < runs; i++)
                    outcomes.Add(await RoofReferenceRun(c, trade, ScenarioContext.DefaultSeed + i, ScenarioContext.Negative));
                int reached = outcomes.Count(o => o.Reached);
                RoofOutcome first = outcomes[0];
                c.Check($"{trade}: the ground of the roofs is tiles, as loud as cobbles (M2.14)",
                    c.Player.CurrentSurface == SurfaceType.Tiles && SurfaceZone.Loudness(SurfaceType.Tiles) == SurfaceZone.Loudness(SurfaceType.Cobble), $"{c.Player.CurrentSurface}");
                c.Check($"{trade}: the reference reaches G5 {runs} times out of {runs}", reached == runs,
                    FormattableString.Invariant($"{reached}/{runs}; first: {first.Story}"));
                double contactMax = outcomes.Where(o => o.PlankContact >= 0).Select(o => o.PlankContact).DefaultIfEmpty(-1).Max();
                c.Note(FormattableString.Invariant(
                    $"{trade}: {reached}/{runs} reached, {first.Seconds:0.0} s, {first.Jumps} jumps, breath left {first.BreathLeft:0}; giving plank held {contactMax:0.000} s of {first.PlankHold:0.00} s (margin {first.PlankHold - contactMax:0.000} s)"));
                c.Check($"{trade}: the runs are the same seed by seed (no guard, no chance)",
                    outcomes.Select(o => o.Story).Distinct().Count() == 1, $"{outcomes.Select(o => o.Story).Distinct().Count()} stories");
                if (!ScenarioContext.Negative)
                    c.Check($"{trade}: the giving plank holds the run with a margin", contactMax > 0 && contactMax < first.PlankHold,
                        FormattableString.Invariant($"{contactMax:0.000} s on it, hold {first.PlankHold:0.00} s"));
            }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ roofs_planks_are_wood

    /// <summary>
    /// M2.14, step 1b: the planks are wood and are heard as wood over the tiles
    /// (planks 1.25 where they hold, creaking boards 1.60 where they give), and
    /// the wood goes with the plank that breaks. With <c>--negative</c> the
    /// zones are switched off first: the checks must fail.
    /// </summary>
    private static async Task RoofsPlanksAreWood(ScenarioContext c)
    {
        foreach ((string name, SurfaceType wood) in new[]
        {
            ("CatPlank", SurfaceType.Wood), ("SoundPlank", SurfaceType.Wood),
            ("RottenPlank", SurfaceType.CreakingWood), ("YieldingPlank", SurfaceType.CreakingWood),
        })
        {
            RooftopsLevel level = await LoadRoofs(c, GameState.Instance.Profile.TradeId);
            c.Check($"{name}: the roofs are loaded", level != null);
            if (level == null) return;
            PlayerController p = c.Player;
            float tiles = p.FootstepRadius();
            BreakablePlank plank = RoofPlank(level, name);
            var zone = plank.GetNode<SurfaceZone>("Surface");
            if (ScenarioContext.Negative) zone.Monitoring = false;
            var box = (BoxShape3D)plank.GetNode<CollisionShape3D>("Shape").Shape;
            PutOnRoof(c, plank.GlobalPosition + plank.GlobalBasis.Y * (box.Size.Y / 2f + 0.02f));
            SurfaceType heard = SurfaceType.Tiles;
            float radius = 0f;
            for (int i = 0; i < 6 && heard != wood; i++)
            {
                await c.Frames(1);
                heard = p.CurrentSurface;
                radius = p.FootstepRadius();
            }
            c.Check($"{name}: underfoot it is {wood}, not tiles", heard == wood, $"{heard}");
            c.Check(FormattableString.Invariant($"{name}: heard {SurfaceZone.Loudness(wood):0.00} times as far as tiles"),
                Mathf.Abs(radius - tiles * SurfaceZone.Loudness(wood)) < 0.01f, FormattableString.Invariant($"{radius:0.00} m against {tiles:0.00} m"));
            plank.Break();
            await c.Frames(4);
            c.Check($"{name}: broken, the wood is gone with it", plank.Broken && p.CurrentSurface == SurfaceType.Tiles && !zone.Monitoring, $"{p.CurrentSurface}");
        }
        await SettleRouter(c);
    }

    // ------------------------------------------------ roofs_careless

    /// <summary>
    /// A3. Four careless players for each trade, each from a fresh load: onto the
    /// rotten plank G1 → G2; over the giving plank at a walk; standing still on
    /// the tiles of G1's south edge; the 4 m jump G3 → G4 at a walk. Every one
    /// falls (the attempt is lost with no actor) and none reaches G5. With
    /// <c>--negative</c> each does the right thing instead (sound plank, a run,
    /// a step back, a run-up): nobody falls and the checks must fail.
    /// </summary>
    private static async Task RoofsCareless(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        bool careful = ScenarioContext.Negative;
        try
        {
            foreach (string trade in RoofTrades)
            {
                // The rotten plank.
                RoofBot bot = await CarelessBot(c, trade, careful ? RoofSoundFoot : RoofRottenFoot);
                if (bot == null) return;
                await bot.Go(careful ? RoofSoundTop : RoofRottenTop, false, RoofFallLimit);
                await bot.AwaitEnd(2.0);
                CheckFell(c, $"{trade}: onto the rotten plank", bot);

                // The giving plank at a walk.
                bot = await CarelessBot(c, trade, RoofG4RunUp);
                await bot.Go(RoofG5Inside, careful, RoofFallLimit + 4);
                await bot.AwaitEnd(2.0);
                CheckFell(c, $"{trade}: the giving plank at a walk", bot, FormattableString.Invariant($"hold {RoofPlank(bot.Level, "YieldingPlank").Hold:0.00} s"));

                // Standing on the tiles of G1's south edge (Z −3), 0.4 m from it.
                bot = await CarelessBot(c, trade, new Vector3(10f, 5.05f, -3.4f));
                if (careful) await bot.Go(new Vector3(10f, 5.05f, -6f), false, 2.0);
                await bot.Stand(RoofFallLimit);
                CheckFell(c, $"{trade}: standing on the tiles", bot);

                // The 4 m jump at a walk (G3 → G4).
                bot = await CarelessBot(c, trade, RoofG3RunUp);
                await bot.Go(RoofG4Landing, careful, RoofFallLimit, p => p.GlobalPosition.Z <= -10.8f, within: 1.2f);
                await bot.AwaitEnd(2.0);
                CheckFell(c, $"{trade}: the 4 m jump at a walk", bot, $"{bot.Player.JumpCount} jumps");
            }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    private static async Task<RoofBot> CarelessBot(ScenarioContext c, string trade, Vector3 at)
    {
        RooftopsLevel level = await LoadRoofs(c, trade);
        c.Check($"{trade}: the roofs are loaded", level != null, c.Scene?.SceneFilePath);
        if (level == null) return null;
        PutOnRoof(c, at);
        await c.Frames(2);
        return new RoofBot(c, level);
    }

    private static void CheckFell(ScenarioContext c, string name, RoofBot bot, string extra = "")
    {
        c.Check($"{name}: falls", bot.Fell && !bot.Level.Reached,
            FormattableString.Invariant($"fell {bot.Fell} at {bot.FellAt:0.00} s, at ({bot.Player.GlobalPosition.X:0.00}; {bot.Player.GlobalPosition.Y:0.00}; {bot.Player.GlobalPosition.Z:0.00}) {extra}"));
    }

    // ------------------------------------------------ roofs_trades

    /// <summary>
    /// Revision 2 (D-54). The trade is felt on the roofs, with the same input
    /// for all: standing on the tiles of G1's south edge, the centre
    /// <see cref="RoofTileStand"/> from it, the player reacts after
    /// <see cref="RoofTileDelay"/> and walks back: the Roof-rat (slip × 0.75)
    /// keeps his feet, the Garrotter falls, and nearer the edge he falls too (favoured, not safe); the giving plank gives at a walk for
    /// every trade (the Cutpurse's longer hold included); at the first time the
    /// breath runs out the Poisoner keeps running (second wind 40), the others
    /// walk. M2.18 (D-59): a jump costs the Roof-rat 5 and the others 8, and he
    /// alone gets back 18 a second standing or creeping, 14 where the jump is off
    /// (the street). With <c>--negative</c> every trade is played as the Roof-rat and
    /// the plank is run: the checks must fail.
    /// </summary>
    private static async Task RoofsTrades(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        bool negative = ScenarioContext.Negative;
        string As(string trade) => negative ? "roofrat" : trade;
        try
        {
            // The tiles.
            var kept = new Dictionary<string, bool>();
            foreach (string trade in RoofTrades)
            {
                (bool keeps, float past, double entered) = await TileTry(c, As(trade), RoofTileStand);
                kept[trade] = keeps;
                c.Note(FormattableString.Invariant(
                    $"tiles, {trade}: {(keeps ? "keeps his feet" : "falls")}; centre {RoofTileStand:0.00} m from the edge, in the band {entered:0.000} s after the put, reacts {RoofTileDelay:0.00} s later, the centre at most {past:0.000} m past the edge"));
            }
            c.Check("tiles, same 0.70 s: the Roof-rat keeps his feet", kept["roofrat"]);
            c.Check("tiles, same 0.70 s: the Garrotter falls", !kept["garrotter"]);
            c.Note($"tiles: cutpurse {(kept["cutpurse"] ? "keeps" : "falls")}, poisoner {(kept["poisoner"] ? "keeps" : "falls")} (slip × 1 as the Garrotter)");
            // Nearer the edge the Roof-rat falls as well: favoured, not safe (M2.18). With slip × 0.6 he kept his feet here.
            (bool saved, float savedPast, _) = await TileTry(c, "roofrat", RoofTileNearer);
            c.Check(FormattableString.Invariant($"tiles, {RoofTileNearer:0.00} m from the edge: the Roof-rat falls too (favoured, not safe)"), !saved,
                FormattableString.Invariant($"centre at most {savedPast:+0.000;-0.000} m past the edge"));
            if (!negative)
            {
                // Where the same delay tells the two apart: a sweep of the standing point (a note, not a check).
                var sweep = new List<string>();
                foreach (float stand in new[] { 0.35f, 0.65f, 0.75f })
                    foreach (string trade in new[] { "roofrat", "garrotter" })
                    {
                        (bool keeps, float past, _) = await TileTry(c, trade, stand);
                        sweep.Add(FormattableString.Invariant($"{stand:0.00} m {trade} {(keeps ? "keeps" : "falls")} ({past:+0.000;-0.000} m)"));
                    }
                c.Note("tiles, sweep of the standing point: " + string.Join("; ", sweep));
            }

            // The giving plank at a walk.
            foreach (string trade in RoofTrades)
            {
                RoofBot bot = await CarelessBot(c, As(trade), RoofG4RunUp);
                BreakablePlank plank = RoofPlank(bot.Level, "YieldingPlank");
                await bot.Go(RoofG5Inside, negative, RoofFallLimit + 4);
                await bot.AwaitEnd(2.0);
                float expected = trade == "cutpurse" ? 1.8f : 1.5f;
                c.Check(FormattableString.Invariant($"plank, {trade}: holds {expected:0.0} s, then gives under a walk"), bot.Fell && plank.Broken && Mathf.IsEqualApprox(plank.Hold, expected),
                    FormattableString.Invariant($"hold {plank.Hold:0.00} s, broken {plank.Broken}, fell {bot.Fell} at {bot.FellAt:0.00} s"));
            }

            // The breath, running to the first zero.
            foreach (string trade in RoofTrades)
            {
                RoofBot bot = await CarelessBot(c, As(trade), new Vector3(7f, 5.05f, -7.5f));
                var a = new Vector3(7f, 5.05f, -7.5f);
                var b = new Vector3(13.5f, 5.05f, -7.5f);
                Vector3 target = b;
                bool zero = false;
                double zeroAt = -1;
                float max = bot.Player.StaminaMax;
                while (!zero && bot.Time < 15.0 && !bot.Over)
                {
                    if (bot.Near(target, 0.6f)) target = target == a ? b : a;
                    bot.Run(true);
                    bot.Steer(target);
                    await bot.Tick();
                    if (bot.Player.SecondWindUsed || bot.Player.Exhausted) { zero = true; zeroAt = bot.Time; }
                }
                // Half a second more of the same input: who still runs?
                double until = bot.Time + 0.5;
                int running = 0, steps = 0;
                while (bot.Time < until && !bot.Over)
                {
                    if (bot.Near(target, 0.6f)) target = target == a ? b : a;
                    bot.Run(true);
                    bot.Steer(target);
                    await bot.Tick();
                    steps++;
                    if (bot.Player.CurrentStance == PlayerController.Stance.Run) running++;
                }
                bot.Stop();
                bool keepsRunning = steps > 0 && running == steps;
                bool expectRun = trade == "poisoner";
                c.Check($"breath, {trade}: at the first zero {(expectRun ? "keeps running (second wind)" : "runs no more")}",
                    zero && keepsRunning == expectRun && bot.Player.SecondWindUsed == expectRun,
                    FormattableString.Invariant($"max {max:0}, zero at {zeroAt:0.00} s, running {running}/{steps} steps, breath {bot.Player.StaminaValue:0.0}, second wind {bot.Player.SecondWindUsed}, exhausted {bot.Player.Exhausted}"));
            }

            // M2.18 (D-59): what a jump costs, and the breath got back at rest, on the roofs and where the jump is off.
            foreach (string trade in RoofTrades)
            {
                RoofBot bot = await CarelessBot(c, As(trade), new Vector3(7f, 5.05f, -7.5f));
                PlayerController p = bot.Player;
                await bot.Go(new Vector3(13.5f, 5.05f, -7.5f), true, 5.0);
                await bot.Go(new Vector3(7f, 5.05f, -7.5f), true, 5.0);
                await bot.Stand(0.5);
                float standing = await BreathASecond(bot);
                float unjumped = p.StaminaValue;
                bot.PressJump();
                for (int i = 0; i < 4; i++) await bot.Tick();
                float jump = unjumped - p.StaminaValue + standing * 4 * (float)ScenarioContext.Step;   // these steps also give breath back
                await bot.Stand(1.0);
                await bot.Go(new Vector3(13.5f, 5.05f, -7.5f), true, bot.Time + 5.0);
                await bot.Go(new Vector3(7f, 5.05f, -7.5f), true, bot.Time + 5.0);
                await bot.Stand(0.5);
                await c.Tap(InputActions.Sneak);
                await bot.Tick();
                bot.Steer(new Vector3(13.5f, 5.05f, -7.5f));
                for (int i = 0; i < 30; i++) await bot.Tick();
                float creeping = await BreathASecond(bot);
                bool crept = p.Crouched && p.GroundSpeed > 0.3f;
                bot.Stop();
                p.JumpEnabled = false;
                await bot.Stand(0.3);
                float street = await BreathASecond(bot);
                float cost = trade == "roofrat" ? 5f : 8f, rest = trade == "roofrat" ? 18f : 14f;
                c.Check($"breath, {trade}: a jump costs {cost:0}", p.JumpCount == 1 && Mathf.Abs(jump - cost) < 0.05f, FormattableString.Invariant($"{jump:0.00}, {p.JumpCount} jumps"));
                c.Check($"breath, {trade}: {rest:0} a second at rest on the roofs, standing and creeping", crept && Mathf.Abs(standing - rest) < 0.05f && Mathf.Abs(creeping - rest) < 0.05f,
                    FormattableString.Invariant($"standing {standing:0.00}, creeping {creeping:0.00} (creeps {crept})"));
                c.Check($"breath, {trade}: 14 a second where the jump is off", Mathf.Abs(street - 14f) < 0.05f && p.StaminaValue < p.StaminaMax, FormattableString.Invariant($"{street:0.00}"));
            }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    /// <summary>Breath got back a second over a quarter of a second of what the bot is doing now.</summary>
    private static async Task<float> BreathASecond(RoofBot bot)
    {
        const int Steps = 36;
        float before = bot.Player.StaminaValue;
        for (int i = 0; i < Steps; i++) await bot.Tick();
        return (bot.Player.StaminaValue - before) / (float)(Steps * ScenarioContext.Step);
    }

    /// <summary>
    /// One try on the tiles of G1's south edge (Z −3): the player stands still
    /// with the centre <paramref name="stand"/> m from the edge; from the step
    /// the band takes him he waits <see cref="RoofTileDelay"/>, then walks
    /// back. Whether he keeps his feet, how far past the edge his centre went
    /// (negative = never past it) and when the band took him.
    /// </summary>
    private static async Task<(bool Keeps, float Past, double Entered)> TileTry(ScenarioContext c, string trade, float stand)
    {
        RooftopsLevel level = await LoadRoofs(c, trade);
        if (level == null) return (false, 0f, -1);
        var bot = new RoofBot(c, level);
        var band = level.GetNode<SlipEdge>("Roofs/Edges/G1South");
        PutOnRoof(c, new Vector3(10f, 5.05f, -3f - stand));
        while (band.WalkersInside == 0 && bot.Time < 1.0) await bot.Tick();
        double entered = bot.Time;
        float worst = bot.Player.GlobalPosition.Z;
        double react = bot.Time + RoofTileDelay;
        while (!bot.Over && bot.Time < react)
        {
            await bot.Tick();
            worst = Mathf.Max(worst, bot.Player.GlobalPosition.Z);
        }
        double until = bot.Time + 3.0;
        while (!bot.Over && bot.Time < until)
        {
            bot.Steer(new Vector3(10f, 5.05f, -7f));
            await bot.Tick();
            if (!bot.Fell) worst = Mathf.Max(worst, bot.Player.GlobalPosition.Z);
        }
        bot.Stop();
        await bot.AwaitEnd(1.0);
        return (!bot.Fell, worst + 3f, entered);
    }

    // ------------------------------------------------ roofs_no_shortcut

    /// <summary>A roof's walkable top: its rectangle (X, Z) and height, read from the scene's box.</summary>
    private sealed record RoofTop(string Name, Rect2 Plan, float Height);

    /// <summary>The top of the box of the static body at <paramref name="path"/> (no rotation in the scene).</summary>
    private static RoofTop TopOf(Node level, string name, string path)
    {
        var body = level.GetNode<StaticBody3D>(path);
        var shape = body.GetNode<CollisionShape3D>("Shape");
        var box = (BoxShape3D)shape.Shape;
        Vector3 centre = shape.GlobalPosition;
        Vector3 size = box.Size;
        return new RoofTop(name, new Rect2(centre.X - size.X / 2, centre.Z - size.Z / 2, size.X, size.Z), centre.Y + size.Y / 2);
    }

    /// <summary>The shortest horizontal distance between two rectangles (0 if they touch).</summary>
    private static float Gap(Rect2 a, Rect2 b)
    {
        float dx = Mathf.Max(0f, Mathf.Max(a.Position.X - b.End.X, b.Position.X - a.End.X));
        float dz = Mathf.Max(0f, Mathf.Max(a.Position.Y - b.End.Y, b.Position.Y - a.End.Y));
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>
    /// The longest jump down a height <paramref name="drop"/> (negative = up):
    /// the run speed over the time of flight plus the coyote time, plus a capsule
    /// diameter (half beyond the edge of take-off, half beyond the edge of
    /// landing): the wide estimate of the briefing of step 3. +∞ never; −1 if
    /// the height cannot be reached at all.
    /// </summary>
    private static float Reach(float run, float push, float gravity, float coyote, float radius, float drop)
    {
        float under = push * push + 2f * gravity * drop;   // v² − 2g·rise
        if (under < 0f) return -1f;
        float flight = (push + Mathf.Sqrt(under)) / gravity;
        return run * (flight + coyote) + 2f * radius;
    }

    /// <summary>
    /// A4 (revision 2: for every trade). The geometry: for every pair of roofs
    /// not joined forward (and for G1 → G2 over the cornice, G4 → G5 without the
    /// plank, the merchant's roof) the gap is beyond the longest jump of every
    /// trade (their run speed, push, coyote time, gravity and capsule, read from
    /// the player of each). Then the bot, for every trade: G1 → G2 off the planks
    /// at a run, from several take-off points, never stands on G2; dropping onto
    /// the alley wall from G2 is a fall (step 3b); and after the rotten plank has
    /// gone its 1 m gap in the cornice (+1.0 m against a jump of 0.9 m) does not
    /// let the capsule climb onto G2 (the corner case of §8). With
    /// <c>--negative</c> the reach is doubled, the bot walks the sound plank and
    /// stays on G3 by the alley instead of the wall: the checks must fail.
    /// </summary>
    private static async Task RoofsNoShortcut(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        bool negative = ScenarioContext.Negative;
        try
        {
            foreach (string trade in RoofTrades)
            {
                RooftopsLevel level = await LoadRoofs(c, trade);
                c.Check($"{trade}: the roofs are loaded", level != null);
                if (level == null) return;
                PlayerController p = c.Player;
                var capsule = (CapsuleShape3D)p.GetNode<CollisionShape3D>("Collision").Shape;
                float gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
                float scale = negative ? 2f : 1f;
                float ReachOf(float drop) => scale * Reach(p.RunSpeed, p.Jump.Push, gravity, p.Jump.CoyoteSeconds, capsule.Radius, drop);
                float apex = p.Jump.Push * p.Jump.Push / (2f * gravity);

                var roofs = new[]
                {
                    TopOf(level, "G0", "Roofs/BaleShed"), TopOf(level, "G1", "World/HouseEast"), TopOf(level, "G2", "World/HouseMid"),
                    TopOf(level, "G3", "World/HouseWest"), TopOf(level, "G4", "Roofs/TitheBarn"), TopOf(level, "G5", "Roofs/Chandlery"),
                };
                RoofTop merchant = TopOf(level, "merchant's roof", "World/MerchantHouse");
                RoofTop cornice = TopOf(level, "cornice", "Roofs/Cornice/Middle");
                var lines = new List<string>();
                bool closed = true;
                void Pair(RoofTop from, RoofTop to, float height, string why)
                {
                    float gap = Gap(from.Plan, to.Plan);
                    float drop = from.Height - height;
                    float rise = height - from.Height;
                    float reach = ReachOf(drop);
                    bool shut = reach < 0f || gap > reach;
                    closed &= shut;
                    string reachText = reach < 0 ? "too high" : "reach " + reach.ToString("0.00", CultureInfo.InvariantCulture) + " m";
                    lines.Add(FormattableString.Invariant($"{from.Name}→{to.Name}{why} {gap:0.00} m, {rise:+0.0;-0.0;0.0} m: {reachText}{(shut ? "" : " OPEN")}"));
                }
                for (int i = 0; i < roofs.Length; i++)
                    for (int j = 0; j < roofs.Length; j++)
                        if (j != i && j != i + 1 && j > i) Pair(roofs[i], roofs[j], roofs[j].Height, "");
                Pair(roofs[1], roofs[2], cornice.Height, " over the cornice");
                Pair(roofs[4], roofs[5], roofs[5].Height, " without the plank");
                foreach (RoofTop r in roofs) Pair(r, merchant, merchant.Height, "");
                c.Check(FormattableString.Invariant($"{trade}: no pair of roofs not joined forward is within a jump (apex {apex:0.00} m)"), closed, string.Join("; ", lines));
            }

            // The bot off the planks, G1 → G2, at a run from several take-off points.
            foreach (string trade in RoofTrades)
            {
                var results = new List<string>();
                bool onG2 = false;
                foreach (float z in new[] { -8.5f, -7.5f, -6.9f, -6.0f, -5.2f })
                    foreach (float at in new[] { 5.9f, 5.6f, 5.35f })
                    {
                        // West of the hoist (X 8.4…9.6, Z −5.6…−4.4) on the southern lane.
                        float from = z > -5.7f ? 7.6f : 9.5f;
                        RoofBot bot = await CarelessBot(c, trade, new Vector3(from, 5.05f, negative ? -9.6f : z));
                        if (bot == null) return;
                        float lane = negative ? -9.6f : z;
                        bool stood = false;
                        await bot.Go(new Vector3(-1f, 6.05f, lane), true, 4.0, negative ? null : p => p.GlobalPosition.X <= at, within: 0.6f);
                        stood |= bot.Player.GlobalPosition.X < 2.6f && bot.Player.GlobalPosition.Y > 5.9f;
                        await bot.AwaitEnd(1.5);
                        stood |= !bot.Fell && bot.Player.GlobalPosition.X < 2.6f && bot.Player.GlobalPosition.Y > 5.9f;
                        onG2 |= stood;
                        results.Add(FormattableString.Invariant($"Z {lane:0.0} take-off X {at:0.00}: {(stood ? "ON G2" : bot.Fell ? "falls" : "stays")} at ({bot.Player.GlobalPosition.X:0.00}; {bot.Player.GlobalPosition.Y:0.00}; {bot.Player.GlobalPosition.Z:0.00})"));
                    }
                c.Check($"{trade}: G1 → G2 off the planks never stands on G2", !onG2, string.Join("; ", results));
            }

            // The alley wall: dropping on it from G2's north-west corner is a fall (step 3b).
            foreach (string trade in RoofTrades)
            {
                RoofBot bot = await CarelessBot(c, trade, negative ? new Vector3(-12f, 5.05f, -9f) : new Vector3(-5.8f, 6.05f, -10.0f));
                if (bot == null) return;
                if (!negative) await bot.Go(new Vector3(-9.0f, 4.55f, -10.75f), false, 3.0);
                await bot.AwaitEnd(2.0);
                c.Check($"{trade}: the alley wall is a fall", bot.Fell,
                    FormattableString.Invariant($"fell {bot.Fell} at {bot.FellAt:0.00} s, at ({bot.Player.GlobalPosition.X:0.00}; {bot.Player.GlobalPosition.Y:0.00}; {bot.Player.GlobalPosition.Z:0.00})"));
            }

            // The corner case of §8: the gap the rotten plank leaves in the cornice.
            foreach (string trade in RoofTrades)
            {
                var results = new List<string>();
                bool climbed = false;
                foreach (float at in new[] { 6.2f, 5.9f, 5.6f, 5.35f, 5.15f })
                {
                    RoofBot bot = await CarelessBot(c, trade, new Vector3(10f, 5.05f, -4.3f));
                    if (bot == null) return;
                    BreakablePlank rotten = RoofPlank(bot.Level, "RottenPlank");
                    if (!negative)
                    {
                        rotten.Break();
                        await bot.Tick();
                        await bot.Tick();
                    }
                    float lane = negative ? -9.6f : -4.3f;
                    if (negative) PutOnRoof(c, new Vector3(10f, 5.05f, lane));
                    await bot.Go(new Vector3(-1f, 6.05f, lane), true, 4.0, negative ? null : p => p.GlobalPosition.X <= at, within: 0.6f);
                    bool stood = bot.Player.GlobalPosition.X < 2.6f && bot.Player.GlobalPosition.Y > 5.9f;
                    await bot.AwaitEnd(1.5);
                    stood |= !bot.Fell && bot.Player.GlobalPosition.X < 2.6f && bot.Player.GlobalPosition.Y > 5.9f;
                    climbed |= stood;
                    results.Add(FormattableString.Invariant($"take-off X {at:0.00}: {(stood ? "ON G2" : bot.Fell ? "falls" : "stays")} at ({bot.Player.GlobalPosition.X:0.00}; {bot.Player.GlobalPosition.Y:0.00}; {bot.Player.GlobalPosition.Z:0.00}), broken {rotten.Broken}"));
                }
                c.Check($"{trade}: through the rotten plank's gap the capsule never climbs onto G2", !climbed, string.Join("; ", results));
            }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ roofs_restart_time

    /// <summary>
    /// A5. From the fall to the controls, under 2 s: the player walks off G0
    /// (the lowest roof) and off G2 (the highest); the time runs from the step
    /// he leaves the roof to the first step of the new roofs with the input
    /// free and the player on the section's marker. It notes where the time
    /// goes (falling to the zone, the delay, the fade out, the load, the fade
    /// in). Simulated time: the load itself costs no simulated time headless.
    /// With <c>--negative</c> the delay of the restart is set to 3 s on the
    /// loaded level: the checks must fail.
    /// </summary>
    private static async Task RoofsRestartTime(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach ((string roof, Vector3 at, Vector3 off) in new[]
                     {
                         ("G0", new Vector3(14.5f, 4.45f, -15.5f), new Vector3(14.5f, 4.45f, -19f)),
                         ("G2", new Vector3(-2f, 6.05f, -9.5f), new Vector3(-2f, 6.05f, -13f)),
                     })
            {
                RoofBot bot = await CarelessBot(c, "cutpurse", at);
                if (bot == null) return;
                if (ScenarioContext.Negative) bot.Attempt.RestartSeconds = 3.0;
                ulong first = c.Scene.GetInstanceId();
                float top = bot.Player.GlobalPosition.Y;
                double leftAt = -1, fellAt = -1, loadedAt = -1, controlAt = -1, clearAt = -1;
                double t = 0;
                bool fell = false;
                bot.Attempt.Caught += _ => fell = true;
                while (t < 8.0)
                {
                    PlayerController p = c.Player;
                    bool sameScene = c.Scene != null && c.Scene.GetInstanceId() == first;
                    if (sameScene && p != null && !p.InputLocked) PressTowards(((off - p.GlobalPosition) with { Y = 0 }).Normalized());
                    else ReleaseMovement();
                    await c.Frames(1);
                    t += ScenarioContext.Step;
                    if (sameScene && leftAt < 0 && c.Player != null && c.Player.GlobalPosition.Y < top - 0.05f) leftAt = t;
                    if (fell && fellAt < 0) fellAt = t;
                    if (!sameScene && c.Scene is RooftopsLevel fresh && fresh.IsNodeReady() && loadedAt < 0) loadedAt = t;
                    if (loadedAt >= 0 && controlAt < 0 && c.Player is { InputLocked: false } np && c.Scene.GetNodeOrNull<LevelAttempt>("Attempt") is { Over: false, Section: "roofs" } a
                        && a.FindSection("roofs") is { } marker && ScenarioContext.Flat(np.GlobalPosition, marker.GlobalPosition) < 0.2f) controlAt = t;
                    if (controlAt >= 0 && SceneRouter.Instance is { Busy: false }) { clearAt = t; break; }
                }
                ReleaseMovement();
                double total = controlAt - leftAt;
                c.Check($"{roof}: from the fall to the controls under 2 s", leftAt >= 0 && fellAt >= 0 && controlAt >= 0 && total < 2.0,
                    FormattableString.Invariant($"{total:0.000} s"));
                c.Note(FormattableString.Invariant(
                    $"{roof}: edge → fall zone {fellAt - leftAt:0.000} s; fall zone → new roofs ready {loadedAt - fellAt:0.000} s (delay {(ScenarioContext.Negative ? 3.0 : 0.5):0.0} + fade out 0.25 + two frames); ready → controls {controlAt - loadedAt:0.000} s; controls → fade clear {clearAt - controlAt:0.000} s; total to the controls {total:0.000} s, to a clear screen {clearAt - leftAt:0.000} s"));
            }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ roofs_resume

    /// <summary>
    /// A6. From the trap with the writing on and the prologue's save of the
    /// trap: the dormer leads to the roofs and, every physics step of the
    /// passage, the slot is on disk and readable (first the prologue's, then the
    /// roofs'); once on the roofs it names <c>rooftops.tscn</c> · <c>roofs</c>,
    /// written once. Then the game is closed (the menu loaded from scratch):
    /// "Resume" is lit and names «The roofs of Woolgate» in both languages;
    /// pressed, it starts the roofs at their section, on the marker, with the
    /// jump on, writing nothing. With <c>--negative</c> the writing stays off:
    /// no slot, "Resume" dark, and the checks must fail.
    /// </summary>
    private static async Task RoofsResume(ScenarioContext c)
    {
        if (!BeginSaveScenario(c, out SavedGameState state)) return;
        try
        {
            SaveStore.WritingEnabled = false;
            SetRoofTrade("roofrat");   // the trade in play when the roofs write the slot
            PrologueLevel level = await LoadSection(c, "trap");
            SaveStore.WritingEnabled = !ScenarioContext.Negative;
            if (!ScenarioContext.Negative) SaveStore.Write(PrologueSave("trap", 1));
            FreezeGuards(c);
            Put(c, AtDormer);
            await c.Frames(4);
            c.Check("the shutter gives", await ForceShutter(c, level));
            int writes = SaveStore.Writes;
            level.GetNode<LevelExit>("House/Dormer").Interact(c.Player);
            await c.Frames(1);
            c.Check("the dormer leaves the prologue (the attempt is over)", level.GetNode<LevelAttempt>("Attempt").Over);

            // Every step of the passage: the slot is there and readable.
            int missing = 0, steps = 0;
            var seen = new List<string>();
            double t = 0;
            while (t < 6.0 && !(c.Scene is RooftopsLevel && SceneRouter.Instance is { Busy: false }))
            {
                string read = SaveStore.TryLoad(out SaveGame save) ? $"{save.ScenePath.GetFile()}·{save.SectionId}" : "none";
                if (read == "none") missing++;
                if (seen.Count == 0 || seen[^1] != read) seen.Add(read);
                steps++;
                await c.Frames(1);
                t += ScenarioContext.Step;
            }
            c.Check("the passage ends on the roofs", c.Scene is RooftopsLevel, c.Scene?.SceneFilePath);
            c.Check("the save is never missing during the passage", missing == 0 && steps > 0, $"{missing} of {steps} steps without a save; {string.Join(" → ", seen)}");
            bool read2 = SaveStore.TryLoad(out SaveGame onRoofs);
            c.Check("on the roofs the slot names rooftops.tscn · roofs, with the trade in play", read2 && onRoofs.ScenePath == RooftopsLevel.ScenePath
                && onRoofs.SectionId == RooftopsLevel.SectionRoofs && onRoofs.TradeId == "roofrat",
                read2 ? $"{onRoofs.ScenePath} · {onRoofs.SectionId} · {onRoofs.Order} · {onRoofs.TradeId}" : "none");
            c.Check("one write for the roofs", SaveStore.Writes == writes + 1, $"{SaveStore.Writes - writes} writes");
            c.Check("no temporary file is left", !File.Exists(SlotOnDisk + SaveStore.TempSuffix));

            // The game is closed and started again: the menu, from scratch, with the default trade in memory.
            Checkpoints.Clear();
            SetRoofTrade("cutpurse");
            Control menu = await LoadMenu(c);
            c.Check("the menu is loaded", menu != null, c.Scene?.SceneFilePath);
            if (menu == null) return;
            var resume = menu.GetNode<Button>("%Continue");
            var place = menu.GetNode<Label>("%ContinuePlace");
            c.Check("\"Resume\" is lit", !resume.Disabled);
            c.Check("the line below names the roofs (SAVE_PLACE_ROOFS)", place.Visible && place.Text == "SAVE_PLACE_ROOFS", $"visible {place.Visible}, '{place.Text}'");
            string it = TranslateIn("it", "SAVE_PLACE_ROOFS"), en = TranslateIn("en", "SAVE_PLACE_ROOFS");
            c.Check("the place reads «I tetti di Woolgate» and «The roofs of Woolgate»", it == "I tetti di Woolgate" && en == "The roofs of Woolgate", $"it '{it}', en '{en}'");

            writes = SaveStore.Writes;
            if (!resume.Disabled) resume.EmitSignal(BaseButton.SignalName.Pressed);
            bool loaded = await AwaitScene(c, RooftopsLevel.ScenePath);
            c.Check("\"Resume\" loads the roofs", loaded, c.Scene?.SceneFilePath);
            if (!loaded) return;
            await SettleRouter(c);
            await c.Frames(6);
            var attempt = c.Scene.GetNode<LevelAttempt>("Attempt");
            c.Check("the attempt starts in section 'roofs'", attempt.Section == RooftopsLevel.SectionRoofs, $"'{attempt.Section}'");
            Vector3 marker = c.Scene.GetNode<Node3D>("Sections/Roofs").GlobalPosition;
            float offBy = ScenarioContext.Flat(c.Player.GlobalPosition, marker);
            c.Check("the player is on the roofs' marker", offBy <= SaveMarkerTolerance && Mathf.Abs(c.Player.GlobalPosition.Y - marker.Y) < 0.5f, FormattableString.Invariant($"{offBy:0.000} m"));
            c.Check("the jump is on", c.Player.JumpEnabled);
            c.Check("the saved trade is back (Roof-rat over the Cutpurse in memory)", GameState.Instance.Profile.TradeId == "roofrat", GameState.Instance.Profile.TradeId);
            c.Check("resuming writes nothing", SaveStore.Writes == writes, $"{SaveStore.Writes - writes} writes");
        }
        finally
        {
            await SettleRouter(c);
            EndSaveScenario(state);
        }
    }

    // ------------------------------------------------ jump_is_off_in_the_street

    /// <summary>
    /// A8. In the street (the prologue's start), in the house and in the trap
    /// Space does nothing: the jump is off, no jump is counted, the player never
    /// leaves the ground. The control: on the roofs the same tap jumps. With
    /// <c>--negative</c> the jump is switched on in the prologue: the checks must fail.
    /// </summary>
    private static async Task JumpIsOffInTheStreet(ScenarioContext c)
    {
        foreach (string section in new[] { "", "house", "trap" })
        {
            string name = section == "" ? "street" : section;
            if (section == "") await c.Load(Routes.Prologue);
            else
            {
                LevelAttempt.RequestedSection = section;
                await c.Load(Routes.Prologue);
            }
            await c.Frames(12);
            PlayerController p = c.Player;
            if (ScenarioContext.Negative) p.JumpEnabled = true;
            bool off = !p.JumpEnabled;
            int jumps = p.JumpCount;
            float y = p.GlobalPosition.Y, highest = y;
            for (int i = 0; i < 3; i++)
            {
                await c.Tap(InputActions.Jump);
                for (int k = 0; k < 20; k++)
                {
                    await c.Frames(1);
                    highest = Mathf.Max(highest, p.GlobalPosition.Y);
                }
            }
            c.Check($"{name}: Space does nothing (jump off, no jump, feet on the ground)", off && p.JumpCount == jumps && highest - y < 0.05f && !p.Airborne,
                FormattableString.Invariant($"enabled {p.JumpEnabled}, {p.JumpCount - jumps} jumps, rose {highest - y:0.000} m"));
        }

        // The control: on the roofs the same taps jump.
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            RooftopsLevel roofs = await LoadRoofs(c, before.TradeId);
            await c.Frames(12);
            PlayerController rp = c.Player;
            int jumps = rp.JumpCount;
            float y = rp.GlobalPosition.Y, highest = y;
            await c.Tap(InputActions.Jump);
            for (int k = 0; k < 30; k++)
            {
                await c.Frames(1);
                highest = Mathf.Max(highest, rp.GlobalPosition.Y);
            }
            c.Check("control, roofs: the same tap jumps", roofs != null && rp.JumpEnabled && rp.JumpCount == jumps + 1 && highest - y > 0.5f,
                FormattableString.Invariant($"{rp.JumpCount - jumps} jumps, rose {highest - y:0.00} m"));
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }
}

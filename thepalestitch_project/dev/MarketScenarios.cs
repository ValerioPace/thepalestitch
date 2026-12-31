using System;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the last stretch of the flight (M2.15, CR-050, Design n. 6 §2,
/// G5–G8): the grease, the gutter, the herb stalls and the drain.
/// Coordinates are those of <c>levels/prologue/rooftops.tscn</c>.
/// </summary>
public static partial class Scenarios
{
    /// <summary>At the foot of the gutter, and on the drain.</summary>
    private static readonly Vector3 MarketFoot = new(-35.5f, 0.05f, -17f), MarketDrain = new(-55f, 0.05f, -13f);

    /// <summary>Ground of the market a man can walk on, m²: the bent way and nothing else.</summary>
    private const float MarketArea = 79f;

    private static readonly Rect2 MarketBounds = new(-61f, -28f, 28f, 30f);

    // ------------------------------------------------ market_is_closed

    /// <summary>
    /// M2.15, A5. From the foot of the gutter the market is one closed piece of
    /// ground: the drain is reached, nothing outside is, nor the ground behind
    /// the stalls, and its area is the one of the bent way. Whoever pushes against the rows all round stays in, and
    /// is not taken for a man who fell. With <c>--negative</c> the cart of the
    /// lane and a stall are taken away: the checks must fail.
    /// </summary>
    private static async Task MarketIsClosed(ScenarioContext c)
    {
        RooftopsLevel level = await LoadRoofs(c, "cutpurse");
        c.Check("the roofs are loaded", level != null);
        if (level == null) return;
        if (ScenarioContext.Negative)
            foreach (string name in new[] { "LaneCart1", "OnionRow4" }) level.GetNode($"Market/{name}").Free();
        var map = new ReachabilityMap();
        PutOnRoof(c, MarketFoot);
        await map.Build(level, level, MarketFoot, MarketBounds);
        c.Check("the drain is reached on foot", map.CanReach(MarketFoot, MarketDrain));
        foreach ((string name, Vector3 at) in new[]
        {
            ("the lane behind the shop", new Vector3(-36.3f, 0, -22f)), ("the street side", new Vector3(-37f, 0, -3f)),
            ("the ground west of the market", new Vector3(-58.6f, 0, -13f)), ("the ground north of the market", new Vector3(-50f, 0, -20f)),
            ("the ground round the cross", new Vector3(-44.4f, 0, -11f)), ("the ground behind the leeks", new Vector3(-37f, 0, -10f)),
        })
            c.Check($"no way to {name}", !map.CanReach(MarketFoot, at));
        c.Check("walkable ground of the market as designed", Mathf.Abs(map.AreaSquareMetres - MarketArea) <= 6f, FormattableString.Invariant($"{map.AreaSquareMetres:0.#} m² (expected {MarketArea} ± 6)"));
        foreach (string png in map.SavePictures(c.ReportDir, "market_reachability")) c.Note($"Map: {png}");
        map.Free();

        c.Player.JumpEnabled = false;
        var bot = new RoofBot(c, level) { ToTheDrain = true };
        int outside = 0;
        foreach ((Vector3 from, Vector3 push) in MarketPushes)
        {
            PutOnRoof(c, from);
            double until = bot.Time + 1.2;
            while (bot.Time < until && !bot.Over)
            {
                bot.Run(true);
                bot.Steer(bot.Player.GlobalPosition + push);
                await bot.Tick();
            }
            if (!map.Holds(bot.Player.GlobalPosition)) outside++;
        }
        bot.Stop();
        c.Check("whoever pushes against the rows stays on the way", outside == 0, $"{outside} of {MarketPushes.Length} got out");
        c.Check("standing in the market is no fall", !bot.Fell);
    }

    /// <summary>Where a man tries to get out of the market, and which way he pushes.</summary>
    private static readonly (Vector3 From, Vector3 Push)[] MarketPushes =
    {
        (new(-36.3f, 0.05f, -17f), Vector3.Forward), (new(-40f, 0.05f, -17f), Vector3.Forward), (new(-41f, 0.05f, -17f), Vector3.Left),
        (new(-37.4f, 0.05f, -16.5f), Vector3.Back), (new(-41f, 0.05f, -11.4f), Vector3.Left), (new(-41f, 0.05f, -9.5f), Vector3.Right),
        (new(-41f, 0.05f, -8f), Vector3.Back), (new(-45.6f, 0.05f, -8f), Vector3.Back), (new(-48f, 0.05f, -8f), Vector3.Left),
        (new(-48f, 0.05f, -13f), Vector3.Forward), (new(-48f, 0.05f, -12f), Vector3.Right), (new(-55f, 0.05f, -13f), Vector3.Left),
        (new(-55f, 0.05f, -13f), Vector3.Back), (new(-53f, 0.05f, -13f), Vector3.Forward),
    };

    // ------------------------------------------------ market_falls_kill

    /// <summary>
    /// M2.15, A5. Whoever leaves the chandler's roof on any side has fallen, over
    /// the market too and beside the gutter: the attempt is lost before he touches
    /// the ground. With <c>--negative</c> the layer over the market is taken away: the checks must fail.
    /// </summary>
    private static async Task MarketFallsKill(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach ((string side, Vector3 from, Vector3 push, bool jumps) in new[]
            {
                ("west, by the gutter", new Vector3(-33.5f, 5.05f, -17f), Vector3.Left, false),
                ("west, at a run and with a jump", new Vector3(-31f, 5.05f, -17f), Vector3.Left, true),
                ("west, north end", new Vector3(-33.5f, 5.05f, -21.8f), Vector3.Left, false),
                ("west, south end", new Vector3(-33.5f, 5.05f, -16.2f), Vector3.Left, false),
                ("south, by the corner", new Vector3(-34.4f, 5.05f, -17f), Vector3.Back, false),
                ("north", new Vector3(-31f, 5.05f, -21f), Vector3.Forward, false),
                ("east", new Vector3(-27.5f, 5.05f, -17f), Vector3.Right, false),
            })
            {
                RooftopsLevel level = await LoadRoofs(c, "cutpurse");
                PutOnRoof(c, from);
                var bot = new RoofBot(c, level) { ToTheDrain = true };
                await bot.Tick();
                if (ScenarioContext.Negative) level.GetNode<CollisionShape3D>("FallZone/OverMarket").Disabled = true;
                bool jumped = false;
                while (!bot.Fell && bot.Time < 4.0)
                {
                    bot.Run(jumps);
                    if (jumps && !jumped && bot.Player.GlobalPosition.X < -34.6f) { jumped = true; bot.PressJump(); }
                    if (bot.Player.GlobalPosition.Y < 1f) bot.Stop();
                    else bot.Steer(bot.Player.GlobalPosition + push);
                    await bot.Tick();
                }
                Vector3 at = bot.Player.GlobalPosition;
                bot.Stop();
                c.Check($"off the shop, {side}: a fall, before the ground", bot.Fell && at.Y > 1f, FormattableString.Invariant($"fell {bot.Fell} at {bot.FellAt:0.00} s, ({at.X:0.0}; {at.Y:0.0}; {at.Z:0.0})"));
            }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ market_descent

    /// <summary>
    /// M2.15, order §2, D-47. On the chandler's roof the gutter refuses whoever
    /// has no grease; the pot takes half a second of the held action, and letting
    /// go gives nothing; greased, the gutter carries him down in 4.7 s without
    /// taking him for a fallen man; at the foot the section <c>gutter</c>
    /// starts, Space does nothing any more and the view looks from the west. With
    /// <c>--negative</c> he never touches the pot: the checks must fail.
    /// </summary>
    private static async Task MarketDescent(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            RooftopsLevel level = await LoadRoofs(c, "roofrat");
            var bot = new RoofBot(c, level) { ToTheDrain = true };
            var pot = level.GetNode<PickupItem>("Market/Grease");
            var gutter = level.GetNode<SlideDescent>("Market/Gutter");
            var attempt = level.GetNode<LevelAttempt>("Attempt");
            PlayerController p = c.Player;

            PutOnRoof(c, AtGutter);
            await Press(bot, 0.3);
            c.Check("without grease the gutter refuses, and says why", gutter.Rider == null && c.Hud.VisibleHintKey == "PROLOGUE_GUTTER_WET" && !p.InputLocked && !bot.Fell, c.Hud.VisibleHintKey);

            PutOnRoof(c, AtGrease);
            await bot.Tick();
            c.Check("the shop is reached, the grease is the objective", level.Reached && c.Hud.GetNode<Label>("%Objective").Text == "PROLOGUE_OBJ_GREASE");
            if (!ScenarioContext.Negative)
            {
                await Press(bot, 0.3);
                c.Check("let go too soon: nothing taken, the legs are free", !pot.IsTaken && !p.InputLocked);
                double started = bot.Time;
                RoofBot.Interact(true);
                while (!pot.IsTaken && bot.Time - started < 2.0) await bot.Tick();
                double took = bot.Time - started;
                RoofBot.Interact(false);
                await bot.Tick();
                c.Check("the grease takes half a second of the held action", pot.IsTaken && Math.Abs(took - 0.5) < 0.06 && !p.InputLocked, FormattableString.Invariant($"{took:0.000} s"));
                await c.Frames(12);
                c.Check("with the grease in hand the refusal is off the screen", c.Hud.VisibleHintKey != "PROLOGUE_GUTTER_WET", c.Hud.VisibleHintKey);
                c.Hud.Notify("PROLOGUE_GUTTER_WET", 30f);   // whatever is still written when he takes hold
                c.Check("the pot is empty to the eye", !level.GetNode<Node3D>("Visual/Market/Grease").Visible);
            }

            PutOnRoof(c, AtGutter);
            await bot.Tick();
            await bot.Tick();
            RoofBot.Interact(true);
            await bot.Tick();
            RoofBot.Interact(false);
            double taken = -1, top = -1, down = -1;
            bool wetGoingDown = false;
            float fastest = 0f, last = p.GlobalPosition.Y;
            for (int i = 0; i < 480 && down < 0 && !bot.Fell; i++)
            {
                await bot.Tick();
                float y = p.GlobalPosition.Y;
                if (gutter.Rider != null && taken < 0) taken = bot.Time;
                if (taken >= 0 && top < 0 && y < 4.99f) top = bot.Time;
                if (top >= 0) fastest = Mathf.Max(fastest, (last - y) / (float)ScenarioContext.Step);
                last = y;
                wetGoingDown |= top >= 0 && c.Hud.VisibleHintKey == "PROLOGUE_GUTTER_WET";
                if (taken >= 0 && gutter.Rider == null) down = bot.Time;
            }
            c.Check("nor is it there on the way down", !wetGoingDown);
            c.Check("he goes down in 4.7 s", down > 0 && Math.Abs(down - top - 4.67) < 0.1, FormattableString.Invariant($"over the edge {top - taken:0.00} s, down {down - top:0.00} s"));
            c.Check("he goes down evenly, 1.07 m/s", down > 0 && Mathf.Abs(fastest - 1.07f) < 0.05f, FormattableString.Invariant($"{fastest:0.00} m/s at most"));
            await bot.Stand(0.5);
            c.Check("it is no fall", !bot.Fell && !attempt.Over && p.GlobalPosition.Y < 0.2f && p.IsOnFloor(), FormattableString.Invariant($"({p.GlobalPosition.X:0.00}; {p.GlobalPosition.Y:0.00}; {p.GlobalPosition.Z:0.00})"));
            c.Check("the section gutter starts, the legs are free", attempt.Section == RooftopsLevel.SectionGutter && !p.InputLocked, attempt.Section);
            c.Check("the archer of the corner is announced", c.Hud.VisibleHintKey == "HINT_CORNER", c.Hud.VisibleHintKey);
            int jumps = p.JumpCount;
            await c.Tap(InputActions.Jump);
            await bot.Stand(0.3);
            c.Check("on the ground Space does nothing", !p.JumpEnabled && p.JumpCount == jumps && p.GlobalPosition.Y < 0.2f);
            float yaw = Mathf.RadToDeg(CameraRig.Current.Yaw);
            await bot.Stand(3.5);
            c.Check("after 4 s the warning is gone, and does not come back", c.Hud.VisibleHintKey != "HINT_CORNER", c.Hud.VisibleHintKey);
            c.Check("the view looks from the west", Mathf.Abs(yaw - level.MarketYawDegrees) < 1f, FormattableString.Invariant($"{yaw:0.0}°"));
        }
        finally
        {
            RoofBot.Interact(false);
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }

    /// <summary>Within reach of the pot, and of the gutter, on the flat top.</summary>
    private static readonly Vector3 AtGrease = new(-28.6f, 5.05f, -20.9f), AtGutter = new(-33.6f, 5.05f, -17f);

    /// <summary>Holds the interact action for <paramref name="seconds"/>, then lets go; a few steps for it to be seen.</summary>
    private static async Task Press(RoofBot bot, double seconds)
    {
        await bot.Tick();
        RoofBot.Interact(true);
        double until = bot.Time + seconds;
        while (bot.Time < until && !bot.Over) await bot.Tick();
        RoofBot.Interact(false);
        await bot.Tick();
        await bot.Tick();
    }

    // ------------------------------------------------ market_drain

    /// <summary>
    /// M2.15, order §2. The drain takes three seconds of the held action; let go
    /// half way with the step back, what is done stays; open, the flight is over:
    /// <c>Finished</c> once, the legs locked, down to the channel (M2.16). With <c>--negative</c>
    /// the player only stands on it: the checks must fail.
    /// </summary>
    private static async Task MarketDrainScenario(ScenarioContext c)
    {
        RooftopsLevel level = await LoadMarket(c, RooftopsLevel.SectionDrain, 2);
        c.Check("the market is loaded at the drain", level != null);
        if (level == null) return;
        var bot = new RoofBot(c, level) { ToTheDrain = true };
        var drain = level.GetNode<LockInteraction>("Market/Drain");
        int finished = 0;
        level.Finished += () => finished++;
        double held = 0;
        async Task Hold(double seconds)
        {
            RoofBot.Interact(true);
            double until = bot.Time + seconds;
            while (bot.Time < until && !level.Escaped) { await bot.Tick(); if (drain.Picking) held += ScenarioContext.Step; }
            RoofBot.Interact(false);
            await bot.Tick();
        }
        await bot.Tick();
        if (!ScenarioContext.Negative) await Hold(1.5);
        float half = drain.Fraction;
        await c.Tap(InputActions.MoveBack);
        c.Check("let go half way: the legs are free, the work stays", !drain.Picking && !c.Player.InputLocked && half > 0.4f && Mathf.IsEqualApprox(drain.Fraction, half), FormattableString.Invariant($"{half:0.00}"));
        await bot.Stand(0.5);
        if (!ScenarioContext.Negative) await Hold(3.0);
        c.Check("three seconds in all open it", level.Escaped && Math.Abs(held - 3.0) < 0.1, FormattableString.Invariant($"{held:0.00} s"));
        await c.Frames(6);
        c.Check("Finished once, the attempt is over, the legs are locked", finished == 1 && level.GetNode<LevelAttempt>("Attempt").Over && c.Player.InputLocked, $"{finished}");
        c.Check("it leads down to the channel", await AwaitScene(c, CanalLevel.ScenePath), c.Scene?.SceneFilePath);
        await SettleRouter(c);
    }

    /// <summary>Loads the roofs at one of the sections of the market.</summary>
    private static async Task<RooftopsLevel> LoadMarket(ScenarioContext c, string section, int order, int seed = ScenarioContext.DefaultSeed)
    {
        await SettleRouter(c);
        await c.LoadAtSection(RooftopsLevel.ScenePath, section, order, seed);
        await c.Frames(6);
        return c.Scene as RooftopsLevel;
    }

    /// <summary>Opens the drain by hand, from wherever he is, at the end of the flight (the scenarios of the save).</summary>
    private static async Task OpenDrain(ScenarioContext c)
    {
        PutOnRoof(c, MarketDrain + new Vector3(1.2f, 0f, 0f));
        await c.Frames(4);
        RoofBot.Interact(true);
        for (int i = 0; i < 240 && c.Scene is RooftopsLevel { Escaped: false }; i++) await c.Frames(1);
        RoofBot.Interact(false);
        await c.Frames(6);
    }

    // ------------------------------------------------ market_resume

    /// <summary>
    /// M2.15, A6, A7. The two sections write the slot; "Resume" names the place
    /// in both languages and starts there: on the marker, no jump, the view from
    /// the west, the drain still to force. Whoever is lost in the market starts
    /// again from his section in less than 2 s. With <c>--negative</c> the
    /// writing stays off: the checks must fail.
    /// </summary>
    private static async Task MarketResume(ScenarioContext c)
    {
        if (!BeginSaveScenario(c, out SavedGameState state)) return;
        try
        {
            foreach ((string section, string marker, Vector3 at, string en, string it) in new[]
            {
                (RooftopsLevel.SectionGutter, "Gutter", MarketFoot, "Under the chandler's gutter", "Sotto la grondaia del candelaio"),
                (RooftopsLevel.SectionDrain, "Drain", new Vector3(-53f, 0.05f, -13f), "The drain in the market", "Il chiusino del mercato"),
            })
            {
                SaveStore.WritingEnabled = !ScenarioContext.Negative;
                RooftopsLevel level = await LoadRoofs(c, "cutpurse");
                PutOnRoof(c, at);
                await c.Frames(2);
                if (section == RooftopsLevel.SectionGutter) level.GetNode<LevelAttempt>("Attempt").EnterSection(section);   // as when he lands
                await c.Frames(4);
                bool read = SaveStore.TryLoad(out SaveGame save);
                c.Check($"{section}: the slot names it", read && save.SectionId == section && save.ScenePath == RooftopsLevel.ScenePath, read ? save.SectionId : "none");
                Checkpoints.Clear();
                Control menu = await LoadMenu(c);
                var resume = menu.GetNode<Button>("%Continue");
                string key = menu.GetNode<Label>("%ContinuePlace").Text;
                c.Check($"{section}: \"Resume\" names «{it}»", !resume.Disabled && TranslateIn("en", key) == en && TranslateIn("it", key) == it, key);
                if (!resume.Disabled) resume.EmitSignal(BaseButton.SignalName.Pressed);
                bool loaded = await AwaitScene(c, RooftopsLevel.ScenePath);
                c.Check($"{section}: \"Resume\" loads it", loaded);
                if (!loaded) return;
                await SettleRouter(c);
                await c.Frames(6);
                CheckMarketStart(c, section, marker);

                // Lost there: back to the controls.
                var attempt = c.Scene.GetNode<LevelAttempt>("Attempt");
                ulong first = c.Scene.GetInstanceId();
                attempt.Fail();
                double t = 0;
                while (t < 6.0 && !(c.Scene is RooftopsLevel fresh && fresh.GetInstanceId() != first && fresh.IsNodeReady()
                    && c.Player is { InputLocked: false } && fresh.GetNode<LevelAttempt>("Attempt") is { Over: false } again && again.Section == section))
                {
                    await c.Frames(1);
                    t += ScenarioContext.Step;
                }
                c.Check($"{section}: lost there, back to the controls under 2 s", t < 2.0, FormattableString.Invariant($"{t:0.000} s"));
                await SettleRouter(c);
                CheckMarketStart(c, section, marker);
            }
        }
        finally
        {
            await SettleRouter(c);
            EndSaveScenario(state);
        }
    }

    /// <summary>The start of a section of the market: the marker, no jump, the view, nothing done yet.</summary>
    private static void CheckMarketStart(ScenarioContext c, string section, string marker)
    {
        var level = (RooftopsLevel)c.Scene;
        float off = ScenarioContext.Flat(c.Player.GlobalPosition, level.GetNode<Node3D>($"Sections/{marker}").GlobalPosition);
        float yaw = Mathf.RadToDeg(CameraRig.Current.Yaw);
        c.Check($"{section}: starts on its marker, no jump, the view from the west, the drain shut", level.GetNode<LevelAttempt>("Attempt").Section == section && off < 0.2f
            && !c.Player.JumpEnabled && Mathf.Abs(yaw - level.MarketYawDegrees) < 1f && !level.GetNode<LockInteraction>("Market/Drain").IsOpen,
            FormattableString.Invariant($"{off:0.00} m, {yaw:0}°, jump {c.Player.JumpEnabled}"));
    }
}

using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of M2.21 (the river bank and the cell, the end of the prologue):
/// the ground is closed, who comes when, where one can give himself up, and how
/// the prologue ends.
/// </summary>
public static partial class Scenarios
{
    private const float BankFloor = -4f;
    private static readonly Vector3 BankMouth = new(-103f, BankFloor, 31f), BankStone = new(-109f, BankFloor, 48f);
    /// <summary>Beside the stone, in the circle.</summary>
    private static readonly Vector3 BankCircle = new(-108.2f, BankFloor, 47.4f);

    /// <summary>The bank as drawn, holes in the wall and gate included (x, z).</summary>
    private static readonly Vector2[] BankPlan =
    {
        new(-106.7f, 27.9f), new(-107.6f, 33f), new(-110.7f, 40f), new(-113.7f, 47f), new(-114.7f, 56.1f), new(-110.5f, 56.1f), new(-110.5f, 58.7f),
        new(-107.5f, 58.7f), new(-107.5f, 56.1f), new(-102.9f, 56.1f), new(-99.1f, 39.4f), new(-98.5f, 32.3f), new(-98.5f, 27.9f),
    };

    private static async Task<RiversideLevel> LoadBank(ScenarioContext c, int seed = ScenarioContext.DefaultSeed)
    {
        await c.Load(RiversideLevel.ScenePath, seed);
        await c.Frames(6);
        return c.Scene as RiversideLevel;
    }

    private static void PutOnBank(ScenarioContext c, Vector3 at)
    {
        c.Player.GlobalPosition = at + Vector3.Up * 0.05f;
        c.Player.Velocity = Vector3.Zero;
        c.Player.ResetPhysicsInterpolation();
    }

    // ------------------------------------------------ riverside_is_closed

    /// <summary>
    /// One way only: from the mouth the stone is reached, and nobody who pushes
    /// against the water, the wall, the nets or the gate gets off the bank. With
    /// <c>--negative</c> the kerb is taken away: the check must fail.
    /// </summary>
    private static async Task RiversideIsClosed(ScenarioContext c)
    {
        RiversideLevel level = await LoadBank(c);
        c.Check("the bank is loaded, in its section, the staff in hand", level != null && level.GetNode<LevelAttempt>("Attempt").Section == RiversideLevel.SectionRiverside && c.Player.HasStaff);
        if (level == null) return;
        if (ScenarioContext.Negative)
            for (int i = 1; i <= 4; i++) level.GetNode($"World/Kerb{i}").Free();
        level.SetPhysicsProcess(false);
        var map = new ReachabilityMap();
        await map.Build(level, level.GetNode<Node3D>("World"), BankMouth, new Rect2(-125f, 20f, 35f, 48f), BankFloor);
        c.Check("the stone is reached from the mouth", map.CanReach(BankMouth, BankCircle) && map.CanReach(BankCircle, BankMouth));
        c.Check("walkable ground as designed", Mathf.Abs(map.AreaSquareMetres - 288f) <= 8f, $"{map.AreaSquareMetres:0.#} m² (expected 288 ± 8)");
        foreach (string png in map.SavePictures(c.ReportDir, "riverside_reachability")) c.Note($"Map: {png}");
        int outside = 0, pushes = 0;
        foreach (Vector3 from in new[] { BankMouth, new(-104f, BankFloor, 35f), new(-105.5f, BankFloor, 39f), new(-108f, BankFloor, 44f), new(-111f, BankFloor, 50f), new(-105f, BankFloor, 52f), new(-109f, BankFloor, 54.5f) })
            for (int k = 0; k < 8; k++)
            {
                PutOnBank(c, from);
                Input.ActionPress(InputActions.Run);
                PressTowards(Vector3.Forward.Rotated(Vector3.Up, k * Mathf.Pi / 4f));
                await c.Frames(80);
                pushes++;
                Vector3 p = c.Player.GlobalPosition;
                if (p.Y < BankFloor - 0.3f || !Geometry2D.IsPointInPolygon(new Vector2(p.X, p.Z), BankPlan)) outside++;
            }
        ReleaseMovement();
        Input.ActionRelease(InputActions.Run);
        map.Free();
        c.Check("whoever pushes against the edges stays on the bank", outside == 0, $"{outside} of {pushes} got out");
    }

    // ------------------------------------------------ riverside_yield

    /// <summary>
    /// A7, order §3. Before the shout nothing shows in the circle; after it, nothing
    /// outside; inside, the action, held for 1.5 s: letting go gives legs and staff
    /// back, holding on leaves the staff and leads to the cell. To men he has struck
    /// he cannot give himself up. With <c>--negative</c> the circle is ten times as wide.
    /// </summary>
    private static async Task RiversideYield(ScenarioContext c)
    {
        RiversideLevel level = await LoadBank(c);
        var item = level.GetNode<PickupItem>("Yield");
        if (ScenarioContext.Negative)
        {
            level.CircleRadius = 15f;
            ((SphereShape3D)item.GetNode<CollisionShape3D>("Shape").Shape).Radius = 15f;
        }
        level.WatchAfterMetres = 1000f;
        level.WatchAfterSeconds = 3f;
        level.Men.PauseSeconds = 1000f;   // the silent stay in the dark: here only the rules of the surrender count
        PutOnBank(c, BankCircle);
        await c.Frames(10);
        c.Check("before the shout nothing shows, even at the stone", !level.WatchThere && !item.Enabled && c.Player.Focus == null);
        await Pass(c, () => level.WatchThere, 5);
        await c.Frames(6);
        c.Check("the shout, and the lanterns on the stone", level.WatchThere && c.Hud.VisibleHintKey == "RIVER_SHOUT_ALIVE" && level.GetNode<Node3D>("Lanterns").Visible, c.Hud.VisibleHintKey);
        c.Check("in the circle the action shows", c.Player.Focus == item && item.PromptKey == "PROMPT_YIELD");
        int shown = 0, looks = 0;
        for (int ring = 0; ring < 3; ring++)
            for (int k = 0; k < 12; k++)
            {
                PutOnBank(c, BankStone + new Vector3(1.6f + ring, 0f, 0f).Rotated(Vector3.Up, k * Mathf.Pi / 6f));
                await c.Frames(4);
                looks++;
                if (c.Player.Focus != null) shown++;
            }
        c.Check("outside the circle it never shows", shown == 0, $"{shown} of {looks} places");

        PutOnBank(c, BankCircle);
        await c.Frames(6);
        await HoldInteract(c, 1.0);
        c.Check("let go too soon: legs and staff are his again", !level.Yielded && !c.Player.InputLocked && c.Player.HasStaff);
        double held = await HoldInteract(c, 3.0, () => level.Yielded);
        c.Check("held for 1.5 s he leaves the staff and kneels", level.Yielded && !c.Player.HasStaff && Mathf.Abs(held - 1.5) < 0.1, $"{held:0.00} s");
        double t = await Pass(c, () => c.Scene is CellLevel, 6);
        c.Check("a blow, black, and the cell", c.Scene is CellLevel, $"{t:0.0} s");
        await SettleRouter(c);

        level = await LoadBank(c);
        level.WatchAfterSeconds = 0f;
        level.Men.PauseSeconds = 1000f;
        await Pass(c, () => level.WatchThere, 5);
        level.Men.Watch[4].Struck(BankCircle, new StaffBlow(1f, 1f));
        PutOnBank(c, BankCircle);
        await c.Frames(4);
        c.Check("to men he has struck he cannot", level.StruckTheWatch && c.Player.Focus == null);
    }

    private static async Task<double> HoldInteract(ScenarioContext c, double seconds, System.Func<bool> until = null)
    {
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Interact, Pressed = true });
        double t = await Pass(c, () => until?.Invoke() == true, seconds);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Interact, Pressed = false });
        await c.Frames(3);
        return t;
    }

    // ------------------------------------------------ cell_ends_the_prologue

    /// <summary>
    /// Order §4. Two seconds of black, six on the straw, then his legs; he cannot
    /// leave the room; the gaoler speaks; the title, the attempt won, the save gone,
    /// the menu. With <c>--negative</c> the legs are his at once: the check must fail.
    /// </summary>
    private static async Task CellEndsThePrologue(ScenarioContext c)
    {
        await SettleRouter(c);
        Checkpoints.Clear();
        SaveStore.WritingEnabled = true;
        try
        {
            await c.Load(CellLevel.ScenePath);
            var level = c.Scene as CellLevel;
            await c.Frames(4);
            if (ScenarioContext.Negative) c.Player.InputLocked = false;
            bool finished = false;
            level.Finished += () => finished = true;
            c.Check("the cell is a place to resume from", SaveStore.TryLoad(out SaveGame save) && save.SectionId == CellLevel.SectionCell);
            Vector3 lay = c.Player.GlobalPosition;
            PressTowards(Vector3.Right);
            double lying = await Pass(c, () => level.OnHisFeet, 15);
            c.Check("he lies there and cannot move", ScenarioContext.Flat(lay, c.Player.GlobalPosition) < 0.05f && lying > 8, $"{lying:0.0} s, {ScenarioContext.Flat(lay, c.Player.GlobalPosition):0.00} m");
            float walked = 0f;
            for (int k = 0; k < 4; k++)
            {
                PressTowards(Vector3.Right.Rotated(Vector3.Up, k * Mathf.Pi / 2f));
                await c.Wait(0.8);
                walked = Mathf.Max(walked, ScenarioContext.Flat(lay, c.Player.GlobalPosition));
            }
            ReleaseMovement();
            c.Check("three steps and no more", walked is > 1f and < 3.2f, $"{walked:0.0} m");
            await Pass(c, () => c.Hud.VisibleHintKey == "CELL_GAOLER", 6);
            c.Check("the gaoler speaks", c.Hud.VisibleHintKey == "CELL_GAOLER");
            await Pass(c, () => level.Ended, 8);
            c.Check("the title of chapter one", finished && c.Hud.GetNode<Label>("%BannerTitle").Text == "CHAPTER_ONE_TITLE");
            c.Check("the attempt is won and the save is gone", level.GetNode<LevelAttempt>("Attempt").Over && !SaveStore.TryLoad(out _));
            c.Check("back to the menu", await AwaitScene(c, Frontend.Routes.MainMenu), c.Scene?.SceneFilePath);
            await SettleRouter(c);
        }
        finally
        {
            ReleaseMovement();
            SaveStore.WritingEnabled = false;
        }
    }

    // ------------------------------------------------ drain_to_cell

    /// <summary>
    /// A8. From the drain of the market to the title of chapter one in one game,
    /// never through the menu: the channel, the dam, the bank (a new checkpoint, the
    /// staff in his hands, no suggestion), a death there that starts again there,
    /// the surrender, the cell. Inside the channel he is put before the dam: its way is judged by
    /// its own bench. With <c>--negative</c> he never opens the dam.
    /// </summary>
    private static async Task DrainToCell(ScenarioContext c)
    {
        if (!BeginSaveScenario(c, out SavedGameState state)) return;
        try
        {
            SaveStore.WritingEnabled = true;
            RooftopsLevel market = await LoadMarket(c, RooftopsLevel.SectionDrain, 2);
            market.CalmTheStreet();
            await OpenDrain(c);
            c.Check("the drain leads to the channel", await AwaitScene(c, CanalLevel.ScenePath), c.Scene?.SceneFilePath);
            await SettleRouter(c);
            if (c.Scene is not CanalLevel canal) return;
            var dam = canal.GetNode<LockInteraction>("DamLock");
            PutInCanal(c, canal.GetNode<LevelAttempt>("Attempt").FindSection(CanalLevel.SectionSluice).GlobalPosition);
            await c.Frames(6);
            if (!ScenarioContext.Negative) dam.Interact(c.Player);
            await HoldInteract(c, 8, () => canal.Escaped);
            c.Check("the dam leads to the bank", await AwaitScene(c, RiversideLevel.ScenePath), c.Scene?.SceneFilePath);
            await SettleRouter(c);
            if (c.Scene is not RiversideLevel bank) return;
            await c.Frames(4);
            c.Check("with the staff in his hands, whole, and nobody suggests anything", c.Player.HasStaff && c.Player.HealthValue == c.Player.HealthMax && c.Hud.VisibleHintKey == "", c.Hud.VisibleHintKey);
            c.Check("the save names the bank", SaveStore.TryLoad(out SaveGame save) && save.ScenePath == RiversideLevel.ScenePath && save.SectionId == RiversideLevel.SectionRiverside);
            c.Check("no deaths on it yet", RiversideLevel.Deaths == 0);

            ulong before = bank.GetInstanceId();
            c.Player.Wound(1000f, 0f);
            await Pass(c, () => c.Scene is RiversideLevel now && now.GetInstanceId() != before, 8);
            await SettleRouter(c);
            bank = c.Scene as RiversideLevel;
            c.Check("dead there, he starts again there with the staff", bank != null && bank.GetInstanceId() != before && RiversideLevel.Deaths == 1 && c.Player.HasStaff, $"{RiversideLevel.Deaths}");
            if (bank == null) return;

            Vector3[] way = bank.GetNode<PatrolRoute>("Way").Points;
            int next = 1;
            await Pass(c, () =>
            {
                Vector3 me = c.Player.GlobalPosition;
                if (next < way.Length - 1 && ScenarioContext.Flat(me, way[next]) < 0.6f) next++;
                Vector3 to = (next < way.Length - 1 ? way[next] : BankCircle) - me;
                to.Y = 0f;
                PressTowards(to.Normalized());
                return ScenarioContext.Flat(me, BankCircle) < 0.3f;
            }, 25);
            ReleaseMovement();
            await Pass(c, () => bank.WatchThere, 4);
            await c.Frames(6);
            await HoldInteract(c, 3, () => bank.Yielded);
            c.Check("he gives himself up, and wakes in the cell", await AwaitScene(c, CellLevel.ScenePath), c.Scene?.SceneFilePath);
            await SettleRouter(c);
            if (c.Scene is not CellLevel cell) return;
            await Pass(c, () => cell.Ended, 40);
            c.Check("chapter one, and the prologue is over", cell.Ended && c.Hud.GetNode<Label>("%BannerTitle").Text == "CHAPTER_ONE_TITLE" && !SaveStore.TryLoad(out _));
            c.Check("only now the menu", await AwaitScene(c, Frontend.Routes.MainMenu), c.Scene?.SceneFilePath);
        }
        finally
        {
            ReleaseMovement();
            RoofBot.Interact(false);
            await SettleRouter(c);
            EndSaveScenario(state);
        }
    }

    // ------------------------------------------------ riverside_pictures

    /// <summary>
    /// To be looked at with a window and <c>--write-movie</c>: the bank from the four
    /// corners at the mouth, half way, before and after the shout; then the cell.
    /// Headless it only checks that the scenes load.
    /// </summary>
    private static async Task RiversidePictures(ScenarioContext c)
    {
        RiversideLevel level = await LoadBank(c);
        level.WatchAfterSeconds = level.WatchAfterMetres = 1000f;
        bool window = DisplayServer.GetName() != "headless";
        foreach ((Vector3 at, bool lit) in new List<(Vector3, bool)> { (BankMouth, false), (new(-105.6f, BankFloor, 39f), false), (new(-107f, BankFloor, 44.5f), false), (new(-107.8f, BankFloor, 46.9f), true) })
        {
            PutOnBank(c, at);
            CameraRig.Current.GlobalPosition = at;
            if (lit) { level.WatchAfterSeconds = 0f; await Pass(c, () => level.WatchThere, 5); }
            for (int turn = 0; window && turn < 4; turn++)
            {
                CameraRig.Current.TurnTo(45f + 90f * turn, atOnce: true);
                await c.Wait(1.0);
            }
        }
        c.Check("the bank is there", level.WatchThere);
        if (window) await RiversideMoments(c);
        await c.Load(CellLevel.ScenePath);
        if (window)
        {
            await c.Wait(10.5);
            for (int turn = 1; turn < 4; turn++)
            {
                CameraRig.Current.TurnTo(45f + 90f * turn, atOnce: true);
                await c.Wait(1.0);
            }
        }
        c.Check("the cell is there", c.Scene is CellLevel);
    }

    /// <summary>A6: whole frames of the three moments, as they come in play, in the four rotations.</summary>
    private static async Task RiversideMoments(ScenarioContext c)
    {
        for (int turn = 0; turn < 4; turn++)
        {
            RiversideLevel level = await LoadBank(c);
            CameraRig.Current.TurnTo(45f + 90f * turn, atOnce: true);
            Vector3[] way = level.GetNode<PatrolRoute>("Way").Points;
            int next = 1;
            async Task WalkUntil(System.Func<bool> there)
            {
                await Pass(c, () =>
                {
                    Vector3 me = c.Player.GlobalPosition;
                    if (next < way.Length - 1 && ScenarioContext.Flat(me, way[next]) < 0.6f) next++;
                    Vector3 to = (next < way.Length - 1 ? way[next] : BankCircle) - me;
                    to.Y = 0f;
                    PressTowards(to.Normalized());
                    return there();
                }, 25);
                ReleaseMovement();
            }
            await WalkUntil(() => level.SilentThere);
            await c.Wait(1.5);
            await Shot(c, $"1-silenziosi-{turn}");
            await WalkUntil(() => level.Shouted);
            await Pass(c, () => level.WatchThere, 4);
            await c.Wait(0.4);
            await Shot(c, $"2-ronda-{turn}");
            await WalkUntil(() => ScenarioContext.Flat(c.Player.GlobalPosition, BankCircle) < 0.3f);
            await c.Frames(3);
            Input.ParseInputEvent(new InputEventAction { Action = InputActions.Interact, Pressed = true });
            await Pass(c, () => level.Yielded, 4);
            Input.ParseInputEvent(new InputEventAction { Action = InputActions.Interact, Pressed = false });
            await c.Wait(1.6);
            await Shot(c, $"3-resa-{turn}");
            await Pass(c, () => c.Scene is CellLevel, 6);
            await SettleRouter(c);
        }
    }

    // ------------------------------------------------ riverside_two_groups

    /// <summary>
    /// Order §2, §3, A5. The three come out after 6 m, the five after 14 m or 12 s.
    /// The five run to their places and stay there, sword down, whatever happens
    /// to him; the three reach whoever stands between the groups in 5 to 8 s, and at
    /// most two strike at once. Struck, the five fight, all of them. While he gives
    /// himself up the three stop at the light, and come on again if he lets go. With
    /// <c>--negative</c> the watch does not wait.
    /// </summary>
    private static async Task RiversideTwoGroups(ScenarioContext c)
    {
        RiversideLevel level = await LoadBank(c);
        RiversideMen men = level.Men;
        level.WatchAfterSeconds = 1000f;
        PutOnBank(c, new Vector3(-104.4f, BankFloor, 35.2f));
        await c.Frames(4);
        c.Check("before 6 m nobody", men.Silent.Count == 0 && men.Watch.Count == 0, $"{level.Along:0.0} m");
        PutOnBank(c, new Vector3(-105.2f, BankFloor, 37.6f));
        await c.Frames(4);
        c.Check("after 6 m the three, in silence", men.Silent.Count == 3 && men.Watch.Count == 0 && !level.Shouted && !c.Hud.VisibleHintKey.StartsWith("RIVER"), $"{level.Along:0.0} m, '{c.Hud.VisibleHintKey}'");

        // As he would have walked: from 6 to 14 m at a walk, then he stands between the two groups.
        Vector3 between = new(-107.9f, BankFloor, 45.2f);
        await Pass(c, () =>
        {
            Vector3 to = between - c.Player.GlobalPosition;
            to.Y = 0f;
            PressTowards(to.Normalized());
            return to.Length() < 0.4f;
        }, 8);
        ReleaseMovement();
        c.Check("after 14 m the shout and the five", level.Shouted && men.Watch.Count == 5, $"{level.Along:0.0} m");
        double reached = 0, first = -1;
        var spots = level.GetNode<Node3D>("GuardSpots");
        float strayed = 0f;
        int most = 0, struck = 0;
        double placed = await Pass(c, () => level.WatchThere, 5);
        if (ScenarioContext.Negative) foreach (Swordsman man in men.Watch) man.Wake();
        reached = placed;
        float near = float.MaxValue;
        await Pass(c, () =>
        {
            reached += ScenarioContext.Step;
            foreach (Swordsman man in men.Silent)
            {
                near = Mathf.Min(near, ScenarioContext.Flat(man.GlobalPosition, c.Player.GlobalPosition));
                if (first < 0 && ScenarioContext.Flat(man.GlobalPosition, c.Player.GlobalPosition) <= man.Def.StrikeFrom) first = reached;
            }
            for (int i = 0; i < men.Watch.Count; i++) strayed = Mathf.Max(strayed, ScenarioContext.Flat(men.Watch[i].GlobalPosition, spots.GetChild<Node3D>(i).GlobalPosition));
            most = Mathf.Max(most, level.Ring.Attacking);
            struck = Mathf.Max(struck, System.Linq.Enumerable.Sum(men.Watch, m => m.BlowsStruck));
            return !c.Player.Alive;
        }, 20);
        c.Check("the five are in their places within 2 s of the shout", placed < 2.1, $"{placed:0.0} s");
        c.Check("the three reach him in 5 to 8 s from the shout (A5)", first is >= 5 and <= 8, $"{first:0.0} s, nearest {near:0.0} m");
        c.Check("the five neither advance nor strike", strayed < 0.4f && struck == 0, $"{strayed:0.00} m, {struck} blows");
        c.Check("two at once at most", most is > 0 and <= 2, $"{most}");
        c.Check("who stands there dies", !c.Player.Alive);

        // Struck, all five fight.
        level = await LoadBank(c);
        level.WatchAfterSeconds = 0f;
        await Pass(c, () => level.WatchThere, 5);
        level.Men.Watch[0].Struck(BankCircle, new StaffBlow(1f, 1f));
        await c.Frames(2);
        c.Check("one struck, five fight", System.Linq.Enumerable.All(level.Men.Watch, m => !m.Waiting) && level.StruckTheWatch);

        // In the light, with the three on him.
        level = await LoadBank(c);
        level.WatchAfterSeconds = 0f;
        PutOnBank(c, BankMouth);
        // On foot: out of sight, the silent men follow where he has walked.
        Vector3[] way = level.GetNode<PatrolRoute>("Way").Points;
        int next = 1;
        await Pass(c, () =>
        {
            Vector3 me = c.Player.GlobalPosition;
            if (next < way.Length - 1 && ScenarioContext.Flat(me, way[next]) < 0.6f) next++;
            Vector3 to = (next < way.Length - 1 ? way[next] : BankCircle) - me;
            to.Y = 0f;
            PressTowards(to.Normalized());
            return ScenarioContext.Flat(me, BankCircle) < 0.3f;
        }, 25);
        ReleaseMovement();
        c.Check("he walked to the light", ScenarioContext.Flat(c.Player.GlobalPosition, BankCircle) < 0.6f, $"{c.Player.GlobalPosition}");
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Interact, Pressed = false });
        await Pass(c, () => System.Linq.Enumerable.Any(level.Men.Silent, m => ScenarioContext.Flat(m.GlobalPosition, BankStone) < 4.2f), 15);
        level.GetNode<PickupItem>("Yield").HoldSeconds = 100f;
        float life = c.Player.HealthValue;
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Interact, Pressed = true });
        await Pass(c, () => System.Linq.Enumerable.All(level.Men.Silent, m => m.Waiting), 20);
        await c.Wait(2.0);
        c.Check("while he gives himself up the three stop at the light", System.Linq.Enumerable.All(level.Men.Silent, m => m.Waiting && m.Now == Swordsman.Mood.Idle) && c.Player.HealthValue >= life,
            string.Join("; ", System.Linq.Enumerable.Select(level.Men.Silent, m => $"{m.Now} {ScenarioContext.Flat(m.GlobalPosition, BankStone):0.0} m")) + $", health {c.Player.HealthValue:0}");
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Interact, Pressed = false });
        await c.Frames(6);
        c.Check("he lets go: they come on", System.Linq.Enumerable.All(level.Men.Silent, m => !m.Waiting));
    }
}

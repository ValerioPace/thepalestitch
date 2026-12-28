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
        level.StruckTheWatch = true;
        await c.Frames(4);
        c.Check("to men he has struck he cannot", c.Player.Focus == null);
        level.StruckTheWatch = false;
        await c.Frames(4);
        double held = await HoldInteract(c, 3.0, () => level.Yielded);
        c.Check("held for 1.5 s he leaves the staff and kneels", level.Yielded && !c.Player.HasStaff && Mathf.Abs(held - 1.5) < 0.1, $"{held:0.00} s");
        double t = await Pass(c, () => c.Scene is CellLevel, 6);
        c.Check("a blow, black, and the cell", c.Scene is CellLevel, $"{t:0.0} s");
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
            if (lit) { level.WatchAfterSeconds = 0f; await c.Frames(3); }
            for (int turn = 0; window && turn < 4; turn++)
            {
                CameraRig.Current.TurnTo(45f + 90f * turn, atOnce: true);
                await c.Wait(1.0);
            }
        }
        c.Check("the bank is there", level.WatchThere);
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
}

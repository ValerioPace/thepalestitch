using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;
using ThePaleStitch.UI;

namespace ThePaleStitch.Dev;

/// <summary>
/// The seven defects seen in the owner's video (M2.23, FIX-022), one scenario
/// each: every one of them fails on the milestone the video was made with.
/// </summary>
public static partial class Scenarios
{
    private static readonly Vector3 InStudy = new(23f, 3.05f, -11f), InStoreroom = new(23f, 0.05f, -12f), InStreet = new(22f, 0.05f, -5.5f);

    /// <summary>Defect 1, A3: the signs of who is on another storey do not show, whichever way the camera is turned.</summary>
    private static async Task SignsStayOnTheirStorey(ScenarioContext c)
    {
        await c.LoadAtSection(Routes.Prologue, "trap", 1);
        await c.Frames(10);
        var signs = new (string Who, Vector3 Bearer)[] { ("study", InStudy), ("storeroom", InStoreroom), ("street", InStreet) };
        Actor guard = c.Guard;
        guard.SetPhysicsProcess(false);
        var mark = guard.GetNode<Label3D>("Mark");
        mark.Text = "!";
        CameraRig rig = CameraRig.Current;
        foreach (float yaw in new[] { 45f, 135f, 225f, 315f })
        {
            rig.TurnTo(yaw, atOnce: true);
            foreach ((string where, Vector3 me) in signs)
            {
                c.Player.GlobalPosition = me;
                c.Player.Velocity = Vector3.Zero;
                foreach ((string who, Vector3 at) in signs)
                {
                    guard.GlobalPosition = at;
                    await c.Frames(3);
                    // In the street everybody shows; in the house only who is on the player's own storey.
                    bool shows = who == "street" || who == where;
                    c.Check($"{yaw:0}°, player in the {where}: a sign in the {who} {(shows ? "shows" : "does not show")}", mark.IsVisibleInTree() == shows);
                }
            }
        }
    }

    /// <summary>Defect 1, the other half: the <c>!</c> of the maid in the trap goes out after 3 s, and does not come back.</summary>
    private static async Task MaidSignGoesOut(ScenarioContext c)
    {
        await c.LoadAtSection(Routes.Prologue, "trap", 1);
        await c.Frames(6);
        Sleeper maid = MaidOf(c);
        c.Check("the bell wakes her: the sign shows", SignOf(maid) == "!", SignOf(maid));
        await c.Wait(2.7);
        c.Check("just before 3 s it is there", SignOf(maid) == "!", SignOf(maid));
        await c.Wait(0.5);
        c.Check("after 3 s it is out", SignOf(maid) == "", SignOf(maid));
        await c.Wait(5.0);
        c.Check("and stays out after the line of the scream", SignOf(maid) == "", SignOf(maid));
    }

    /// <summary>Defect 2: boards underfoot on the whole first floor, for the HUD and for the noise; the stairs keep their own.</summary>
    private static async Task FirstFloorIsBoards(ScenarioContext c)
    {
        await c.LoadAtSection(Routes.Prologue, "house", 0);
        PlayerController p = c.Player;
        async Task<SurfaceType> At(Vector3 feet)
        {
            p.GlobalPosition = feet;
            p.Velocity = Vector3.Zero;
            await c.Frames(6);
            return p.CurrentSurface;
        }
        foreach ((string room, Vector3 at) in new[] { ("study", InStudy), ("corridor", new Vector3(23f, 3.05f, -15f)), ("chamber", new Vector3(19f, 3.05f, -12f)), ("study door", new Vector3(22f, 3.05f, -13.2f)), ("dormer", new Vector3(18.2f, 3.05f, -15f)) })
        {
            SurfaceType surface = await At(at);
            c.Check($"{room}: boards", surface == SurfaceType.Wood, surface.ToString());
        }
        c.Check("a step on them is 1.25 times one on stone", Mathf.IsEqualApprox(p.FootstepRadius(), p.WalkNoise * 1.25f * p.Profile.NoiseMultiplier), $"{p.FootstepRadius():0.00} m");
        SurfaceType ground = await At(InStoreroom);
        c.Check("the ground floor is as it was", ground == SurfaceType.Straw, ground.ToString());
    }

    /// <summary>Defect 3: a stuck arrow has a shaft one can see, and is gone after its time.</summary>
    private static async Task StuckArrowsFade(ScenarioContext c)
    {
        await c.Load(RooftopsLevel.ScenePath);
        await c.Frames(6);
        ((RooftopsLevel)c.Scene).CalmTheStreet();
        ArrowPool pool = c.Scene.FindChildren("*", owned: false).OfType<ArrowPool>().First();
        pool.Target = null;
        Vector3 at = c.Player.GlobalPosition + Vector3.Up * 4f;
        pool.Loose(at, at + new Vector3(1.5f, -4f, 0f), 0.6f);
        int arrow = pool.LastLoosed;
        while (pool.InFlight(arrow)) await c.Frames(1);
        c.Check("the arrow is stuck, in sight", pool.ArrowShown(arrow));
        var look = pool.GetNode<Node3D>($"Arrow{arrow}");
        float Bright(string part) => ((StandardMaterial3D)look.GetNode<MeshInstance3D>(part).GetActiveMaterial(0)).AlbedoColor.Luminance;
        c.Check("the shaft shows and the feather does not shine: one is not twice as bright as the other", Bright("Shaft") > 0.3f && Bright("Feather") < 2f * Bright("Shaft"), $"shaft {Bright("Shaft"):0.00}, feather {Bright("Feather"):0.00}");
        await c.Wait(5.0);
        c.Check("after 5 s it is still there", pool.ArrowShown(arrow));
        await c.Wait(1.3);
        c.Check("after 6 s it is gone", !pool.ArrowShown(arrow));
    }

    /// <summary>
    /// Defect 4, A4: with everything on at once no line of the play screen lies on
    /// another, at every size of window and in both languages.
    /// </summary>
    private static async Task HudLinesDoNotOverlap(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.3);
        c.Player.SetPhysicsProcess(false);   // the HUD shows what this scenario tells it
        Hud hud = c.Hud;
        Window window = c.Tree.Root;
        Vector2I before = window.Size;
        string locale = TranslationServer.GetLocale();
        string[] names = { "Objective", "Bell", "Alert", "Hint", "Prompt", "ActionProgress", "Breath", "Health", "Stance", "Surface", "Noise", "Staff", "LightGem" };
        // The longest of each: what can be asked of the player, and where he can stand.
        string[] prompts = { "PROMPT_DRAIN", "PROMPT_PICK_LOCK", "PROMPT_FORCE_SHUTTER", "PROMPT_GUTTER" };
        try
        {
            foreach (string language in new[] { "it", "en" })
            {
                TranslationServer.SetLocale(language);
                foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1600, 900), new Vector2I(1920, 1080) })
                {
                    window.Size = size;
                    var clashes = new HashSet<string>();
                    foreach (string prompt in prompts)
                    {
                        GameEvents.Player(new GameEvents.PlayerStatus(0.5f, 0.5f, "STANCE_RUN", "SURFACE_CREAKINGWOOD", prompt));
                        GameEvents.Stamina(40f, 95f);
                        GameEvents.Health(40f, 100f);
                        GameEvents.Staff(true);
                        hud.SetProgress(0.5f);
                        hud.SetBell(true);
                        hud.SetContextHint("HINT_LOCKPICK");
                        hud.SetObjective("PROLOGUE_OBJ_ROOFS");
                        for (int i = 0; i < 4; i++) await c.Tree.ToSignal(c.Tree, SceneTree.SignalName.ProcessFrame);
                        var rects = names.Select(n => (Name: n, Rect: Drawn(hud.GetNode<Control>("%" + n)))).ToList();
                        for (int a = 0; a < rects.Count; a++)
                            for (int b = 0; b < a; b++)
                                if (rects[a].Rect.Intersects(rects[b].Rect)) clashes.Add($"{rects[b].Name} on {rects[a].Name}");
                    }
                    c.Check($"{language}, {size.X} x {size.Y}: no line on another", clashes.Count == 0, string.Join(", ", clashes));
                }
            }
        }
        finally
        {
            window.Size = before;
            TranslationServer.SetLocale(locale);
            GameEvents.Staff(false);
        }
    }

    /// <summary>What a control really covers: a label its text, not its whole box.</summary>
    private static Rect2 Drawn(Control control)
    {
        Rect2 box = control.GetGlobalRect();
        if (!control.IsVisibleInTree()) return new Rect2(-1000f, -1000f, 0f, 0f);
        if (control is not Label label) return box;
        if (label.Text == "") return new Rect2(-1000f, -1000f, 0f, 0f);
        string text = label.CanAutoTranslate() ? label.Tr(label.Text) : label.Text;
        Font font = label.GetThemeFont("font");
        int size = label.GetThemeFontSize("font_size");
        Vector2 need = font.GetMultilineStringSize(text, HorizontalAlignment.Left, label.AutowrapMode == TextServer.AutowrapMode.Off ? -1f : box.Size.X, size);
        float x = label.HorizontalAlignment switch
        {
            HorizontalAlignment.Center => box.Position.X + (box.Size.X - need.X) / 2f,
            HorizontalAlignment.Right => box.End.X - need.X,
            _ => box.Position.X,
        };
        return new Rect2(x, box.Position.Y, need.X, need.Y);
    }

    /// <summary>Defect 5: with the candle out the first floor is not black for the eye, and just as dark for the player's sensor.</summary>
    private static async Task StudyHasMoonlight(ScenarioContext c)
    {
        await c.LoadAtSection(Routes.Prologue, "trap", 1);
        await c.Frames(30);
        List<Light3D> blades = c.Scene.GetNode("Visual").FindChildren("*", "Light3D", owned: false).OfType<Light3D>().Where(l => l.IsVisibleInTree()).ToList();
        foreach ((string room, Vector3 at) in new[] { ("study", InStudy), ("shutter", new Vector3(18.2f, 3.05f, -14.6f)) })
        {
            c.Check($"{room}: a light for the eye reaches it", blades.Any(l => l.GlobalPosition.DistanceTo(at) < (l is SpotLight3D s ? s.SpotRange : ((OmniLight3D)l).OmniRange)), $"{blades.Count} lights in the visual scene");
            c.Player.GlobalPosition = at;
            c.Player.Velocity = Vector3.Zero;
            await c.Wait(0.4);
            float with = c.Player.Sensor.Exposure;
            foreach (Light3D light in blades) light.Visible = false;
            await c.Wait(0.4);
            c.Check($"{room}: the sensor does not know it", Mathf.Abs(with - c.Player.Sensor.Exposure) < 0.002f, $"{with:0.000} / {c.Player.Sensor.Exposure:0.000}");
            foreach (Light3D light in blades) light.Visible = true;
        }
    }

    /// <summary>Defect 6: a hint is given once a game: not at every toll, not at every new attempt; a new game gives it again.</summary>
    private static async Task HintsAreGivenOnce(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.3);
        c.Hud.SetBell(true);
        c.Check("the first toll explains the bell", c.Hud.VisibleHintKey == "HINT_BELL", c.Hud.VisibleHintKey);
        await c.Wait(6.5);
        c.Hud.SetBell(false);
        c.Hud.SetBell(true);
        c.Check("the second does not", c.Hud.VisibleHintKey != "HINT_BELL", c.Hud.VisibleHintKey);
        c.Check("the note at the top stays", c.Hud.GetNode<Label>("%Bell").Visible);
        c.Hud.Notify("TRAP_SHOUT_DOOR", 1f);
        c.Hud.Notify("", 0f);
        c.Hud.Notify("TRAP_SHOUT_DOOR", 1f);
        c.Check("a shout can come again", c.Hud.VisibleHintKey == "TRAP_SHOUT_DOOR", c.Hud.VisibleHintKey);

        // A new attempt, as the game does it: the same scene again.
        await c.Load(RooftopsLevel.ScenePath);
        await c.Frames(6);
        c.Check("the first time on the roofs he is told how to jump", c.Hud.VisibleHintKey == "HINT_JUMP", c.Hud.VisibleHintKey);
        SceneRouter.ChangeScene(c.Tree, RooftopsLevel.ScenePath);
        await c.Frames(10);
        c.Check("at the next attempt he is not", c.Hud.VisibleHintKey != "HINT_JUMP", c.Hud.VisibleHintKey);
        await c.Load(RooftopsLevel.ScenePath);
        await c.Frames(6);
        c.Check("a new game tells it again", c.Hud.VisibleHintKey == "HINT_JUMP", c.Hud.VisibleHintKey);
    }

    /// <summary>Defect 7: no pointer in play, a pointer in the pause and in the menus.</summary>
    private static async Task PointerIsHiddenInPlay(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.2);
        c.Check("in play: hidden", Mouse.Wanted == Input.MouseModeEnum.Captured, Mouse.Wanted.ToString());
        await c.Tap(InputActions.Pause);
        c.Check("in the pause: there", c.Tree.Paused && Mouse.Wanted == Input.MouseModeEnum.Visible, Mouse.Wanted.ToString());
        await c.Tap(InputActions.Pause);
        c.Check("after it: hidden again", !c.Tree.Paused && Mouse.Wanted == Input.MouseModeEnum.Captured, Mouse.Wanted.ToString());
        CameraRig.Current.EnterFirstPerson(null, scripted: true);
        CameraRig.Current.ExitFirstPerson();
        c.Check("after a look in first person: hidden", Mouse.Wanted == Input.MouseModeEnum.Captured, Mouse.Wanted.ToString());
        SceneRouter.Instance.GoTo(Routes.MainMenu);
        await c.Wait(2.5);
        c.Check("in the menu: there", c.Scene.SceneFilePath == Routes.MainMenu && Mouse.Wanted == Input.MouseModeEnum.Visible, Mouse.Wanted.ToString());
    }
}

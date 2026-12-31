using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Audio;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of M2.22: the maid is noticed. Her breath and its silence, the line
/// of text, the light on her that no guard's eye counts, the pictures.
/// </summary>
public static partial class Scenarios
{
    private const string BreathKey = "maid_breath", BreathingText = "HOUSE_BREATHING";

    /// <summary>Just inside the front door; the foot of the stairs, before the first step.</summary>
    private static readonly Vector3 InsideTheDoor = new(22f, 0.05f, -9.5f), FirstStep = new(25.6f, 0.05f, -10.2f);

    /// <summary>
    /// Order M2.22. Asleep she breathes every 4 s and the blanket moves with it; no
    /// noise of the game comes of it. Heard at the front door, louder at the stairs. A
    /// creak: the breath stops at once and does not come back until she sleeps
    /// again. The candle and the scream sound. With <c>--negative</c> she is never
    /// disturbed: the silence must fail.
    /// </summary>
    private static async Task MaidBreathes(ScenarioContext c)
    {
        await LoadSection(c, "house");
        SilenceTheBell(c);
        Sleeper maid = MaidOf(c);
        var board = c.Scene.GetNode<SoundBoard>("Audio");
        var blanket = maid.GetNode<Node3D>("Visual/Lying/Blanket");
        int noises = 0;
        void Count(NoiseEvent n) { if (n.Source == maid) noises++; }
        NoiseBus.Emitted += Count;
        try
        {
            int first = Played(board, BreathKey) + 1;
            await Pass(c, () => Played(board, BreathKey) >= first, 6);
            float low = 9f, high = 0f;
            double t = await Pass(c, () =>
            {
                low = Mathf.Min(low, blanket.Scale.Y);
                high = Mathf.Max(high, blanket.Scale.Y);
                return Played(board, BreathKey) >= first + 3;
            }, 20);
            c.Check("a breath every 4 s", Mathf.Abs(t - 12) < 0.1, $"three in {t:0.00} s");
            c.Check("the blanket rises and falls", high - low > 0.4f, $"× {low:0.00}–{high:0.00}");
            c.Check("no noise of the game comes of it", noises == 0, $"{noises}");

            float bank = BankVolume(board, BreathKey);
            Put(c, InsideTheDoor);
            int before = Played(board, BreathKey);
            await Pass(c, () => Played(board, BreathKey) > before, 6);
            float door = Volume(board, BreathKey);
            Put(c, FirstStep);
            before = Played(board, BreathKey);
            await Pass(c, () => Played(board, BreathKey) > before, 6);
            float stairs = Volume(board, BreathKey);
            c.Check("heard at the front door", door > bank - 16f, $"{door:0.0} dB, the bank says {bank:0.0}");
            c.Check("louder at the stairs", stairs > door + 1f, $"{stairs:0.0} dB against {door:0.0}");

            await c.Tap(InputActions.Sneak);
            Put(c, BehindTheBales);
            before = Played(board, BreathKey);
            await Pass(c, () => Played(board, BreathKey) > before, 6);
            await c.Wait(0.5);
            before = Played(board, BreathKey);
            if (!ScenarioContext.Negative) Creak(c, WornStep);
            await c.Frames(3);
            float still = blanket.Scale.Y;
            c.Check("a creak: she turns over, with a sound", Played(board, "maid_turns") == 1, $"{Played(board, "maid_turns")}");
            c.Check("and the breath is cut short", !board.GetNode<AudioStreamPlayer>(BreathKey).Playing);
            await c.Wait(9);
            c.Check("the silence is the alarm: no breath, the blanket still", Played(board, BreathKey) == before && Mathf.IsEqualApprox(blanket.Scale.Y, still), $"{Played(board, BreathKey) - before} breaths");
            await Pass(c, () => maid.Current == StateKind.Asleep, 25);
            await Pass(c, () => Played(board, BreathKey) > before, 6);
            c.Check("asleep again, she breathes again", Played(board, BreathKey) > before);

            Creak(c, WornStep);
            await c.Frames(6);
            Creak(c, WornStep);
            await Pass(c, () => maid.Pose.CandleLit, 6);
            await c.Frames(2);
            c.Check("the candle sounds once", Played(board, "maid_candle") == 1, $"{Played(board, "maid_candle")}");
            GameEvents.Alarm(maid);
            await c.Frames(2);
            c.Check("so does the scream", Played(board, "maid_scream") == 1, $"{Played(board, "maid_scream")}");
        }
        finally
        {
            NoiseBus.Emitted -= Count;
            ReleaseMovement();
        }
    }

    /// <summary>
    /// A4. The line is shown when he enters after the lock, not in the street;
    /// caught and back at the door of the house, not again; the trap never shows
    /// it. A new game shows it again. With <c>--negative</c> the lock is never
    /// opened: the line must be missing.
    /// </summary>
    private static async Task MaidToldOnce(ScenarioContext c)
    {
        for (int game = 1; game <= 2; game++)
        {
            LevelAttempt.RequestedSection = null;
            await c.Load(Routes.Prologue);
            SilenceTheBell(c);
            Put(c, new Vector3(22f, 0.05f, -6.6f));
            await c.Frames(6);
            c.Check($"game {game}: nothing in the street", c.Hud.VisibleHintKey != BreathingText, c.Hud.VisibleHintKey);
            var door = c.Scene.GetNode<LockInteraction>("MerchantDoor");
            if (!ScenarioContext.Negative)
            {
                door.Interact(c.Player);
                Input.ActionPress(InputActions.Interact);
                await Pass(c, () => door.IsOpen, 20);
                Input.ActionRelease(InputActions.Interact);
                await c.Wait(0.5);
                Put(c, InsideTheDoor);
            }
            await Pass(c, () => c.Hud.VisibleHintKey == BreathingText, 2);
            c.Check($"game {game}: told on entering", c.Hud.VisibleHintKey == BreathingText, c.Hud.VisibleHintKey);
            if (ScenarioContext.Negative) return;

            ulong before = c.Scene.GetInstanceId();
            GameEvents.Alarm(MaidOf(c));
            await Pass(c, () => c.Scene != null && c.Scene.GetInstanceId() != before, 8);
            bool again = false;
            await Pass(c, () => { again |= c.Hud != null && c.Hud.VisibleHintKey == BreathingText; return false; }, 3);
            c.Check($"game {game}: the house starts over, not told again", !again && c.Scene.GetNode<LevelAttempt>("Attempt").Section == "house");
        }
    }

    /// <summary>
    /// A2, A3. The glow of the hearth on the maid is only for the eye: the sensor of
    /// the player reads the same with it and without, all round her bed. Then, with a
    /// window, whole frames: from the front door and from the first step, in the
    /// four rotations, and two 2 s apart. With <c>--negative</c> the glow is put
    /// among the lights of the game: the sensor must notice.
    /// </summary>
    private static async Task MaidIsSeen(ScenarioContext c)
    {
        await LoadSection(c, "house");
        SilenceTheBell(c);
        Sleeper maid = MaidOf(c);
        var glow = c.Scene.GetNode<Light3D>("Visual/World/MerchantHouse/Ground/Kitchen/HearthGlow");
        if (ScenarioContext.Negative) glow.AddToGroup(LightSensor.LightGroup);
        c.Check("the glow is not a light of the game", !glow.IsInGroup(LightSensor.LightGroup));
        c.Check("and falls on her only", glow.LightCullMask == 2u);
        float worst = 0f;
        foreach (Vector3 at in new[] { new Vector3(19.3f, 0.05f, -13.6f), new(20.4f, 0.05f, -12f), new(20.4f, 0.05f, -11f), new(20.6f, 0.05f, -9.6f), new(22f, 0.05f, -11.2f), FirstStep })
        {
            Put(c, at);
            glow.Visible = true;
            await c.Wait(2);
            float with = LightOn(c.Player.Sensor);
            glow.Visible = false;
            await c.Wait(2);
            worst = Mathf.Max(worst, Mathf.Abs(LightOn(c.Player.Sensor) - with));
        }
        glow.Visible = true;
        c.Check("the sensor of the player does not know of it", worst < 0.0005f, $"{worst:0.0000}");
        if (DisplayServer.GetName() == "headless") return;

        var rig = CameraRig.Current;
        foreach (var (name, at) in new[] { ("porta", InsideTheDoor), ("gradino", FirstStep) })
        {
            Put(c, at);
            for (int turn = 0; turn < 4; turn++)
            {
                rig.TurnTo(rig.StartYawDegrees + 90f * turn, atOnce: true);
                await c.Wait(2.5);
                await Shot(c, $"{name}-{turn}");
            }
        }
        rig.TurnTo(rig.StartYawDegrees, atOnce: true);
        Put(c, InsideTheDoor);
        await c.Wait(2);
        var blanket = maid.GetNode<Node3D>("Visual/Lying/Blanket");
        await Pass(c, () => blanket.Scale.Y < 0.78f, 6);
        await Shot(c, "respiro-0");
        await c.Wait(2);
        await Shot(c, "respiro-2s");
    }

    /// <summary>The light on every point of the body, added up.</summary>
    private static float LightOn(LightSensor sensor)
    {
        float sum = 0f;
        for (int i = 0; i < sensor.PointCount; i++) sum += sensor.PointLight(i);
        return sum;
    }

    private static async Task Shot(ScenarioContext c, string name)
    {
        await c.Scene.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        c.Scene.GetViewport().GetTexture().GetImage().SavePng($"{c.ReportDir}/{name}.png");
    }
}

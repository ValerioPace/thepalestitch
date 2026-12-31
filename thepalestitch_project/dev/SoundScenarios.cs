using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Audio;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the sound (M2.10, CR-007 first part). Headless Godot runs the
/// dummy audio driver: nothing is heard, so these scenarios prove the wiring
/// (events → sound requests, keys, buses, volumes) on the counters of the
/// <see cref="SoundBoard"/>. The listening is the committente's, on the PC.
/// With <c>--negative</c> the smoke scene loses its board before the checks:
/// they must fail.
/// </summary>
public static partial class Scenarios
{
    public const string SoundSmokeScene = "res://dev/scenes/SoundSmoke.tscn";

    /// <summary>Footstep radii of the player before the surface (PlayerController: SneakNoise, WalkNoise, RunNoise).</summary>
    private static readonly (string Stance, float Radius)[] StanceRadii = { ("sneak", 1.5f), ("walk", 4.5f), ("run", 9.0f) };

    /// <summary>Volumes are compared to this tolerance, in dB.</summary>
    private const float DbTolerance = 0.05f;

    /// <summary>A lock picker without a body, for the smoke scene.</summary>
    private sealed class SmokePicker : ILockpicker
    {
        public SmokePicker(Node3D source) => NoiseSource = source;
        public float LockpickSeconds => 1.5f;
        public float NoiseMultiplier => 1f;
        public Vector3 GlobalPosition => NoiseSource.GlobalPosition;
        public Node3D NoiseSource { get; }
    }

    /// <summary>Loads the smoke scene, stops its bell, and returns its board (null with --negative).</summary>
    private static async Task<SoundBoard> LoadSoundSmoke(ScenarioContext c, bool bellRuns = false)
    {
        await c.Load(SoundSmokeScene);
        NoiseBus.Reset();
        var bell = c.Scene.GetNode<AmbientNoiseSource>("Bell");
        if (!bellRuns) bell.SetPhysicsProcess(false);
        var board = c.Scene.GetNodeOrNull<SoundBoard>("Audio");
        if (ScenarioContext.Negative && board != null)
        {
            board.Free();
            board = null;
        }
        await c.Frames(2);
        return board;
    }

    private static int Played(SoundBoard board, string key) =>
        board != null && board.Played.TryGetValue(key, out int n) ? n : 0;

    private static float Volume(SoundBoard board, string key) =>
        board != null && board.LastVolumeDb.TryGetValue(key, out float db) ? db : float.NaN;

    private static float BankVolume(SoundBoard board, string key) => board?.Bank?.Find(key)?.VolumeDb ?? float.NaN;

    private static void SetSurface(SurfaceType surface) =>
        GameEvents.Player(new GameEvents.PlayerStatus(0f, 0f, "", SurfaceZone.NameKey(surface), ""));

    // ---------------------------------------------- sound_steps_follow_surface

    private static async Task SoundStepsFollowSurface(ScenarioContext c)
    {
        SoundBoard board = await LoadSoundSmoke(c);
        float reference = board?.Bank?.ReferenceRadius ?? 9f;
        Vector3 at = new(0f, 0f, 0f);

        // One step per surface, at the radius a walk on it has: the key follows the ground.
        var wrong = new List<string>();
        var volumes = new List<string>();
        foreach (Node node in c.Scene.GetNode("Surfaces").GetChildren())
        {
            if (node is not SurfaceZone zone) continue;
            string key = SoundBank.StepPrefix + zone.Surface.ToString().ToLowerInvariant();
            SetSurface(zone.Surface);
            int before = Played(board, key);
            float radius = NoiseBus.Emit(at, StanceRadii[1].Radius * zone.NoiseMultiplier, NoiseKind.Footstep, null);
            await c.Frames(1);
            float expected = BankVolume(board, key) + 20f * MathF.Log10(radius / reference);
            float got = Volume(board, key);
            if (board?.StepKey != key || Played(board, key) != before + 1 || MathF.Abs(got - expected) > DbTolerance)
                wrong.Add($"{zone.Surface}: key {board?.StepKey ?? "none"}, played {Played(board, key) - before}, {got:0.0} dB (expected {expected:0.0})");
            volumes.Add($"{zone.Surface} {got:0.0}");
        }
        c.Check("a step per surface, of the right key, at the volume of its radius (7 surfaces)", wrong.Count == 0 && volumes.Count == 7,
            wrong.Count > 0 ? string.Join("; ", wrong) : string.Join(", ", volumes) + " dB");

        // Sneak, walk, run on cobbles: louder and louder; the run on cobbles is the reference (0 dB).
        SetSurface(SurfaceType.Cobble);
        var byStance = new List<float>();
        foreach (var (_, radius) in StanceRadii)
        {
            NoiseBus.Emit(at, radius, NoiseKind.Footstep, null);
            await c.Frames(1);
            byStance.Add(Volume(board, "step_cobble"));
        }
        bool rising = byStance.Count == 3 && byStance[0] < byStance[1] && byStance[1] < byStance[2];
        c.Check("sneaking, walking and running sound louder and louder; running on cobbles at 0 dB",
            rising && MathF.Abs(byStance[2] - BankVolume(board, "step_cobble")) <= DbTolerance,
            string.Join(" < ", byStance.ConvertAll(v => $"{v:0.0} dB")));

        // Under the bell the same run is masked like its ring, so it sounds lower.
        float run = byStance.Count == 3 ? byStance[2] : float.NaN;
        NoiseBus.AmbientMask = 0.8f;
        float masked = NoiseBus.Emit(at, StanceRadii[2].Radius, NoiseKind.Footstep, null);
        await c.Frames(1);
        float under = Volume(board, "step_cobble");
        NoiseBus.AmbientMask = 0f;
        c.Check("under the bell a step is lower, by its masked radius",
            under < run && MathF.Abs(under - (BankVolume(board, "step_cobble") + 20f * MathF.Log10(masked / reference))) <= DbTolerance,
            $"run {run:0.0} dB, under the bell {under:0.0} dB (radius {masked:0.0} m)");

        // Four players in turn: eight steps never create a node.
        int children = board?.GetChildCount() ?? -1;
        for (int i = 0; i < 8; i++) { NoiseBus.Emit(at, 4.5f, NoiseKind.Footstep, null); await c.Frames(1); }
        c.Check("steps reuse the board's players (no node per sound)", board != null && board.GetChildCount() == children,
            $"{children} → {board?.GetChildCount() ?? -1} children");
    }

    // ---------------------------------------------- sound_bell_follows_mask

    private static async Task SoundBellFollowsMask(ScenarioContext c)
    {
        SoundBoard board = await LoadSoundSmoke(c, bellRuns: true);
        var bell = c.Scene.GetNode<AmbientNoiseSource>("Bell");
        float full = BankVolume(board, SoundBoard.BellKey);
        var player = board?.GetNodeOrNull<AudioStreamPlayer>(SoundBoard.BellKey);

        int tolls = 0, silences = 0;
        bell.RingingChanged += Count;
        void Count(bool ringing) { if (ringing) tolls++; else silences++; }

        // Sample at every drawn frame, after the board's _Process of the frame before.
        float worst = 0f, rise = float.NaN, hold = float.NaN, fall = float.NaN, peakMask = 0f;
        bool playingWhileMasked = true;
        double t = 0;
        try
        {
            while (t < 12 && silences == 0)
            {
                float mask = NoiseBus.AmbientMask;
                await c.Tree.ToSignal(c.Tree, SceneTree.SignalName.ProcessFrame);
                await c.Tree.ToSignal(c.Tree, SceneTree.SignalName.ProcessFrame);
                t += 2.0 / 144.0;
                float now = NoiseBus.AmbientMask;
                if (mask != now || mask <= 0.1f) continue;   // compare only when the mask held over the frame
                float got = Volume(board, SoundBoard.BellKey);
                worst = MathF.Max(worst, MathF.Abs(got - (full + 20f * MathF.Log10(mask))));
                peakMask = MathF.Max(peakMask, mask);
                if (player == null || !player.Playing) playingWhileMasked = false;
                if (float.IsNaN(rise) && mask < 0.6f) rise = got;
                if (mask >= 0.999f) hold = got;
                if (!float.IsNaN(hold) && mask < 0.6f) fall = got;
            }
            await c.Frames(3);
            await c.Tree.ToSignal(c.Tree, SceneTree.SignalName.ProcessFrame);
        }
        finally { bell.RingingChanged -= Count; }

        c.Check("the bell starts at its toll and plays while it masks", Played(board, SoundBoard.BellKey) == tolls && tolls >= 1 && playingWhileMasked,
            $"{tolls} tolls, played {Played(board, SoundBoard.BellKey)}");
        c.Check("its volume follows the mask (rise, hold, fall)", worst <= 0.5f && rise < hold && fall < hold && MathF.Abs(hold - full) <= DbTolerance,
            $"rise {rise:0.0}, hold {hold:0.0}, fall {fall:0.0} dB; worst error {worst:0.00} dB; peak mask {peakMask:0.00}");
        c.Check("silent again when the toll ends", silences >= 1 && player != null && !player.Playing && Volume(board, SoundBoard.BellKey) <= -79f,
            $"{silences} silences, playing {player?.Playing}, {Volume(board, SoundBoard.BellKey):0.0} dB");

        // Hammering (M2.5): the mask stays up with no new toll; the bell rings on at full cover.
        bell.SetPhysicsProcess(false);
        NoiseBus.AmbientMask = 1f;
        bool always = true;
        for (int i = 0; i < 4 * 60; i++)
        {
            await c.Frames(1);
            if (player == null || !player.Playing) always = false;
        }
        float hammer = Volume(board, SoundBoard.BellKey);
        NoiseBus.AmbientMask = 0f;
        await c.Frames(2);
        await c.Tree.ToSignal(c.Tree, SceneTree.SignalName.ProcessFrame);
        c.Check("hammering: a mask held without new tolls keeps the bell ringing at full volume, and it stops with the mask",
            always && MathF.Abs(hammer - full) <= DbTolerance && player != null && !player.Playing,
            $"4 s held: always playing {always}, {hammer:0.0} dB, playing after {player?.Playing}");
    }

    // ---------------------------------------------- sound_lock_and_door

    private static async Task SoundLockAndDoor(ScenarioContext c)
    {
        SoundBoard board = await LoadSoundSmoke(c);
        var lockNode = c.Scene.GetNode<LockInteraction>("Lock");
        var door = c.Scene.GetNode<DoorLeaf>("Door");
        var picker = new SmokePicker(c.Scene.GetNode<Node3D>("Lock"));

        int tools = 0;
        Vector3 last = Vector3.Zero;
        void Count(NoiseEvent noise)
        {
            if (noise.Kind != NoiseKind.Tool) return;
            tools++;
            last = noise.Origin;
        }
        NoiseBus.Emitted += Count;
        double t = 0;
        try
        {
            lockNode.Begin(picker);
            Input.ActionPress(InputActions.Interact);
            while (t < 5 && !lockNode.IsOpen)
            {
                await c.Frames(1);
                t += ScenarioContext.Step;
            }
        }
        finally
        {
            Input.ActionRelease(InputActions.Interact);
            NoiseBus.Emitted -= Count;
        }
        await c.Frames(2);

        Vector3? scrape = board != null && board.Origins.TryGetValue(SoundBoard.ScrapeKey, out Vector3 scraped) ? scraped : null;
        c.Check("a scrape for every Tool noise of the lock, where it was made", tools >= 1 && Played(board, SoundBoard.ScrapeKey) == tools
            && scrape is { } at && at.DistanceTo(last) < 0.01f,
            $"{tools} Tool noises, {Played(board, SoundBoard.ScrapeKey)} scrapes, made at {scrape}");
        c.Check("the latch clicks once when the lock opens", lockNode.IsOpen && Played(board, SoundBoard.LatchKey) == 1,
            $"open {lockNode.IsOpen} after {t:0.00} s, {Played(board, SoundBoard.LatchKey)} clicks");

        door.Open();
        door.Open();   // a second call does nothing, and makes no sound
        await c.Frames(2);
        c.Check("the door creaks once when it opens", door.IsOpen && Played(board, SoundBoard.DoorKey) == 1,
            $"open {door.IsOpen}, {Played(board, SoundBoard.DoorKey)} creaks");
    }

    // ---------------------------------------------- sound_shout_and_alarm

    private static async Task SoundShoutAndAlarm(ScenarioContext c)
    {
        SoundBoard board = await LoadSoundSmoke(c);
        Vector3[] origins = { new(-5f, 0f, 2f), new(0f, 0f, -3f), new(7f, 0f, 1f) };
        foreach (Vector3 origin in origins)
        {
            NoiseBus.Emit(origin, 12f, NoiseKind.Voice, null);
            await c.Frames(2);
        }
        var shout = board?.GetNodeOrNull<AudioStreamPlayer>(SoundBoard.ShoutKey);
        Vector3? shouted = board != null && board.Origins.TryGetValue(SoundBoard.ShoutKey, out Vector3 from) ? from : null;
        c.Check("a shout for every Voice noise, where it was made", Played(board, SoundBoard.ShoutKey) == origins.Length
            && shout != null && shouted is { } there && there.DistanceTo(origins[^1]) < 0.01f && shout.Bus == "Voice",
            $"{Played(board, SoundBoard.ShoutKey)} shouts of {origins.Length}, made at {shouted} on {shout?.Bus}");

        Node actor = c.Scene.GetNode("Camera");
        GameEvents.Alarm(actor);
        await c.Frames(2);
        GameEvents.Alarm(actor);   // a second alarm in the same attempt: no second chord
        await c.Frames(2);
        var sting = board?.GetNodeOrNull<AudioStreamPlayer>(SoundBoard.AlarmKey);
        c.Check("one alarm chord per attempt, on the music bus", Played(board, SoundBoard.AlarmKey) == 1 && sting != null && sting.Bus == "Music",
            $"{Played(board, SoundBoard.AlarmKey)} chords for 2 alarms, bus {sting?.Bus}");
        c.Check("other noises make no sound of their own", Played(board, SoundBoard.ScrapeKey) == 0 && Played(board, SoundBoard.DoorKey) == 0
            && Played(board, SoundBoard.LatchKey) == 0 && board != null,
            $"scrapes {Played(board, SoundBoard.ScrapeKey)}, creaks {Played(board, SoundBoard.DoorKey)}, clicks {Played(board, SoundBoard.LatchKey)}");
    }

    // ---------------------------------------------- sound_survives_scene_reload

    /// <summary>
    /// Menu → prologue → caught → menu, twice (A8): every board is freed with its
    /// scene, each prologue plays its own chord, and the program quits without a
    /// "leaked at exit" (that line fails the verify). Notes the synthesis time.
    /// </summary>
    private static async Task SoundSurvivesSceneReload(ScenarioContext c)
    {
        var gone = new List<ulong>();
        var synthesis = new List<string>();
        bool chords = true, wired = true;
        for (int round = 0; round < 2; round++)
        {
            await c.Load(Routes.MainMenu);
            await c.Wait(0.3);
            var watch = Stopwatch.StartNew();
            await c.Load(Routes.Prologue);
            watch.Stop();
            var board = c.Scene.GetNodeOrNull<SoundBoard>("Audio");
            if (ScenarioContext.Negative && board != null) { board.Free(); board = null; }
            if (board == null) { wired = false; continue; }
            synthesis.Add($"load {watch.Elapsed.TotalMilliseconds:0} ms (incl. frame alignment), synthesis {board.SynthesisMs:0.0} ms");
            gone.Add(board.GetInstanceId());
            await c.Wait(0.5);
            GameEvents.Alarm(c.Guard);   // caught, as in a game
            await c.Wait(0.5);
            if (Played(board, SoundBoard.AlarmKey) != 1) chords = false;
            await c.Load(Routes.MainMenu);
            await c.Wait(0.3);
        }
        bool freed = gone.Count == 2 && gone.TrueForAll(id => GodotObject.InstanceFromId(id) == null);
        c.Check("each prologue has its board and plays one chord when caught", wired && chords && gone.Count == 2, $"{gone.Count} boards");
        c.Check("every board is freed with its scene", freed, $"{gone.Count} boards, freed {freed}");
        foreach (string line in synthesis) c.Note(line);
    }
}

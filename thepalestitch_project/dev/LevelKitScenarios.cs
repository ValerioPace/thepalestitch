using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the level kit (M1.8: CR-014 part one, FIX-007). Step 1 measured
/// the "before" of FIX-007 (9 noises outside the physics step in three games);
/// step 8 turned that measure into a check that wants zero, and added the
/// frame-rate independence of the lock.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Seeds of the bench (1000 + i × 7919) the check plays: the first three.</summary>
    private const int NoiseMeasureGames = 3;

    /// <summary>
    /// FIX-007, A7. Plays the reference route at the bench seeds and counts the
    /// noises that reach <see cref="NoiseBus.Emitted"/> outside the physics step
    /// (<see cref="Engine.IsInPhysicsFrame"/> false). Before step 8 the lock
    /// scraped from the drawn frame (9 in three games); now there must be none,
    /// and the lock must still have scraped inside the step (or zero proves nothing).
    /// </summary>
    private static async Task NoisesAreEmittedInPhysics(ScenarioContext c)
    {
        int outside = 0, inside = 0, toolsInside = 0;
        var outsideByKind = new Dictionary<NoiseKind, int>();
        void Count(NoiseEvent noise)
        {
            if (Engine.IsInPhysicsFrame())
            {
                inside++;
                if (noise.Kind == NoiseKind.Tool) toolsInside++;
                return;
            }
            outside++;
            outsideByKind[noise.Kind] = outsideByKind.GetValueOrDefault(noise.Kind) + 1;
        }

        int played = 0;
        NoiseBus.Emitted += Count;
        try
        {
            for (int i = 0; i < NoiseMeasureGames; i++)
            {
                int outsideBefore = outside, insideBefore = inside;
                Attempt a = await ReferenceRoute(c, 1000 + i * 7919);
                ReleaseMovement();
                Input.ActionRelease(InputActions.Interact);
                played++;
                c.Note($"seme {a.Seed}: {(a.Succeeded ? "riuscito" : "fallito")} in {a.Seconds:0.0} s; rumori nel passo fisico {inside - insideBefore}, fuori {outside - outsideBefore}");
            }
        }
        finally
        {
            NoiseBus.Emitted -= Count;
        }

        foreach (var kind in outsideByKind) c.Note($"  fuori dal passo fisico: {kind.Value} × {kind.Key}");
        c.Note($"rumori fuori dal passo fisico: {outside} (nel passo fisico: {inside}, di cui Tool {toolsInside}) in {played} partite del percorso di riferimento");
        c.Check("the reference games ran", played == NoiseMeasureGames, $"{played} games");
        c.Check("the lock scraped inside the physics step", toolsInside > 0, $"{toolsInside} Tool noises inside");
        c.Check("no noise outside the physics step (FIX-007)", outside == 0, $"{outside} outside, {inside} inside");
    }

    // ------------------------------------------------ lock_time_is_fps_independent

    /// <summary>
    /// FIX-007, A8. In KitSmoke, the lock is picked with interact held from the
    /// first step to the last; the scenario counts the physics steps from the
    /// start to the opening, and the progress ticks. Both must equal the steps
    /// <see cref="LockRules"/> needs at the physics rate alone, and every tick
    /// must fall inside a physics step: then the count is the same at
    /// <c>--fixed-fps 60</c> and <c>144</c> (run it once at each and compare the
    /// note, which also gives the drawn frames: the lock in <c>_Process</c> ticked
    /// once per drawn frame).
    /// </summary>
    private static async Task LockTimeIsFpsIndependent(ScenarioContext c)
    {
        await c.Load(KitSmokeScene);
        var lockNode = c.Scene.GetNode<LockInteraction>("Lock");
        ILockpicker picker = c.Player;

        int ticks = 0, ticksOutside = 0;
        bool opened = false;
        lockNode.Progress += _ =>
        {
            ticks++;
            if (!Engine.IsInPhysicsFrame()) ticksOutside++;
        };
        lockNode.Opened += () => opened = true;

        // Expected steps: the rule run at the physics step alone.
        float dt = (float)ScenarioContext.Step;
        int expected = 0;
        for (float f = 0f; !LockRules.IsOpen(f); f = LockRules.Advance(f, dt, picker.LockpickSeconds)) expected++;

        int steps = 0;
        ulong drawnAtStart = Engine.GetProcessFrames();
        Input.ActionPress(InputActions.Interact);
        lockNode.Interact(c.Player);
        try
        {
            while (!opened && steps < expected * 3)
            {
                await c.Frames(1);
                steps++;
            }
        }
        finally
        {
            Input.ActionRelease(InputActions.Interact);
        }

        ulong drawn = Engine.GetProcessFrames() - drawnAtStart;
        c.Note($"physics {Engine.PhysicsTicksPerSecond} Hz, {drawn} drawn frames during the lock: open after {steps} physics steps, {ticks} progress ticks (expected {expected}, {picker.LockpickSeconds:0.##} s)");
        c.Check("the lock opens", opened && lockNode.IsOpen, $"fraction {lockNode.Fraction:0.000}");
        c.Check("every progress tick is a physics step", ticksOutside == 0 && ticks == expected, $"{ticks} ticks, {ticksOutside} outside, expected {expected}");
        c.Check("the lock lasts the physics steps of its rule", steps == expected, $"{steps} steps, expected {expected}");
    }

    // ------------------------------------------- kit_works_without_a_level_script

    /// <summary>The scene built only from kit components (A5).</summary>
    private const string KitSmokeScene = "res://dev/scenes/KitSmoke.tscn";

    /// <summary>
    /// CR-014, A5. KitSmoke has no level script: the bell tolls and masks, the
    /// lock started by an interaction opens while interact is held and scrapes
    /// Tool noises, the guard walks his round. The proof that the kit is reusable.
    /// </summary>
    private static async Task KitWorksWithoutALevelScript(ScenarioContext c)
    {
        await c.Load(KitSmokeScene);
        Node root = c.Scene;
        c.Check("the scene has no level script", root != null && root.GetScript().VariantType == Variant.Type.Nil,
            root?.SceneFilePath ?? "no scene");
        var bell = root.GetNode<AmbientNoiseSource>("Bell");
        var lockNode = root.GetNode<LockInteraction>("Lock");
        var round = root.GetNode<PatrolRoute>("Round");
        var guard = c.Guard;
        var player = c.Player;

        int tolls = 0, silences = 0, started = 0, opened = 0, cancelled = 0, tools = 0;
        float peakMask = 0f;
        bell.RingingChanged += ringing => { if (ringing) tolls++; else silences++; };
        lockNode.Started += () => started++;
        lockNode.Cancelled += () => cancelled++;
        lockNode.Opened += () => opened++;
        void Count(NoiseEvent noise)
        {
            if (noise.Kind == NoiseKind.Tool) tools++;
        }

        Vector3 far = round.Points[1];
        bool reached = false;
        double t = 0;
        NoiseBus.Emitted += Count;
        try
        {
            lockNode.Interact(player);
            lockNode.Interact(player);   // a second use while picking starts nothing new
            Input.ActionPress(InputActions.Interact);
            while (t < 40 && !(reached && opened > 0 && silences > 0))
            {
                await c.Frames(1);
                t += ScenarioContext.Step;
                peakMask = Mathf.Max(peakMask, NoiseBus.AmbientMask);
                if (ScenarioContext.Flat(guard.GlobalPosition, far) < 0.8f) reached = true;
            }
        }
        finally
        {
            Input.ActionRelease(InputActions.Interact);
            NoiseBus.Emitted -= Count;
        }

        c.Check("the bell tolls, masks and falls silent", tolls >= 1 && silences >= 1 && peakMask > 0.5f,
            $"{tolls} tolls, {silences} silences, peak mask {peakMask:0.00}");
        c.Check("the lock opens once, after one start", started == 1 && opened == 1 && cancelled == 0 && lockNode.IsOpen && !lockNode.Enabled,
            $"started {started}, opened {opened}, cancelled {cancelled}, fraction {lockNode.Fraction:0.00} in {t:0.0} s");
        c.Check("the lock scrapes Tool noises", tools >= 1, $"{tools} Tool noises");
        c.Check("the guard walks his round", reached, $"guard at {guard.GlobalPosition} after {t:0.0} s, second point {far}");
    }

    // ---------------------------------------------- prologue_is_wired_with_the_kit

    /// <summary>The tutorial lines of the prologue, west edge and key, as the X thresholds were before M1.8.</summary>
    private static readonly (float West, string Key)[] PrologueHints =
    {
        (-100f, "HINT_MOVE"),
        (-16f, "HINT_LIGHT"),
        (-13f, "HINT_SURFACE"),
        (-8f, "HINT_WATCH"),
        (-2f, "HINT_LOOK"),
        (15f, "HINT_DOOR"),
    };

    /// <summary>
    /// CR-014, step 6. The prologue is built from the kit: round of 4 points and
    /// 11 hiding places; the bell ahead of the lock in the physics step; six tutorial
    /// triggers with the old thresholds as west edges, firing in order and not
    /// before their delay; the objective goes reach, pick, reach; no tutorial line
    /// while the picks are working.
    /// </summary>
    private static async Task PrologueIsWiredWithTheKit(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        Node level = c.Scene;

        var round = level.GetNodeOrNull<PatrolRoute>("PatrolRound");
        var places = level.GetNodeOrNull<SearchPointSet>("SearchPoints");
        c.Check("PatrolRound is a PatrolRoute of 4 points", round != null && round.Points.Length == 4, $"{round?.Points.Length}");
        c.Check("SearchPoints is a SearchPointSet of 11 places", places != null && places.Points.Length == 11, $"{places?.Points.Length}");

        var bell = level.GetNodeOrNull<AmbientNoiseSource>("Bell");
        var door = level.GetNodeOrNull<LockInteraction>("MerchantDoor");
        var player = c.Player;
        var guard = c.Guard;
        c.Check("bell, then lock, ahead of the rest of the physics step (FIX-007)",
            bell != null && door != null && bell.ProcessPhysicsPriority < door.ProcessPhysicsPriority
            && door.ProcessPhysicsPriority < player.ProcessPhysicsPriority && door.ProcessPhysicsPriority < guard.ProcessPhysicsPriority,
            $"bell {bell?.ProcessPhysicsPriority}, lock {door?.ProcessPhysicsPriority}, player {player.ProcessPhysicsPriority}, guard {guard.ProcessPhysicsPriority}");

        Node tutorial = level.GetNode("Tutorial");
        var triggers = new List<TutorialTrigger>();
        foreach (Node child in tutorial.GetChildren())
            if (child is TutorialTrigger trigger) triggers.Add(trigger);
        bool layout = triggers.Count == PrologueHints.Length;
        string detail = "";
        for (int i = 0; layout && i < triggers.Count; i++)
        {
            var shape = triggers[i].GetNode<CollisionShape3D>("Shape");
            float west = triggers[i].GlobalPosition.X + shape.Position.X - ((BoxShape3D)shape.Shape).Size.X / 2f;
            detail += $"{triggers[i].Key}@{west:0.##} ";
            layout = triggers[i].Key == PrologueHints[i].Key && Mathf.IsEqualApprox(west, PrologueHints[i].West);
        }
        c.Check("six tutorial triggers, old thresholds as west edges", layout, detail);

        // Lines in order, walking east with the guard out of play.
        c.Guard.ProcessMode = Node.ProcessModeEnum.Disabled;
        var shown = new List<string>();
        foreach (TutorialTrigger trigger in triggers) trigger.Triggered += (key, _) => shown.Add(key);
        await c.Wait(0.5);
        c.Check("no line before the delay", shown.Count == 0, string.Join(",", shown));
        await c.Wait(0.8);
        foreach (float x in new[] { -15f, -12f, -7f, -1f, 16f })
        {
            Teleport(c.Player, new Vector3(x, 0.05f, 1.2f));
            await c.Wait(0.3);
        }
        string order = string.Join(",", shown);
        string expected = string.Join(",", Array.ConvertAll(PrologueHints, h => h.Key));
        c.Check("lines in the order of the street", order == expected, order);

        // Objective and pause, on a fresh load where no line has shown yet.
        await c.Load(Routes.Prologue);
        level = c.Scene;
        c.Guard.ProcessMode = Node.ProcessModeEnum.Disabled;
        var objective = level.GetNode<ObjectiveTracker>("ObjectiveTracker");
        door = level.GetNode<LockInteraction>("MerchantDoor");
        var objectives = new List<string> { objective.Current };
        objective.Changed += key => objectives.Add(key);
        int lines = 0;
        foreach (Node child in level.GetNode("Tutorial").GetChildren())
            if (child is TutorialTrigger trigger) trigger.Triggered += (_, _) => lines++;

        await c.Wait(0.3);
        Teleport(c.Player, new Vector3(22f, 0.05f, -6.6f));
        await c.Wait(0.3);
        door.Interact(c.Player);
        await c.Wait(1.5);
        c.Check("no line while picking", lines == 0, $"{lines} lines");
        await c.Tap(InputActions.MoveBack);
        await c.Wait(0.3);
        c.Check("lines resume after giving up", lines > 0, $"{lines} lines");
        c.Check("objective reach, pick, reach", string.Join(",", objectives) == "PROLOGUE_OBJ_REACH,PROLOGUE_OBJ_PICK,PROLOGUE_OBJ_REACH",
            string.Join(",", objectives));
    }

    private static void Teleport(Node3D body, Vector3 at)
    {
        body.GlobalPosition = at;
        if (body is CharacterBody3D character) character.Velocity = Vector3.Zero;
        body.ResetPhysicsInterpolation();
    }
}

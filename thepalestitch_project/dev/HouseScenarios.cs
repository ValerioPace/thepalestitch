using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of M2.4 (the merchant's house): the contract of the attempt
/// (<see cref="LevelAttempt"/>) and of the interiors (<see cref="InteriorZone"/>,
/// <see cref="InteriorOpening"/>), step 2 of the order; and the house itself,
/// step 7: reachability by floor, the stairs, the keyhole, the ledger, moment E,
/// the dormer and the declared sections.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Smoke scene of the interiors: two zones one above the other and a stairwell.</summary>
    public const string InteriorSmokeScene = "res://dev/scenes/InteriorSmoke.tscn";

    // ------------------------------------------------ level_attempt_cycle

    /// <summary>
    /// CR-014, C-1, A3. In the prologue and in the group yard an alarm (raised as a
    /// guard raises it, through GameEvents) is one catch: the attempt is over, the
    /// level locks the player, a second alarm adds nothing, and the level restarts
    /// once, after <see cref="LevelAttempt.RestartSeconds"/>, with a new seed.
    /// With <c>--negative</c> the attempt is ended first (<see cref="LevelAttempt.End"/>):
    /// no catch, no restart, and the checks must fail.
    /// </summary>
    private static async Task LevelAttemptCycle(ScenarioContext c)
    {
        foreach (string path in new[] { Routes.Prologue, GroupYardScene })
            await AttemptCycleIn(c, path);
    }

    private static async Task AttemptCycleIn(ScenarioContext c, string path)
    {
        string name = path.GetFile().GetBaseName();
        await c.Load(path);
        await c.Wait(0.5);
        Node level = c.Scene;
        var attempt = level.GetNodeOrNull<LevelAttempt>("Attempt");
        c.Check($"{name}: Attempt is the first child and a LevelAttempt",
            attempt != null && attempt.GetIndex() == 0, attempt == null ? "missing" : $"index {attempt.GetIndex()}");
        if (attempt == null) return;
        c.Check($"{name}: restarts after 4 s", Mathf.IsEqualApprox(attempt.RestartSeconds, 4.0), $"{attempt.RestartSeconds} s");

        int caught = 0;
        attempt.Caught += _ => caught++;
        if (ScenarioContext.Negative) attempt.End();

        // A new seed for the next attempt: free the forced one until the reload.
        int seedBefore = RunSeed.Current;
        RunSeed.Forced = null;
        ulong before = level.GetInstanceId();
        GameEvents.Alarm(c.Guard);
        await c.Frames(1);
        GameEvents.Alarm(c.Guard);   // a second alarm in the same attempt counts for nothing
        await c.Frames(1);
        c.Check($"{name}: one catch for two alarms", caught == 1, $"{caught}");
        c.Check($"{name}: the attempt is over", attempt.Over);
        c.Check($"{name}: the player is locked", c.Player is { InputLocked: true });

        // Watch the scene for seven seconds: exactly one reload, after the delay.
        int reloads = 0;
        double t = 0, firstAt = -1;
        ulong current = before;
        while (t < 7.0)
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
            if (c.Scene != null && c.Scene.GetInstanceId() != current)
            {
                reloads++;
                current = c.Scene.GetInstanceId();
                if (firstAt < 0) firstAt = t;
            }
        }
        RunSeed.Forced = ScenarioContext.DefaultSeed;
        c.Check($"{name}: restarted once", reloads == 1, $"{reloads} reloads");
        c.Check($"{name}: not before the delay", firstAt >= 4.0, $"{firstAt:0.00} s");
        c.Check($"{name}: same level again", c.Scene?.SceneFilePath == path, c.Scene?.SceneFilePath);
        c.Check($"{name}: a new seed for the new attempt", reloads == 1 && RunSeed.Current != seedBefore, $"{seedBefore} → {RunSeed.Current}");
    }

    // ------------------------------------------------ interior_zones_report_the_place

    /// <summary>
    /// CR-014, A4. In InteriorSmoke the player is put in the hall (ground floor),
    /// outside, on the chamber floor (first floor, on the slab) and outside again:
    /// the zones must report, in this order, entered and left with building,
    /// floor and room. Every opening must name rooms that exist in the same
    /// building. With <c>--negative</c> the hall loses its room: the checks must fail.
    /// </summary>
    private static async Task InteriorZonesReportThePlace(ScenarioContext c)
    {
        await c.Load(InteriorSmokeScene);
        await c.Wait(0.3);
        var zones = c.Tree.GetNodesInGroup(InteriorZone.Group).OfType<InteriorZone>().ToList();
        c.Check("two interior zones in the group", zones.Count == 2, $"{zones.Count}");
        if (ScenarioContext.Negative)
            foreach (var z in zones.Where(z => z.Room == "hall")) z.Room = "";

        var log = new List<string>();
        foreach (var z in zones)
        {
            z.Entered += (zone, body) => log.Add($"in {Describe(zone.Place)} ({body.Name})");
            z.Exited += (zone, body) => log.Add($"out {Describe(zone.Place)} ({body.Name})");
        }

        var player = c.Player;
        Vector3 outside = player.GlobalPosition;
        foreach (Vector3 to in new[] { new Vector3(0, 0.05f, 0), outside, new Vector3(0, 3.05f, 0), outside })
        {
            player.GlobalPosition = to;
            player.Velocity = Vector3.Zero;
            await c.Wait(0.3);
        }

        string body = player.Name;
        var expected = new[]
        {
            $"in smoke_house/0/hall ({body})", $"out smoke_house/0/hall ({body})",
            $"in smoke_house/1/chamber ({body})", $"out smoke_house/1/chamber ({body})",
        };
        c.Check("entered and left hall then chamber, in order, with building, floor and room",
            log.SequenceEqual(expected), string.Join("; ", log));

        // The openings name rooms of their own building (A4).
        var rooms = zones.Select(z => (z.Building, z.Room)).ToHashSet();
        var openings = c.Scene.FindChildren("*", nameof(Marker3D), true, false).OfType<InteriorOpening>().ToList();
        c.Check("the smoke scene has an opening", openings.Count > 0, $"{openings.Count}");
        foreach (var o in openings)
        {
            bool a = rooms.Contains((o.Building, o.RoomA));
            bool b = o.ToOutside || rooms.Contains((o.Building, o.RoomB));
            c.Check($"opening {o.Name} names rooms of {o.Building}", a && b, $"{o.RoomA} ↔ {(o.ToOutside ? "outside" : o.RoomB)}");
            c.Check($"opening {o.Name} without a door is open", (o.DoorPath != null && !o.DoorPath.IsEmpty) || o.IsOpen);
        }
    }


    // ================================================ the house (step 7)

    /// <summary>The house block in plan (x 17..27, z -16..-8).</summary>
    private static readonly Rect2 HouseRect = new(17f, -16f, 10f, 8f);
    private static readonly Vector3 HouseFoot = new(26.15f, 0.05f, -9.4f);   // foot of the stairs, against the wall
    private static readonly Vector3 CorridorAtKeyhole = new(22f, 3.05f, -14.5f);
    private static readonly Vector3 StudyAtDesk = new(23.7f, 3.05f, -9.8f);
    private static readonly Vector3 AtDormer = new(18.2f, 3.05f, -15f);

    /// <summary>Loads the prologue from a declared section (ADR-023), as a checkpoint would.</summary>
    private static async Task<PrologueLevel> LoadSection(ScenarioContext c, string section, int seed = ScenarioContext.DefaultSeed)
    {
        LevelAttempt.RequestedSection = section;
        await c.Load(Routes.Prologue, seed);
        await c.Frames(6);
        return c.Scene as PrologueLevel;
    }

    private static void Put(ScenarioContext c, Vector3 at)
    {
        c.Player.GlobalPosition = at;
        c.Player.Velocity = Vector3.Zero;
    }

    private static string GuardState(Watchman g) =>
        $"{g.GlobalPosition.X:0.000},{g.GlobalPosition.Z:0.000} {g.Current} {g.AlertLevel} {g.Suspicion:0.000}";

    // ------------------------------------------------ house_reachability

    /// <summary>
    /// A6. Door closed: no room of the house is reachable and the street is as
    /// before (385 m² on Linux, every point of prologue_reachability). Entrance
    /// open: every room of both floors but the study (its door is shut);
    /// study door open too: the study. Never the attic, the roof, behind the
    /// house or the ledge over the foot of the stairs; the street never changes.
    /// One picture per floor and phase.
    /// </summary>
    private static async Task HouseReachability(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        var level = c.Scene as PrologueLevel;
        var entrance = level.GetNode<DoorLeaf>("World/Door");
        var study = level.GetNode<DoorLeaf>("World/MerchantHouse/First/Study/StudyDoor");
        var rooms = new (string Name, Vector3 At)[]
        {
            ("kitchen", new Vector3(19f, 0, -13f)), ("storeroom", new Vector3(23f, 0, -10f)), ("foot of the stairs", new Vector3(25.75f, 0, -9.5f)),
            ("corridor", new Vector3(23f, 3, -14.5f)), ("chamber", new Vector3(19f, 3, -12f)),
        };
        var never = new (string Name, Vector3 At)[]
        {
            ("attic", new Vector3(22f, 6, -12f)), ("attic by the dormer", new Vector3(18f, 6, -15f)), ("behind the house", new Vector3(22f, 0, -20f)),
            ("ledge over the stair foot", new Vector3(25.75f, 3, -9f)), ("behind the ramp, on the corridor floor", new Vector3(26f, 3, -12f)),
        };
        Vector3 studyPoint = new(23.5f, 3, -11.5f);

        float street = -1;
        foreach (string phase in new[] { "closed", "entrance", "study" })
        {
            if (phase == "entrance") entrance.Open();
            if (phase == "study") study.Open();
            if (ScenarioContext.Negative && phase == "closed") entrance.Open();
            await c.Frames(3);
            var map = new ReachabilityMap();
            await map.Build(c.Scene, c.Scene.GetNode<Node3D>("World"), Start, PrologueBounds, PrologueFloors);
            float outside = map.AreaOf(0, HouseRect, inside: false);
            if (street < 0) street = outside;
            c.Note($"{phase}: piano terra {map.Areas[0]:0.#} m² (strada {outside:0.#}, casa {map.AreaOf(0, HouseRect, true):0.#}), primo piano {map.Areas[1]:0.#} m², sottotetto {map.Areas[2]:0.#} m²");
            c.Check($"{phase}: the street is as designed", Mathf.Abs(outside - ExpectedArea) <= 15f && Mathf.IsEqualApprox(outside, street), $"{outside:0.#} m² (first phase {street:0.#})");
            foreach (var (name, at) in rooms)
                c.Check($"{phase}: {name} {(phase == "closed" ? "unreachable" : "reachable")}", map.CanReach(Start, at) == (phase != "closed"));
            c.Check($"{phase}: study {(phase == "study" ? "reachable" : "unreachable")}", map.CanReach(Start, studyPoint) == (phase == "study"));
            foreach (var (name, at) in never)
                c.Check($"{phase}: no way to the {name}", !map.CanReach(Start, at));
            c.Check($"{phase}: nothing reachable on the attic floor", map.Areas[2] == 0f, $"{map.Areas[2]} m²");
            foreach (string png in map.SavePictures(c.ReportDir, $"house_reachability_{phase}")) c.Note($"Map: {png}");
            map.Free();
        }
    }

    // ------------------------------------------------ worn_steps_creak

    /// <summary>
    /// A8. Up the stairs along the wall: boards by the wall (×0.7) the whole way.
    /// Up the middle: boards (×1.25), and creaking boards (×1.6) on the three
    /// worn steps. With <c>--negative</c> the worn steps are plain boards.
    /// </summary>
    private static async Task WornStepsCreak(ScenarioContext c)
    {
        await LoadSection(c, "house");
        if (ScenarioContext.Negative) c.Scene.GetNode<SurfaceZone>("House/Surfaces/WornSteps").Surface = SurfaceType.Wood;
        foreach (var (lane, x) in new[] { ("along the wall", 26.15f), ("up the middle", 25.65f) })
        {
            Put(c, new Vector3(x, 0.05f, -9.3f));
            await c.Frames(4);
            var seen = new List<(float Z, float Y, float Loud)>();
            double t = 0;
            while (t < 8 && c.Player.GlobalPosition.Z > -14.6f)
            {
                PressTowards(new Vector3(x - c.Player.GlobalPosition.X, 0, -1f).Normalized());
                await c.Frames(1);
                t += ScenarioContext.Step;
                Vector3 p = c.Player.GlobalPosition;
                if (p.Z < -10.6f && p.Z > -13.8f) seen.Add((p.Z, p.Y, SurfaceZone.Loudness(c.Player.CurrentSurface)));
            }
            ReleaseMovement();
            c.Check($"{lane}: climbed to the corridor", c.Player.GlobalPosition.Y > 2.9f, $"y {c.Player.GlobalPosition.Y:0.00} at z {c.Player.GlobalPosition.Z:0.00}");
            if (lane == "along the wall")
                c.Check("along the wall: ×0.7 on every step", seen.Count > 0 && seen.All(s => Mathf.IsEqualApprox(s.Loud, 0.7f)),
                    string.Join(" ", seen.Select(s => s.Loud).Distinct().Select(v => $"×{v:0.00}")));
            else
            {
                var worn = seen.Where(s => s.Z < -11.5f && s.Z > -12.0f).ToList();
                var plain = seen.Where(s => s.Z > -10.9f || s.Z < -12.6f).ToList();
                c.Check("up the middle: ×1.6 on the worn steps", worn.Count > 0 && worn.All(s => Mathf.IsEqualApprox(s.Loud, 1.6f)),
                    string.Join(" ", worn.Select(s => s.Loud).Distinct().Select(v => $"×{v:0.00}")));
                c.Check("up the middle: ×1.25 elsewhere on the stairs", plain.Count > 0 && plain.All(s => Mathf.IsEqualApprox(s.Loud, 1.25f)),
                    string.Join(" ", plain.Select(s => s.Loud).Distinct().Select(v => $"×{v:0.00}")));
            }
        }
    }

    // ------------------------------------------------ keyhole_is_only_a_look

    /// <summary>
    /// A9. Two games at the same seed from the "house" section: in one the player
    /// looks through the keyhole for 3 s, in the other he stands still. The guard
    /// and the bell must be the same, step for step; the look shows the keyhole
    /// camera, locks the controls and makes no noise; V gives the view back and
    /// opens the study door. With <c>--negative</c> the look also makes a noise.
    /// </summary>
    private static async Task KeyholeIsOnlyALook(ScenarioContext c)
    {
        var states = new List<string>();
        foreach (bool look in new[] { false, true })
        {
            var level = await LoadSection(c, "house");
            var keyhole = level.GetNode<PeepHole>("House/Keyhole");
            var view = keyhole.GetNode<Camera3D>("KeyholeView");
            Put(c, CorridorAtKeyhole);
            await c.Frames(6);
            int noises = 0;
            void Count(NoiseEvent n) { if (n.Source == c.Player) noises++; }
            NoiseBus.Emitted += Count;
            try
            {
                if (look)
                {
                    keyhole.Interact(c.Player);
                    await c.Frames(2);
                    c.Check("the keyhole camera shows", c.Tree.Root.GetViewport().GetCamera3D() == view);
                    c.Check("the controls are locked", c.Player.InputLocked);
                    if (ScenarioContext.Negative) NoiseBus.Emit(c.Player.GlobalPosition, 20f, NoiseKind.Footstep, c.Player);
                }
                else await c.Frames(2);
                await c.Wait(3.0);
                if (look)
                {
                    await c.Tap(InputActions.ToggleView);
                    c.Check("V gives the view back", c.Tree.Root.GetViewport().GetCamera3D() != view && !keyhole.Looking);
                    c.Check("the controls come back", !c.Player.InputLocked);
                    c.Check("the study door opens after the look", level.GetNode<DoorLeaf>("World/MerchantHouse/First/Study/StudyDoor").IsOpen);
                    c.Check("no noise from the look", noises == 0, $"{noises}");
                }
                else await c.Frames(4);   // as long as the tap of V
            }
            finally { NoiseBus.Emitted -= Count; }
            states.Add($"{GuardState(c.Guard)} bell {level.BellRinging} {level.SecondsToBell:0.000}");
        }
        c.Check("guard and bell as without the look", states[0] == states[1], $"{states[0]} | {states[1]}");
    }

    // ------------------------------------------------ ledger_names_the_alias

    /// <summary>
    /// A10. The page of the ledger names the alias chosen, translated, in English
    /// and Italian, with two aliases; no placeholder is left. With
    /// <c>--negative</c> the page is the raw translation.
    /// </summary>
    private static async Task LedgerNamesTheAlias(ScenarioContext c)
    {
        var level = await LoadSection(c, "house");
        var profile = GameState.Instance.Profile;
        string aliasBefore = profile.Alias;
        string locale = TranslationServer.GetLocale();
        try
        {
            foreach (string lang in new[] { "en", "it" })
            foreach (string alias in CharacterCatalog.Aliases.Take(2))
            {
                TranslationServer.SetLocale(lang);
                profile.Alias = alias;
                string page = ScenarioContext.Negative ? TranslationServer.Translate("LEDGER_PAGE") : level.LedgerPage();
                string name = TranslationServer.Translate(CharacterCatalog.AliasKey(alias));
                c.Check($"{lang}, {alias}: the page names {name}", page.Contains(name) && !page.Contains('{') && name != CharacterCatalog.AliasKey(alias), page);
            }
        }
        finally
        {
            profile.Alias = aliasBefore;
            TranslationServer.SetLocale(locale);
        }
    }

    // ------------------------------------------------ merchant_turns_his_head

    /// <summary>
    /// A11. Taking the ledger: the page shows with the alias, the guard and the
    /// bell stand still for the whole moment (same position and state at its
    /// start and end), the head block turns, the candle goes out as the turn ends
    /// (invisible: the light sensor skips it), then the section is "trap" and the
    /// dormer works. With <c>--negative</c> the guards are woken during the moment.
    /// </summary>
    private static async Task MerchantTurnsHisHead(ScenarioContext c)
    {
        var level = await LoadSection(c, "house");
        level.GetNode<DoorLeaf>("World/MerchantHouse/First/Study/StudyDoor").Open();
        var candle = level.GetNode<Light3D>("House/Lights/Candle");
        var head = level.GetNode<Node3D>("Visual/World/MerchantHouse/First/Study/MerchantHead");
        var attempt = level.GetNode<LevelAttempt>("Attempt");
        Put(c, StudyAtDesk);
        await c.Frames(6);
        c.Check("the candle is lit before", candle.IsVisibleInTree());

        level.GetNode<Interactable>("House/Ledger").Interact(c.Player);
        await c.Frames(2);
        string guardAtStart = GuardState(c.Guard);
        string alias = TranslationServer.Translate(CharacterCatalog.AliasKey(GameState.Instance.Profile.Alias));
        c.Check("moment E plays", level.MomentPlaying);
        c.Check("the page names the alias", c.Hud.VisibleHintKey.Contains(alias), c.Hud.VisibleHintKey);
        c.Check("first person, controls locked", c.Player.InputLocked);
        if (ScenarioContext.Negative) c.Guard.ProcessMode = Node.ProcessModeEnum.Inherit;

        await c.Wait(6.6);
        c.Check("the head is turning", Mathf.Abs(head.Rotation.Y) > 0.01f, $"{head.Rotation.Y:0.00} rad");
        c.Check("the candle still burns while the head turns", candle.IsVisibleInTree());
        while (level.MomentPlaying) await c.Frames(1);
        string guardAtEnd = GuardState(c.Guard);
        c.Check("the guard did not move during the moment", guardAtStart == guardAtEnd, $"{guardAtStart} | {guardAtEnd}");
        c.Check("the candle is out, out of the sensor", !candle.IsVisibleInTree());
        Vector3 to = c.Player.GlobalPosition - level.GetNode<Node3D>("House/Merchant/Head").GlobalPosition;
        c.Check("the head faces the player", Mathf.Abs(Mathf.AngleDifference(head.Rotation.Y, Mathf.Atan2(to.X, to.Z))) < 0.05f, $"{head.Rotation.Y:0.00}");
        c.Check("section trap", attempt.Section == "trap", attempt.Section);
        c.Check("the shutter of the dormer can be forced now", level.GetNode<LockInteraction>("House/DormerForce").Enabled && !level.GetNode<LevelExit>("House/Dormer").Enabled);
        c.Check("the controls are back", !c.Player.InputLocked);
        await c.Wait(1.0);
        c.Check("the guard moves again", GuardState(c.Guard) != guardAtEnd || c.Guard.Current != StateKind.Patrol, GuardState(c.Guard));
    }

    // ------------------------------------------------ dormer_ends_the_prologue

    /// <summary>
    /// A12, with the new end of M2.7. Before moment E the dormer does nothing;
    /// from the "trap" section, once the shutter gives, it ends the attempt in
    /// the house: the player is locked, no banner shows, a catch after it
    /// counts for nothing, and the router leads to the roofs (not to the menu),
    /// which start in their section with the jump on. With <c>--negative</c>
    /// the dormer is used in the "house" section only: the checks must fail.
    /// </summary>
    private static async Task DormerEndsThePrologue(ScenarioContext c)
    {
        var level = await LoadSection(c, "house");
        var dormer = level.GetNode<LevelExit>("House/Dormer");
        int used = 0;
        dormer.Used += _ => used++;
        Put(c, AtDormer);
        await c.Frames(4);
        dormer.Interact(c.Player);
        await c.Frames(2);
        c.Check("before moment E the dormer is shut", used == 0 && !level.GetNode<LevelAttempt>("Attempt").Over);

        if (!ScenarioContext.Negative)
        {
            level = await LoadSection(c, "trap");
            dormer = level.GetNode<LevelExit>("House/Dormer");
            Put(c, AtDormer);
            await c.Frames(4);
            dormer.Interact(c.Player);
            await c.Frames(2);
            c.Check("from the trap the shut dormer does nothing", !level.GetNode<LevelAttempt>("Attempt").Over);
            c.Check("the shutter gives after it is forced", await ForceShutter(c, level));
            dormer.Interact(c.Player);
            await c.Frames(2);
        }
        var attempt = level.GetNode<LevelAttempt>("Attempt");
        int caught = 0;
        attempt.Caught += _ => caught++;
        c.Check("the attempt is over", attempt.Over);
        c.Check("the player is locked", c.Player.InputLocked);
        c.Check("no banner shows (the prologue goes on)", c.Hud != null && !c.Hud.GetNode<Control>("%Banner").Visible);
        GameEvents.Alarm(c.Guard);   // a catch during the passage counts for nothing
        await c.Frames(2);
        c.Check("a catch after the dormer counts for nothing", caught == 0);
        bool onRoofs = await AwaitScene(c, RooftopsLevel.ScenePath);
        c.Check("the dormer leads to the roofs, not to the menu", onRoofs, c.Scene?.SceneFilePath);
        await SettleRouter(c);
        await c.Frames(6);
        var roofsAttempt = c.Scene?.GetNodeOrNull<LevelAttempt>("Attempt");
        c.Check("the roofs start in their section, with the jump on", onRoofs && roofsAttempt?.Section == RooftopsLevel.SectionRoofs && c.Player is { JumpEnabled: true },
            $"'{roofsAttempt?.Section}'");
    }

    /// <summary>Forces the dormer shutter (M2.5, revision 2) holding the interact action; true once it gives, within 10 s.</summary>
    private static async Task<bool> ForceShutter(ScenarioContext c, PrologueLevel level)
    {
        var force = level.GetNode<LockInteraction>("House/DormerForce");
        force.Interact(c.Player);
        Input.ActionPress(InputActions.Interact);
        for (int i = 0; i < 10 * Engine.PhysicsTicksPerSecond && !force.IsOpen; i++) await c.Frames(1);
        Input.ActionRelease(InputActions.Interact);
        await c.Frames(2);
        return force.IsOpen && level.GetNode<DoorLeaf>("World/MerchantHouse/First/Chamber/DormerShutter").IsOpen;
    }

    // ------------------------------------------------ house_section_starts_declared

    /// <summary>
    /// A5 (G-3). Starting from "house" or "trap" puts the player on the marker with
    /// the state of the section; the same seed gives the same story (guard and
    /// player after 5 s). With <c>--negative</c> the second game uses another seed.
    /// </summary>
    private static async Task HouseSectionStartsDeclared(ScenarioContext c)
    {
        foreach (string section in new[] { "house", "trap" })
        {
            var stories = new List<string>();
            for (int i = 0; i < 2; i++)
            {
                int seed = ScenarioContext.Negative && i == 1 ? ScenarioContext.DefaultSeed + 1 : ScenarioContext.DefaultSeed;
                var level = await LoadSection(c, section, seed);
                var attempt = level.GetNode<LevelAttempt>("Attempt");
                var marker = attempt.FindSection(section);
                if (i == 0)
                {
                    c.Check($"{section}: the attempt starts in the section", attempt.Section == section, attempt.Section);
                    c.Check($"{section}: the player is on its marker", marker != null && ScenarioContext.Flat(c.Player.GlobalPosition, marker.GlobalPosition) < 0.3f,
                        $"{c.Player.GlobalPosition} vs {marker?.GlobalPosition}");
                    c.Check($"{section}: the entrance is open", level.DoorOpened && level.GetNode<DoorLeaf>("World/Door").IsOpen);
                    c.Check($"{section}: the candle as declared", level.CandleOut == (section == "trap"));
                    c.Check($"{section}: the study door as declared",
                        level.GetNode<DoorLeaf>("World/MerchantHouse/First/Study/StudyDoor").IsOpen == (section == "trap"));
                    c.Check($"{section}: the request is used once", LevelAttempt.RequestedSection == null);
                }
                await c.Wait(5.0);
                stories.Add($"{GuardState(c.Guard)} player {c.Player.GlobalPosition.X:0.000},{c.Player.GlobalPosition.Y:0.000},{c.Player.GlobalPosition.Z:0.000} seed {RunSeed.Current}");
            }
            c.Check($"{section}: same seed, same story", stories[0] == stories[1], $"{stories[0]} | {stories[1]}");
        }
    }

    private static string Describe(InteriorPlace p) => $"{p.Building}/{p.Floor}/{p.Room}";
}

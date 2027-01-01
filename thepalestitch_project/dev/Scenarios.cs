using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Frontend;
using ThePaleStitch.Core;
using ThePaleStitch.Player;
using ThePaleStitch.UI;
using ThePaleStitch.LevelKit;

namespace ThePaleStitch.Dev;

/// <summary>
/// Gameplay scenarios run headless by <see cref="ScenarioRunner"/>. Each one
/// sets up a situation in a real scene, lets simulated time pass and checks
/// what the game did. Names refer to backlog items where they guard a fix.
/// </summary>
public static partial class Scenarios
{
    public sealed record Entry(string Name, string Covers, Func<ScenarioContext, Task> Run);

    public static readonly IReadOnlyList<Entry> All = new Entry[]
    {
        new("scenes_load", "smoke", ScenesLoad),
        new("prologue_reachability", "CR-021", PrologueReachability),
        new("player_cannot_cross_guard", "FIX-001", PlayerCannotCrossGuard),
        new("guard_hears_walking_from_behind", "regression", GuardHearsWalkingFromBehind),
        new("lock_hint_survives_bell", "FIX-004", LockHintSurvivesBell),
        new("hint_keys_are_bound_keys", "FIX-009", HintKeysAreBoundKeys),
        new("sneak_is_a_toggle", "CR-022, FIX-005", SneakIsAToggle),
        new("caught_then_quit_stays_in_menu", "FIX-014", CaughtThenQuitStaysInMenu),
        new("debug_overlay_toggles", "CR-020", DebugOverlayToggles),
        new("scene_requests_are_not_lost", "FIX-008", SceneRequestsAreNotLost),
        new("motion_is_smooth_at_144hz", "FIX-002", MotionIsSmooth),
        new("standing_beside_guard_is_caught", "CR-024 (playtest)", StandingBesideGuardIsCaught),
        new("standing_behind_crate_is_caught", "CR-024 (playtest)", StandingBehindCrateIsCaught),
        new("crouched_behind_crate_survives", "CR-024", CrouchedBehindCrateSurvives),
        new("lit_torso_in_cone_is_instant_alarm", "CR-023, D-05", LitTorsoIsInstantAlarm),
        new("lit_shoulder_is_strong_suspicion", "CR-023, D-05", LitShoulderIsStrongSuspicion),
        new("far_glimpse_lengthens_the_round", "CR-024, CR-026", FarGlimpseLengthensTheRound),
        new("glances_are_warned_and_seeded", "CR-024, D-06, D-10", GlancesAreWarnedAndSeeded),
        new("search_points_are_reachable", "D-08", SearchPointsAreReachable),
        new("archetypes_are_valid", "CR-031, D-17", ArchetypesAreValid),
        new("hud_follows_game_events", "CR-010", HudFollowsGameEvents),
        new("playability_reference", "CR-027, D-09", PlayabilityReference),
        new("playability_careless_standing", "CR-027, D-09", PlayabilityStandingNearGuard),
        new("playability_careless_walking", "CR-027, D-09", PlayabilityWalkingStraight),
        new("playability_careless_torch", "CR-027, D-09", PlayabilityDawdlingInLight),
        new("playability_dawdling", "CR-025, D-09, D-22", PlayabilityDawdling),
        new("playability_by_difficulty", "D-09, D-22", PlayabilityByDifficulty),
        new("alert_rises_with_time", "CR-025, D-22", AlertRisesWithTime),
        new("alert_fades_after_a_scare", "CR-025", AlertFadesAfterAScare),
        new("reaction_time_follows_difficulty", "D-22", ReactionTimeFollowsDifficulty),
        new("calm_guard_never_enters_alley", "CR-026", CalmGuardNeverEntersAlley),
        new("hunting_guard_walks_alley_to_the_end", "CR-026", HuntingGuardWalksAlleyToTheEnd),
        new("suspicious_round_has_extra_stops", "CR-026, D-22", SuspiciousRoundHasExtraStops),
        // M1.7
        new("group_yard_loads", "CR-034, CR-021", GroupYardLoads),
        new("shout_brings_the_ally", "CR-034, S2", ShoutBringsTheAlly),
        new("shout_behind_walls_is_not_heard", "CR-034, S2", ShoutBehindWallsIsNotHeard),
        new("ally_footsteps_are_ignored", "CR-015, CR-034", AllyFootstepsAreIgnored),
        new("seeing_ally_search_raises_alert", "CR-034, S3", SeeingAllySearchRaisesAlert),
        new("sentry_holds_post_and_glances", "CR-036, S1", SentryHoldsPostAndGlances),
        new("sentry_is_data_only", "CR-036, S1", SentryIsDataOnly),
        new("group_is_deterministic", "G8, CR-034", GroupIsDeterministic),
        new("group_playability_reference", "G3, D-09", GroupPlayabilityReference),
        new("group_playability_careless_gate", "G3, D-09", GroupPlayabilityStandingInTheGateLight),
        new("group_playability_careless_crossing", "G3, D-09", GroupPlayabilityCrossingTheCentre),
        new("load_twelve_actors", "CR-035, S4", LoadTwelveActors),
        new("scene_reload_survives_gc", "ADR-022", SceneReloadSurvivesGc),
        // M1.8
        new("noises_are_emitted_in_physics", "FIX-007", NoisesAreEmittedInPhysics),
        new("lock_time_is_fps_independent", "FIX-007", LockTimeIsFpsIndependent),
        new("kit_works_without_a_level_script", "CR-014", KitWorksWithoutALevelScript),
        new("prologue_is_wired_with_the_kit", "CR-014", PrologueIsWiredWithTheKit),
        // end M1.8
        // M2.4
        new("level_attempt_cycle", "CR-014, C-1, ADR-023", LevelAttemptCycle),
        new("interior_zones_report_the_place", "CR-014, ADR-023", InteriorZonesReportThePlace),
        new("house_reachability", "CR-021, A6", HouseReachability),
        new("worn_steps_creak", "S4, A8", WornStepsCreak),
        new("keyhole_is_only_a_look", "A9", KeyholeIsOnlyALook),
        new("ledger_names_the_alias", "A10", LedgerNamesTheAlias),
        new("merchant_turns_his_head", "S5, A11", MerchantTurnsHisHead),
        new("dormer_ends_the_prologue", "CR-014, A12", DormerEndsThePrologue),
        new("house_section_starts_declared", "G-3, A5", HouseSectionStartsDeclared),
        new("interior_playability_reference", "S2, A14", InteriorPlayabilityReference),
        // end M2.4
        // M2.6
        new("checkpoint_restart_from_reached_point", "CR-006, D-12", CheckpointRestartFromReachedPoint),
        new("checkpoint_unreached_restarts_from_start", "CR-006, D-12", CheckpointUnreachedRestartsFromStart),
        new("checkpoint_does_not_regress", "CR-006, D-12", CheckpointDoesNotRegress),
        new("checkpoint_cleared_when_leaving_level", "CR-006, D-41", CheckpointClearedWhenLeavingLevel),
        new("section_start_is_deterministic", "G-3, D-10", SectionStartIsDeterministic),
        // end M2.6
        // M2.9
        new("floor_below_does_not_feel_above", "D-43, G-1, A3", FloorBelowDoesNotFeelAbove),
        new("floor_below_does_not_see_above", "D-43, G-1, A3", FloorBelowDoesNotSeeAbove),
        new("floor_same_storey_sees", "D-43, A3", FloorSameStoreySees),
        new("floor_stairs_within_band_sees", "D-43, A3", FloorStairsWithinBandSees),
        new("floor_bump_same_storey_only", "D-43, A3", FloorBumpSameStoreyOnly),
        new("floor_raised_gaze_sees_above", "D-43, A5", FloorRaisedGazeSeesAbove),
        new("floor_guard_climbs_to_a_noise", "S2, A6", FloorGuardClimbsToANoise),
        new("hearing_is_unchanged", "G-2, A7", HearingIsUnchanged),
        // end M2.9
        // M2.1
        new("lookdev_alley_loads", "CR-039, R1", LookdevAlleyLoads),
        new("lookdev_hatch_follows_sensor", "CR-039, A2, R1", LookdevHatchFollowsSensor),
        new("lookdev_roof_lifts_inside", "CR-001, D-01, A4", LookdevRoofLiftsInside),
        new("lookdev_silhouette_on_player", "CR-001, D-01, R3, A4", LookdevSilhouetteOnPlayer),
        new("kitgen_meshes_match_definitions", "CR-042, D-24, A3", KitgenMeshesMatchDefinitions),
        new("lookdev_hatch_pixels", "CR-039, A2 (window)", LookdevHatchPixels),
        new("lookdev_frame_time", "CR-048, A5 (window)", LookdevFrameTime),
        // end M2.1
        // M2.10
        new("sound_steps_follow_surface", "CR-007, A4", SoundStepsFollowSurface),
        new("sound_bell_follows_mask", "CR-007, A5", SoundBellFollowsMask),
        new("sound_lock_and_door", "CR-007, A6", SoundLockAndDoor),
        new("sound_shout_and_alarm", "CR-007, A6", SoundShoutAndAlarm),
        new("sound_survives_scene_reload", "ADR-022, A8", SoundSurvivesSceneReload),
        // end M2.10
        // M2.5
        new("house_guard_reachability", "FIX-020, M2.5 rev. 1", HouseGuardReachability),
        new("trap_bell_hammers", "S2, A4", TrapBellHammers),
        new("trap_guards_arrive_on_time", "S2, A5", TrapGuardsArriveOnTime),
        new("trap_guards_hunt_without_knowing", "CR-034, CR-026, A6", TrapGuardsHuntWithoutKnowing),
        new("trap_guards_shout_to_each_other", "CR-034, A6", TrapGuardsShoutToEachOther),
        new("trap_lanterns_climb_the_stairs", "D-43, A6", TrapLanternsClimbTheStairs),
        new("trap_section_start_is_complete", "G-3, D-41, A7", TrapSectionStartIsComplete),
        new("trap_street_is_untouched", "D-21, A2", TrapStreetIsUntouched),
        new("trap_shutter_is_forced", "M2.5 rev. 2", TrapShutterIsForced),
        new("trap_varies_with_the_seed", "M2.5 rev. 3", TrapVariesWithTheSeed),
        new("playability_sections", "M2 exit, D-09, S3", PlayabilitySections),
        new("trap_reference", "D-09, M2.5 rev. 4, A3", TrapReference),
        new("trap_careless_stays", "D-09, S3, A3", TrapCarelessStaysScenario),
        new("trap_careless_in_sight", "D-09, M2.5 rev. 4, A3", TrapCarelessInSightScenario),
        // end M2.5
        // M2.11
        new("roof_reveal_fades_grey_blocks", "CR-001, D-01, A5", RoofRevealFadesGreyBlocks),
        new("prologue_house_reveal", "CR-001, D-01, A2, A3, A4", PrologueHouseReveal),
        new("prologue_facades_cut", "CR-001, D-01, S1, A6", PrologueFacadesCut),
        // end M2.11
        // M2.12
        new("save_written_at_checkpoint", "CR-006, D-12, D-46, A4", SaveWrittenAtCheckpoint),
        new("save_resume_from_menu", "CR-006, D-46, A2", SaveResumeFromMenu),
        new("save_resume_trap", "CR-006, D-46, A3", SaveResumeTrap),
        new("save_ignored_when_invalid", "CR-006, D-46, A5", SaveIgnoredWhenInvalid),
        new("save_cleared_at_end", "CR-006, S2, A6", SaveClearedAtEnd),
        new("scenarios_never_touch_player_save", "D-46, A7", ScenariosNeverTouchPlayerSave),
        // end M2.12
        // M2.7
        new("roofs_reference", "CR-050, D-54, A3", RoofsReference),
        new("roofs_careless", "CR-050, A3", RoofsCareless),
        new("roofs_planks_are_wood", "M2.14, CR-064", RoofsPlanksAreWood),
        new("roofs_trades", "D-54, revision 2", RoofsTrades),
        new("roofs_flight_reference", "M2.14, CR-064, D-09, D-54, A2", RoofsFlightReference),
        new("roofs_flight_imprecise", "M2.18, D-54, D-59, A3", RoofsFlightImprecise),
        new("roofs_flight_careless", "M2.14, CR-064, D-09, A3", RoofsFlightCareless),
        new("roofs_cover", "M2.14, CR-064, A4", RoofsCover),
        new("roofs_arrows", "M2.14, CR-064, CR-063, A5", RoofsArrows),
        new("roofs_pursuit", "M2.14, CR-064", RoofsPursuit),
        new("roofs_arrow_reuse", "M2.14, CR-059, A6", RoofsArrowReuse),
        new("roofs_no_shortcut", "CR-050, D-54, A4", RoofsNoShortcut),
        new("roofs_restart_time", "CR-050, A5", RoofsRestartTime),
        new("roofs_are_heard", "M2.25, CR-069, A1", RoofsAreHeard),
        new("roofs_danger_is_heard", "M2.25, CR-069, A1", RoofsDangerIsHeard),
        new("roofs_body_reads", "M2.25, CR-072, A2", RoofsBodyReads),
        new("roofs_watch_looks_at_him", "M2.25, CR-072", RoofsWatchLooksAtHim),
        new("roofs_resume", "CR-050, CR-006, A6", RoofsResume),
        // M2.15
        new("market_is_closed", "M2.15, CR-050, A5", MarketIsClosed),
        new("market_falls_kill", "M2.15, CR-050, A5", MarketFallsKill),
        new("market_descent", "M2.15, CR-050, D-47, A5", MarketDescent),
        new("market_drain", "M2.15, CR-050", MarketDrainScenario),
        new("market_archers", "M2.15, CR-050, A4", MarketArchers),
        new("market_watch", "M2.15, CR-050, A6", MarketWatch),
        new("market_trades", "M2.15, CR-050, D-54", MarketTrades),
        new("market_whole_flight", "M2.15, CR-050, D-09", MarketWholeFlight),
        new("market_reference", "M2.15, CR-050, D-09, A2", MarketReference),
        new("market_careless", "M2.15, CR-050, D-09, A3", MarketCareless),
        new("market_resume", "M2.15, CR-050, CR-006, A6, A7", MarketResume),
        new("jump_is_off_in_the_street", "CR-050, A8", JumpIsOffInTheStreet),
        // end M2.7
        // M2.17
        new("roofs_dressing_matches_scenes", "CR-068, A4", RoofsDressingMatchesScenes),
        new("roofs_feet_follow_the_tiles", "CR-068, A5, R5", RoofsFeetFollowTheTiles),
        new("roofs_frame_time", "CR-068, A6 (window)", RoofsFrameTime),
        // end M2.17
        // M2.16
        new("canal_is_closed", "M2.16, CR-065, A5", CanalIsClosed),
        new("canal_man_is_seen", "M2.16, CR-065, A2", CanalManIsSeen),
        new("canal_shows_only_here", "M2.16, CR-065, revision 2", CanalShowsOnlyHere),
        new("canal_water", "M2.16, CR-065", CanalWater),
        new("canal_dam", "M2.16, CR-065, D-62", CanalDam),
        new("canal_resume", "M2.16, CR-065, CR-006, A7", CanalResume),
        new("canal_sounds", "M2.16, CR-065, A6", CanalSounds),
        new("canal_moments", "M2.16, CR-065, revision 4", CanalMoments),
        new("canal_rats", "M2.16, CR-065, revision 4 §3", CanalRats),
        new("canal_pack", "M2.16, CR-065, revision 4, R1, R2", CanalPack),
        new("canal_threads", "M2.16, CR-065, revision 4 §4", CanalThreads),
        new("canal_flood", "M2.16, CR-065, revision 4 §4", CanalFlood),
        new("canal_ring_in_time", "M2.16, CR-065, revision 4 §1", CanalRingInTime),
        new("canal_watch", "M2.16, CR-065, revision 4 §2", CanalWatch),
        new("canal_den", "M2.16, CR-065, revision 4, R4", CanalDen),
        new("canal_pack_drowned", "M2.16, CR-065, revision 4, R8", CanalPackDrowned),
        new("canal_pack_moment", "M2.16, CR-065, revision 4, R8", CanalPackMoment),
        new("canal_run", "M2.16, CR-065, revision 4, R3, R8", CanalRun),
        new("canal_reference", "M2.16, CR-065, D-09, R5", CanalReference),
        new("canal_careless", "M2.16, CR-065, D-09, R5", CanalCareless),
        // end M2.16
        // M2.20
        new("staff_needs_a_staff", "M2.20, CR-070, A1", StaffNeedsAStaff),
        new("staff_strikes", "M2.20, CR-070", StaffStrikes),
        new("staff_steps", "M2.20, CR-070", StaffSteps),
        new("staff_breaks_and_trades", "M2.20, CR-070, D-59", StaffBreaksAndTrades),
        new("rats_behave", "M2.20, CR-070", RatsBehave),
        new("melee_is_deterministic", "M2.20, G8", MeleeIsDeterministic),
        new("rats_without_staff", "M2.20, CR-070, A2", RatsWithoutStaff),
        new("rats_bite_the_runner", "M2.20 step 2b, CR-070", RatsBiteTheRunner),
        new("melee_rats", "M2.20, CR-070, D-59, A3, A7", MeleeRatsBench),
        new("swords_behave", "M2.20, CR-070", SwordsBehave),
        new("swords_can_be_dodged", "M2.20, CR-070, A6", SwordsCanBeDodged),
        new("eight_swords", "M2.20, CR-070, A8", EightSwords),
        new("melee_men", "M2.20, CR-070, D-59, A4, A5, A7", MeleeMenBench),
        // end M2.20
        // M2.8
        new("sleeper_bed_hears", "CR-003, CR-036, A3", SleeperBedHears),
        new("sleeper_starts_with_the_house", "CR-003, D-21", SleeperStartsWithTheHouse),
        new("sleeper_wakes_and_goes_back", "CR-003, A5", SleeperWakesAndGoesBack),
        new("sleeper_screams_at_a_lit_torso", "CR-003, D-05", SleeperScreamsAtALitTorso),
        new("sleeper_touch_and_bell", "CR-003", SleeperTouchAndBell),
        new("sleeper_hiding_places", "CR-003, A4", SleeperHidingPlaces),
        new("sleeper_candle_reach", "CR-003, D-05, A3", SleeperCandleReach),
        new("sleeper_playability", "CR-003, D-09, A2, A3, A4", SleeperPlayability),
        new("sleeper_trades", "CR-003, A3", SleeperTrades),
        // end M2.8
        // M2.21
        new("riverside_is_closed", "CR-065, S1", RiversideIsClosed),
        new("riverside_yield", "CR-070, A7", RiversideYield),
        new("riverside_two_groups", "CR-070, A5", RiversideTwoGroups),
        new("riverside_playability", "CR-070, D-09, A3, A4", RiversidePlayability),
        new("riverside_no_victory", "CR-070, A2", RiversideNoVictory),
        new("cell_ends_the_prologue", "CR-065, A8", CellEndsThePrologue),
        new("drain_to_cell", "CR-065, CR-070, A8", DrainToCell),
        new("riverside_pictures", "CR-065, A6 (window)", RiversidePictures),
        // end M2.21
        // M2.22
        new("maid_breathes", "CR-003, A1", MaidBreathes),
        new("maid_told_once", "CR-003, A4", MaidToldOnce),
        new("maid_is_seen", "CR-003, A2, A3", MaidIsSeen),
        // end M2.22
        // M2.23
        new("maid_sign_goes_out", "M2.23, FIX-022", MaidSignGoesOut),
        new("signs_stay_on_their_storey", "M2.23, FIX-022, A3", SignsStayOnTheirStorey),
        new("first_floor_is_boards", "M2.23, FIX-022, A2", FirstFloorIsBoards),
        new("stuck_arrows_fade", "M2.23, FIX-022", StuckArrowsFade),
        new("hud_lines_do_not_overlap", "M2.23, FIX-022, A4", HudLinesDoNotOverlap),
        new("study_has_moonlight", "M2.23, FIX-022", StudyHasMoonlight),
        new("hints_are_given_once", "M2.23, FIX-022, D-56", HintsAreGivenOnce),
        new("pointer_is_hidden_in_play", "M2.23, FIX-022", PointerIsHiddenInPlay),
        // end M2.23
    };

    // Prologue geometry (see thepalestitch_prologue.tscn).
    private static readonly Vector3 Start = new(-18.5f, 0f, 1.2f);
    private static readonly Rect2 PrologueBounds = new(-32f, -25f, 72f, 46f);
    private const float ExpectedArea = 382.5f;
    /// <summary>Declared floor heights of the prologue (D-24 grid: storeys of 3 m), M2.4.</summary>
    private static readonly float[] PrologueFloors = { 0f, 3f, 6f };

    private static async Task ScenesLoad(ScenarioContext c)
    {
        foreach (string path in new[]
                 {
                     "res://frontend/boot/Boot.tscn", "res://frontend/intro/IntroCinematic.tscn",
                     "res://frontend/menu/MainMenu.tscn", "res://frontend/character/CharacterCreation.tscn",
                     Routes.Prologue,
                 })
        {
            await c.Load(path);
            await c.Wait(1.0);
            c.Check($"loads {path.GetFile()}", c.Scene != null && c.Scene.SceneFilePath == path, c.Scene?.SceneFilePath ?? "no scene");
        }
    }

    private static async Task PrologueReachability(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        var map = new ReachabilityMap();
        // Three declared floors since M2.4 (ground, first floor, attic): the ground floor is judged as before.
        await map.Build(c.Scene, c.Scene.GetNode<Node3D>("World"), Start, PrologueBounds, PrologueFloors);

        c.Check("walkable area as designed", Mathf.Abs(map.AreaSquareMetres - ExpectedArea) <= 15f,
            $"{map.AreaSquareMetres:0.#} m² (expected {ExpectedArea} ± 15)");
        c.Check("alley reachable", map.CanReach(Start, new Vector3(-8.5f, 0, -9.5f)));
        c.Check("yard reachable through the gate", map.CanReach(Start, new Vector3(22f, 0, -6f)));
        foreach (var (name, point) in new[]
                 {
                     ("behind the houses", new Vector3(0, 0, -14)),
                     ("west end, behind", new Vector3(-20.2f, 0, -6)),
                     ("gap between houses", new Vector3(4, 0, -6)),
                     ("west side of the yard", new Vector3(16, 0, -10)),
                     ("east side of the yard", new Vector3(28.2f, 0, -10)),
                     ("behind the merchant's house", new Vector3(22, 0, -20)),
                     ("south of the parapet", new Vector3(0, 0, 8)),
                 })
            c.Check($"no way {name}", !map.CanReach(Start, point));

        for (int f = 1; f < map.Floors.Count; f++)
            c.Note($"piano a {map.Floors[f]:0.#} m: {map.Areas[f]:0.#} m² raggiungibili");
        foreach (string png in map.SavePictures(c.ReportDir, "prologue_reachability"))
            c.Note($"Map: {png}");
        map.Free();
    }

    private static async Task PlayerCannotCrossGuard(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.5);
        var player = c.Player;
        var guard = c.Guard;

        // Put the player two metres in front of the guard and walk into him.
        Vector3 forward = -guard.GlobalBasis.Z;
        player.GlobalPosition = guard.GlobalPosition + forward * 2f + Vector3.Up * 0.05f;
        await c.Frames(2);
        PressTowards(-forward);

        float closest = float.MaxValue;
        for (int i = 0; i < 90; i++)
        {
            await c.Frames(1);
            closest = Mathf.Min(closest, ScenarioContext.Flat(player.GlobalPosition, guard.GlobalPosition));
        }
        ReleaseMovement();
        c.Check("bodies never overlap", closest >= 0.6f, $"closest {closest:0.00} m (capsules 0.35 + 0.35)");
    }

    private static async Task GuardHearsWalkingFromBehind(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.5);
        var player = c.Player;
        var guard = c.Guard;
        Vector3 forward = -guard.GlobalBasis.Z;
        player.GlobalPosition = guard.GlobalPosition - forward * 7f + Vector3.Up * 0.05f;
        await c.Frames(2);
        PressTowards(forward);

        double seconds = 0;
        while (seconds < 8 && guard.Current != Actors.StateKind.Alert)
        {
            await c.Wait(0.1);
            seconds += 0.1;
            if (ScenarioContext.Flat(player.GlobalPosition, guard.GlobalPosition) < 2f) ReleaseMovement();
        }
        ReleaseMovement();
        c.Check("walking up behind a guard gets you caught", guard.Current == Actors.StateKind.Alert,
            $"state {guard.Current} after {seconds:0.0} s");
    }

    private static async Task LockHintSurvivesBell(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.3);
        var player = c.Player;
        player.GlobalPosition = new Vector3(22f, 0.05f, -6.6f);
        await c.Wait(0.3);
        var door = c.Scene.GetNode<Interactable>("MerchantDoor");
        door.Interact(player);
        await c.Wait(0.5);
        Hud hud = c.Hud;
        c.Check("lock hint shown", hud.VisibleHintKey == "HINT_LOCKPICK", hud.VisibleHintKey);

        hud.SetBell(true);
        await c.Wait(0.5);
        c.Check("bell notice covers it", hud.VisibleHintKey == "HINT_BELL", hud.VisibleHintKey);

        await c.Wait(6.5);
        c.Check("lock hint back after the bell", hud.VisibleHintKey == "HINT_LOCKPICK", hud.VisibleHintKey);
    }

    private static async Task HintKeysAreBoundKeys(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        string lockHint = Hud.FillKeys(TranslationServer.Translate("HINT_LOCKPICK"));
        string moveHint = Hud.FillKeys(TranslationServer.Translate("HINT_MOVE"));
        c.Check("no placeholder left", !lockHint.Contains('{') && !moveHint.Contains('{'), lockHint);
        c.Check("lock hint names E and S", lockHint.Contains(Hud.KeyLabel(InputActions.Interact)) && lockHint.Contains(Hud.KeyLabel(InputActions.MoveBack)), lockHint);
        c.Check("move hint names C for creeping", Hud.KeyLabel(InputActions.Sneak) == "C" && moveHint.Contains(" C "), moveHint);
    }

    private static async Task SneakIsAToggle(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.3);
        var player = c.Player;

        c.Check("starts walking", player.CurrentStance == PlayerController.Stance.Walk, player.CurrentStance.ToString());
        await c.Tap(InputActions.Sneak);
        await c.Wait(0.5);
        c.Check("one press: creeping, and it stays", player.SneakToggled && player.CurrentStance == PlayerController.Stance.Sneak, player.CurrentStance.ToString());

        Input.ActionPress(InputActions.Run);
        await c.Frames(3);
        c.Check("holding run: running", player.CurrentStance == PlayerController.Stance.Run, player.CurrentStance.ToString());
        Input.ActionRelease(InputActions.Run);
        await c.Frames(3);
        c.Check("release run: back to creeping (D-04)", player.CurrentStance == PlayerController.Stance.Sneak, player.CurrentStance.ToString());

        player.GlobalPosition = new Vector3(22f, 0.05f, -6.6f);
        await c.Wait(0.3);
        c.Scene.GetNode<Interactable>("MerchantDoor").Interact(player);
        await c.Frames(3);
        c.Check("at the lock: busy, neutral visibility (D-03)",
            player.CurrentStance == PlayerController.Stance.Busy && Mathf.IsEqualApprox(player.BusyVisibility, 1f),
            $"{player.CurrentStance}, factor {player.BusyVisibility}");
        await c.Tap(InputActions.MoveBack);
        await c.Frames(3);
        c.Check("leaving the lock restores creeping", player.CurrentStance == PlayerController.Stance.Sneak, player.CurrentStance.ToString());

        await c.Tap(InputActions.Sneak);
        await c.Frames(3);
        c.Check("second press: walking", !player.SneakToggled && player.CurrentStance == PlayerController.Stance.Walk, player.CurrentStance.ToString());
    }

    private static async Task CaughtThenQuitStaysInMenu(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.3);
        // Get caught: the guard raises the alarm, as in a game (GameEvents, M2.4)...
        GameEvents.Alarm(c.Guard);
        await c.Wait(0.5);
        // ...then leave to the menu before the level restarts by itself.
        SceneRouter.Instance.GoTo(Routes.MainMenu);
        await c.Wait(6.0);
        c.Check("still in the menu after the restart delay", c.Scene?.SceneFilePath == Routes.MainMenu, c.Scene?.SceneFilePath);
    }

    private static async Task DebugOverlayToggles(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.3);
        var overlay = c.Tree.Root.GetNodeOrNull<DebugOverlay>("DebugOverlay");
        c.Check("overlay exists in debug builds", overlay != null);
        if (overlay == null) return;
        await c.Tap(InputActions.DebugOverlay);
        await c.Wait(0.5);
        c.Check("F3 turns it on and the sensor records rays", overlay.On && c.Player.Sensor.RecordRays && c.Player.Sensor.Rays.Count > 0,
            $"{c.Player.Sensor.Rays.Count} rays");

        // D-22: F4 and F5 cycle difficulty and progression, from the next attempt only.
        try
        {
            float warning = c.Guard.Gaze.ReactionTime;
            var seen = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                await PressKey(c, DebugOverlay.CycleDifficultyKey);
                seen.Add(DevDifficulty.Active);
            }
            c.Check("F4 cycles the difficulty: hard, novice, normal", string.Join(",", seen) == "hard,novice,normal", string.Join(",", seen));
            seen.Clear();
            for (int i = 0; i < 3; i++)
            {
                await PressKey(c, DebugOverlay.CycleProgressionKey);
                seen.Add(DevDifficulty.Progression.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            }
            c.Check("F5 cycles the progression: 0.5, 1, 0", string.Join(",", seen) == "0.5,1,0", string.Join(",", seen));
            await PressKey(c, DebugOverlay.CycleDifficultyKey);   // hard
            c.Check("the attempt in progress keeps its pace", c.Guard.Gaze.ReactionTime == warning,
                $"warning {c.Guard.Gaze.ReactionTime:0.00} s, was {warning:0.00} s");
            await c.Load(Routes.Prologue);
            c.Check("the next attempt takes the new difficulty (hard: warning 0.6 s)", Mathf.IsEqualApprox(c.Guard.Gaze.ReactionTime, c.Guard.Gaze.Profile.ReactionTime),
                $"warning {c.Guard.Gaze.ReactionTime:0.00} s");
            await c.Tap(InputActions.DebugOverlay);
            await PressKey(c, DebugOverlay.CycleDifficultyKey);
            c.Check("with the panel off F4 does nothing", DevDifficulty.Active == "hard", DevDifficulty.Active);
            await c.Tap(InputActions.DebugOverlay);
        }
        finally
        {
            DevDifficulty.Reset();
        }
        await c.Tap(InputActions.DebugOverlay);
        await c.Frames(2);
        c.Check("F3 again turns it off", !overlay.On && !c.Player.Sensor.RecordRays);
    }

    private static async Task SceneRequestsAreNotLost(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.3);
        SceneRouter.Instance.GoTo(Routes.MainMenu);
        await c.Wait(0.2);
        SceneRouter.Instance.GoTo(Routes.CharacterCreation);   // arrives mid-transition
        await c.Wait(4.0);
        c.Check("the last request wins", c.Scene?.SceneFilePath == Routes.CharacterCreation, c.Scene?.SceneFilePath);
        c.Check("router free again", !SceneRouter.Instance.Busy);
    }

    /// <summary>
    /// With the bench at --fixed-fps 144 the screen draws 144 frames for 60
    /// physics steps, like a fast monitor. Without interpolation the body moves
    /// on some frames and not on others; with it, every frame moves about the same.
    /// </summary>
    private static async Task MotionIsSmooth(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        await c.Wait(0.3);
        var player = c.Player;
        player.GlobalPosition = new Vector3(-17f, 0.05f, 0.5f);
        await c.Frames(2);
        player.ResetPhysicsInterpolation();
        PressTowards(Vector3.Right);
        await c.Wait(0.6);   // up to speed

        async Task<float> Unevenness()
        {
            var steps = new System.Collections.Generic.List<float>();
            Vector3 last = player.GetGlobalTransformInterpolated().Origin;
            for (int i = 0; i < 72; i++)
            {
                await c.Tree.ToSignal(c.Tree, SceneTree.SignalName.ProcessFrame);
                Vector3 now = player.GetGlobalTransformInterpolated().Origin;
                steps.Add(ScenarioContext.Flat(now, last));
                last = now;
            }
            float mean = 0f;
            foreach (float d in steps) mean += d;
            mean /= steps.Count;
            float variance = 0f;
            foreach (float d in steps) variance += (d - mean) * (d - mean);
            return Mathf.Sqrt(variance / steps.Count) / Mathf.Max(mean, 1e-5f);   // coefficient of variation
        }

        float on = await Unevenness();
        c.Tree.PhysicsInterpolation = false;
        float off = await Unevenness();
        c.Tree.PhysicsInterpolation = true;
        ReleaseMovement();

        c.Note($"frame-to-frame unevenness: {on:0.00} interpolated, {off:0.00} without (render {Engine.GetFramesPerSecond()} fps)");
        c.Check("even movement on screen", on < 0.2f, $"variation {on:0.00} (without interpolation {off:0.00})");
    }

    /// <summary>Hold the movement keys that move the player along <paramref name="world"/>, given the camera yaw.</summary>
    private static void PressTowards(Vector3 world)
    {
        float yaw = CameraRig.Current?.Yaw ?? Mathf.DegToRad(45f);
        Vector3 local = world.Rotated(Vector3.Up, -yaw);   // camera space: x right, z back
        ReleaseMovement();
        if (local.X > 0.3f) Input.ActionPress(InputActions.MoveRight, Mathf.Clamp(local.X, 0, 1));
        if (local.X < -0.3f) Input.ActionPress(InputActions.MoveLeft, Mathf.Clamp(-local.X, 0, 1));
        if (local.Z > 0.3f) Input.ActionPress(InputActions.MoveBack, Mathf.Clamp(local.Z, 0, 1));
        if (local.Z < -0.3f) Input.ActionPress(InputActions.MoveForward, Mathf.Clamp(-local.Z, 0, 1));
    }

    /// <summary>Press and release a physical key, through the input pipeline (tools bound to keys, not to actions).</summary>
    private static async Task PressKey(ScenarioContext c, Key key)
    {
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Pressed = true });
        await c.Frames(2);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Pressed = false });
        await c.Frames(2);
    }

    private static void ReleaseMovement()
    {
        Input.ActionRelease(InputActions.MoveLeft);
        Input.ActionRelease(InputActions.MoveRight);
        Input.ActionRelease(InputActions.MoveForward);
        Input.ActionRelease(InputActions.MoveBack);
    }
}

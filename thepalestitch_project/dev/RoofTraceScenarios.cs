using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;
using ThePaleStitch.Rules;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>What a noise costs on the roofs and in the market, and how the tiles pull (M2.25 part 2, D-65).</summary>
public static partial class Scenarios
{
    /// <summary>A loud noise in the shadow tells the archer of that roof where: worse aimed than by eye; a walk tells nothing.</summary>
    private static async Task RoofsNoiseTells(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            float byEye = 0f;
            foreach ((string how, float radius) in new[] { ("a run", 9f), ("a walk", 4.5f), ("a creep", 1.5f) })
            {
                RooftopsLevel level = await LoadRoofs(c, "cutpurse", threats: true);
                HoldPursuit(level);
                PlayerController p = c.Player;
                level.GetNode<ArrowPool>("Arrows").DamageScale = 0f;   // he is told, not hurt
                // The roofs are all moon: this is the one spot of shadow found on them, for a man who creeps.
                await c.Tap(InputActions.Sneak);
                PutOnRoof(c, OnRoof(c, 0.2f, -6.6f));
                await c.Frames(45);
                c.Check($"{how}: he is in the shadow", p.InShadow, FormattableString.Invariant($"{p.Sensor.PointLight(PerceptionRules.ChestIndex):0.00} at {p.GlobalPosition}, over {level.GetNode<LevelAttempt>("Attempt").Over}"));
                ArcherPost archer = level.GetNode("Archers").GetChildren().OfType<ArcherPost>().First(a => a.Score.Covers(p.GlobalPosition));
                var pool = level.GetNode<ArrowPool>("Arrows");
                var errors = new List<float>();
                archer.Loosed += _ => errors.Add(ScenarioContext.Flat(pool.AimOf(pool.LastLoosed), p.GlobalPosition));
                Vector3 there = p.GlobalPosition;
                for (int i = 0; i < 60 * 12; i++)
                {
                    if (i % 18 == 0) NoiseBus.Emit(there, ScenarioContext.Negative ? 1f : radius, NoiseKind.Footstep, p);
                    await c.Frames(1);
                }
                if (radius > pool.Arrow.HeardRadius)
                {
                    c.Check("a run in the shadow: he is heard and shot at", archer.Heard > 0 && errors.Count > 0, $"heard {archer.Heard}, {errors.Count} arrows");
                    byEye = pool.Arrow.Scatter;
                    c.Check("near him, but worse aimed than by eye", errors.Count > 0 && errors.Max() > byEye && errors.Max() <= pool.Arrow.HeardScatter + 0.05f, $"{(errors.Count > 0 ? errors.Max() : 0):0.00} m at most, by eye {byEye:0.00}");
                }
                else c.Check($"{how} in the shadow: nobody hears it, no arrow", archer.Heard == 0 && errors.Count == 0, $"heard {archer.Heard}, {errors.Count} arrows");
            }
        }
        finally { GameState.Instance.CommitProfile(before); }
    }

    /// <summary>Seconds from his place among the stalls until the watch has him, noisy or silent; −1 = never in 40 s.</summary>
    private static async Task<(double Taken, double Listened)> AmongTheStalls(ScenarioContext c, Vector3 at, bool noisy)
    {
        RooftopsLevel level = await LoadMarket(c, RooftopsLevel.SectionGutter, 1);
        foreach (Node child in level.GetNode("MarketArchers").GetChildren()) ((ArcherPost)child).StandDown();
        var watch = level.GetNode<RoofPursuit>("MarketWatch");
        double taken = -1, listened = 0, t = 0;
        watch.Caught += () => taken = t;
        if (!noisy) await c.Tap(InputActions.Sneak);
        while (!watch.Running && t < 10) { await c.Frames(1); t += ScenarioContext.Step; }
        PutOnRoof(c, at);
        t = 0;
        for (int i = 0; taken < 0 && t < 40; i++)
        {
            if (noisy && i % 18 == 0) NoiseBus.Emit(c.Player.GlobalPosition, 9f, NoiseKind.Footstep, c.Player);
            await c.Frames(1);
            t += ScenarioContext.Step;
            if (watch.Listening) listened += ScenarioContext.Step;
        }
        return (taken, listened);
    }

    /// <summary>A4: at the same distance who is silent among the stalls gains at least 3 s on who makes a noise.</summary>
    private static async Task MarketSilencePays(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            SetRoofTrade("cutpurse");
            foreach ((string name, Vector3 at) in new[]
            {
                ("the first lane", new Vector3(-41.4f, 0.05f, -9.4f)), ("the second", new Vector3(-44.4f, 0.05f, -8.4f)), ("the third", new Vector3(-47.6f, 0.05f, -10.6f)), ("the last", new Vector3(-52f, 0.05f, -12.6f)),
            })
            {
                (double loud, double loudWait) = await AmongTheStalls(c, at, noisy: true);
                (double silent, double wait) = await AmongTheStalls(c, at, noisy: ScenarioContext.Negative);
                double gain = (silent < 0 ? 40 : silent) - loud;
                c.Check($"{name}: silence gains at least 3 s", loud > 0 && gain >= 3.0, FormattableString.Invariant($"taken after {loud:0.0} s with noise, {silent:0.0} s without ({gain:0.0} s more); they listened {loudWait:0.0} and {wait:0.0} s"));
                c.Check($"{name}: where they lost him they stop 3 s", wait is >= 2.9 and < 3.6, FormattableString.Invariant($"{wait:0.0} s"));
            }
        }
        finally { GameState.Instance.CommitProfile(before); }
    }

    /// <summary>A5: from the outer half of the tiles a walk does not save him; who runs or leaps 0.4 s after the slope takes him is safe.</summary>
    private static async Task RoofsTilesAreFeared(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach (string trade in new[] { "cutpurse", "garrotter", "poisoner", "roofrat" })
            {
                int fellWalking = 0, savedRunning = 0, savedLeaping = 0, tries = 0;
                for (float depth = 0.05f; depth < 0.31f; depth += 0.05f)
                {
                    tries++;
                    if (!await SavedFromTiles(c, trade, depth, -1f, "walk")) fellWalking++;
                    if (await SavedFromTiles(c, trade, depth, 0.4f, "run")) savedRunning++;
                    if (await SavedFromTiles(c, trade, depth, 0.4f, "leap")) savedLeaping++;
                }
                if (trade == "roofrat") c.Note($"{trade}: walking back from the outer half he falls {fellWalking} of {tries} (his feet read the tiles)");
                else c.Check($"{trade}: once in the outer half, walking back is not enough", fellWalking == tries, $"falls {fellWalking} of {tries}");
                c.Check($"{trade}: who runs back within 0.4 s is safe, 90 %", savedRunning >= 0.9 * tries, $"{savedRunning} of {tries}");
                c.Check($"{trade}: who leaps back within 0.4 s is safe, 90 %", savedLeaping >= 0.9 * tries, $"{savedLeaping} of {tries}");
            }
        }
        finally { GameState.Instance.CommitProfile(before); }
    }

    /// <summary>
    /// He stands <paramref name="depth"/> metres into the tiles of G1's south edge and the slope takes him.
    /// After <paramref name="late"/> seconds, or with −1 as soon as he is in the outer half, he goes back.
    /// </summary>
    private static async Task<bool> SavedFromTiles(ScenarioContext c, string trade, float depth, float late, string how)
    {
        const float edge = -3f, width = 0.8f;
        RooftopsLevel level = await LoadRoofs(c, trade);
        var bot = new RoofBot(c, level);
        PutOnRoof(c, new Vector3(10f, 5.05f, edge - width + depth));
        while (!bot.Player.Sliding && bot.Time < 1.0) await bot.Tick();
        double taken = bot.Time;
        while (!bot.Over && (late >= 0f ? bot.Time - taken < late : bot.Player.GlobalPosition.Z < edge - width / 2f) && bot.Time < 5.0) await bot.Tick();
        bot.Run(how != "walk");
        if (how == "leap") Input.ActionPress(InputActions.Jump);
        double until = bot.Time + 2.5;
        while (!bot.Over && bot.Time < until && bot.Player.GlobalPosition.Z > edge - width - 0.6f)
        {
            bot.Steer(new Vector3(10f, 5.05f, -7f));
            await bot.Tick();
        }
        Input.ActionRelease(InputActions.Jump);
        bot.Stop();
        await bot.AwaitEnd(0.6);
        return !bot.Fell;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;

namespace ThePaleStitch.Dev;

/// <summary>
/// The bench of the maid (M2.8, step 4): three ways through the storeroom, and
/// how far her candle lights a man. Seeds N + i × 7919, N = 1000 or
/// <c>--maid-seed-base=N</c>; <c>--runs</c> and <c>--difficulty</c> as the bench
/// of the street. The hand of the bot varies with the seed: where it starts,
/// where the feet fall, how soon it reacts.
/// </summary>
public static partial class Scenarios
{
    /// <summary>What a game with the maid tells, besides its outcome.</summary>
    private sealed record MaidGame(int Seed, bool Woken, bool Seen, bool Succeeded, double Seconds, string Story);

    private const float UpTheMiddle = 25.6f;
    /// <summary>The far corner of the storeroom, north of the bales: where the bot hides from her.</summary>
    private static readonly Vector3[] ToTheHiding = { new(25.5f, 0, -10.0f), new(24.5f, 0, -10.7f), new(24.5f, 0, -13.4f), new(23.4f, 0, -14.6f) };

    private static int MaidSeed(int i)
    {
        int from = 1000;
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--maid-seed-base=") && int.TryParse(arg["--maid-seed-base=".Length..], out int n)) from = n;
        return from + i * 7919;
    }

    /// <summary>
    /// From the house section to the stairs and, walking, up the middle until she
    /// sits up or he is at the top. The feet start from a place drawn with the seed.
    /// </summary>
    private static async Task<(Bot Bot, Random Hand)> WalkUpTheMiddle(ScenarioContext c, int seed, bool bell)
    {
        await c.SettleRouter();
        LevelAttempt.RequestedSection = "house";
        Bot b = await Begin(c, seed);
        if (!bell) SilenceTheBell(c);
        var hand = new Random(unchecked(seed * 31 + 7));
        float lane = UpTheMiddle + (float)(hand.NextDouble() * 0.3 - 0.15);
        float from = -9.2f - (float)hand.NextDouble() * 0.85f;   // one step on the ramp is 0.85 m
        await b.SetCreeping(true);
        b.Phase = "to the stairs";
        if (!await b.Walk(new[] { new Vector3(22.8f, 0, -10.3f), new Vector3(25.3f, 0, -10.1f), new Vector3(lane, 0, from) }, 60)) return (b, hand);
        await b.SetCreeping(false);
        b.Phase = "up the middle";
        await b.WaitUntil(() => false, b.Time + 0.3 + hand.NextDouble() * 0.7);
        while (!b.Caught && b.Time < 60 && b.Player.GlobalPosition.Z > -14.4f && b.Maid.Current != StateKind.Waking)
        {
            PressTowards(new Vector3(lane - b.Player.GlobalPosition.X, 0f, -1f).Normalized());
            await b.Tick();
        }
        ReleaseMovement();
        return (b, hand);
    }

    /// <summary>A walk up the middle, to the top whatever happens: does she get up? (A3, first half)</summary>
    private static async Task<MaidGame> MaidWalkGame(ScenarioContext c, int seed)
    {
        var (b, _) = await WalkUpTheMiddle(c, seed, bell: false);
        await b.WaitUntil(() => b.Maid.Current == StateKind.Waking, b.Time + 2);
        bool woken = b.Maid.Sleep.Wakings > 0;
        return new MaidGame(seed, woken, false, woken, b.Time, $"{b.Maid.Sleep.NoisesHeard} passi sentiti, {b.Maid.Current}");
    }

    /// <summary>
    /// Wakes her and stays: he goes and stands, upright, where his last noise
    /// was, and she comes there with the candle (A3, second half).
    /// </summary>
    private static async Task<MaidGame> MaidStaysGame(ScenarioContext c, int seed)
    {
        var (b, hand) = await WalkUpTheMiddle(c, seed, bell: false);
        if (b.Maid.Sleep.Wakings == 0) return new MaidGame(seed, false, false, false, b.Time, "non si sveglia");
        b.Phase = "standing in her way";
        Vector3 at = b.Maid.Sleep.Interest;
        await b.WaitUntil(() => false, b.Time + 0.2 + hand.NextDouble() * 0.6);
        await b.Walk(new[] { at }, b.Time + 5);
        float nearest = float.MaxValue, brightest = 0f;
        await b.WaitUntil(() =>
        {
            nearest = Mathf.Min(nearest, b.Player.BodyPointWorld(1).DistanceTo(b.Maid.Pose.Candle.GlobalPosition));
            brightest = Mathf.Max(brightest, b.Player.PointSalience(1));
            return b.Maid.Current == StateKind.Asleep;
        }, b.Time + 60);
        return new MaidGame(seed, true, b.Caught, b.Caught, b.Time, $"fiamma a {nearest:0.0} m, petto {brightest:0.00}, {b.Maid.Current}");
    }

    /// <summary>
    /// Wakes her, understands late, comes down and hides crouched north of the
    /// bales; once she sleeps again he goes up as he should have (A4).
    /// </summary>
    private static async Task<MaidGame> MaidHidesGame(ScenarioContext c, int seed)
    {
        var (b, hand) = await WalkUpTheMiddle(c, seed, bell: true);
        MaidGame End(bool ok, string why) => new(seed, b.Maid.Sleep.Wakings > 0, b.Maid.Current == StateKind.Alert, ok, b.Time, why);
        if (b.Maid.Sleep.Wakings == 0) return End(false, $"non si sveglia ({b.Maid.Sleep.NoisesHeard} passi sentiti)");
        await b.WaitUntil(() => false, b.Time + 0.4 + hand.NextDouble() * 0.6);
        b.Phase = "to the hiding place";
        string Where() => $"in {b.Phase}, a ({b.Player.GlobalPosition.X:0.0}, {b.Player.GlobalPosition.Y:0.0}, {b.Player.GlobalPosition.Z:0.0}), lei a ({b.Maid.GlobalPosition.X:0.0}, {b.Maid.GlobalPosition.Z:0.0}) {b.Maid.Current}, petto {b.Player.PointSalience(1):0.00}";
        // Down the stairs in a hurry, then low among the bales.
        if (!await b.Walk(ToTheHiding.Take(1), 120)) return End(false, Where());
        await b.SetCreeping(true);
        if (!await b.Walk(ToTheHiding.Skip(1), 120)) return End(false, Where());
        b.Phase = "hidden";
        if (!await b.WaitUntil(() => b.Maid.Current == StateKind.Asleep, 120)) return End(false, Where());
        await b.WaitUntil(() => false, b.Time + 1 + hand.NextDouble() * 2);
        b.Phase = "back to the stairs";
        if (!await b.Walk(new[] { new Vector3(24.5f, 0, -13.4f), new Vector3(24.5f, 0, -10.7f) }, 180)) return End(false, Where());
        Attempt rest = await UpToTheTrap(c, b, seed, 240);
        return End(rest.Succeeded, rest.Succeeded ? $"svegliata {b.Maid.Sleep.Wakings} volte" : Where());
    }

    /// <summary>The reference of the house: creeping by the wall, she must never even stir (A2).</summary>
    private static async Task<MaidGame> MaidReferenceGame(ScenarioContext c, int seed)
    {
        await c.SettleRouter();
        LevelAttempt.RequestedSection = "house";
        Bot b = await Begin(c, seed);
        Attempt a = await UpToTheTrap(c, b, seed, 120);
        return new MaidGame(seed, b.Maid.Sleep.Wakings > 0, b.Maid.Current == StateKind.Alert, a.Succeeded, a.Seconds, $"{b.Maid.Sleep.NoisesHeard} passi sentiti");
    }

    private static async Task<List<MaidGame>> PlayMaid(ScenarioContext c, Func<ScenarioContext, int, Task<MaidGame>> game, int runs)
    {
        var games = new List<MaidGame>();
        for (int i = 0; i < runs; i++)
        {
            games.Add(await game(c, MaidSeed(i)));
            ReleaseMovement();
            Input.ActionRelease(InputActions.Interact);
        }
        return games;
    }

    private static void NoteMaid(ScenarioContext c, string name, List<MaidGame> games)
    {
        c.Note($"{name}: riuscite {games.Count(g => g.Succeeded)}/{games.Count}, svegliata {games.Count(g => g.Woken)}, visto {games.Count(g => g.Seen)}, {games.Average(g => g.Seconds):0.0} s");
        foreach (var why in games.GroupBy(g => $"{(g.Succeeded ? "✓" : "✗")} {g.Story}").OrderByDescending(g => g.Count()).Take(12))
            c.Note($"    {why.Count()} × {why.Key} (seme {why.First().Seed})");
    }

    // ------------------------------------------------ sleeper_playability

    /// <summary>
    /// A2–A4 with the default character: the reference never disturbs her and
    /// reaches the trap (≥ 80 %); a walk up the middle always wakes her; whoever
    /// then stands in her candlelight is seen (≥ 90 %); whoever hides among the
    /// bales still makes it (≥ 70 %). Judged at normal; at other grades only noted.
    /// </summary>
    private static async Task SleeperPlayability(ScenarioContext c)
    {
        if (AskedConfig(c) is not { } config) return;
        int runs = Runs();
        await At(config, async () =>
        {
            var reference = await PlayMaid(c, MaidReferenceGame, runs);
            NoteMaid(c, "riferimento", reference);
            var walks = await PlayMaid(c, MaidWalkGame, runs);
            NoteMaid(c, "cammina al centro", walks);
            var stays = await PlayMaid(c, MaidStaysGame, runs);
            NoteMaid(c, "resta in luce", stays);
            var hides = await PlayMaid(c, MaidHidesGame, runs);
            NoteMaid(c, "si nasconde", hides);
            if (!config.IsDefault) return;
            c.Check("A2: the reference reaches the trap", reference.Count(g => g.Succeeded) >= 0.8 * runs, $"{reference.Count(g => g.Succeeded)}/{runs}");
            c.Check("A2: and never wakes her", reference.All(g => !g.Woken), $"{reference.Count(g => g.Woken)} woken");
            c.Check("A3: a walk up the middle always wakes her", walks.All(g => g.Woken), $"{walks.Count(g => g.Woken)}/{runs}");
            int woke = stays.Count(g => g.Woken);
            c.Check("A3: who stays in her light is seen", woke > 0 && stays.Count(g => g.Seen) >= 0.9 * woke, $"{stays.Count(g => g.Seen)}/{woke}");
            int up = hides.Count(g => g.Woken);
            c.Check("A4: who hides among the bales still makes it", up > 0 && hides.Count(g => g.Woken && g.Succeeded) >= 0.7 * up, $"{hides.Count(g => g.Woken && g.Succeeded)}/{up}");
        });
    }

    // ------------------------------------------------ sleeper_trades

    /// <summary>
    /// The same for every pair of trade and costume (PM, 27 December 2026): how
    /// often a walk up the middle wakes her is only noted (a quiet costume is
    /// meant to be felt); whoever wakes her and stays in the light is seen at
    /// least 9 times in 10, whatever he wears. Games per pair: <c>--runs</c>, 3 by default.
    /// </summary>
    private static async Task SleeperTrades(ScenarioContext c)
    {
        int runs = OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--runs=")) ? Runs() : 3;
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            int woken = 0, seen = 0;
            c.Note("| mestiere / veste | si sveglia | visto se resta in luce |");
            c.Note("|---|---|---|");
            foreach (var (trade, costume) in TradesAndCostumes())
            {
                GameState.Instance.Profile.TradeId = trade.Id;
                GameState.Instance.Profile.CostumeId = costume.Id;
                var walks = await PlayMaid(c, MaidWalkGame, runs);
                var stays = await PlayMaid(c, MaidStaysGame, runs);
                int w = stays.Count(g => g.Woken), s = stays.Count(g => g.Seen);
                (woken, seen) = (woken + w, seen + s);
                c.Note($"| {trade.Id} / {costume.Id} | {walks.Count(g => g.Woken)}/{runs} | {s}/{w} |");
                foreach (MaidGame lost in stays.Where(g => g.Woken && !g.Seen).Take(2)) c.Note($"    non visto, seme {lost.Seed}: {lost.Story}");
                c.Check($"{trade.Id}/{costume.Id}: who stays in her light is seen", s >= 0.9 * w, $"{s}/{w}");
            }
            c.Check("she woke in some games", woken > 0, $"{seen} seen of {woken}");
        }
        finally
        {
            GameState.Instance.Profile.TradeId = before.TradeId;
            GameState.Instance.Profile.CostumeId = before.CostumeId;
        }
    }

    // ------------------------------------------------ sleeper_candle_reach

    /// <summary>
    /// How far her candle gives the default character away (PM, 27 December
    /// 2026): his chest, upright and in line of sight, passes the threshold of the
    /// light up to 1.8–2.2 m from the flame, and beyond 3 m he is in the dark.
    /// <c>--candle=energy,range</c> tries other values. With <c>--negative</c> it
    /// is the candle of the study (1.0, 4 m).
    /// </summary>
    private static async Task SleeperCandleReach(ScenarioContext c)
    {
        await LoadSection(c, "house");
        Sleeper maid = MaidOf(c);
        maid.SetPhysicsProcess(false);
        maid.GlobalPosition = new Vector3(21.5f, 0f, -8.95f);
        maid.Pose.Take(SleeperPose.Standing);
        maid.Pose.CandleLit = true;
        var candle = (OmniLight3D)maid.Pose.Candle;
        if (ScenarioContext.Negative) (candle.LightEnergy, candle.OmniRange) = (1f, 4f);
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--candle="))
            {
                float[] v = arg["--candle=".Length..].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                (candle.LightEnergy, candle.OmniRange) = (v[0], v[1]);
            }

        c.Note($"candle {candle.LightEnergy:0.00}, {candle.OmniRange:0.0} m; flame at {candle.GlobalPosition}");
        foreach (bool creeping in new[] { false, true })
        {
            if (c.Player.SneakToggled != creeping) await c.Tap(InputActions.Sneak);
            float reach = 0f, beyond = 0f;
            var row = new List<string>();
            for (float d = 0.6f; d <= 4.01f; d += 0.1f)
            {
                Put(c, new Vector3(candle.GlobalPosition.X, 0.05f, candle.GlobalPosition.Z - d));
                await c.Wait(1.2);
                float chest = c.Player.PointSalience(1);
                float distance = c.Player.BodyPointWorld(1).DistanceTo(candle.GlobalPosition);
                if (chest >= Rules.PerceptionRules.LitAt) reach = Mathf.Max(reach, distance);
                if (distance > 3f) beyond = Mathf.Max(beyond, chest);
                if (Mathf.RoundToInt(d * 10) % 5 == 0) row.Add($"{distance:0.0} m {chest:0.00}");
            }
            c.Note($"{(creeping ? "crouched" : "upright")}: {string.Join(" · ", row)}");
            if (creeping) c.Check("crouched he is given away from closer", reach < 1.8f, $"{reach:0.00} m");
            else c.Check("upright his chest is lit up to 1.8–2.2 m from the flame", reach is >= 1.8f and <= 2.2f, $"{reach:0.00} m");
            c.Check($"{(creeping ? "crouched" : "upright")}: beyond 3 m he is in the dark", beyond < Rules.PerceptionRules.LitAt, $"{beyond:0.00}");
        }
    }
}

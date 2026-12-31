using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Audio;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>The rats of the abbey channel (M2.16, revision 4 §3): what they notice, how they come, how they are lost, how loud they are.</summary>
public static partial class Scenarios
{
    /// <summary>Goes to a point, creeping, walking or running, whatever it was doing before.</summary>
    private static async Task<bool> GoInCanal(ScenarioContext c, Vector3 to, bool run = false, bool low = false, double limit = 14.0, Func<bool> until = null)
    {
        if (c.Player.SneakToggled != low) await c.Tap(InputActions.Sneak);
        for (double t = 0; t < limit && c.Player.HealthValue > 0f && until?.Invoke() != true; t += ScenarioContext.Step)
        {
            if (ScenarioContext.Flat(c.Player.GlobalPosition, to) < 0.3f) { StopInCanal(); return true; }
            if (run) Input.ActionPress(InputActions.Run); else Input.ActionRelease(InputActions.Run);
            SteerInCanal(to - c.Player.GlobalPosition);
            await c.Frames(1);
        }
        StopInCanal();
        return false;
    }

    /// <summary>
    /// Revision 4 §3. A noise that reaches them: silence at once, all of them, for half a second, then the
    /// shriek and they come. Two corners and two seconds of silence and they have lost him: they nose about where
    /// he was, then go back to their round. In the dark they pass by; in the light they see him. Three upon him slow
    /// him; a bite takes 20; one blow, one rat, and the other draws back. With <c>--negative</c> they are deaf and blind: the checks must fail.
    /// </summary>
    private static async Task CanalRats(ScenarioContext c)
    {
        async Task<(CanalLevel Level, RatNest Pack)> Load()
        {
            CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal, quiet: false);
            foreach (Node thread in level.GetNode("Threads").GetChildren()) ((TripWire)thread).Slack = true;
            level.GetNode<Area3D>("Crash").Monitoring = false;
            var nest = level.GetNode<RatNest>("Rats/NestPack");
            if (ScenarioContext.Negative) foreach (Rat rat in nest.Rats) rat.SetPhysicsProcess(false);
            return (level, nest);
        }

        // Noise, silence, shriek.
        (CanalLevel canal, RatNest pack) = await Load();
        var board = canal.GetNode<SoundBoard>("Audio");
        double still = -1, shriek = -1, clock = 0;
        pack.WentStill += () => still = clock;
        pack.Shrieked += () => shriek = clock;
        PutInCanal(c, new Vector3(-62.4f, CanalFloor, -7f));
        for (; clock < 40 && !(pack.Walked is > 20.5f and < 22f); clock += ScenarioContext.Step) await c.Frames(1);
        int paws = board.Played[RatSounds.PawsKey];
        c.Check("their paws are heard before they are seen", paws > 5, $"{paws}");
        bool silent = true, stood = true;
        Input.ActionPress(InputActions.Run);
        for (double t = 0; t < 6 && shriek < 0; t += ScenarioContext.Step, clock += ScenarioContext.Step)
        {
            SteerInCanal(new Vector3(c.Player.GlobalPosition.X < -63.5f ? 1f : -1f, 0f, 0f));
            int before = board.Played[RatSounds.PawsKey];
            await c.Frames(1);
            if (!pack.Hushed) continue;
            silent &= board.Played[RatSounds.PawsKey] == before && board.Played[RatSounds.ShriekKey] == 0;
            stood &= pack.Rats.All(r => r.Now == Rat.Mood.Listening);
        }
        StopInCanal();
        c.Check("a noise: all still and silent for half a second, then the shriek", still >= 0 && Math.Abs(shriek - still - 0.5) < 0.05 && silent && stood && board.Played[RatSounds.ShriekKey] == 1,
            FormattableString.Invariant($"still {still:0.00}, shriek {shriek:0.00} s"));

        // Three upon him: slower; and what a bite takes.
        int wounds = c.Player.WoundCount;
        float health = c.Player.HealthValue;
        for (double t = 0; t < 8 && c.Player.WoundCount == wounds; t += ScenarioContext.Step) await c.Frames(1);
        c.Check("a bite takes 20", c.Player.WoundCount == wounds + 1 && Mathf.Abs(health - c.Player.HealthValue - 20f * ((IMeleeTarget)c.Player).BiteScale) < 0.6f, FormattableString.Invariant($"{health - c.Player.HealthValue:0.0}"));

        // Lost: two corners and two seconds of silence.
        (canal, pack) = await Load();
        PutInCanal(c, new Vector3(-73f, CanalFloor, -1.4f));
        pack.Gather(new Vector3(-73f, CanalFloor, -11.5f), Vector3.Forward * 0.8f);
        await c.Frames(3);
        pack.Notice();
        await c.Wait(0.6);
        c.Check("they come", pack.Rats.All(r => r.Roused), string.Join(", ", pack.Rats.Select(r => r.Now)));
        // When each of them gives the trail up, from the moment they came; and how far behind they were.
        var gaveUp = new Dictionary<Rat, (double At, int Crumb)>();
        clock = 0;
        bool Watch()
        {
            clock += ScenarioContext.Step;
            foreach (Rat rat in pack.Rats)
                if (rat.Now == Rat.Mood.Searching) gaveUp.TryAdd(rat, (clock, canal.GetNode<MeleeRing>("Fight").Newest));
            return false;
        }
        foreach (Vector3 to in new[] { new Vector3(-73f, CanalFloor, -1f), new Vector3(-67f, CanalFloor, -1f), new Vector3(-67f, CanalFloor, 5f), new Vector3(-61f, CanalFloor, 5f), new Vector3(-61f, CanalFloor, 11f) })
            await GoInCanal(c, to, run: true, until: Watch);
        // Then low, into the blind branch and round its corner.
        foreach (Vector3 to in new[] { new Vector3(-61f, CanalFloor, 17f), new Vector3(-63.4f, CanalFloor, 17f) }) await GoInCanal(c, to, low: true, until: Watch);
        double stopped = clock;
        for (double t = 0; t < 12 && gaveUp.Count < 3; t += ScenarioContext.Step) { await c.Frames(1); Watch(); }
        c.Check("corners away and silent for two seconds: they lose him", gaveUp.Count == 3 && gaveUp.Values.All(g => g.At >= 2.0),
            FormattableString.Invariant($"he was round the corner at {stopped:0.0} s, they gave up at {string.Join(", ", gaveUp.Values.Select(g => g.At.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)))} s"));
        for (double t = 0; t < 40 && !pack.Rats.All(r => r.Now == Rat.Mood.Roaming); t += ScenarioContext.Step) await c.Frames(1);
        c.Check("they nose about and go back to their round, he is whole", pack.Rats.All(r => r.Now == Rat.Mood.Roaming) && c.Player.WoundCount == 0, string.Join(", ", pack.Rats.Select(r => r.Now)));

        // Dark and light, at the corner of the loop.
        foreach ((string name, Vector3 at, bool seen) in new[] { ("still in the dark, three metres from them", new Vector3(-63.6f, CanalFloor, -6.42f), false), ("still in the light", new Vector3(-66.2f, CanalFloor, -7f), true) })
        {
            (canal, pack) = await Load();
            PutInCanal(c, at);
            if (!seen) c.Player.GlobalPosition = at with { Y = CanalFloor + 0.75f };
            bool noticed = false;
            pack.WentStill += () => noticed = true;
            for (double t = 0; t < 28 && !noticed; t += ScenarioContext.Step) await c.Frames(1);
            c.Check($"{name}: {(seen ? "they see him" : "they pass by")}", noticed == seen);
        }

        // Holding on to a ring stops the water, not them.
        (canal, pack) = await Load();
        var ring = canal.GetNode<HoldRing>("Rings/PackWest");
        ring.Enabled = true;
        PutInCanal(c, new Vector3(-73.3f, CanalFloor, -10.2f));
        pack.Gather(new Vector3(-73f, CanalFloor, -7f), Vector3.Back * 0.8f);
        await c.Frames(4);
        RoofBot.Interact(true);
        await c.Frames(4);
        bool held = ring.Held;
        pack.Wake();
        for (double t = 0; t < 6 && c.Player.WoundCount == 0; t += ScenarioContext.Step) { await c.Frames(1); held &= ring.Held; }
        RoofBot.Interact(false);
        c.Check("holding on to a ring he is bitten all the same", held && c.Player.WoundCount > 0, $"held {held}, {c.Player.WoundCount} bites");

        // One blow, one rat. At the staff, two of them in front of him.
        (canal, pack) = await Load();
        c.Player.TakeStaff(canal.GetNode<MeleeRing>("Fight"));
        PutInCanal(c, new Vector3(-67f, CanalFloor, 11f));
        c.Player.Visual.Rotation = Vector3.Zero;
        pack.Rats[0].Put(new Vector3(-67.3f, CanalFloor, 10f));
        pack.Rats[1].Put(new Vector3(-66.7f, CanalFloor, 9.9f));
        pack.Rats[2].Put(new Vector3(-66.2f, CanalFloor, 11.6f));
        await c.Frames(2);
        pack.Wake();
        float share = 1f;
        await Stroke(c, InputActions.Attack);
        bool drew = false;
        for (double t = 0; t < 0.6; t += ScenarioContext.Step)
        {
            await c.Frames(1);
            drew |= pack.Rats.Any(r => r.Now == Rat.Mood.Flinching);
            share = Mathf.Min(share, c.Player.PaceShare);
        }
        c.Check("one blow, one rat; the one beside it draws back", pack.Left == 2 && drew, $"{pack.Left} left, drew back {drew}");
        c.Check("three upon him: a quarter of his pace is gone", Mathf.IsEqualApprox(share, 0.75f), FormattableString.Invariant($"{share:0.00}"));
    }

    /// <summary>Into a blind branch, round its corner to the bottom, and back to the fork.</summary>
    private static Vector3[] BlindAndBack(string fork, string end)
    {
        Vector3 from = CanalNode(fork), to = CanalEnds.First(n => n.Name == end).At, corner = new(to.X, CanalFloor, from.Z);
        return new[] { corner, to, corner, from };
    }

    /// <summary>
    /// R1 and R2, the first look (30 seeds with <c>--runs=30</c>; the bench proper is of delivery 4). He comes when he comes: the
    /// pack is anywhere on its round. Whoever waits in the dark until they have turned the corner and creeps behind them is not noticed (85 %);
    /// whoever walks straight across is (80 %). With <c>--negative</c> the one who waits does not wait: the first check must fail.
    /// </summary>
    private static async Task CanalPack(ScenarioContext c)
    {
        int runs = Runs(), unseen = 0, found = 0;
        var how = new List<string>();
        foreach (bool careful in new[] { true, false })
            for (int run = 0; run < runs; run++)
            {
                int seed = 5200 + run;
                CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal, seed, quiet: false);
                var pack = level.GetNode<RatNest>("Rats/NestPack");
                bool noticed = false;
                pack.WentStill += () => noticed = true;
                var dice = new Random(seed);
                // Where on the round they are when he arrives, and how well he keeps to the middle.
                await c.Wait(dice.NextDouble() * 24);
                float aside = (float)(dice.NextDouble() - 0.5);
                PutInCanal(c, new Vector3(-61f, CanalFloor, -8f));
                if (careful)
                {
                    await GoInCanal(c, new Vector3(-61.6f, CanalFloor, -6.42f), low: true);
                    await GoInCanal(c, new Vector3(-63.6f, CanalFloor, -6.42f), low: true);
                    // They have turned: the last of them is out of sight up the east side.
                    double reflex = 0.3 + dice.NextDouble() * 0.7;
                    for (double t = 0; !ScenarioContext.Negative && t < 40 && !(pack.Walked is > 3.2f and < 6f); t += ScenarioContext.Step) await c.Frames(1);
                    await c.Wait(reflex);
                }
                foreach (Vector3 to in new[] { new Vector3(-67f, CanalFloor, -7f + aside), new Vector3(-73f + aside, CanalFloor, -7f), new Vector3(-73f + aside, CanalFloor, -2.6f) })
                    await GoInCanal(c, to, low: careful, until: () => noticed);
                if (careful && !noticed) unseen++;
                if (!careful && noticed) found++;
                if (noticed == careful) how.Add(FormattableString.Invariant($"{(careful ? "waits" : "walks")} {seed}: ({c.Player.GlobalPosition.X:0.0}; {c.Player.GlobalPosition.Z:0.0}), pack at {pack.Walked:0.0}"));
            }
        c.Check("R1: who waits and creeps behind them is not noticed", unseen >= 0.85 * runs, $"{unseen} of {runs}");
        c.Check("R2: who walks across is found out", found >= 0.8 * runs, $"{found} of {runs}");
        if (how.Count > 0) c.Note(string.Join("; ", how.Take(10)));

        // R3, only written down: the run from the grating to the niche, on the right road, with one blind branch to its bottom and back, with two.
        foreach (int blind in new[] { 0, 1, 2 })
        {
            int hurt = 0, dead = 0, bites = 0;
            for (int run = 0; run < runs; run++)
            {
                CanalLevel level = await LoadCanal(c, CanalLevel.SectionChase, 5200 + run, quiet: false);
                await c.Wait(0.3);
                var road = new List<Vector3> { CanalNode("the old grating"), CanalNode("the first fork") };
                if (blind > 0) road.AddRange(BlindAndBack("the first fork", "the first blind end"));
                road.AddRange(new[] { CanalNode("the second fork"), CanalNode("the third fork") });
                if (blind > 1) road.AddRange(BlindAndBack("the third fork", "the third blind end"));
                road.AddRange(new[] { CanalNode("the fourth fork"), CanalNode("the niche's corner") });
                bool over = false;
                level.GetNode<LevelAttempt>("Attempt").Caught += _ => over = true;
                foreach (Vector3 to in road) await GoInCanal(c, to, run: true, until: () => over);
                int wounds = c.Player.WoundCount;
                bites += wounds;
                if (wounds > 0) hurt++;
                if (over || c.Player.HealthValue <= 0f) dead++;
            }
            c.Note(FormattableString.Invariant($"R3, {blind} blind branches: hurt {hurt} of {runs}, dead {dead}, {(float)bites / runs:0.0} bites each"));
        }
    }
}

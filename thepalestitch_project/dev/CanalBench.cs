using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;

namespace ThePaleStitch.Dev;

/// <summary>
/// The bench of the abbey channel (M2.16, revision 4 §6): R1–R5 and R8, played by a man who errs a little. Coordinates are those
/// of <see cref="CanalNodes"/>. <c>--runs</c>, <c>--trade=</c>, <c>--stories</c>; to try a number without touching the scene,
/// <c>--pack=HearScale:1.5,RunSpeed:4.2</c> and <c>--den=</c> change a <see cref="RatDef"/> for that run, <c>--behind=-6</c> where the pack comes from.
/// </summary>
public static partial class Scenarios
{
    private enum CanalWay4 { Careful, Runs, Guesses }

    private sealed record CanalTry(string Trade, int Seed, bool Through, string End, double Seconds, int Bites, float Health);

    /// <summary>A man in the channel: his seed decides how quick he is, how straight he walks and what he fails to see.</summary>
    private sealed class CanalMan
    {
        public readonly CanalLevel Level;
        public readonly RatNest Pack, Den;
        public double Time;
        public bool Over;
        public string End = "";
        public readonly List<string> Story = new();
        private readonly ScenarioContext _c;
        private readonly Random _hand;
        private readonly MeleeRing _ring;
        private readonly double _reflex;
        private readonly float _error;
        private double _readyAt;

        public CanalMan(ScenarioContext c, CanalLevel level, int seed)
        {
            _c = c;
            Level = level;
            _hand = new Random(seed * 7919 + 13);
            _reflex = 0.25 + _hand.NextDouble() * 0.35;
            _error = (float)(_hand.NextDouble() * 2 - 1);
            Pack = level.GetNode<RatNest>("Rats/NestPack");
            Den = level.GetNode<RatNest>("Rats/NestDen");
            _ring = level.GetNode<MeleeRing>("Fight");
            Tune(Pack, "--pack=");
            Tune(Den, "--den=");
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--most=", StringComparison.Ordinal)) is { } most) _ring.Def.MostAttackers = int.Parse(most[7..], CultureInfo.InvariantCulture);
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--behind=", StringComparison.Ordinal)) is { } z)
                level.GetNode<Node3D>("PackBehind").GlobalPosition = new Vector3(-73f, CanalFloor, float.Parse(z[9..], CultureInfo.InvariantCulture));
            level.GetNode<LevelAttempt>("Attempt").Caught += _ =>
            {
                Over = true;
                if (End.Length == 0) End = level.Drowning ? "drowned" : c.Player.HealthValue <= 0f ? "bitten to death" : "taken";
            };
        }

        public PlayerController Me => _c.Player;
        public float Dice() => (float)_hand.NextDouble();
        public float Error => _error;
        public void Say(string what) => Story.Add(FormattableString.Invariant($"{Time:0.0} {what}"));

        private static void Tune(RatNest nest, string flag)
        {
            string arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(flag, StringComparison.Ordinal));
            if (arg == null) return;
            foreach (string pair in arg[flag.Length..].Split(','))
                nest.Def.Set(pair.Split(':')[0], float.Parse(pair.Split(':')[1], CultureInfo.InvariantCulture));
        }

        public async Task Step()
        {
            await _c.Frames(1);
            Time += ScenarioContext.Step;
        }

        public async Task Wait(double seconds, Func<bool> until = null)
        {
            StopInCanal();
            for (double t = 0; t < seconds && !Over && until?.Invoke() != true; t += ScenarioContext.Step) await Step();
        }

        /// <summary>To a point; with a staff in hand whoever comes near is fought first. False if it is over, or <paramref name="until"/> says so.</summary>
        public async Task<bool> Go(Vector3 to, bool run = false, bool low = false, double limit = 16, Func<bool> until = null)
        {
            if (Over) return false;
            if (Me.SneakToggled != low && !Me.InputLocked) { await _c.Tap(InputActions.Sneak); Time += ScenarioContext.Step; }
            for (double t = 0; t < limit && !Over && until?.Invoke() != true; t += ScenarioContext.Step)
            {
                if (ScenarioContext.Flat(Me.GlobalPosition, to) < 0.35f) { StopInCanal(); return true; }
                if (Me.HasStaff && Near(3.2f) != null) { await Fight(); if (Over) return false; }
                if (run) Input.ActionPress(InputActions.Run); else Input.ActionRelease(InputActions.Run);
                SteerInCanal(to - Me.GlobalPosition);
                await Step();
            }
            StopInCanal();
            return false;
        }

        private Rat Near(float metres) => _ring.Foes.OfType<Rat>().Where(r => r.Standing && r.Now is Rat.Mood.Running or Rat.Mood.Gathering or Rat.Mood.Leaping or Rat.Mood.Pausing or Rat.Mood.Flinching)
            .Where(r => r.Standing && ScenarioContext.Flat(r.Place, Me.GlobalPosition) < metres).MinBy(r => ScenarioContext.Flat(r.Place, Me.GlobalPosition));

        /// <summary>He faces the nearest and strikes when it is in reach; out of the way of a leap if he sees it in time.</summary>
        public async Task Fight()
        {
            Say("fights");
            if (Me.SneakToggled) await _c.Tap(InputActions.Sneak);
            double calm = 0;
            for (double t = 0; t < 25 && !Over && calm < 1.2; t += ScenarioContext.Step)
            {
                Input.ActionRelease(InputActions.Run);
                Rat foe = Near(6f);
                calm = foe == null ? calm + ScenarioContext.Step : 0;
                ReleaseMovement();
                if (foe != null)
                {
                    float far = ScenarioContext.Flat(foe.Place, Me.GlobalPosition);
                    Vector3 to = foe.Place - Me.GlobalPosition;
                    if (Me.Arm.Now == StaffArm.Phase.Ready && Time >= _readyAt)
                    {
                        if (far < 1.7f)
                        {
                            SteerInCanal(to);
                            await Step();
                            await Press(InputActions.Attack);
                            _readyAt = Time + _reflex * 0.5;
                        }
                        else if (far > 2.4f) SteerInCanal(to);
                    }
                }
                await Step();
            }
            StopInCanal();
        }

        private async Task Press(StringName key)
        {
            Input.ActionPress(key);
            await Step();
            Input.ActionRelease(key);
        }

        /// <summary>The staff leaning in the niche.</summary>
        public async Task TakeStaff()
        {
            await Go(new Vector3(-73f, CanalFloor, 10.1f), run: true);
            for (int i = 0; i < 6 && !Me.HasStaff && !Over; i++)
            {
                RoofBot.Interact(true);
                for (int k = 0; k < 14; k++) await Step();
                RoofBot.Interact(false);
                for (int k = 0; k < 6; k++) await Step();
            }
            Say(Me.HasStaff ? "has the staff" : "no staff");
        }

        // ---- the parts of the way

        /// <summary>From the shaft across the loop, behind them. Sometimes he misjudges the moment.</summary>
        public async Task PastThePack(bool waits)
        {
            bool noticed = false;
            Pack.WentStill += () => noticed = true;
            if (waits)
            {
                await Go(CanalNode("the first corner"));
                await Go(new Vector3(-61.4f, CanalFloor, -7.6f));
                await Go(new Vector3(-61.8f, CanalFloor, -6.42f), low: true);
                await Go(new Vector3(-63.6f, CanalFloor, -6.42f), low: true);
                float moment = 3f + 1.4f * Dice() - 1.2f * (Dice() < 0.12f ? 1 : 0);
                await Wait(60, () => noticed || (Pack.Walked > moment && Pack.Walked < moment + 1.5f && Pack.Rats.All(r => !r.Standing || r.Now == Rat.Mood.Roaming)));
                await Wait(_reflex);
            }
            else foreach (string corner in new[] { "the first corner", "the drowned man's corner" }) await Go(CanalNode(corner), run: true);
            foreach (Vector3 to in new[] { new Vector3(-67f, CanalFloor, -7f + 0.35f * _error), new Vector3(-73f, CanalFloor, -7f), new Vector3(-73f, CanalFloor, -2.4f) })
                await Go(to, run: !waits || noticed, low: waits && !noticed);
            if (noticed) Say("the pack is on him");
        }

        /// <summary>From the grating to the niche. <paramref name="blind"/>: how many branches he takes first, at the forks of the seed; −1: at every fork he guesses.</summary>
        public async Task TheRun(int blind)
        {
            string[] forks = { "the first fork", "the second fork", "the third fork", "the fourth fork" };
            string[] ends = { "the first blind end", "the second blind end", "the third blind end", "the fourth blind end" };
            var wrong = new HashSet<int>();
            while (blind > 0 && wrong.Count < blind) wrong.Add(_hand.Next(4));
            if (blind < 0) for (int i = 0; i < 4; i++) if (Dice() < 0.5f) wrong.Add(i);
            await Go(CanalNode("the old grating"), run: true);
            for (int i = 0; i < 4 && !Over; i++)
            {
                await Go(CanalNode(forks[i]), run: true);
                if (!wrong.Contains(i)) continue;
                Say($"into blind branch {i + 1}");
                Vector3 from = CanalNode(forks[i]), to = CanalEnds.First(n => n.Name == ends[i]).At;
                // From the corner he sees the bottom, and turns back.
                Vector3 corner = i < 3 ? new Vector3(to.X, CanalFloor, from.Z) : new Vector3(from.X, CanalFloor, to.Z);
                await Go(corner, run: true);
                // Half of them go on round it before they understand.
                if (Dice() < 0.5f) { await Go(corner.Lerp(to, 0.6f), run: true); await Go(corner, run: true); }
                else await Wait(_reflex);
                await Go(from, run: true);
            }
            await Go(CanalNode("the niche's corner"), run: true);
        }

        /// <summary>From the niche to the dam: low past the threads, round the den or along its wall.</summary>
        public async Task TheDen(bool guesses)
        {
            if (guesses && Dice() < 0.5f)
            {
                await Go(CanalNode("the fifth fork"));
                await Go(new Vector3(-73f, CanalFloor, 22.5f));
                Say("into blind branch 5");
            }
            await Go(CanalNode("the fifth fork"));
            bool sees = Dice() > 0.06f, dry = Dice() < 0.4f;
            await Go(new Vector3(-78.4f, CanalFloor, 17f), low: true);
            if (dry)
            {
                Say("the dry tunnel");
                foreach (Vector3 to in new[] { new Vector3(-79f, CanalFloor, 16.4f), new Vector3(-79f, CanalFloor, 11f), new Vector3(-91f, CanalFloor, 11f), new Vector3(-91f, CanalFloor, 17f) }) await Go(to, low: true);
            }
            else
            {
                Say(sees ? "along the wall" : "along the wall, he does not see the thread");
                await Go(new Vector3(-80.6f, CanalFloor, 17f), low: true);
                await Go(new Vector3(-82f, CanalFloor, 16.6f), low: sees);
                float wall = 14.8f + 0.5f * Dice();
                foreach (Vector3 to in new[] { new Vector3(-83f, CanalFloor, wall), new Vector3(-87f, CanalFloor, wall), new Vector3(-88.6f, CanalFloor, 16.7f), new Vector3(-91f, CanalFloor, 17f) })
                {
                    if (Level.GetNode<FloodWave>("Floods/Den").Running) await ToARing();
                    await Go(to, low: true);
                }
            }
            await Go(new Vector3(-91f, CanalFloor, 21f));
            await TheDam();
        }

        /// <summary>A bell: to the nearest ring, and he holds on until the water is gone.</summary>
        public async Task ToARing()
        {
            HoldRing ring = Level.GetNode("Rings").GetChildren().OfType<HoldRing>().MinBy(r => ScenarioContext.Flat(r.GlobalPosition, Me.GlobalPosition));
            Say($"to the ring {ring.Name}");
            await Go(ring.GlobalPosition with { Y = CanalFloor }, run: true, limit: 4, until: () => Me.Focus == ring);
            RoofBot.Interact(true);
            await Wait(14, () => !Level.GetNode("Floods").GetChildren().OfType<FloodWave>().Any(f => f.Running));
            RoofBot.Interact(false);
            await Wait(0.1);
        }

        public async Task TheDam()
        {
            await Go(CanalNode("the dam"));
            for (int i = 0; i < 4 && !Over && !Level.Escaped; i++)
            {
                RoofBot.Interact(true);
                await Wait(5, () => Level.Escaped || (Me.HasStaff && Near(2f) != null));
                RoofBot.Interact(false);
                if (!Level.Escaped && Near(2f) != null) { await _c.Tap(InputActions.MoveBack); await Fight(); await Go(CanalNode("the dam")); }
            }
            if (Level.Escaped) End = "through";
        }
    }

    private static async Task<CanalTry> TryCanal(ScenarioContext c, string trade, int seed, CanalWay4 way)
    {
        SetRoofTrade(trade);
        CanalLevel level = await LoadCanal(c, CanalLevel.SectionCanal, seed, quiet: false);
        var man = new CanalMan(c, level, seed);
        int bites = 0;
        foreach (Rat rat in man.Pack.Rats.Concat(man.Den.Rats)) rat.Bit += _ => bites++;
        await man.Wait(man.Dice() * 12);
        if (way == CanalWay4.Runs)
        {
            await man.PastThePack(waits: false);
            await man.TheRun(0);
            foreach (string corner in new[] { "the fifth fork", "the mouth of the den", "the den", "beyond the den" }) await man.Go(CanalNode(corner), run: true);
            await man.Go(new Vector3(-91f, CanalFloor, 21f), run: true);
            await man.TheDam();
        }
        else
        {
            await man.PastThePack(waits: true);
            await man.TheRun(way == CanalWay4.Guesses ? -1 : 0);
            await man.TakeStaff();
            await man.TheDen(way == CanalWay4.Guesses);
        }
        RoofBot.Interact(false);
        StopInCanal();
        man.Say(man.End);
        var result = new CanalTry(trade, seed, level.Escaped, man.End.Length == 0 ? "stuck" : man.End, man.Time, bites, level.Escaped ? c.Player.HealthValue : 0f);
        if (OS.GetCmdlineUserArgs().Contains("--stories")) c.Note($"{way} {trade} {seed}: {string.Join("; ", man.Story)}");
        return result;
    }

    // ------------------------------------------------ canal_run

    /// <summary>
    /// R3 and the second half of R8: the run from the grating to the niche, on the right road, with one blind branch and with two, before the pack and
    /// before the watch (the pack drowned). The rats have lost him or he has the staff in hand: that is the end of the run.
    /// With <c>--negative</c> nobody comes: whoever errs is not punished and the checks must fail.
    /// </summary>
    private static async Task CanalRun(ScenarioContext c)
    {
        int runs = Runs();
        foreach (bool watch in OS.GetCmdlineUserArgs().Contains("--rats-only") ? new[] { false } : new[] { false, true })
            foreach (int blind in OS.GetCmdlineUserArgs().Contains("--one-blind") ? new[] { 1 } : new[] { 0, 1, 2 })
            {
                int fine = 0, hurt = 0, lost = 0, bites = 0;
                var ends = new List<string>();
                for (int run = 0; run < runs; run++)
                {
                    CanalLevel level = await LoadCanal(c, CanalLevel.SectionChase, 7300 + run, quiet: false);
                    var man = new CanalMan(c, level, 7300 + run);
                    int wounds = 0;
                    foreach (Rat rat in man.Pack.Rats)
                    {
                        rat.Bit += _ => wounds++;
                        if (watch) rat.Drown();
                        if (ScenarioContext.Negative) rat.SetPhysicsProcess(false);
                    }
                    await man.Wait(0.2 + man.Dice() * 0.4);
                    await man.TheRun(blind);
                    await man.TakeStaff();
                    if (wounds <= 1 && !man.Over) fine++;
                    if (wounds > 0 || man.Over) hurt++;
                    if (man.Over) lost++;
                    bites += wounds;
                    ends.Add(man.End.Length == 0 ? "through" : man.End);
                    if (OS.GetCmdlineUserArgs().Contains("--stories")) c.Note(string.Join("; ", man.Story));
                }
                string told = FormattableString.Invariant($"{fine} with a bite at most, {hurt} hurt, {lost} lost of {runs}, {(float)bites / runs:0.0} bites each; {string.Join(", ", ends.GroupBy(e => e).Select(g => $"{g.Key} {g.Count()}"))}");
                float share = (float)lost / runs;
                if (watch)
                {
                    if (blind == 0) c.Check("R8: before the watch, on the right road, he makes it (75 %)", runs - lost >= 0.75 * runs, told);
                    else c.Note($"before the watch, {blind} blind: {told}");
                }
                else if (blind == 0) c.Check("R3: before the pack, on the right road, one bite at most (85 %)", fine >= 0.85 * runs, told);
                else if (blind == 1) c.Check("R3: one blind branch: hurt 80 %, dead 20 to 50 %", hurt >= 0.8 * runs && share is >= 0.2f and <= 0.5f, told);
                else c.Check("R3: two blind branches: dead 80 %", share >= 0.8f, told);
            }
    }

    // ------------------------------------------------ canal_reference, canal_careless

    /// <summary>R5: the careful way, whole, for every trade (80 %). With <c>--negative</c> he runs all the way: the checks must fail.</summary>
    private static async Task CanalReference(ScenarioContext c)
    {
        try
        {
            foreach (string trade in FlightTrades())
            {
                List<CanalTry> all = await TryAll(c, trade, ScenarioContext.Negative ? CanalWay4.Runs : CanalWay4.Careful, Runs());
                c.Check($"R5, {trade}: through 80 % of the times", all.Count(t => t.Through) >= 0.8 * all.Count, $"{all.Count(t => t.Through)}/{all.Count}");
            }
        }
        finally { await SettleRouter(c); SetRoofTrade("cutpurse"); }
    }

    /// <summary>R5: whoever always runs (10 %) and whoever guesses at the forks (25 %). With <c>--negative</c> he is careful: the checks must fail.</summary>
    private static async Task CanalCareless(ScenarioContext c)
    {
        try
        {
            foreach ((CanalWay4 way, float most) in new[] { (CanalWay4.Runs, 0.1f), (CanalWay4.Guesses, 0.25f) })
            {
                List<CanalTry> all = await TryAll(c, "cutpurse", ScenarioContext.Negative ? CanalWay4.Careful : way, Runs());
                c.Check(FormattableString.Invariant($"R5, {(way == CanalWay4.Runs ? "always running" : "guessing at the forks")}: through {100 * most:0} % at most"), all.Count(t => t.Through) <= most * all.Count, $"{all.Count(t => t.Through)}/{all.Count}");
            }
        }
        finally { await SettleRouter(c); }
    }

    private static async Task<List<CanalTry>> TryAll(ScenarioContext c, string trade, CanalWay4 way, int runs)
    {
        var all = new List<CanalTry>();
        for (int i = 0; i < runs; i++) all.Add(await TryCanal(c, trade, 8100 + i, way));
        c.Note(FormattableString.Invariant($"{way}, {trade}: {all.Count(t => t.Through)}/{runs}, {string.Join(", ", all.GroupBy(t => t.End).Select(g => $"{g.Key} {g.Count()}"))}; {all.Average(t => t.Seconds):0} s, {all.Average(t => t.Bites):0.0} bites, health of who is through {all.Where(t => t.Through).Select(t => t.Health).DefaultIfEmpty().Average():0}"));
        return all;
    }
}

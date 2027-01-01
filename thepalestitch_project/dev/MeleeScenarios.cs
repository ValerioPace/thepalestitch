using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;
using ThePaleStitch.UI;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the fight (M2.20, CR-070), in <see cref="MeleeYard"/>: the staff
/// in hand, then the rats and the swords. Every number is read from the data,
/// so a tuned one does not break them; the bench is in <c>MeleeBench.cs</c>.
/// </summary>
public static partial class Scenarios
{
    public const string MeleeYardScene = "res://dev/scenes/MeleeYard.tscn";

    /// <summary>The trades, the default one first (<c>CharacterCatalog.Trades</c>).</summary>
    private static readonly string[] MeleeTrades = CharacterCatalog.Trades.Select(t => t.Id).ToArray();

    /// <summary>Somebody to strike who does nothing: he counts.</summary>
    private sealed partial class Dummy : Node3D, IMeleeFoe
    {
        public Vector3 Place => GlobalPosition;
        public bool Standing { get; set; } = true;
        public bool IsMan { get; init; }
        public float Needs { get; init; } = 1f;
        public float Taken { get; private set; }
        public int Flinched { get; private set; }
        public void Flinch(Vector3 from) => Flinched++;
        public bool Roused => false;

        public bool OpenTo(Vector3 from) => false;

        public bool Struck(Vector3 from, StaffBlow blow)
        {
            Taken += IsMan ? blow.Plain : 1f;
            Standing = !Rules.MeleeRules.Felled(Taken, Needs);
            return !Standing;
        }
    }

    private static Dummy AddDummy(MeleeYard yard, Vector3 at, bool man = false, float needs = 1000f)
    {
        var dummy = new Dummy { IsMan = man, Needs = needs };
        yard.AddChild(dummy);
        dummy.GlobalPosition = at;
        yard.Ring.Join(dummy);
        return dummy;
    }

    private static async Task<MeleeYard> LoadMeleeYard(ScenarioContext c, string trade, int seed = ScenarioContext.DefaultSeed)
    {
        SetRoofTrade(trade);
        await c.Load(MeleeYardScene, seed);
        await c.Frames(6);
        return (MeleeYard)c.Scene;
    }

    /// <summary>Plays a scenario with the profile of the player put back at the end.</summary>
    private static async Task WithOwnProfile(Func<Task> play)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            await play();
        }
        finally
        {
            ReleaseMovement();
            Input.ActionRelease(InputActions.Attack);
            Input.ActionRelease(InputActions.Jump);
            GameState.Instance.CommitProfile(before);
        }
    }

    /// <summary>A key down for two steps of physics.</summary>
    private static async Task Stroke(ScenarioContext c, StringName action)
    {
        Input.ActionPress(action);
        await c.Frames(2);
        Input.ActionRelease(action);
    }

    /// <summary>
    /// CR-070. Without a staff neither key does anything, in the yard as in the
    /// street; the pickup gives it at a touch, the HUD shows it and tells the keys once.
    /// </summary>
    private static Task StaffNeedsAStaff(ScenarioContext c) => WithOwnProfile(async () =>
    {
        MeleeYard yard = await LoadMeleeYard(c, "cutpurse");
        PlayerController p = c.Player;
        Vector3 start = p.GlobalPosition;
        await Stroke(c, InputActions.Attack);
        await Stroke(c, InputActions.Jump);
        await c.Wait(0.5);
        c.Check("without a staff neither key does anything", !p.HasStaff && p.GlobalPosition.DistanceTo(start) < 0.02f && p.StaminaValue == p.StaminaMax && !c.Hud.StaffVisible);
        c.Check("the staff is in reach", p.Focus == yard.Pickup && p.Focus.PromptKey == "PROMPT_STAFF", p.Focus?.Name ?? "nothing");
        await c.Tap(InputActions.Interact);
        c.Check("taken at a touch, with the legs free", p.HasStaff && !p.InputLocked && yard.Pickup.IsTaken);
        c.Check("the HUD shows it and tells the keys", c.Hud.StaffVisible && c.Hud.VisibleHintKey == "HINT_STAFF", c.Hud.VisibleHintKey);
        string hint = Hud.FillKeys(TranslationServer.Translate("HINT_STAFF"));
        c.Check("the hint names the button and the key", !hint.Contains('{') && !hint.Contains('?') && !hint.Contains("KEY_"), hint);

        c.Player.DropStaff();
        c.Hud.Notify("", 0f);
        c.Player.TakeStaff(yard.Ring);
        await c.Frames(2);
        c.Check("the second time no hint", c.Hud.StaffVisible && c.Hud.VisibleHintKey != "HINT_STAFF", c.Hud.VisibleHintKey);

        await c.Load(Frontend.Routes.Prologue);
        await c.Wait(0.3);
        p = c.Player;
        start = p.GlobalPosition;
        await Stroke(c, InputActions.Attack);
        await Stroke(c, InputActions.Jump);
        await c.Wait(0.5);
        c.Check("in the street the keys still do nothing", !p.HasStaff && p.GlobalPosition.DistanceTo(start) < 0.02f && p.StaminaValue == p.StaminaMax);
    });

    /// <summary>
    /// CR-070, ORDINE M2.20 §2. The swing: when it lands, how far and how wide,
    /// the help of the aim, what it costs, what is heard, and that a wall stops it.
    /// </summary>
    private static Task StaffStrikes(ScenarioContext c) => WithOwnProfile(async () =>
    {
        MeleeYard yard = await LoadMeleeYard(c, "roofrat");
        PlayerController p = c.Player;
        StaffDef def = p.Staff;
        yard.Put(MeleeYard.Court);   // he looks north, -Z
        p.TakeStaff(yard.Ring);
        await c.Frames(3);
        Vector3 at = p.GlobalPosition;
        Vector3 Polar(float degrees, float metres) => at + new Vector3(Mathf.Sin(Mathf.DegToRad(degrees)), 0f, -Mathf.Cos(Mathf.DegToRad(degrees))) * metres;
        var near = AddDummy(yard, Polar(0f, def.Reach - 0.1f));
        var far = AddDummy(yard, Polar(5f, def.Reach + 0.1f));
        var side = AddDummy(yard, Polar(def.ArcDegrees / 2f - 5f, def.Reach - 0.1f));
        var wide = AddDummy(yard, Polar(def.ArcDegrees / 2f + 8f, def.Reach - 0.1f));
        var behind = AddDummy(yard, Polar(180f, 0.8f));

        var noises = new List<float>();
        void Heard(NoiseEvent n) { if (n.Kind == NoiseKind.Impact) noises.Add(n.Radius); }
        NoiseBus.Emitted += Heard;
        try
        {
            float breath = p.StaminaValue;
            Input.ActionPress(InputActions.Attack);
            int steps = 0, landed = -1, free = -1;
            while (steps < 120 && free < 0)
            {
                await c.Frames(1);
                steps++;
                if (landed < 0 && near.Taken > 0f) landed = steps;
                if (landed >= 0 && p.Arm.Now == StaffArm.Phase.Ready) free = steps;
            }
            Input.ActionRelease(InputActions.Attack);
            float rate = Engine.PhysicsTicksPerSecond;
            c.Check("the blow lands when it should", Mathf.Abs(landed / rate - def.StrikeSeconds) <= 2.1f / rate, $"{landed / rate:0.000} s, wanted {def.StrikeSeconds:0.00}");
            c.Check("then he is open for a while", Mathf.Abs((free - landed) / rate - def.RecoverSeconds) <= 2.1f / rate, $"{(free - landed) / rate:0.000} s, wanted {def.RecoverSeconds:0.00}");
            c.Check("of two rats in the sweep it takes the nearest, the other draws back", near.Taken + side.Taken == 1f && near.Flinched + side.Flinched == 1, $"{near.Taken}, {side.Taken}");
            c.Check("it misses who is too far, too wide, or behind", far.Taken == 0f && wide.Taken == 0f && behind.Taken == 0f, $"far {far.Taken}, wide {wide.Taken}, behind {behind.Taken}");
            c.Check("it costs breath, and none comes back meanwhile", Mathf.Abs(breath - def.StrikeCost - p.StaminaValue) < 0.5f, $"{breath:0.0} -> {p.StaminaValue:0.0}");
            c.Check("a blow that lands is heard", noises.Count == 1 && Mathf.IsEqualApprox(noises[0], def.HitNoise), string.Join(", ", noises));

            // Nobody in reach: the air is quieter.
            foreach (Dummy d in new[] { near, side }) d.Standing = false;
            noises.Clear();
            await Stroke(c, InputActions.Attack);
            await c.Wait(def.StrikeSeconds + def.RecoverSeconds + 0.1);
            c.Check("a swing in the air is heard less", noises.Count == 1 && Mathf.IsEqualApprox(noises[0], def.SwingNoise), string.Join(", ", noises));

            // The help: the foe at the edge of the sweep is out of it, but within the help of the aim.
            far.Standing = wide.Standing = behind.Standing = false;
            yard.Put(MeleeYard.Court);
            var helped = AddDummy(yard, Polar(-(def.AimHelpDegrees - 3f), def.Reach - 0.1f));
            var beyond = AddDummy(yard, Polar(-(def.AimHelpDegrees + def.ArcDegrees / 2f - 8f), def.Reach - 0.1f));
            await Stroke(c, InputActions.Attack);
            await c.Wait(def.StrikeSeconds + def.RecoverSeconds + 0.1);
            c.Check("the swing turns to the nearest foe the body nearly looks at", helped.Taken + beyond.Taken == 1f && helped.Flinched + beyond.Flinched == 1, $"{helped.Taken}, {beyond.Taken}");
            float turned = Mathf.RadToDeg(p.Visual.Rotation.Y);
            c.Check("and the body turns with it", Mathf.Abs(turned - (def.AimHelpDegrees - 3f)) < 3f, $"{turned:0.0} degrees");
            helped.Standing = beyond.Standing = false;

            // A wall in between: the corridor from outside.
            yard.Put(new Vector3(-8f, 0.05f, 0.95f), 180f);
            var walled = AddDummy(yard, new Vector3(-8f, 0.05f, 2.1f));
            await c.Frames(3);
            await Stroke(c, InputActions.Attack);
            await c.Wait(def.StrikeSeconds + 0.1);
            c.Check("not through a wall", walled.Taken == 0f && p.GlobalPosition.DistanceTo(walled.Place) < def.Reach, $"{p.GlobalPosition.DistanceTo(walled.Place):0.00} m away");
        }
        finally
        {
            NoiseBus.Emitted -= Heard;
        }
    });

    /// <summary>
    /// CR-070, ORDINE M2.20 §2. The step: how far, how fast, which way, what it
    /// costs; not while he swings, not out of breath, not where Space jumps. Out of breath the swing is slow.
    /// </summary>
    private static Task StaffSteps(ScenarioContext c) => WithOwnProfile(async () =>
    {
        MeleeYard yard = await LoadMeleeYard(c, "garrotter");
        PlayerController p = c.Player;
        StaffDef def = p.Staff;
        p.TakeStaff(yard.Ring);

        async Task<Vector3> Step(Vector3 keys)
        {
            yard.Put(MeleeYard.Court);
            await c.Frames(3);
            Vector3 from = p.GlobalPosition;
            if (keys != Vector3.Zero) PressTowards(keys);
            Input.ActionPress(InputActions.Jump);
            await c.Frames(1 + Mathf.RoundToInt(def.StepSeconds * Engine.PhysicsTicksPerSecond));
            Input.ActionRelease(InputActions.Jump);
            ReleaseMovement();
            Vector3 way = p.GlobalPosition - from;
            await c.Wait(0.6);
            return way;
        }

        float breath = p.StaminaValue;
        Vector3 back = await Step(Vector3.Zero);
        c.Check("with no key he steps back from where he looks", back.Z > 0f && Mathf.Abs(back.X) < 0.05f && Mathf.Abs(back.Length() - def.StepMetres) < 0.15f, $"{back.X:0.00}; {back.Z:0.00}");
        c.Check("then he stands: none of the speed is left", p.GroundSpeed < 0.05f && p.GlobalPosition.Z - MeleeYard.Court.Z < def.StepMetres + 0.15f, $"{p.GlobalPosition.Z - MeleeYard.Court.Z:0.00} m in all");
        c.Check("he keeps looking where he looked", Mathf.Abs(p.Visual.Rotation.Y) < 0.05f);
        Vector3 aside = await Step(Vector3.Right);
        c.Check("with a key he goes that way", aside.X > def.StepMetres - 0.15f && Mathf.Abs(aside.Z) < 0.1f, $"{aside.X:0.00}; {aside.Z:0.00}");

        yard.Put(MeleeYard.Court);
        await c.Wait(2.0);
        breath = p.StaminaValue;
        Input.ActionPress(InputActions.Jump);
        await c.Frames(3);
        Input.ActionRelease(InputActions.Jump);
        c.Check("it costs breath", Mathf.Abs(breath - p.StaminaValue - def.StepCost) < 0.01f, $"{breath - p.StaminaValue:0.0}");
        await c.Wait(0.5);

        int steps = p.Arm.Steps;
        await Stroke(c, InputActions.Attack);
        await c.Frames(4);
        await Stroke(c, InputActions.Jump);
        await c.Frames(4);
        c.Check("no step out of a swing", p.Arm.Swinging && p.Arm.Steps == steps);
        await c.Wait(1.0);

        // Out of breath: swings until there is none.
        for (int i = 0; i < 30 && !p.Exhausted; i++)
        {
            await Stroke(c, InputActions.Attack);
            while (p.Arm.Now != StaffArm.Phase.Ready) await c.Frames(1);
        }
        c.Check("swinging without a pause leaves him out of breath", p.Exhausted, $"after {p.Arm.Swings} swings");
        steps = p.Arm.Steps;
        await Stroke(c, InputActions.Jump);
        await c.Frames(3);
        c.Check("out of breath there is no step", p.Arm.Steps == steps);
        int swings = p.Arm.Swings, waited = 0;
        Input.ActionPress(InputActions.Attack);
        while (!p.Arm.Blew && waited < 120) { await c.Frames(1); waited++; }
        Input.ActionRelease(InputActions.Attack);
        c.Check("and the swing is half as slow again", p.Arm.Swings == swings + 1 && Mathf.Abs(waited / 60f - def.StrikeSeconds * def.WindedScale) <= 2.6f / 60f, $"{waited / 60f:0.000} s");

        // Where Space jumps it does not step.
        yard = await LoadMeleeYard(c, "garrotter");
        p = c.Player;
        p.TakeStaff(yard.Ring);
        p.JumpEnabled = true;
        await c.Frames(3);
        await Stroke(c, InputActions.Jump);
        await c.Frames(3);
        c.Check("where Space jumps it does not step", p.JumpCount == 1 && p.Arm.Steps == 0);
    });

    /// <summary>
    /// CR-070, D-59. The staff breaks on the blow that fells the second man, and
    /// the level hears it; and what each trade changes of the staff.
    /// </summary>
    private static Task StaffBreaksAndTrades(ScenarioContext c) => WithOwnProfile(async () =>
    {
        foreach (string trade in MeleeTrades)
        {
            MeleeYard yard = await LoadMeleeYard(c, trade);
            PlayerController p = c.Player;
            StaffDef def = p.Staff;
            yard.Put(MeleeYard.Court);
            p.TakeStaff(yard.Ring);
            await c.Frames(3);
            float breath = p.StaminaValue;
            Input.ActionPress(InputActions.Jump);
            await c.Frames(3);
            Input.ActionRelease(InputActions.Jump);
            float step = breath - p.StaminaValue;
            await c.Wait(1.0);
            yard.Put(MeleeYard.Court);
            await c.Frames(3);

            var blows = new List<int>();
            int open = 0;
            for (int man = 0; man < 2; man++)
            {
                Dummy dummy = AddDummy(yard, p.GlobalPosition + Vector3.Forward * 1.2f, man: true, needs: 3f);
                int count = 0;
                while (dummy.Standing && count < 9)
                {
                    await Stroke(c, InputActions.Attack);
                    count++;
                    open = 0;
                    while (p.Arm is { Now: not StaffArm.Phase.Ready })
                    {
                        if (p.Arm.Now == StaffArm.Phase.Recovering) open++;
                        await c.Frames(1);
                    }
                    if (man == 0 && !dummy.Standing) c.Check($"{trade}: after the first man he still has it", p.HasStaff && yard.StaffsBroken == 0);
                    if (count == 1) await c.Wait(0.8);
                }
                blows.Add(count);
            }
            const int wanted = 3;   // plain blows: the well placed ones are in swords_behave
            c.Check($"{trade}: {wanted} blows a man", blows.All(b => b == wanted), string.Join(", ", blows));
            c.Check($"{trade}: it breaks on the last blow at the second, and the level hears it once", !p.HasStaff && yard.StaffsBroken == 1 && !c.Hud.StaffVisible, $"{yard.StaffsBroken}");
            float cost = trade == "roofrat" ? def.StepCost / 2f : def.StepCost;
            c.Check($"{trade}: a step costs {cost:0}", Mathf.Abs(step - cost) < 0.01f, $"{step:0.0}");
            await Stroke(c, InputActions.Attack);
            await c.Frames(3);
            c.Check($"{trade}: without it he strikes no more", !p.HasStaff && p.Arm == null);

            p.TakeStaff(yard.Ring);
            await Stroke(c, InputActions.Attack);
            while (p.Arm.Now != StaffArm.Phase.Recovering) await c.Frames(1);
            open = 0;
            while (p.Arm.Now == StaffArm.Phase.Recovering) { await c.Frames(1); open++; }
            float after = def.RecoverSeconds * p.Traits.StaffRecoverScale[trade].AsSingle();
            c.Check($"{trade}: open for {after:0.00} s after a blow", Mathf.Abs(open / 60f - after) <= 1.6f / 60f, $"{open / 60f:0.000} s");
        }
    });

    /// <summary>
    /// CR-070, ORDINE M2.20 §2–§3. How the rats behave: asleep until he is near,
    /// two at most at a time, every bite announced, out of the way = not bitten,
    /// round the corner after him, home past the leash, out with one blow, nothing allocated.
    /// </summary>
    private static Task RatsBehave(ScenarioContext c) => WithOwnProfile(async () =>
    {
        MeleeYard yard = await LoadMeleeYard(c, "cutpurse");
        PlayerController p = c.Player;
        yard.Put(new Vector3(-20f, 0.05f, 0f), -90f);
        RatNest nest = yard.AddNest(new Vector3(-10f, 0f, 0f), 5);
        await c.Wait(1.0);
        c.Check("far from the nest they sleep", nest.Rats.All(r => r.Now == Rat.Mood.Asleep));
        RatDef def = nest.Def;

        // He stands: every bite is announced by its whole warning, and two attack at most.
        yard.Put(new Vector3(-13f, 0.05f, 0f), -90f);
        var warned = new Dictionary<Rat, float>();
        var since = new Dictionary<Rat, float>();
        int bites = 0, sudden = 0, most = 0;
        void OnBite(Rat rat)
        {
            bites++;
            if (!warned.TryGetValue(rat, out float w) || w < def.WarnSeconds - 0.03f) sudden++;
        }
        foreach (Rat rat in nest.Rats) rat.Bit += OnBite;
        for (int i = 0; i < 1200 && p.Alive; i++)
        {
            await c.Frames(1);
            int attacking = 0;
            foreach (Rat rat in nest.Rats)
            {
                if (rat.Warns) since[rat] = since.GetValueOrDefault(rat) + (float)ScenarioContext.Step;
                else if (rat.Now == Rat.Mood.Leaping) { if (since.Remove(rat, out float s)) warned[rat] = s; }
                else since.Remove(rat);
                if (rat.Now is Rat.Mood.Gathering or Rat.Mood.Leaping) attacking++;
            }
            most = Math.Max(most, attacking);
        }
        c.Check("who stands among them dies", !p.Alive && bites > 0, $"{bites} bites");
        c.Check("every bite was announced by the whole warning", sudden == 0, $"{sudden} of {bites} were not");
        c.Check("two attack at most", most == yard.Ring.Def.MostAttackers && yard.Ring.MostSeenAttacking == 2, $"{most}");
        await c.Wait(8.0);
        c.Check("with nobody alive they go home and sleep", nest.Rats.All(r => r.Now == Rat.Mood.Asleep), string.Join(", ", nest.Rats.Select(r => r.Now)));

        // One rat: he steps aside in the warning, it misses; then one blow puts it out.
        yard = await LoadMeleeYard(c, "cutpurse");
        p = c.Player;
        yard.Put(MeleeYard.Court);
        p.TakeStaff(yard.Ring);
        nest = yard.AddNest(MeleeYard.Court + new Vector3(0f, 0f, -4f), 1);
        await c.Frames(3);
        nest.Wake();
        Rat one = nest.Rats[0];
        while (!one.Warns) await c.Frames(1);
        PressTowards(Vector3.Right);
        await c.Frames(6);
        await Stroke(c, InputActions.Jump);
        while (one.Now != Rat.Mood.Pausing) await c.Frames(1);
        ReleaseMovement();
        c.Check("who moves aside in the warning is not bitten", p.WoundCount == 0);
        yard.Put(one.Place + new Vector3(0f, 0.05f, 1.2f));
        await Stroke(c, InputActions.Attack);
        await c.Wait(p.Staff.StrikeSeconds + 0.1);
        c.Check("one blow puts a rat out", !one.Standing && nest.Left == 0 && p.HasStaff, one.Now.ToString());
        await c.Wait(1.0);
        c.Check("and it never comes back", one.Now == Rat.Mood.Out && !one.IsPhysicsProcessing());

        // Round the corner: he runs from the corridor into the court, they come after him out of his sight.
        yard = await LoadMeleeYard(c, "roofrat");
        p = c.Player;
        yard.Put(new Vector3(-9f, 0.05f, 0f), -90f);
        nest = yard.AddNest(new Vector3(-12f, 0f, 0f), 5);
        await c.Frames(3);
        nest.Wake();
        Input.ActionPress(InputActions.Run);
        var unseen = new int[nest.Rats.Length];   // steps each of them chased without seeing him
        void CountUnseen()
        {
            for (int k = 0; k < unseen.Length; k++)
                if (nest.Rats[k] is { Now: Rat.Mood.Running, Sees: false }) unseen[k]++;
        }
        foreach (Vector3 to in new[] { new Vector3(-4f, 0f, 0.3f), new Vector3(-4.4f, 0f, 9.5f), new Vector3(-9f, 0f, 11f) })
            for (int i = 0; i < 300 && ScenarioContext.Flat(p.GlobalPosition, to) > 0.5f; i++)
            {
                PressTowards(to - p.GlobalPosition);
                await c.Frames(1);
                CountUnseen();
            }
        ReleaseMovement();
        Input.ActionRelease(InputActions.Run);
        float farthest = 0f;
        for (int i = 0; i < 420; i++)
        {
            await c.Frames(1);
            CountUnseen();
            farthest = Mathf.Max(farthest, nest.Rats.Max(r => ScenarioContext.Flat(r.Place, nest.GlobalPosition)));
        }
        int inCourt = nest.Rats.Count(r => r.Place.Z > 8f);
        c.Check("out of sight round two corners they still come", unseen.Min() >= 30 && inCourt == 5, $"{inCourt} of 5 in the court; each lost sight of him for {unseen.Min() / 60f:0.0} s at least");
        c.Check("never past the leash", farthest <= def.LeashMetres + 0.6f, $"{farthest:0.0} m from the nest");

        // Past the leash they turn back, and find the way home.
        yard.Put(new Vector3(2.5f, 0.05f, 22.5f));
        for (int i = 0; i < 1500 && !nest.Rats.All(r => r.Now == Rat.Mood.Asleep); i++) await c.Frames(1);
        c.Check("past the leash they give up and go home, all of them", nest.Rats.All(r => r.Now == Rat.Mood.Asleep && ScenarioContext.Flat(r.Place, nest.GlobalPosition) < 1.2f),
            string.Join(", ", nest.Rats.Select(r => $"{r.Now} {ScenarioContext.Flat(r.Place, nest.GlobalPosition):0.0}")));

        // A kerb of 0.2 m does not stop them, a drop does.
        yard = await LoadMeleeYard(c, "cutpurse");
        p = c.Player;
        AddBlock(yard, new Vector3(-4f, 0.1f, 16f), new Vector3(6f, 0.2f, 3f));
        yard.Put(new Vector3(-4f, 0.25f, 16f));
        nest = yard.AddNest(new Vector3(-4f, 0f, 21f), 3);
        await c.Frames(3);
        nest.Wake();
        await c.Wait(4.0);
        c.Check("a kerb does not stop them", p.WoundCount > 0 && nest.Rats.Any(r => r.Place.Y > 0.15f), $"{p.WoundCount} bites, highest {nest.Rats.Max(r => r.Place.Y):0.00} m");

        // The step of physics allocates nothing.
        long before = 0, bytes = 0;
        var meter = new Rat[nest.Rats.Length];
        nest.Rats.CopyTo(meter, 0);
        foreach (Rat rat in meter) rat.SetPhysicsProcess(false);
        for (int i = 0; i < 240; i++)
        {
            await c.Frames(1);
            int wounds = p.WoundCount;
            before = GC.GetAllocatedBytesForCurrentThread();
            foreach (Rat rat in meter) rat._PhysicsProcess(ScenarioContext.Step);
            // A bite tears the seam of the HUD, and that makes a tween: not the rats' own.
            if (i >= 60 && p.WoundCount == wounds) bytes += GC.GetAllocatedBytesForCurrentThread() - before;
        }
        c.Check("their step allocates nothing", bytes == 0, $"{bytes} bytes in 180 steps");
    });

    /// <summary>A block of the world, made for a scenario.</summary>
    private static void AddBlock(MeleeYard yard, Vector3 at, Vector3 size)
    {
        var body = new StaticBody3D { Position = at };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        yard.AddChild(body);
    }

    /// <summary>G8: the same seed plays the same fight, step by step.</summary>
    private static Task MeleeIsDeterministic(ScenarioContext c) => WithOwnProfile(async () =>
    {
        async Task<(long Print, int Steps)> Play(int seed)
        {
            Bout bout = await FightRats(c, "garrotter", seed, attentive: false);
            long h = 17;
            foreach (IMeleeFoe foe in ((MeleeYard)c.Scene).Ring.Foes)
                h = h * 31 + BitConverter.SingleToInt32Bits(foe.Place.X) * 7L + BitConverter.SingleToInt32Bits(foe.Place.Z);
            return (h * 31 + BitConverter.SingleToInt32Bits(c.Player.GlobalPosition.X) + bout.Wounds, (int)Math.Round(bout.Seconds * 60));
        }
        (long Print, int Steps) a = await Play(ScenarioContext.DefaultSeed), other = await Play(ScenarioContext.DefaultSeed + 1), b = await Play(ScenarioContext.DefaultSeed);
        c.Check("the same seed plays the same fight", a == b, $"{a} / {b}");
        c.Check("another seed plays another", a != other, $"{other}");
    });

    /// <summary>
    /// CR-070, ORDINE M2.20 §2. How a man with a sword behaves: his warnings,
    /// one blow in three charged, what a blow of the staff interrupts and what it
    /// does not, how he goes down and how he gets over it, and that he waits when told.
    /// </summary>
    private static Task SwordsBehave(ScenarioContext c) => WithOwnProfile(async () =>
    {
        MeleeYard yard = await LoadMeleeYard(c, "cutpurse");
        PlayerController p = c.Player;
        SwordsmanDef def;

        // The rhythm: the target stands out of the cut (never wounded), the man strikes again and again.
        var sham = new Sham { Place = MeleeYard.Court with { Y = 0f } };
        yard.Ring.Target = sham;
        yard.Put(MeleeYard.CorridorWest);
        Swordsman man = yard.AddMan(sham.Place + new Vector3(0f, 0f, -4f));
        await c.Frames(3);
        def = man.Def;
        var warnings = new List<(bool Charged, float Seconds, bool Cut, bool Shone)>();
        float raised = 0f;
        bool charging = false, shone = false;
        man.BladeFell += (_, cut) => warnings.Add((charging, raised, cut, shone));
        man.Wake();
        for (int i = 0; i < 6000 && warnings.Count < 30; i++)
        {
            await c.Frames(1);
            if (man.Now != Swordsman.Mood.Raising) { raised = 0f; continue; }
            raised += (float)ScenarioContext.Step;
            charging = man.Charging;
            shone = man.Shines;
        }
        int every = def.ChargedEvery;
        bool groups = warnings.Count == 30 && Enumerable.Range(0, 30 / every).All(g => warnings.Skip(g * every).Take(every).Count(w => w.Charged) == 1);
        c.Check("one blow in three is charged, in every three", groups, string.Concat(warnings.Select(w => w.Charged ? "C" : "q")));
        c.Check("not always the same of the three", warnings.Select((w, i) => (w.Charged, i % every)).Where(w => w.Charged).Select(w => w.Item2).Distinct().Count() > 1);
        c.Check("each blow has its whole warning", warnings.All(w => Mathf.Abs(w.Seconds - (w.Charged ? def.ChargedWarn : def.QuickWarn)) <= 2.1f / 60f),
            $"quick {warnings.Where(w => !w.Charged).Min(w => w.Seconds):0.00} s, charged {warnings.Where(w => w.Charged).Min(w => w.Seconds):0.00} s");
        c.Check("only the charged one shines", warnings.All(w => w.Shone == w.Charged));
        c.Check("who stands still is cut every time, for the right damage", warnings.All(w => w.Cut) && Mathf.IsEqualApprox(sham.Lost, 20 * def.QuickDamage + 10 * def.ChargedDamage), $"{sham.Lost:0}");

        // What a blow interrupts.
        async Task Until(bool charged)
        {
            for (int i = 0; i < 1200 && !(man.Now == Swordsman.Mood.Raising && man.Charging == charged); i++) await c.Frames(1);
            await c.Frames(6);
        }
        await Until(charged: false);
        int fell = man.BlowsStruck;
        man.Struck(sham.Place, new StaffBlow(1f, 1f));
        c.Check("struck, he loses the quick blow", man.Now == Swordsman.Mood.Flinching && man.Taken == 1f);
        await c.Frames(4);
        c.Check("and it never falls", man.BlowsStruck == fell);
        await c.Wait(def.ShakeSeconds);
        c.Check("left alone he gets over it", man.Taken == 0f, $"{man.Taken}");
        await Until(charged: true);
        man.Struck(sham.Place, new StaffBlow(1f, 1f));
        c.Check("struck, he does not lose the charged one", man.Now == Swordsman.Mood.Raising && man.Charging);
        fell = man.ChargedStruck;
        await c.Wait(def.ChargedWarn);
        c.Check("and it falls", man.ChargedStruck == fell + 1);
        int felled = 0;
        yard.Ring.Fell += _ => felled++;
        man.Struck(sham.Place, new StaffBlow(1f, 1f));
        bool still = man.Standing;
        man.Struck(sham.Place, new StaffBlow(1f, 1f));
        await c.Wait(1.0);
        c.Check("the third blow puts him down, and the level hears it once", still && !man.Standing && felled == 1 && man.CollisionLayer == 0 && !man.Shines);

        // D-63: two well placed blows of the garrotter, three plain ones; three of any other, however placed.
        foreach (string trade in MeleeTrades)
        {
            var blow = new StaffBlow(p.Traits.ManBlowWeight[trade].AsSingle(), p.Traits.OpenBlowWeight[trade].AsSingle());
            async Task<int> Blows(Func<Swordsman, Vector3> from, bool afterMiss)
            {
                yard = await LoadMeleeYard(c, trade);
                yard.Put(MeleeYard.CorridorWest);
                var aside = new Dodger { Place = MeleeYard.Court with { Y = 0f } };
                yard.Ring.Target = aside;
                Swordsman one = yard.AddMan(aside.Place + new Vector3(0f, 0f, -4f));
                await c.Frames(3);
                one.Wake();
                int count = 0;
                while (one.Standing && count < 9)
                {
                    // Coming at him, or open after a blow that found nobody.
                    aside.Man = afterMiss ? one : null;
                    for (int i = 0; i < 1200 && one.Now != (afterMiss ? Swordsman.Mood.Open : Swordsman.Mood.Raising); i++) await c.Frames(1);
                    if (!afterMiss) await c.Frames(12);   // his body has turned to his man
                    one.Struck(from(one), blow);
                    count++;
                }
                return count;
            }
            Vector3 Front(Swordsman m) => m.Place - m.GlobalBasis.Z;
            Vector3 Back(Swordsman m) => m.Place + m.GlobalBasis.Z;
            int front = await Blows(Front, false), missed = await Blows(Front, true), behind = await Blows(Back, false);
            int good = trade == "garrotter" ? 2 : 3;
            c.Check($"{trade}: three blows in his face, {good} once he has missed, {good} from behind", front == 3 && missed == good && behind == good, $"{front}, {missed}, {behind}");
        }

        // D-63: the moment that counts is also when the swing begins, though he has raised the sword again when it lands.
        yard = await LoadMeleeYard(c, "garrotter");
        yard.Ring.Target = new Sham { Place = MeleeYard.Court with { Y = 0f } };
        yard.Put(MeleeYard.CorridorWest);
        man = yard.AddMan(MeleeYard.Court with { Y = 0f } + new Vector3(0f, 0f, -4f));
        await c.Frames(3);
        man.Wake();
        await Until(charged: false);
        man.Struck(man.Place - man.GlobalBasis.Z, new StaffBlow(1f, 1.5f, Chosen: true));
        c.Check("a swing begun while he was open is well placed", man.Taken == 1.5f && man.WellPlaced == 1, $"{man.Taken}");

        // Waiting: nothing moves him but a blow or a call.
        yard = await LoadMeleeYard(c, "cutpurse");
        p = c.Player;
        yard.Put(MeleeYard.Court);
        man = yard.AddMan(MeleeYard.Court with { Y = 0f } + new Vector3(0f, 0f, -1.4f));
        man.Waiting = true;
        p.TakeStaff(yard.Ring);
        bool provoked = false;
        man.Provoked += _ => provoked = true;
        Vector3 at = man.Place;
        await c.Wait(3.0);
        c.Check("told to wait he does not move, not even beside his man", man.Now == Swordsman.Mood.Idle && man.Place.DistanceTo(at) < 0.05f && p.WoundCount == 0);
        await Stroke(c, InputActions.Attack);
        await c.Wait(0.5);
        c.Check("struck, he fights", provoked && !man.Waiting && man.Now != Swordsman.Mood.Idle, man.Now.ToString());
        man.StandOff();
        await c.Wait(2.5);
        c.Check("called off, he stands again", man.Now == Swordsman.Mood.Idle, man.Now.ToString());
    });

    /// <summary>A target that is out of the cut as soon as <see cref="Man"/> raises his sword.</summary>
    private sealed class Dodger : IMeleeTarget
    {
        public bool Armed => false;
        public Vector3 Place { get; init; }
        public Swordsman Man { get; set; }
        public Vector3 Feet => Man is { Now: Swordsman.Mood.Raising } ? Place + Man.BlowWay.Rotated(Vector3.Up, Mathf.Pi / 2f) * 1.5f : Place;
        public Vector3 Motion => Vector3.Zero;
        public bool Alive => true;
        public float BiteScale => 1f;
        public void Wound(float damage, float staggerSeconds) { }
    }

    /// <summary>A target that stands still and only counts what it loses.</summary>
    private sealed class Sham : IMeleeTarget
    {
        public bool Armed => false;
        public Vector3 Place { get; init; }
        public Vector3 Feet => Place;
        public Vector3 Motion => Vector3.Zero;
        public bool Alive => true;
        public float BiteScale => 1f;
        public float Lost { get; private set; }
        public void Wound(float damage, float staggerSeconds) => Lost += damage;
    }

    /// <summary>
    /// A6. Both blows are avoided by who springs aside 0.3 s after the warning
    /// begins, from anywhere the man may strike; who stands still is always cut.
    /// </summary>
    private static Task SwordsCanBeDodged(ScenarioContext c) => WithOwnProfile(async () =>
    {
        int runs = MeleeRuns(20);
        foreach (bool charged in new[] { false, true })
        {
            int avoided = 0, cut = 0, sides = 0;
            for (int i = 0; i < runs; i++)
                foreach (bool dodges in new[] { true, false })
                {
                    MeleeYard yard = await LoadMeleeYard(c, "cutpurse", ScenarioContext.DefaultSeed + i);
                    var random = new Random(i);
                    yard.Put(MeleeYard.Court, random.NextSingle() * 360f);
                    c.Player.TakeStaff(yard.Ring);
                    Vector3 way = Vector3.Forward.Rotated(Vector3.Up, random.NextSingle() * Mathf.Tau);
                    Swordsman man = yard.AddMan(MeleeYard.Court with { Y = 0f } + way * 4f);
                    await c.Frames(3);
                    man.Wake();
                    // Unarmed men wait for the kind of blow the check is about; the others fall short of him, who is moved away and back.
                    for (int n = 0; n < 2400 && !(man.Now == Swordsman.Mood.Raising && man.Charging == charged); n++)
                    {
                        if (man.Now == Swordsman.Mood.Raising) { while (man.Now == Swordsman.Mood.Raising) { yard.Put(man.Place - man.BlowWay * 1.2f + Vector3.Up * 0.05f); await c.Frames(1); } yard.Put(MeleeYard.Court); }
                        await c.Frames(1);
                    }
                    int wounds = c.Player.WoundCount;
                    if (dodges)
                    {
                        await c.Frames(Mathf.RoundToInt(NoticeSeconds * 60f));
                        bool left = random.Next(2) == 0;
                        if (left) sides++;
                        PressTowards(man.BlowWay.Rotated(Vector3.Up, left ? Mathf.Pi / 2f : -Mathf.Pi / 2f));
                        Input.ActionPress(InputActions.Jump);
                    }
                    while (man.Now == Swordsman.Mood.Raising) await c.Frames(1);
                    ReleaseMovement();
                    Input.ActionRelease(InputActions.Jump);
                    bool hurt = c.Player.WoundCount > wounds;
                    if (dodges && !hurt) avoided++;
                    if (!dodges && hurt) cut++;
                }
            string name = charged ? "charged" : "quick";
            c.Check($"{name}: springing aside 0.3 s after the warning avoids it, 95 %", avoided >= 0.95f * runs, $"{avoided}/{runs}, {sides} to the left");
            c.Check($"{name}: who stands still is cut", cut == runs, $"{cut}/{runs}");
        }
    });

    /// <summary>
    /// A8. Eight men around him: two attack at most, the others keep their
    /// distance and do not pile up; their step of physics, measured, allocates nothing.
    /// </summary>
    private static Task EightSwords(ScenarioContext c) => WithOwnProfile(async () =>
    {
        MeleeYard yard = await LoadMeleeYard(c, "cutpurse");
        var sham = new Sham { Place = MeleeYard.Court with { Y = 0f } };
        yard.Ring.Target = sham;
        yard.Put(MeleeYard.CorridorWest);
        Swordsman[] men = RingOfMen(yard, 8, 6f);
        await c.Frames(3);
        foreach (Swordsman man in men) man.Wake();
        await c.Wait(3.0);
        int most = 0, near = 0, steps = 600;
        float closest = float.PositiveInfinity;
        var struck = new HashSet<Swordsman>();
        foreach (Swordsman man in men) man.SetPhysicsProcess(false);
        double total = 0, worst = 0;
        long bytes = 0;
        var watch = new System.Diagnostics.Stopwatch();
        for (int i = 0; i < steps; i++)
        {
            await c.Frames(1);
            int fell = men.Sum(m => m.BlowsStruck);
            long before = GC.GetAllocatedBytesForCurrentThread();
            watch.Restart();
            foreach (Swordsman man in men) man._PhysicsProcess(ScenarioContext.Step);
            watch.Stop();
            if (i >= 60) bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            total += watch.Elapsed.TotalMilliseconds;
            worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds);
            most = Math.Max(most, men.Count(m => m.Now == Swordsman.Mood.Raising));
            near = Math.Max(near, men.Count(m => ScenarioContext.Flat(m.Place, sham.Place) < m.Def.HoldMetres - 0.45f));
            foreach (Swordsman man in men) if (man.Now == Swordsman.Mood.Raising) struck.Add(man);
            for (int a = 0; a < men.Length; a++)
                for (int b = 0; b < a; b++) closest = Mathf.Min(closest, ScenarioContext.Flat(men[a].Place, men[b].Place));
        }
        c.Check("two raise their swords at most", most == 2 && yard.Ring.MostSeenAttacking <= 2, $"{most}");
        c.Check("the others keep their distance", near <= 4, $"at most {near} within the ring (two attacking, two drawing back)");
        c.Check("they do not pile up", closest >= 0.6f, $"closest pair {closest:0.00} m");
        c.Check("more than two of them take a turn", struck.Count >= 4, $"{struck.Count} of 8 in {steps / 60} s");
        c.Check("their step allocates nothing", bytes == 0, $"{bytes} bytes in {steps - 60} steps");
        double mean = total / steps;
        c.Check($"eight men within the time budget of the load scenario ({BudgetMs:0.0} ms a step), by the mean", mean <= BudgetMs, $"mean {mean:0.000} ms, worst {worst:0.000} ms");
    });
}

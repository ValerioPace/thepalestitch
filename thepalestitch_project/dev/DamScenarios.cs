using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Audio;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>Scenarios of the dam (M2.19, CR-065, D-62), in <see cref="DamYard"/>; the bench is in <c>DamBench.cs</c>.</summary>
public static partial class Scenarios
{
    private static async Task<DamYard> LoadDam(ScenarioContext c, string trade, int seed = ScenarioContext.DefaultSeed)
    {
        SetRoofTrade(trade);
        await c.Load(DamYardScene, seed);
        await c.Frames(6);
        return (DamYard)c.Scene;
    }

    /// <summary>Turns the iron to an angle with the keys, exactly enough.</summary>
    private static async Task TurnTo(ScenarioContext c, GrooveLock sluice, float angle)
    {
        for (int i = 0; i < 1200 && Mathf.Abs(sluice.Angle - angle) > 1.5f; i++)
        {
            StringName key = angle > sluice.Angle ? InputActions.MoveRight : InputActions.MoveLeft;
            StringName other = angle > sluice.Angle ? InputActions.MoveLeft : InputActions.MoveRight;
            Input.ActionRelease(other);
            // Near it, touches: a held key runs past.
            if (Mathf.Abs(sluice.Angle - angle) > 14f || i % 4 < 2) Input.ActionPress(key); else Input.ActionRelease(key);
            await c.Frames(1);
        }
        Input.ActionRelease(InputActions.MoveLeft);
        Input.ActionRelease(InputActions.MoveRight);
        await c.Frames(2);
    }

    /// <summary>An angle well away from the groove.</summary>
    private static float AwayFrom(GrooveLock sluice) => sluice.GrooveAt > 90f ? sluice.GrooveAt - 60f : sluice.GrooveAt + 60f;

    /// <summary>Waits for a blow of the water, so that some seconds are free.</summary>
    private static async Task AfterBlow(ScenarioContext c, GrooveLock sluice)
    {
        bool struck = false;
        void On(bool caught) => struck = true;
        sluice.Struck += On;
        for (int i = 0; i < 600 && !struck; i++) await c.Frames(1);
        sluice.Struck -= On;
    }

    /// <summary>
    /// ORDINE M2.19 §3. The sluice: the push goes in only in the groove, slips
    /// elsewhere, the water throws out who pushes, what is done stays done, and what each trade changes.
    /// </summary>
    private static Task SluiceIsPickedByHand(ScenarioContext c) => WithOwnProfile(async () =>
    {
        var noises = new List<NoiseEvent>();
        void Heard(NoiseEvent n) { if (n.Kind != NoiseKind.Footstep) noises.Add(n); }
        NoiseBus.Emitted += Heard;
        try
        {
            foreach (string trade in MeleeTrades)
            {
                DamYard yard = await LoadDam(c, trade);
                PlayerController p = c.Player;
                GrooveLock sluice = yard.Dam.Sluices[0];
                GrooveDef def = sluice.Def;
                sluice.Interact(p);
                await c.Frames(3);
                c.Check($"{trade}: at work in first person, always from the same place", sluice.Working && p.InputLocked && CameraRig.Current.FirstPerson && ScenarioContext.Flat(p.GlobalPosition, sluice.StandPoint.Value) < 0.05f);

                // Out of place: it slips, and is heard.
                await AfterBlow(c, sluice);
                await TurnTo(c, sluice, AwayFrom(sluice));
                noises.Clear();
                Input.ActionPress(InputActions.Interact);
                int until = 0, lost = 0;
                while (sluice.Slips == 0 && until < 120) { await c.Frames(1); until++; }
                Input.ActionRelease(InputActions.Interact);
                while (sluice.Slipping && lost < 120) { await c.Frames(1); lost++; }
                float wantedLoss = def.SlipSeconds * p.Traits.SlipLossScale[trade].AsSingle();
                c.Check($"{trade}: out of place it slips after {def.SlipAfter:0.0} s and loses {wantedLoss:0.0}", Mathf.Abs(until / 60f - def.SlipAfter) < 0.05f && Mathf.Abs(lost / 60f - wantedLoss) < 0.04f && sluice.Done == 0, $"{until / 60f:0.00}, {lost / 60f:0.00} s");
                c.Check($"{trade}: and is heard", noises.Count == 1 && Mathf.IsEqualApprox(noises[0].Radius, def.SlipNoise * p.Profile.NoiseMultiplier) && noises[0].Kind == NoiseKind.Tool);

                // In the groove, and how wide it is.
                float wide = def.ExactDegrees * p.Traits.GrooveWidthScale[trade].AsSingle();
                await TurnTo(c, sluice, sluice.GrooveAt + (sluice.GrooveAt > 90f ? -1f : 1f) * (wide / 2f - 2f));
                bool edge = GrooveRules.Seated(sluice.Grip);
                await AfterBlow(c, sluice);
                Input.ActionPress(InputActions.Interact);
                int push = 0;
                while (sluice.Done == 0 && push < 200) { await c.Frames(1); push++; }
                float wanted = def.PushSeconds * p.Traits.GroovePushScale[trade].AsSingle();
                c.Check($"{trade}: {wide:0} degrees wide, set by {wanted:0.00} s of push", edge && Mathf.Abs(push / 60f - wanted) < 0.05f, $"{push / 60f:0.00} s");
                await c.Frames(40);
                c.Check($"{trade}: the same push does not go on", sluice.Slips == 1 && sluice.PushShare == 0f);
                Input.ActionRelease(InputActions.Interact);

                // The water: how long it warns, and what it does to who pushes.
                await TurnTo(c, sluice, sluice.GrooveAt);
                int warned = 0;
                bool caught = false;
                void On(bool c2) => caught = c2;
                await AfterBlow(c, sluice);
                await TurnTo(c, sluice, sluice.GrooveAt);
                sluice.Struck += On;
                noises.Clear();
                float before = sluice.Angle;
                for (int i = 0; i < 600 && sluice.Lost == 0; i++)
                {
                    // Pushing only at the last moment, so that the groove is not set before.
                    if (sluice.Groaning) { warned++; Input.ActionPress(InputActions.Interact); }
                    await c.Frames(1);
                }
                Input.ActionRelease(InputActions.Interact);
                sluice.Struck -= On;
                float warning = def.PressureWarning * p.Traits.WaterWarnScale[trade].AsSingle();
                c.Check($"{trade}: the boards groan {warning:0.0} s before the blow", Mathf.Abs(warned / 60f - warning) < 0.05f, $"{warned / 60f:0.00} s");
                c.Check($"{trade}: who pushes then is thrown out, and heard farther; the groove already set stays", caught && sluice.Done == 1 && !GrooveRules.Seated(sluice.Grip) && Mathf.Abs(sluice.Angle - before) > 10f
                    && noises.Count == 1 && Mathf.IsEqualApprox(noises[0].Radius, def.KickNoise * p.Profile.NoiseMultiplier));
                await c.Tap(InputActions.MoveBack);
                c.Check($"{trade}: he can leave, and what is done stays", !sluice.Working && !p.InputLocked && sluice.Done == 1 && !CameraRig.Current.FirstPerson);
            }
        }
        finally
        {
            NoiseBus.Emitted -= Heard;
        }
    });

    /// <summary>§3, G8: the places and the blows come from the seed; two grooves in a row are never in the same place.</summary>
    private static Task SluicePlacesFromTheSeed(ScenarioContext c) => WithOwnProfile(async () =>
    {
        async Task<List<float>> Places(int seed)
        {
            DamYard yard = await LoadDam(c, "garrotter", seed);
            var at = new List<float>();
            foreach (GrooveLock sluice in yard.Dam.Sluices)
            {
                sluice.Interact(c.Player);
                await c.Frames(3);
                for (int i = 0; i < 4000 && sluice.Working; i++)
                {
                    if (at.Count == 0 || at[^1] != sluice.GrooveAt) at.Add(sluice.GrooveAt);
                    if (!GrooveRules.Seated(sluice.Grip)) { Input.ActionRelease(InputActions.Interact); await TurnTo(c, sluice, sluice.GrooveAt); }
                    else if (sluice.Groaning) Input.ActionRelease(InputActions.Interact);
                    else Input.ActionPress(InputActions.Interact);
                    await c.Frames(1);
                }
                Input.ActionRelease(InputActions.Interact);
                await c.Frames(2);
            }
            c.Check($"seed {seed}: both sluices open", yard.Dam.Open == 2);
            return at;
        }
        List<float> a = await Places(ScenarioContext.DefaultSeed), b = await Places(ScenarioContext.DefaultSeed), other = await Places(ScenarioContext.DefaultSeed + 1);
        c.Check("the same seed, the same places", a.SequenceEqual(b), string.Join(" ", a.Select(x => $"{x:0}")));
        c.Check("another seed, others", !a.SequenceEqual(other), string.Join(" ", other.Select(x => $"{x:0}")));
    });

    /// <summary>§2, §4. The rope, what the water does, and the water that goes down in sight.</summary>
    private static Task DamGives(ScenarioContext c) => WithOwnProfile(async () =>
    {
        async Task Pull(float seconds)
        {
            Input.ActionPress(InputActions.Interact);
            await c.Frames(Mathf.RoundToInt(seconds * 60f));
            Input.ActionRelease(InputActions.Interact);
        }
        DamYard yard = await LoadDam(c, "cutpurse");
        TensionLine line = yard.Dam.Line;
        line.Interact(c.Player);
        await c.Frames(3);
        await Pull(0.7f);
        await c.Wait(1.2);
        c.Check("a pull too short eases nothing", line.Done == 0 && !line.IsGone);
        await Pull(1.15f);
        c.Check("a whole one eases a length, and the boards groan", line.Done == 0 && line.Groaning);
        await c.Frames(3);
        c.Check("the length is out once he lets go", line.Done == 1);
        await c.Wait(1.5);
        c.Check("the boards settle", !line.Groaning && yard.Damage < 0f);
        await Pull(1.15f);
        await c.Wait(0.2);
        await Pull(1.15f);
        await c.Frames(3);
        c.Check("taken again too soon, the rope is lost", line.IsGone && line.Done == 2);
        c.Check("a moment passes before the water", yard.Damage < 0f);
        await c.Wait(yard.Dam.Def.GiveSeconds + 0.2);
        c.Check("with no drain open it kills", yard.Damage >= 1000f && !c.Player.Alive);

        yard = await LoadDam(c, "cutpurse");
        yard.Dam.Line.Interact(c.Player);
        await c.Frames(3);
        await Pull(1.6f);
        c.Check("held too long, the rope is lost", yard.Dam.Line.IsGone && yard.Dam.Line.Done == 0);

        // The water goes down with the drains, and stops where they leave it.
        yard = await LoadDam(c, "garrotter");
        float full = yard.Dam.Level;
        foreach (GrooveLock sluice in yard.Dam.Sluices)
        {
            sluice.Interact(c.Player);
            await c.Frames(3);
            for (int i = 0; i < 4000 && sluice.Working; i++)
            {
                if (!GrooveRules.Seated(sluice.Grip)) { Input.ActionRelease(InputActions.Interact); await TurnTo(c, sluice, sluice.GrooveAt); }
                else if (sluice.Groaning) Input.ActionRelease(InputActions.Interact);
                else Input.ActionPress(InputActions.Interact);
                await c.Frames(1);
            }
            Input.ActionRelease(InputActions.Interact);
            await c.Wait(yard.Dam.Def.DrainSeconds);
            float want = DamRules.Level(yard.Dam.Open, 2, yard.Dam.Def.DryLevel);
            c.Check($"{yard.Dam.Open} open: the water is down to {want * 100f:0} %", Mathf.Abs(yard.Dam.Level - want) < 0.01f && yard.Dam.Level < full, $"{yard.Dam.Level * 100f:0} %");
        }
        var sounds = yard.GetNode<DamSounds>("Audio");
        c.Check("every sound of the sluice was played", new[] { DamSounds.RoughKey, DamSounds.FullKey, DamSounds.PushKey, DamSounds.SetKey, DamSounds.GroanKey, DamSounds.StrikeKey }.All(k => sounds.Played[k] > 0),
            string.Join(", ", sounds.Played.Select(k => $"{k.Key} {k.Value}")));
    });

    /// <summary>
    /// A6. The three places in the picture, and the other signals: each held for a
    /// while, for whoever films it (<c>--write-movie</c>). What the look shows is checked too.
    /// </summary>
    private static Task SluiceReads(ScenarioContext c) => WithOwnProfile(async () =>
    {
        DamYard yard = await LoadDam(c, "garrotter");
        await c.Wait(1.0);
        GrooveLock sluice = yard.Dam.Sluices[0];
        var look = sluice.GetNode<Node3D>("Visual");
        Node3D rust = look.GetNode<Node3D>("Plate/Rust"), shine = look.GetNode<Node3D>("Plate/Iron/Shine"), spray = look.GetNode<Node3D>("Spray"), depth = look.GetNode<Node3D>("Plate/Iron/Depth");
        sluice.Interact(c.Player);
        await AfterBlow(c, sluice);
        var depths = new List<float>();
        async Task Hold(string name, float angle, bool rusts, bool shines)
        {
            await TurnTo(c, sluice, angle);
            await c.Wait(0.8);
            depths.Add(depth.Position.Z);
            c.Check($"{name}: {(rusts ? "rust" : shines ? "shine" : "neither")} shows", rust.Visible == rusts && shine.Visible == shines, $"grip {sluice.Grip:0.00}, iron {depth.Position.Z * 100f:0} cm out");
        }
        float side = sluice.GrooveAt > 90f ? -1f : 1f;
        await Hold("away", sluice.GrooveAt + side * 60f, false, false);
        await Hold("near", sluice.GrooveAt + side * 16f, true, false);
        await AfterBlow(c, sluice);
        await Hold("in", sluice.GrooveAt, false, true);
        c.Check("the iron goes deeper from one to the other", depths[0] > depths[1] + 0.04f && depths[1] > depths[2] + 0.04f);
        Input.ActionPress(InputActions.Interact);
        await c.Wait(0.8);
        c.Check("pushed, it goes home", depth.Position.Z < depths[2] - 0.02f);
        Input.ActionRelease(InputActions.Interact);
        for (int i = 0; i < 600 && !sluice.Groaning; i++) await c.Frames(1);
        await c.Frames(12);
        c.Check("the boards groan: spray all round", spray.Visible);
        await c.Tap(InputActions.MoveBack);
        await c.Wait(0.4);

        yard.Dam.Line.Interact(c.Player);
        await c.Wait(0.6);
        Input.ActionPress(InputActions.Interact);
        await c.Wait(1.12);
        var ring = yard.Dam.Line.GetNode<Node3D>("Visual/RingLit");
        c.Check("the knot is in the ring: let go", ring.Visible);
        Input.ActionRelease(InputActions.Interact);
        await c.Wait(0.5);
        c.Check("the boards are strained: water comes through", yard.Dam.Line.GetNode<Node3D>("Visual/Spray").Visible);
        await c.Wait(1.2);
        c.Check("they have settled: none", !yard.Dam.Line.GetNode<Node3D>("Visual/Spray").Visible);
    });
}

using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Core;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the level kit (M1.8: CR-014 part one, FIX-007). In step 1 this
/// file holds only a measurement, the "before" of FIX-007; the checks that
/// need zero come with step 8 of the order.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Seeds of the bench (1000 + i × 7919) the measure plays: the first three.</summary>
    private const int NoiseMeasureGames = 3;

    /// <summary>
    /// FIX-007, measure only. Plays the reference route at the bench seeds and
    /// counts the noises that reach <see cref="NoiseBus.Emitted"/> outside the
    /// physics step (<see cref="Engine.IsInPhysicsFrame"/> false): today the lock
    /// emits from the drawn frame. Notes the numbers; the check passes whatever
    /// they are, as long as the games ran.
    /// </summary>
    private static async Task NoisesOutsidePhysicsBefore(ScenarioContext c)
    {
        int outside = 0, inside = 0;
        var outsideByKind = new Dictionary<NoiseKind, int>();
        void Count(NoiseEvent noise)
        {
            if (Engine.IsInPhysicsFrame()) { inside++; return; }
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
        c.Note($"rumori fuori dal passo fisico: {outside} (nel passo fisico: {inside}) in {played} partite del percorso di riferimento");
        c.Check("measure ran (FIX-007, before)", played == NoiseMeasureGames, $"{outside} outside the physics step, {inside} inside, {played} games");
    }
}

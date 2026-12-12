using System.Threading;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Frontend;

namespace ThePaleStitch.Dev;

/// <summary>
/// Regression scenario for the scene-change race between the .NET garbage
/// collector and the engine's resource cache (M1.7, ADR-022, Architecture 13.11).
/// </summary>
public static partial class Scenarios
{
    /// <summary>Milliseconds the finalizer thread is held asleep by <see cref="FinalizerBlocker"/>.</summary>
    private const int FinalizerBlockMs = 1500;

    /// <summary>A finalizable object whose finalizer sleeps: while it runs, no other finalizer can.</summary>
    private sealed class FinalizerBlocker
    {
        public static readonly ManualResetEventSlim Started = new();
        ~FinalizerBlocker()
        {
            Started.Set();
            Thread.Sleep(FinalizerBlockMs);
        }
    }

    // Separate method so that the instance is not kept alive by the caller's stack.
    private static void MakeFinalizerBlocker() { _ = new FinalizerBlocker(); }

    /// <summary>Puts the finalizer thread to sleep and returns once it is asleep.</summary>
    private static void BlockFinalizerThread()
    {
        FinalizerBlocker.Started.Reset();
        MakeFinalizerBlocker();
        System.GC.Collect();
        FinalizerBlocker.Started.Wait(2000);
    }

    /// <summary>
    /// ADR-022. A scene that held C# resources (the guard's archetype) is freed,
    /// the collector takes their managed wrappers while the finalizer thread is
    /// asleep, and the same scene is loaded again inside that window. Through
    /// <c>SceneRouter.ChangeScene</c> the guard must still have its archetype and
    /// the engine must not crash. <c>--negative</c> reloads with the engine call
    /// directly. Before the global data were made resident (M1.7, step 3d) this
    /// made the guard lose the archetype and the engine abort
    /// (<c>gchandle.is_released()</c>); with <c>ResidentResources</c> the archetypes
    /// can no longer be collected, so the negative run passes too: the scenario
    /// now guards both protections together, and fails again only if both go.
    /// </summary>
    private static async Task SceneReloadSurvivesGc(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        c.Check("the first load gives the guard an archetype", c.Guard?.Archetype != null);

        BlockFinalizerThread();
        c.Tree.UnloadCurrentScene();
        await c.Frames(3);
        System.GC.Collect();
        while (Engine.GetProcessFrames() % 12 != 0)
            await c.Tree.ToSignal(c.Tree, SceneTree.SignalName.ProcessFrame);

        // Negative: the engine's own call by name, the one door the architecture test forbids by its C# name.
        if (ScenarioContext.Negative) c.Tree.Call("change_scene_to_file", Routes.Prologue);
        else Core.SceneRouter.ChangeScene(c.Tree, Routes.Prologue);
        await c.Frames(4);

        var guard = c.Guard;
        c.Check("the reloaded scene is running", c.Scene != null && guard != null);
        c.Check("the reloaded guard has its archetype", guard?.Archetype != null);
        await c.Frames(12);
        c.Check("the reloaded guard still runs", guard != null && GodotObject.IsInstanceValid(guard));
    }
}

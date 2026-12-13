using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Frontend;

namespace ThePaleStitch.Dev;

/// <summary>
/// M2.5, revision 1 (FIX-020): the merchant's house is walkable by the guards.
/// The navigation mesh is baked once with the doors shut and an agent radius of
/// 0.5 m, which closes every 1 m opening; the house crosses its openings with
/// <see cref="NavigationLink3D"/> nodes, those of the doors switched on by
/// their <c>DoorLeaf</c> when they open.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Where the test guard starts: the alley of the prologue.</summary>
    private static readonly Vector3 HouseGuardAlley = new(-8.5f, 0f, -9.5f);

    /// <summary>One point per room of the house (plan of M2.4), on its floor.</summary>
    private static readonly (string Room, Vector3 At)[] HouseGuardRooms =
    {
        ("storeroom", new Vector3(23f, 0f, -10f)),
        ("storeroom between the bales", new Vector3(24.4f, 0f, -13.8f)),
        ("kitchen", new Vector3(19f, 0f, -13f)),
        ("stairs, halfway up", new Vector3(25.75f, 1.5f, -12.2f)),
        ("corridor", new Vector3(23.5f, 3f, -14.6f)),
        ("study", new Vector3(22.5f, 3f, -11.5f)),
        ("chamber", new Vector3(19f, 3f, -13.5f)),
    };

    /// <summary>Simulated seconds a test guard has to reach a room from the alley.</summary>
    private const double HouseGuardBudget = 50.0;

    /// <summary>
    /// M2.5 revision 1, FIX-020: a test guard (the street watchman, his mind
    /// switched off, walked by his own locomotion along the navigation mesh at
    /// his investigating speed) goes from the alley to every room of the house.
    /// Doors shut (start of the level): he never enters. Entrance open, study
    /// shut ("house" section): he reaches the corridor, not the study. Both open
    /// ("trap" section): every room. With <c>--negative</c> the links of the
    /// house are switched off after the load, so the rooms are out of reach.
    /// </summary>
    private static async Task HouseGuardReachability(ScenarioContext c)
    {
        // Doors shut: the house stays closed to him.
        var (inside, _) = await WalkTestGuard(c, null, new Vector3(23f, 0f, -10f));
        c.Check("doors shut: he never enters the house", !inside, inside ? "he got in" : "he stayed in the street");

        // Entrance open, study shut.
        var (corridor, detail) = await WalkTestGuard(c, "house", new Vector3(23.5f, 3f, -14.6f));
        c.Check("study shut: the corridor is reached", corridor, detail);
        var (study, studyDetail) = await WalkTestGuard(c, "house", new Vector3(22.5f, 3f, -11.5f));
        c.Check("study shut: the study is not reached", !study, studyDetail);

        // Both doors open: every room.
        foreach (var (room, at) in HouseGuardRooms)
        {
            var (reached, how) = await WalkTestGuard(c, "trap", at);
            c.Check($"doors open: {room} reached from the alley", reached, how);
        }
    }

    /// <summary>
    /// Loads the prologue (at <paramref name="section"/>, or from its start if
    /// null), puts the street watchman in the alley with his brain off and walks
    /// him to <paramref name="target"/>. True if he gets within 0.6 m in plan and
    /// on its floor within the budget; for the shut house, true if he ever
    /// crosses the front wall.
    /// </summary>
    private static async Task<(bool Reached, string Detail)> WalkTestGuard(ScenarioContext c, string section, Vector3 target)
    {
        if (section == null) await c.Load(Routes.Prologue);
        else await c.LoadAtSection(Routes.Prologue, section, section == "house" ? 0 : 1);
        await c.Wait(0.3);
        if (ScenarioContext.Negative)
            foreach (Node link in c.Scene.GetNode("World/MerchantHouse/NavLinks").GetChildren())
                if (link is NavigationLink3D l) l.Enabled = false;

        Watchman guard = c.Guard;
        guard.SetPhysicsProcess(false);
        guard.GlobalPosition = HouseGuardAlley + Vector3.Up * 0.05f;
        guard.Velocity = Vector3.Zero;
        guard.ResetPhysicsInterpolation();
        await c.Frames(2);

        float speed = guard.Archetype.InvestigateSpeed;
        bool crossedFront = false;
        int steps = (int)(HouseGuardBudget * Engine.PhysicsTicksPerSecond);
        for (int i = 0; i < steps; i++)
        {
            float dt = (float)ScenarioContext.Step;
            guard.Locomotion.Apply(guard.Locomotion.StepTowards(target, speed, dt), dt);
            await c.Frames(1);
            Vector3 at = guard.GlobalPosition;
            // The front wall of the house is at z -8.5…-8 between x 17 and 27.
            crossedFront |= at.Z < -8.6f && at.X > 17f && at.X < 27f;
            if (Mathf.Abs(at.Y - target.Y) < 0.5f && ScenarioContext.Flat(at, target) < 0.6f)
                return (section == null ? crossedFront : true, $"in {i * ScenarioContext.Step:0.0} s");
        }
        bool reached = section == null && crossedFront;
        return (reached, $"not within {HouseGuardBudget:0} s: at {guard.GlobalPosition}");
    }
}

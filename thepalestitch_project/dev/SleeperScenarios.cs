using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of M2.8 (the maid who sleeps in the kitchen, moment D): what
/// reaches her pillow, step 1 of the order.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Metres from the floor to the ear of the maid while she lies (work order M2.8, §2).</summary>
    private const float SleeperEar = 0.5f;
    /// <summary>× the radius of every noise for the ears of the maid (work order M2.8, §2).</summary>
    private const float SleeperHearing = 1.2f;

    private enum Heard { Always, Depends, Never }

    /// <summary>One row of the table of §2: where the foot falls, how he goes, on what, and what the order expects.</summary>
    private sealed record StepRow(string Name, Vector3 At, bool Creeping, SurfaceType Surface, float Distance, float Quietest, float Loudest, Heard Expected);

    private static readonly StepRow[] StepRows =
    {
        new("walking on the worn steps", new(25.6f, 0f, -11.75f), false, SurfaceType.CreakingWood, 6.35f, 6.4f, 11.8f, Heard.Always),
        new("walking at the foot of the stairs", new(25.6f, 0f, -10.6f), false, SurfaceType.Wood, 6.34f, 5.0f, 9.2f, Heard.Depends),
        // The order measured this point at x 26.35 (7.10 m); a body cannot stand past 26.15, against the wall.
        new("walking by the wall", new(26.15f, 0f, -11.75f), false, SurfaceType.WallWood, 6.91f, 2.8f, 5.2f, Heard.Never),
        new("creeping on the worn steps", new(25.6f, 0f, -11.75f), true, SurfaceType.CreakingWood, 6.35f, 2.1f, 3.9f, Heard.Never),
        new("walking on the wool of the storeroom", new(23f, 0f, -11f), false, SurfaceType.Straw, 3.74f, 1.8f, 3.3f, Heard.Never),
    };

    private static IEnumerable<(TradeDef Trade, CostumeDef Costume)> TradesAndCostumes() =>
        from trade in CharacterCatalog.Trades from costume in CharacterCatalog.Costumes select (trade, costume);

    /// <summary>The ramp of the stairs in the prologue: 3 m up between z −10.4 and −14.</summary>
    private static float OnTheStairs(Vector3 at) => at.X > 25f ? Mathf.Clamp((-10.4f - at.Z) / 3.6f, 0f, 1f) * 3f : 0f;

    /// <summary>
    /// Order M2.8 §2. The table of the bed, in the engine: for each of the
    /// sixteen pairs of trade and costume, a footstep in each of its five places
    /// is heard (or not) by an ear 0.5 m over the marker <c>House/MaidBed</c>,
    /// with hearing × 1.2, through the walls of the house, the bell silent. Then, for each pair,
    /// how many steps of a whole climb up the middle are heard (a note, not a
    /// check). With <c>--negative</c> the bed is 0.3 m further north, where the
    /// wall covers everything.
    /// </summary>
    private static async Task SleeperBedHears(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            var heardOf = new Dictionary<StepRow, List<string>>();
            var radii = new Dictionary<StepRow, List<float>>();
            var distances = new Dictionary<StepRow, float>();
            foreach (StepRow row in StepRows) (heardOf[row], radii[row]) = (new(), new());

            var climbs = new List<string>();
            foreach (var (trade, costume) in TradesAndCostumes())
            {
                GameState.Instance.Profile.TradeId = trade.Id;
                GameState.Instance.Profile.CostumeId = costume.Id;
                await LoadSection(c, "house");
                SilenceTheBell(c);
                Vector3 ear = EarOfTheBed(c);
                PhysicsDirectSpaceState3D space = c.Player.GetWorld3D().DirectSpaceState;
                foreach (StepRow row in StepRows)
                {
                    Put(c, row.At + Vector3.Up * (OnTheStairs(row.At) + 0.05f));
                    await c.Frames(12);
                    PlayerController player = c.Player;
                    if (player.CurrentSurface != row.Surface)
                        c.Check($"{row.Name}: the ground is {row.Surface}", false, $"{player.CurrentSurface} at {player.GlobalPosition}");
                    float radius = (row.Creeping ? player.SneakNoise : player.WalkNoise)
                        * SurfaceZone.Loudness(row.Surface) * player.Profile.NoiseMultiplier * SleeperHearing;
                    distances[row] = player.GlobalPosition.DistanceTo(ear);
                    radii[row].Add(radius);
                    if (NoiseBus.CanHear(space, new NoiseEvent(player.GlobalPosition, radius, NoiseKind.Footstep, player), ear))
                        heardOf[row].Add($"{trade.Id}/{costume.Id}");
                }
                climbs.Add($"{trade.Id}/{costume.Id} {string.Join("·", await HeardClimbs(c))}");
            }

            int all = CharacterCatalog.Trades.Length * CharacterCatalog.Costumes.Length;
            foreach (StepRow row in StepRows)
            {
                int heard = heardOf[row].Count;
                bool ok = row.Expected switch
                {
                    Heard.Always => heard == all,
                    Heard.Never => heard == 0,
                    _ => heard > 0 && heard < all,
                };
                c.Check($"{row.Name}: heard {row.Expected.ToString().ToLowerInvariant()}", ok, $"{heard}/{all}");
                c.Check($"{row.Name}: distance and radii of the order",
                    Mathf.Abs(distances[row] - row.Distance) < 0.05f && Mathf.Abs(radii[row].Min() - row.Quietest) < 0.06f && Mathf.Abs(radii[row].Max() - row.Loudest) < 0.06f,
                    $"{distances[row]:0.00} m; {radii[row].Min():0.00}–{radii[row].Max():0.00} m");
            }
            c.Note("steps heard in a climb up the middle, from eight starts 0.18 m apart:");
            foreach (string climb in climbs) c.Note($"  {climb}");
        }
        finally
        {
            GameState.Instance.Profile.TradeId = before.TradeId;
            GameState.Instance.Profile.CostumeId = before.CostumeId;
            ReleaseMovement();
        }
    }

    /// <summary>The abbey bell stands still: its toll would cover the steps being measured.</summary>
    private static void SilenceTheBell(ScenarioContext c)
    {
        c.Scene.GetNode("Bell").ProcessMode = Node.ProcessModeEnum.Disabled;
        NoiseBus.AmbientMask = 0f;
    }

    private static Vector3 EarOfTheBed(ScenarioContext c) =>
        c.Scene.GetNode<Marker3D>("House/MaidBed").GlobalPosition + Vector3.Up * SleeperEar
        + (ScenarioContext.Negative ? new Vector3(0f, 0f, -0.3f) : Vector3.Zero);

    /// <summary>
    /// Climbs the stairs walking up the middle eight times, each from 0.18 m
    /// further back (on the ramp a step falls every 0.85 m: the feet meet the worn steps in different places),
    /// and counts the footsteps that reach the ear of the bed.
    /// </summary>
    private static async Task<List<int>> HeardClimbs(ScenarioContext c)
    {
        var counts = new List<int>();
        Vector3 ear = EarOfTheBed(c);
        PhysicsDirectSpaceState3D space = c.Player.GetWorld3D().DirectSpaceState;
        for (int start = 0; start < 8; start++)
        {
            Put(c, new Vector3(25.6f, 0.05f, -8.9f - 0.18f * start));
            await c.Frames(6);
            int heard = 0;
            void Listen(NoiseEvent n)
            {
                if (n.Source == c.Player && NoiseBus.CanHear(space, n with { Radius = n.Radius * SleeperHearing }, ear)) heard++;
            }
            NoiseBus.Emitted += Listen;
            try
            {
                double t = 0;
                while (t < 5 && c.Player.GlobalPosition.Z > -14.3f)
                {
                    PressTowards(new Vector3(25.6f - c.Player.GlobalPosition.X, 0f, -1f).Normalized());
                    await c.Frames(1);
                    t += ScenarioContext.Step;
                }
            }
            finally { NoiseBus.Emitted -= Listen; }
            ReleaseMovement();
            counts.Add(heard);
        }
        return counts;
    }
}

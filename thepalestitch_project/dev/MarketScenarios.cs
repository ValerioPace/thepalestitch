using System;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.Levels.Prologue;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of the last stretch of the flight (M2.15, CR-050, Design n. 6 §2,
/// G5–G8): the grease, the gutter, the herb stalls and the drain.
/// Coordinates are those of <c>levels/prologue/rooftops.tscn</c>.
/// </summary>
public static partial class Scenarios
{
    /// <summary>At the foot of the gutter, and on the drain.</summary>
    private static readonly Vector3 MarketFoot = new(-35.5f, 0.05f, -17f), MarketDrain = new(-55f, 0.05f, -13f);

    /// <summary>Ground of the market a man can walk on, m²: the bent way and nothing else.</summary>
    private const float MarketArea = 79f;

    private static readonly Rect2 MarketBounds = new(-61f, -28f, 28f, 30f);

    // ------------------------------------------------ market_is_closed

    /// <summary>
    /// M2.15, A5. From the foot of the gutter the market is one closed piece of
    /// ground: the drain is reached, nothing outside is, nor the ground behind
    /// the stalls, and its area is the one of the bent way. Whoever pushes against the rows all round stays in, and
    /// is not taken for a man who fell. With <c>--negative</c> the cart of the
    /// lane and a stall are taken away: the checks must fail.
    /// </summary>
    private static async Task MarketIsClosed(ScenarioContext c)
    {
        RooftopsLevel level = await LoadRoofs(c, "cutpurse");
        c.Check("the roofs are loaded", level != null);
        if (level == null) return;
        if (ScenarioContext.Negative)
            foreach (string name in new[] { "LaneCart1", "OnionRow4" }) level.GetNode($"Market/{name}").Free();
        var map = new ReachabilityMap();
        PutOnRoof(c, MarketFoot);
        await map.Build(level, level, MarketFoot, MarketBounds);
        c.Check("the drain is reached on foot", map.CanReach(MarketFoot, MarketDrain));
        foreach ((string name, Vector3 at) in new[]
        {
            ("the lane behind the shop", new Vector3(-36.3f, 0, -22f)), ("the street side", new Vector3(-37f, 0, -3f)),
            ("the ground west of the market", new Vector3(-58.6f, 0, -13f)), ("the ground north of the market", new Vector3(-50f, 0, -20f)),
            ("the ground round the cross", new Vector3(-44.4f, 0, -11f)), ("the ground behind the leeks", new Vector3(-37f, 0, -10f)),
        })
            c.Check($"no way to {name}", !map.CanReach(MarketFoot, at));
        c.Check("walkable ground of the market as designed", Mathf.Abs(map.AreaSquareMetres - MarketArea) <= 6f, FormattableString.Invariant($"{map.AreaSquareMetres:0.#} m² (expected {MarketArea} ± 6)"));
        foreach (string png in map.SavePictures(c.ReportDir, "market_reachability")) c.Note($"Map: {png}");
        map.Free();

        c.Player.JumpEnabled = false;
        var bot = new RoofBot(c, level);
        int outside = 0;
        foreach ((Vector3 from, Vector3 push) in MarketPushes)
        {
            PutOnRoof(c, from);
            double until = bot.Time + 1.2;
            while (bot.Time < until && !bot.Over)
            {
                bot.Run(true);
                bot.Steer(bot.Player.GlobalPosition + push);
                await bot.Tick();
            }
            if (!map.Holds(bot.Player.GlobalPosition)) outside++;
        }
        bot.Stop();
        c.Check("whoever pushes against the rows stays on the way", outside == 0, $"{outside} of {MarketPushes.Length} got out");
        c.Check("standing in the market is no fall", !bot.Fell);
    }

    /// <summary>Where a man tries to get out of the market, and which way he pushes.</summary>
    private static readonly (Vector3 From, Vector3 Push)[] MarketPushes =
    {
        (new(-36.3f, 0.05f, -17f), Vector3.Forward), (new(-40f, 0.05f, -17f), Vector3.Forward), (new(-41f, 0.05f, -17f), Vector3.Left),
        (new(-37.4f, 0.05f, -16.5f), Vector3.Back), (new(-41f, 0.05f, -11.4f), Vector3.Left), (new(-41f, 0.05f, -9.5f), Vector3.Right),
        (new(-41f, 0.05f, -8f), Vector3.Back), (new(-45.6f, 0.05f, -8f), Vector3.Back), (new(-48f, 0.05f, -8f), Vector3.Left),
        (new(-48f, 0.05f, -13f), Vector3.Forward), (new(-48f, 0.05f, -12f), Vector3.Right), (new(-55f, 0.05f, -13f), Vector3.Left),
        (new(-55f, 0.05f, -13f), Vector3.Back), (new(-53f, 0.05f, -13f), Vector3.Forward),
    };

    // ------------------------------------------------ market_falls_kill

    /// <summary>
    /// M2.15, A5. Whoever leaves the chandler's roof on any side has fallen, over
    /// the market too and beside the gutter: the attempt is lost before he touches
    /// the ground. With <c>--negative</c> the layer over the market is taken away: the checks must fail.
    /// </summary>
    private static async Task MarketFallsKill(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            foreach ((string side, Vector3 from, Vector3 push, bool jumps) in new[]
            {
                ("west, by the gutter", new Vector3(-33.5f, 5.05f, -17f), Vector3.Left, false),
                ("west, at a run and with a jump", new Vector3(-31f, 5.05f, -17f), Vector3.Left, true),
                ("west, north end", new Vector3(-33.5f, 5.05f, -21.8f), Vector3.Left, false),
                ("west, south end", new Vector3(-33.5f, 5.05f, -16.2f), Vector3.Left, false),
                ("south, by the corner", new Vector3(-34.4f, 5.05f, -17f), Vector3.Back, false),
                ("north", new Vector3(-31f, 5.05f, -21f), Vector3.Forward, false),
                ("east", new Vector3(-27.5f, 5.05f, -17f), Vector3.Right, false),
            })
            {
                RooftopsLevel level = await LoadRoofs(c, "cutpurse");
                level.GetNode<Area3D>("Finish").Monitoring = false;   // the provisional end is on this very roof
                PutOnRoof(c, from);
                var bot = new RoofBot(c, level);
                await bot.Tick();
                if (ScenarioContext.Negative) level.GetNode<CollisionShape3D>("FallZone/OverMarket").Disabled = true;
                bool jumped = false;
                while (!bot.Fell && bot.Time < 4.0)
                {
                    bot.Run(jumps);
                    if (jumps && !jumped && bot.Player.GlobalPosition.X < -34.6f) { jumped = true; bot.PressJump(); }
                    if (bot.Player.GlobalPosition.Y < 1f) bot.Stop();
                    else bot.Steer(bot.Player.GlobalPosition + push);
                    await bot.Tick();
                }
                Vector3 at = bot.Player.GlobalPosition;
                bot.Stop();
                c.Check($"off the shop, {side}: a fall, before the ground", bot.Fell && at.Y > 1f, FormattableString.Invariant($"fell {bot.Fell} at {bot.FellAt:0.00} s, ({at.X:0.0}; {at.Y:0.0}; {at.Z:0.0})"));
            }
        }
        finally
        {
            GameState.Instance.CommitProfile(before);
            await SettleRouter(c);
        }
    }
}

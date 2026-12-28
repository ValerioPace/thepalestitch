using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.Frontend;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Player;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// Scenarios of M2.8 (the maid who sleeps in the kitchen, moment D): what
/// reaches her pillow (step 1 of the order), and what she does (step 3).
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

    // ================================================ the maid herself (step 3)

    /// <summary>On the worn steps, up the middle: where the noise of the scenarios comes from.</summary>
    private static readonly Vector3 WornStep = new(25.6f, 1.13f, -11.75f);
    /// <summary>In the storeroom north of the bales, which stand between him and her way: the bot of the scenarios waits here.</summary>
    private static readonly Vector3 BehindTheBales = new(23.4f, 0.05f, -14.6f);

    private static Sleeper MaidOf(ScenarioContext c) => c.Scene.GetNode<Sleeper>("House/Maid");

    /// <summary>A footstep loud enough for her, from <paramref name="at"/>, by the player.</summary>
    private static void Creak(ScenarioContext c, Vector3 at) => NoiseBus.Emit(at, 9f, NoiseKind.Footstep, c.Player);

    private static string SignOf(Sleeper maid) => maid.GetNode<Label3D>("Mark").Text;

    /// <summary>Lets time pass until <paramref name="until"/> or <paramref name="limit"/> seconds; returns the seconds passed.</summary>
    private static async Task<double> Pass(ScenarioContext c, System.Func<bool> until, double limit)
    {
        double t = 0;
        while (t < limit && !until())
        {
            await c.Frames(1);
            t += ScenarioContext.Step;
        }
        return t;
    }

    // ------------------------------------------------ sleeper_starts_with_the_house

    /// <summary>
    /// She takes no part in the street (a creak in the house does nothing), and
    /// she is always there from the house on: after the lock, from the
    /// checkpoint of <c>house</c>, after a scream has restarted it. In the trap,
    /// from its checkpoint, she sits and has screamed. With <c>--negative</c>
    /// the night is begun at once: the street check must fail.
    /// </summary>
    private static async Task SleeperStartsWithTheHouse(ScenarioContext c)
    {
        await c.Load(Routes.Prologue);
        SilenceTheBell(c);
        Sleeper maid = MaidOf(c);
        if (ScenarioContext.Negative) maid.BeginTheNight();
        Creak(c, WornStep);
        await c.Wait(0.2);
        c.Check("in the street she hears nothing", !maid.Playing && maid.Sleep.NoisesHeard == 0 && maid.Current == StateKind.Asleep, $"{maid.Current}, {maid.Sleep.NoisesHeard} heard");

        Put(c, new Vector3(22f, 0.05f, -6.6f));
        await c.Frames(6);
        var door = c.Scene.GetNode<LockInteraction>("MerchantDoor");
        door.Interact(c.Player);
        Input.ActionPress(InputActions.Interact);
        await Pass(c, () => door.IsOpen, 20);
        Input.ActionRelease(InputActions.Interact);
        c.Check("the lock did not disturb her", maid.Sleep.NoisesHeard == 0, $"{maid.Sleep.NoisesHeard}");
        await c.Frames(2);
        Creak(c, WornStep);
        await c.Frames(2);
        c.Check("once the lock gives she hears", maid.Playing && maid.Current == StateKind.Restless, maid.Current.ToString());

        for (int again = 0; again < 2; again++)
        {
            string from = again == 0 ? "from the checkpoint of the house" : "after the scream";
            if (again == 0) await c.LoadAtSection(Routes.Prologue, "house", 0);
            await c.Frames(6);
            SilenceTheBell(c);
            maid = MaidOf(c);
            Creak(c, WornStep);
            await c.Frames(2);
            c.Check($"{from} she hears", maid.Playing && maid.Current == StateKind.Restless, maid.Current.ToString());
            if (again == 1) break;
            ulong before = c.Scene.GetInstanceId();
            GameEvents.Alarm(maid);
            await c.Frames(2);
            c.Check("her scream ends the attempt", c.Scene.GetNode<LevelAttempt>("Attempt").Over && c.Player.InputLocked);
            await Pass(c, () => c.Scene != null && c.Scene.GetInstanceId() != before, 8);
            await c.Frames(4);
            c.Check("and the house begins again", c.Scene.GetNode<LevelAttempt>("Attempt").Section == "house", c.Scene.GetNode<LevelAttempt>("Attempt").Section);
        }

        await c.LoadAtSection(Routes.Prologue, "trap", 1);
        await c.Frames(6);
        maid = MaidOf(c);
        c.Check("in the trap she sits and has screamed", maid.ScreamedInTheTrap && maid.Pose.Pose == SleeperPose.Sitting && SignOf(maid) == "!", $"{maid.Pose.Pose} '{SignOf(maid)}'");
        c.Check("no candle in the trap", !maid.Pose.CandleLit);
        await Pass(c, () => c.Hud.VisibleHintKey == "TRAP_SCREAM_MAID", 10);
        c.Check("the scream is a line of text", c.Hud.VisibleHintKey == "TRAP_SCREAM_MAID", c.Hud.VisibleHintKey);
        c.Check("nobody was alarmed", !c.Scene.GetNode<LevelAttempt>("Attempt").Over);
    }

    // ------------------------------------------------ sleeper_wakes_and_goes_back

    /// <summary>
    /// Order §3, A5. One creak: restless, the <c>?</c> shows, and after 20 s of
    /// silence she sleeps again. Two close together: the sign for the warning,
    /// 2 s sitting in the dark, then the candle; at 1.6 m/s to the point of the
    /// noise, 4 s there, back on the very spot with the candle out. From then on
    /// one creak is enough. A creak while she is up is a new point. At novice it
    /// takes three. With <c>--negative</c> the creaks are ten times fainter.
    /// </summary>
    private static async Task SleeperWakesAndGoesBack(ScenarioContext c)
    {
        void Noise(Vector3 at) => NoiseBus.Emit(at, ScenarioContext.Negative ? 0.9f : 9f, NoiseKind.Footstep, c.Player);
        await LoadSection(c, "house");
        SilenceTheBell(c);
        Sleeper maid = MaidOf(c);
        SleeperBrain mind = maid.Sleep;
        Vector3 bed = c.Scene.GetNode<Marker3D>("House/MaidBed").GlobalPosition;
        await c.Tap(InputActions.Sneak);
        Put(c, BehindTheBales);
        await c.Frames(30);
        c.Check("her head is on the marker of the bed", maid.GlobalPosition.DistanceTo(bed) < 0.02f, $"{maid.GlobalPosition}");
        c.Check("her ear is at 0.5 m", Mathf.IsEqualApprox(maid.Perception.Eyes.Y - maid.GlobalPosition.Y, 0.5f), $"{maid.Perception.Eyes.Y:0.00}");

        Noise(WornStep);
        await c.Frames(2);
        c.Check("one creak: restless, with the sign", maid.Current == StateKind.Restless && SignOf(maid) == "?", $"{maid.Current} '{SignOf(maid)}'");
        double settled = await Pass(c, () => maid.Current == StateKind.Asleep, 25);
        c.Check("20 s of silence and she sleeps again", Mathf.Abs(settled - 20) < 0.1 && SignOf(maid) == "", $"{settled:0.00} s '{SignOf(maid)}'");

        Noise(WornStep);
        await c.Frames(6);
        Noise(WornStep);
        double sat = await Pass(c, () => maid.Current == StateKind.Waking, 5);
        c.Check("two creaks: she sits up", maid.Current == StateKind.Waking && maid.Pose.Pose == SleeperPose.Sitting, $"after {sat:0.00} s");
        c.Check("the sign showed for the warning first (A5)", mind.SignBeforeWaking >= maid.Gaze.ReactionTime && SignOf(maid) == "?", $"{mind.SignBeforeWaking:0.00} s of {maid.Gaze.ReactionTime:0.00}");
        c.Check("in the dark", !maid.Pose.CandleLit);
        double lit = await Pass(c, () => maid.Pose.CandleLit, 5);
        c.Check("2 s later the candle", Mathf.Abs(lit - 2) < 0.1, $"{lit:0.00} s");
        c.Check("the candle is a light of the game", maid.Pose.Candle.IsInGroup(LightSensor.LightGroup) && maid.Pose.Candle.IsVisibleInTree());

        float fastest = 0f;
        double walked = await Pass(c, () =>
        {
            fastest = Mathf.Max(fastest, Planar.Flat(maid.Velocity).Length());
            return ScenarioContext.Flat(maid.GlobalPosition, WornStep) <= 1.2f && Mathf.Abs(maid.GlobalPosition.Y - WornStep.Y) < 1.5f;
        }, 20);
        c.Check("she goes to the point of the noise", walked < 20, $"{walked:0.0} s, at {maid.GlobalPosition}");
        c.Check("at 1.6 m/s", Mathf.Abs(fastest - 1.6f) < 0.05f, $"{fastest:0.00} m/s");
        double turning = 0;
        double looked = await Pass(c, () =>
        {
            if (maid.Gaze.Busy) turning += ScenarioContext.Step;
            return maid.Current == StateKind.Return;
        }, 10);
        c.Check("looks about for 4 s, a sharp turn apart", Mathf.Abs(looked - turning - 4) < 0.15, $"{looked:0.00} s, {turning:0.00} of them turned to something");
        double back = await Pass(c, () => maid.Current == StateKind.Asleep, 20);
        c.Check("goes back to bed, on the very spot", back < 20 && maid.GlobalPosition.DistanceTo(bed) < 0.02f, $"{back:0.0} s, {maid.GlobalPosition}");
        c.Check("and the candle is out", !maid.Pose.CandleLit && maid.Pose.Pose == SleeperPose.Lying);
        c.Check("a crouched man behind the bales was not seen", !c.Scene.GetNode<LevelAttempt>("Attempt").Over);

        Noise(WornStep);
        await Pass(c, () => maid.Current == StateKind.Waking, 5);
        c.Check("now one creak wakes her, still after the sign", maid.Current == StateKind.Waking && mind.Wakings == 2 && mind.SignBeforeWaking >= maid.Gaze.ReactionTime, $"{mind.SignBeforeWaking:0.00} s");
        await Pass(c, () => maid.Current == StateKind.Investigate, 5);
        await c.Wait(1.0);
        var other = new Vector3(22.2f, 0f, -9.4f);
        Noise(other);
        await c.Frames(2);
        c.Check("a noise while she is up is a new point", mind.Interest.DistanceTo(other) < 0.01f && maid.Current == StateKind.Investigate, $"{mind.Interest}");
        await Pass(c, () => ScenarioContext.Flat(maid.GlobalPosition, other) <= 1.2f, 20);
        c.Check("and she goes there", ScenarioContext.Flat(maid.GlobalPosition, other) <= 1.2f, $"{maid.GlobalPosition}");

        DifficultyDef before = GameState.Instance.Difficulty;
        try
        {
            GameState.Instance.SetDifficulty(ResourceLoader.Load<DifficultyDef>(DevDifficulty.PathOf("novice")));
            await LoadSection(c, "house");
            SilenceTheBell(c);
            maid = MaidOf(c);
            for (int i = 0; i < 2; i++) { Noise(WornStep); await c.Frames(6); }
            await c.Wait(2.0);
            c.Check("novice: two creaks only trouble her", maid.Current == StateKind.Restless, maid.Current.ToString());
            Noise(WornStep);
            await c.Frames(3);
            c.Check("novice: the third wakes her", maid.Current == StateKind.Waking, maid.Current.ToString());
        }
        finally { GameState.Instance.SetDifficulty(before); }
    }

    // ------------------------------------------------ sleeper_screams_at_a_lit_torso

    /// <summary>
    /// Order §3, D-05. Awake with the candle: a man standing in its light is
    /// recognised and she screams, once; the same man in the dark, or only near
    /// her, makes her turn and nothing else. Asleep she sees nothing, even in the
    /// light. With <c>--negative</c> her candle is out.
    /// </summary>
    private static async Task SleeperScreamsAtALitTorso(ScenarioContext c)
    {
        // Asleep: a man in the light of the embers, out of touch, walks past unseen.
        await LoadSection(c, "house");
        SilenceTheBell(c);
        Sleeper maid = MaidOf(c);
        Put(c, new Vector3(18.6f, 0.05f, -9.6f));
        await c.Wait(2.0);
        c.Check("asleep she sees nothing", maid.Current == StateKind.Asleep && maid.Perception.Target != null, maid.Current.ToString());

        foreach (bool light in new[] { false, true })
        {
            await LoadSection(c, "house");
            SilenceTheBell(c);
            maid = MaidOf(c);
            await c.Tap(InputActions.Sneak);
            Put(c, BehindTheBales);
            Creak(c, WornStep);
            await c.Frames(4);
            Creak(c, WornStep);
            await Pass(c, () => maid.Current == StateKind.Investigate, 8);
            await Pass(c, () => maid.GlobalPosition.X > 22.5f, 10);
            if (!light || ScenarioContext.Negative) maid.Pose.CandleLit = false;
            Vector3 ahead = Planar.Flat(-maid.GlobalBasis.Z).Normalized();
            if (light) await c.Tap(InputActions.Sneak);
            Put(c, maid.GlobalPosition + ahead * (light ? 0.9f : 1.6f));
            bool turned = false;
            var attempt = c.Scene.GetNode<LevelAttempt>("Attempt");
            double t = await Pass(c, () => { turned |= maid.Gaze.Busy; return attempt.Over; }, 3);
            if (light)
            {
                c.Check("a torso in the candlelight: she screams", attempt.Over && maid.Current == StateKind.Alert && SignOf(maid) == "!", $"after {t:0.00} s, {maid.Current}, chest {c.Player.PointSalience(1):0.00}");
                c.Check("the banner is hers", c.Hud.GetNode<Label>("%BannerBody").Text == "CAUGHT_MAID_BODY");
            }
            else c.Check("a shape in the dark: she turns and does not scream", turned && !attempt.Over, $"turned {turned}, {maid.Current}, chest {c.Player.PointSalience(1):0.00}");
        }
    }

    // ------------------------------------------------ sleeper_touch_and_bell

    /// <summary>
    /// Passing within 0.8 m of her body wakes her, along its whole length and
    /// however softly; at 1 m it does not, nor does standing right above her on
    /// the first floor. Under the full toll a walk up the middle does not reach
    /// her. With <c>--negative</c> the soft passage is 1.2 m away and the bell is silent.
    /// </summary>
    private static async Task SleeperTouchAndBell(ScenarioContext c)
    {
        foreach (var (name, at, wakes) in new[]
        {
            ("beside the pillow, 0.7 m", new Vector3(20.0f, 0.05f, -11.2f), true),
            ("beside her feet, 0.7 m", new Vector3(20.0f, 0.05f, -12.7f), true),
            ("1 m away", new Vector3(20.3f, 0.05f, -12.0f), false),
            ("in the bedchamber above her", new Vector3(19.6f, 3.05f, -11.9f), false),
        })
        {
            await LoadSection(c, "house");
            SilenceTheBell(c);
            Sleeper maid = MaidOf(c);
            await c.Tap(InputActions.Sneak);
            Vector3 where = ScenarioContext.Negative && wakes ? at with { X = 20.2f, Z = -13.9f } : at;
            Put(c, where);
            await Pass(c, () => maid.Current == StateKind.Waking, 3);
            c.Check($"{name}: {(wakes ? "she wakes" : "she sleeps on")}", (maid.Current == StateKind.Waking) == wakes, $"{maid.Current}, player at {c.Player.GlobalPosition}");
            if (wakes) c.Check($"{name}: after the sign", maid.Sleep.SignBeforeWaking >= maid.Gaze.ReactionTime, $"{maid.Sleep.SignBeforeWaking:0.00} s");
        }

        await LoadSection(c, "house");
        Node bell = c.Scene.GetNode("Bell");
        bell.ProcessMode = Node.ProcessModeEnum.Disabled;
        NoiseBus.AmbientMask = ScenarioContext.Negative ? 0f : 1f;
        Sleeper sleeper = MaidOf(c);
        Put(c, new Vector3(25.6f, 0.05f, -9.2f));
        await c.Frames(6);
        await Pass(c, () =>
        {
            PressTowards(new Vector3(25.6f - c.Player.GlobalPosition.X, 0f, -1f).Normalized());
            return c.Player.GlobalPosition.Z < -14.3f;
        }, 6);
        ReleaseMovement();
        c.Check("under the bell a walk up the middle is not heard", sleeper.Sleep.NoisesHeard == 0, $"{sleeper.Sleep.NoisesHeard} heard");
    }

    // ------------------------------------------------ sleeper_hiding_places

    /// <summary>
    /// A4 (PM, 27 December 2026): crouched behind the furniture of the storeroom
    /// he is not seen, from her waking to her sleep, though her way passes close;
    /// upright in her way he is. With <c>--negative</c> the hidden man stands in it too.
    /// </summary>
    private static async Task SleeperHidingPlaces(ScenarioContext c)
    {
        foreach (var (name, at, hidden) in new[]
        {
            ("crouched north of the first bales", new Vector3(23.2f, 0.05f, -13.35f), true),
            ("crouched by the second bales", new Vector3(23.2f, 0.05f, -14.6f), true),
            ("crouched in the passage by the bales", new Vector3(24.5f, 0.05f, -13.6f), true),
            ("upright at the foot of the stairs", new Vector3(25.5f, 0.05f, -9.9f), false),
        })
        {
            await LoadSection(c, "house");
            SilenceTheBell(c);
            Sleeper maid = MaidOf(c);
            var attempt = c.Scene.GetNode<LevelAttempt>("Attempt");
            bool covered = hidden && !ScenarioContext.Negative;
            if (covered) await c.Tap(InputActions.Sneak);
            Put(c, hidden && ScenarioContext.Negative ? new Vector3(25.5f, 0.05f, -9.9f) : at);
            await c.Frames(6);
            Creak(c, WornStep);
            await c.Frames(6);
            Creak(c, WornStep);
            float chest = 0f, near = float.MaxValue;
            await Pass(c, () =>
            {
                chest = Mathf.Max(chest, c.Player.PointSalience(1));
                near = Mathf.Min(near, ScenarioContext.Flat(c.Player.GlobalPosition, maid.GlobalPosition));
                return attempt.Over || (maid.Sleep.HasWoken && maid.Current == StateKind.Asleep);
            }, 40);
            c.Check($"{name}: {(hidden ? "not seen" : "seen")}", attempt.Over != hidden, $"she passed at {near:0.0} m, chest {chest:0.00}");
        }
    }
}

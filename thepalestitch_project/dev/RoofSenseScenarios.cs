using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Audio;
using ThePaleStitch.Character;
using ThePaleStitch.Core;
using ThePaleStitch.LevelKit;
using ThePaleStitch.Levels.Prologue;
using ThePaleStitch.Player;
using ThePaleStitch.Render;
using ThePaleStitch.Senses;

namespace ThePaleStitch.Dev;

/// <summary>
/// What is heard and seen on the roofs and in the market (M2.25, CR-069, CR-072).
/// The dummy audio driver plays nothing: the counters of the board prove that what
/// happens asks for its sound. The listening is the owner's.
/// </summary>
public static partial class Scenarios
{
    /// <summary>Every sound of the roofs is asked for by what makes it, and by nothing else.</summary>
    private static async Task RoofsAreHeard(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            RooftopsLevel level = await LoadRoofs(c, "cutpurse");
            var board = level.GetNode<SoundBoard>("Audio");
            c.Note(FormattableString.Invariant($"synthesis of the bank: {board.SynthesisMs:0} ms"));
            c.Check("nothing has sounded yet but the cat's plank", board.Played.All(p => p.Value == 0 || p.Key is "plank_break" or "plank_creak"), string.Join(", ", board.Played.Where(p => p.Value > 0)));

            // The lead of the top, the tiles of the edge, the landing.
            PutOnRoof(c, OnRoof(c, 10f, -7f));
            await c.Frames(20);
            int lead = Played(board, "step_lead"), tiles = Played(board, "step_tiles");
            for (int i = 0; i < 90; i++)
            {
                PressTowards(new Vector3(i < 45 ? 1f : -1f, 0f, 0f));
                await c.Frames(1);
            }
            ReleaseMovement();
            c.Check("on the lead: steps of lead", Played(board, "step_lead") > lead && Played(board, "step_tiles") == tiles, $"{Played(board, "step_lead")} lead, {Played(board, "step_tiles")} tiles");
            await c.Frames(20);
            await c.Tap(InputActions.Jump);
            await c.Wait(1.2);
            c.Check("a jump: one landing", Played(board, "landing") == 1, $"{Played(board, "landing")}");
            var loose = level.GetNode<LooseTiles>("Visual/LooseTiles");
            PutOnRoof(c, new Vector3(10f, 5.05f, -3.65f));
            Input.ActionPress(InputActions.Run);
            for (int i = 0; i < 30; i++)
            {
                PressTowards(Vector3.Right);
                await c.Frames(1);
            }
            Input.ActionRelease(InputActions.Run);
            ReleaseMovement();
            c.Check("on the tiles: steps of tiles, and one comes loose", Played(board, "step_tiles") > tiles && Played(board, "tile_loose") > 0 && Played(board, "tile_loose") == loose.Loosed, $"{Played(board, "step_tiles")} steps, {loose.Loosed} loose");

            // The gutter and the drain.
            level.GetNode<SlideDescent>("Market/Gutter").Greased = true;
            PutOnRoof(c, AtGutter);
            await c.Frames(4);
            await c.Tap(InputActions.Interact);
            await c.Frames(4);
            c.Check("on the gutter he is heard sliding", Played(board, "gutter") == 1);
            int landed = Played(board, "landing");
            var attempt = level.GetNode<LevelAttempt>("Attempt");
            await Pass(c, () => attempt.Section == RooftopsLevel.SectionGutter, 9);
            c.Check("at the foot he lands", Played(board, "landing") == landed + 1 && attempt.Section == RooftopsLevel.SectionGutter, attempt.Section);
            level.CalmTheStreet();
            PutOnRoof(c, new Vector3(-54.2f, 0.05f, -13f));
            await c.Frames(6);
            RoofBot.Interact(true);
            await Pass(c, () => level.Escaped, 6);
            RoofBot.Interact(false);
            c.Check("the drain scrapes and gives", Played(board, SoundBoard.ScrapeKey) > 0 && Played(board, SoundBoard.LatchKey) == 1, $"{Played(board, SoundBoard.ScrapeKey)} scrapes, {Played(board, SoundBoard.LatchKey)} latch");
        }
        finally { GameState.Instance.CommitProfile(before); }
    }

    /// <summary>The bow, the arrow, the wound, the shouts, the planks, the fall: what the danger sounds like.</summary>
    private static async Task RoofsDangerIsHeard(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            RooftopsLevel level = await LoadRoofs(c, "cutpurse", threats: true);
            var board = level.GetNode<SoundBoard>("Audio");
            HoldPursuit(level);
            var pool = level.GetNode<ArrowPool>("Arrows");
            PutOnRoof(c, OnRoof(c, 12f, -4.6f));
            await Pass(c, () => Played(board, "wound") > 0 || level.GetNode<LevelAttempt>("Attempt").Over, 15);
            c.Check("in the open: the bow, the arrow that leaves, passes and wounds",
                Played(board, "bow_draw") > 0 && Played(board, "arrow_loose") == pool.LoosedCount && Played(board, "arrow_pass") > 0 && Played(board, "wound") == c.Player.WoundCount,
                $"{Played(board, "bow_draw")} drawn, {Played(board, "arrow_loose")} loosed, {Played(board, "arrow_pass")} passed, {Played(board, "wound")} wounds");
            level.CalmTheStreet();
            await c.Wait(2.0);
            int stuck = Played(board, "arrow_stick");
            pool.Loose(c.Player.GlobalPosition + new Vector3(3f, 4f, 0f), c.Player.GlobalPosition + new Vector3(3f, 0f, 1f), 0.5f);
            await c.Wait(1.0);
            c.Check("one that misses sticks", Played(board, "arrow_stick") == stuck + 1);

            BreakablePlank plank = RoofPlank(level, "YieldingPlank");
            int broken = Played(board, "plank_break");
            PutOnRoof(c, plank.GlobalPosition + Vector3.Up * 0.3f);
            await Pass(c, () => plank.Broken, 5);
            c.Check("the plank creaks, then gives", Played(board, "plank_creak") == 1 && Played(board, "plank_break") == broken + 1, $"{Played(board, "plank_creak")} creaks, {Played(board, "plank_break") - broken} breaks");
            await Pass(c, () => Played(board, "fall_cry") > 0, 4);
            c.Check("he cries out as he falls", Played(board, "fall_cry") == 1);

            level = await LoadRoofs(c, "cutpurse", threats: true);
            board = level.GetNode<SoundBoard>("Audio");
            QuietArchers(level);
            c.Player.InputLocked = true;
            await Pass(c, () => level.GetNode<RoofPursuit>("Pursuit").Running, 14);
            await c.Frames(3);
            c.Check("the pursuers shout as they set out", Played(board, SoundBoard.ShoutKey) == 1, $"{Played(board, SoundBoard.ShoutKey)}");
        }
        finally { GameState.Instance.CommitProfile(before); }
    }

    /// <summary>Walking, jumping, landing and sliding are four different bodies; the node the guards read does not lean.</summary>
    private static async Task RoofsBodyReads(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            RooftopsLevel level = await LoadRoofs(c, "cutpurse");
            PlayerController p = c.Player;
            var poses = p.GetNode<BodyPoses>("BodyPoses");
            var trunk = p.GetNode<Node3D>("Visual/Trunk");
            var arm = p.GetNode<Node3D>("Visual/Trunk/ArmLeft");
            Transform3D rest = trunk.Transform;
            PutOnRoof(c, OnRoof(c, 7f, -7f));
            await c.Frames(10);
            for (int i = 0; i < 40; i++)
            {
                PressTowards(Vector3.Right);
                await c.Frames(1);
            }
            c.Check("walking: as always", poses.Now == BodyPoses.Pose.None && !arm.Visible && trunk.Transform.IsEqualApprox(rest));
            Input.ActionPress(InputActions.Jump);
            await c.Frames(3);
            Input.ActionRelease(InputActions.Jump);
            bool spring = false, fall = false, land = false, upright = true;
            for (int i = 0; i < 90; i++)
            {
                await c.Frames(1);
                spring |= poses.Now == BodyPoses.Pose.Spring && arm.Visible;
                fall |= poses.Now == BodyPoses.Pose.Fall && arm.Visible;
                land |= poses.Now == BodyPoses.Pose.Land;
                upright &= Mathf.Abs(p.Visual.Rotation.X) < 1e-4f && Mathf.Abs(p.Visual.Rotation.Z) < 1e-4f;
                if (land) ReleaseMovement();
            }
            ReleaseMovement();
            c.Check("a jump: the spring, the arms wide, the knees at the landing", spring && fall && land, $"spring {spring}, fall {fall}, land {land}");
            c.Check("then as before", poses.Now == BodyPoses.Pose.None && !arm.Visible && trunk.Transform.IsEqualApprox(rest));
            PutOnRoof(c, new Vector3(10f, 5.05f, -3.7f));
            bool slides = false, back = false;
            for (int i = 0; i < 24; i++)
            {
                await c.Frames(1);
                slides |= poses.Now == BodyPoses.Pose.Slide && arm.Visible;
                back |= p.Sliding && trunk.GlobalBasis.Y.Dot(p.Drift.Normalized()) < -0.3f;
                upright &= Mathf.Abs(p.Visual.Rotation.X) < 1e-4f && Mathf.Abs(p.Visual.Rotation.Z) < 1e-4f;
            }
            c.Check("on the tiles: arms out, the chest up the slope", slides && back, $"slides {slides}, leans back {back}");
            c.Check("the body the guards look at never leans", upright);
        }
        finally { GameState.Instance.CommitProfile(before); }
    }

    /// <summary>The men of the watch keep their eyes on him while they see him; they look around only when they have stopped.</summary>
    private static async Task RoofsWatchLooksAtHim(ScenarioContext c)
    {
        CharacterProfile before = GameState.Instance.Profile.Clone();
        try
        {
            RooftopsLevel level = await LoadRoofs(c, "cutpurse", threats: true);
            QuietArchers(level);
            level.GetNode<FallZone>("FallZone").ProcessMode = Node.ProcessModeEnum.Disabled;
            c.Player.InputLocked = true;
            var pursuit = level.GetNode<RoofPursuit>("Pursuit");
            var man = pursuit.GetNode<LanternBearer>("First");
            Vector3 open = OnRoof(c, 0f, -9f), hidden = new(0f, 0.05f, 0f);
            PutOnRoof(c, open);
            await Pass(c, () => pursuit.Running, 14);
            pursuit.LetGo();   // nobody is taken: the test lasts as long as it needs
            int sees = 0, eyes = 0, around = 0, running = 0;
            float held = 0f;
            for (int i = 0; i < 60 * 9 && !level.GetNode<LevelAttempt>("Attempt").Over; i++)
            {
                Vector3 spot = i is > 90 and < 330 ? hidden : open;
                if (ScenarioContext.Flat(c.Player.GlobalPosition, spot) > 0.5f) PutOnRoof(c, spot);
                Vector3 from = man.GlobalPosition;
                await c.Frames(1);
                bool moved = man.GlobalPosition.DistanceTo(from) > 0.01f;
                held = man.LooksAt != null ? held + (float)ScenarioContext.Step : 0f;
                if (held > 0.5f)
                {
                    sees++;
                    Vector3 to = c.Player.GlobalPosition - man.GlobalPosition;
                    if (new Vector2(to.X, to.Z).Normalized().Dot(new Vector2(man.Looking.X, man.Looking.Z).Normalized()) > 0.95f) eyes++;
                }
                if (pursuit.Lost && moved) running++;
                if (man.LooksAround && moved) around++;
            }
            c.Check("while he is seen, their eyes are on him", sees > 60 && eyes > 0.95 * sees, $"{eyes} of {sees} steps");
            c.Check("lost, but on the move: nobody plays the search", running > 60 && around == 0, $"{running} steps on the move, {around} in the pose");

            // At the end of the path they really stop.
            PutOnRoof(c, hidden);
            await Pass(c, () => man.LooksAround, 60);
            c.Check("stopped, they look around with the lantern up", man.LooksAround && pursuit.Travelled >= pursuit.RouteLength - 0.01f, FormattableString.Invariant($"{pursuit.Travelled:0.0} of {pursuit.RouteLength:0.0} m"));
        }
        finally { GameState.Instance.CommitProfile(before); }
    }
}

using Godot;

namespace ThePaleStitch.Actors;

/// <summary>
/// Someone of the house who sleeps (M2.8, CR-003, Design n. 4 §3 D): the maid in
/// the kitchen. Asleep she only hears; woken she lights a candle, goes to look
/// and screams if she sees a man in the light. She thinks with a
/// <see cref="SleeperBrain"/>; her numbers are in <c>sleeper.tres</c>. She is not of the
/// watch: she is not in <see cref="Watchman.Group"/> and has no companions.
///
/// Until the level calls <see cref="BeginTheNight"/> she does nothing and hears
/// nothing, so the street before the house is played without her.
/// </summary>
public partial class Sleeper : Actor
{
    /// <summary>Scene group of the people of the house.</summary>
    public const string Group = "household";

    /// <summary>Her mind, for the level and the scenarios.</summary>
    public SleeperBrain Sleep => (SleeperBrain)Brain;

    /// <summary>What she looks like and where her eyes are, pose by pose.</summary>
    public SleeperBody Pose { get; private set; }

    public StateKind Current => Brain.CurrentKind;

    /// <summary>Her part has begun: she hears, and she may wake.</summary>
    public bool Playing { get; private set; }

    /// <summary>She has screamed in the trap: a line of the script, nobody reacts.</summary>
    public bool ScreamedInTheTrap { get; private set; }

    public override bool Attentive => Playing;

    public override void _Ready()
    {
        AddToGroup(Group);
        base._Ready();
        Pose = Get<SleeperBody>();
        SetPhysicsProcess(false);
    }

    /// <summary>The house begins: from now on she sleeps lightly. A second call does nothing.</summary>
    public void BeginTheNight()
    {
        if (Playing || ScreamedInTheTrap) return;
        Playing = true;
        SetPhysicsProcess(true);
    }

    /// <summary>
    /// Moment F: the bell has woken her, she sits on her pallet and screams. Only
    /// a line of text: she no longer hears or sees, lights no candle and tells no one.
    /// </summary>
    public void ScreamInTheTrap()
    {
        Playing = false;
        ScreamedInTheTrap = true;
        SetPhysicsProcess(false);
        Sleep.BackOnThePallet();
        Pose.Take(SleeperPose.Sitting);
        Get<MarkComponent>()?.Scream();
    }

    /// <summary>The <c>!</c> of her scream in the trap goes out (M2.23).</summary>
    public void EndTheScreamSign()
    {
        if (ScreamedInTheTrap) Get<MarkComponent>()?.Clear();
    }
}

using System;

namespace ThePaleStitch.Rules;

/// <summary>
/// Pure arithmetic of the pursuers on the roofs (M2.14, CR-064; Design n. 6
/// §5): they follow a written path, no navigation. Out of sight for a while they
/// slow down and search; seen again, they run. The numbers are in
/// <c>shared/level_kit/pursuit/*.tres</c>. No Godot types, no state; covered by unit tests.
/// </summary>
public static class PursuitRules
{
    /// <summary>Seconds without sight after a step: zero as soon as they see.</summary>
    public static float Unseen(float unseen, bool seen, float dt) => seen ? 0f : unseen + dt;

    /// <summary>Whether they have lost their man: out of sight for at least <paramref name="patience"/> seconds.</summary>
    public static bool Lost(float unseen, float patience) => unseen >= patience;

    /// <summary>Their speed, m/s.</summary>
    public static float Speed(bool lost, float run, float search) => lost ? search : run;

    /// <summary>Metres along the path after a step, never past its end.</summary>
    public static float Advance(float travelled, float speed, float dt, float length) =>
        Math.Clamp(travelled + speed * dt, travelled, MathF.Max(travelled, length));

    /// <summary>
    /// A start that leaves a man <paramref name="length"/> metres along the path <paramref name="lead"/>
    /// seconds before they are on him (M2.15, the checkpoint at the drain): the
    /// metres already run and the seconds still to wait. They are on him
    /// <paramref name="reach"/> metres before that place.
    /// </summary>
    public static (float Travelled, float Delay) Lead(float length, float reach, float speed, float lead)
    {
        float run = MathF.Max(0f, length - reach), covers = MathF.Max(0f, speed * lead);
        return covers <= run ? (run - covers, 0f) : (0f, lead - run / speed);
    }

    /// <summary>
    /// Where <paramref name="travelled"/> metres fall on a path: the leg and
    /// the share of it, from the metres at which each point stands
    /// (<paramref name="marks"/>, growing, the first is 0).
    /// </summary>
    public static (int Leg, float Share) Locate(ReadOnlySpan<float> marks, float travelled)
    {
        if (marks.Length < 2) return (0, 0f);
        int leg = 0;
        while (leg < marks.Length - 2 && travelled >= marks[leg + 1]) leg++;
        float length = marks[leg + 1] - marks[leg];
        return (leg, length > 0f ? Math.Clamp((travelled - marks[leg]) / length, 0f, 1f) : 1f);
    }

    /// <summary>One step of men who follow traces: how far along, how long they have listened, which way they search, and what they are doing.</summary>
    public readonly record struct Trail(float Travelled, float Listened, int Way, bool Listening, bool Searching);

    /// <summary>
    /// Men who follow traces (M2.25, D-65): at a run to <paramref name="trace"/>, either way
    /// along the path; there they stand <paramref name="listen"/> seconds; then they search the
    /// path at <paramref name="search"/> m/s, turning back at its ends.
    /// </summary>
    public static Trail Follow(float travelled, float trace, float listened, float listen, float run, float search, int way, float length, float dt)
    {
        float left = trace - travelled;
        if (MathF.Abs(left) > run * dt) return new Trail(travelled + MathF.Sign(left) * run * dt, 0f, left < 0f ? -1 : 1, false, false);
        if (listened < listen) return new Trail(Math.Clamp(trace, 0f, length), listened + dt, way, true, false);
        float to = travelled + way * search * dt;
        if (to >= length) way = -1;
        else if (to <= 0f) way = 1;
        return new Trail(Math.Clamp(to, 0f, length), listened, way, false, true);
    }
}

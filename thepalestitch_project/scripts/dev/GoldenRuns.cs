using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace ThePaleStitch.Dev;

/// <summary>
/// Reference games (CR-028, decision D-21). The playability bench records,
/// for every route and seed, the outcome and the story of the attempt in
/// <c>dev/golden/&lt;platform&gt;/&lt;route&gt;.json</c>, versioned with the code.
///
/// Where a file for the current platform exists, a refactor must reproduce
/// it exactly, seed by seed (guardrail G2). Without one, the file of another
/// platform is used and only the success rate is compared (floating point may
/// differ between platforms), within ±5 points or one game, whichever is
/// larger. Pass <c>--update-golden</c> to the scenario runner to record the
/// files of the current platform again after an accepted gameplay change.
/// </summary>
public static class GoldenRuns
{
    public sealed record Game(int Seed, bool Succeeded, double Seconds, string Story);

    public sealed record File(string Route, string Platform, string Godot, List<Game> Games);

    private const string Dir = "res://dev/golden";
    private const double RateTolerance = 0.05;   // D-21, other platforms
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static bool Updating => OS.GetCmdlineUserArgs().Contains("--update-golden");

    private static string Platform => OS.GetName().ToLowerInvariant().Replace(' ', '_');

    private static string PathOf(string platform, string route) => ProjectSettings.GlobalizePath($"{Dir}/{platform}/{route}.json");

    /// <summary>The file of this platform if any, otherwise the first one of another platform.</summary>
    private static string Find(string route)
    {
        string own = PathOf(Platform, route);
        if (System.IO.File.Exists(own)) return own;
        string root = ProjectSettings.GlobalizePath(Dir);
        if (!System.IO.Directory.Exists(root)) return null;
        foreach (string dir in System.IO.Directory.GetDirectories(root).OrderBy(d => d))
        {
            string other = System.IO.Path.Combine(dir, route + ".json");
            if (System.IO.File.Exists(other)) return other;
        }
        return null;
    }

    /// <summary>Record or compare the games of one route; adds the checks to the scenario.</summary>
    public static void Verify(ScenarioContext c, string route, IReadOnlyList<Game> games)
    {
        var current = new File(route, Platform, (string)Engine.GetVersionInfo()["string"],
            games.Select(g => g with { Seconds = Math.Round(g.Seconds, 1) }).ToList());

        if (Updating)
        {
            string path = PathOf(Platform, route);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            System.IO.File.WriteAllText(path, JsonSerializer.Serialize(current, Json));
            c.Note($"partite di riferimento registrate: {path}");
            return;
        }

        string found = Find(route);
        if (found == null)
        {
            c.Check($"{route}: reference games exist (CR-028)", false, $"missing {Dir}/<platform>/{route}.json: run with --update-golden");
            return;
        }

        File golden = JsonSerializer.Deserialize<File>(System.IO.File.ReadAllText(found))!;
        var bySeed = golden.Games.ToDictionary(g => g.Seed);
        var compared = current.Games.Where(g => bySeed.ContainsKey(g.Seed)).ToList();
        var changed = compared.Where(g => bySeed[g.Seed] != g).Select(g => g.Seed).ToList();

        if (golden.Platform == current.Platform)
        {
            c.Check($"{route}: same games as the reference, seed by seed (D-21)", changed.Count == 0 && compared.Count > 0,
                changed.Count == 0 ? $"{compared.Count} games identical" : $"changed seeds: {string.Join(", ", changed)}");
            foreach (int seed in changed)
                c.Note($"  seme {seed}: era «{Describe(bySeed[seed])}», ora «{Describe(current.Games.First(g => g.Seed == seed))}»");
        }
        else
        {
            double was = compared.Count(g => bySeed[g.Seed].Succeeded) / (double)Math.Max(1, compared.Count);
            double now = compared.Count(g => g.Succeeded) / (double)Math.Max(1, compared.Count);
            double tolerance = Math.Max(RateTolerance, 1.0 / Math.Max(1, compared.Count));
            c.Check($"{route}: success rate as the reference (D-21, recorded on {golden.Platform})",
                Math.Abs(now - was) <= tolerance + 1e-9, $"{now:P0} now, {was:P0} in the reference, tolerance {tolerance:P0}");
            if (changed.Count > 0) c.Note($"  {changed.Count} partite diverse nel dettaglio (atteso tra piattaforme diverse)");
        }
    }

    private static string Describe(Game g) => $"{(g.Succeeded ? "riuscita" : "fallita")} in {g.Seconds:0.0} s: {g.Story}";
}

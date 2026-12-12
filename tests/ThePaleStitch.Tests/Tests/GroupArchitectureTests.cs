using System.IO;
using System.Text.RegularExpressions;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// ORDINE M1.7, A11 (Architecture §13.7): the alert network passes only what the
/// senses give. The register of the companions, the component that shouts and
/// listens, and the rules of the group know nothing of the player, nor of what
/// the senses perceive: no guard learns where the intruder is from a companion.
/// And they draw no random number (G8).
/// </summary>
public class GroupArchitectureTests
{
    private static string Code(string file)
    {
        string path = Path.Combine(Repo.Project, file);
        Assert.True(File.Exists(path), $"{file} is missing: update the rule if it moved");
        return File.ReadAllText(path);
    }

    [Theory]
    [InlineData("shared/actors/AlertNetwork.cs")]
    [InlineData("shared/actors/components/AlliesComponent.cs")]
    [InlineData("shared/rules/GroupRules.cs")]
    public void The_alert_network_knows_no_player(string file)
    {
        Match m = Regex.Match(Code(file), @"\bPlayer\w*\b|\bIPerceivable\b|\bPerceivables\b|\bTarget\b", RegexOptions.IgnoreCase);
        Assert.True(!m.Success, $"{file} mentions {m.Value}");
    }

    [Theory]
    [InlineData("shared/actors/AlertNetwork.cs")]
    [InlineData("shared/actors/components/AlliesComponent.cs")]
    [InlineData("shared/rules/GroupRules.cs")]
    public void The_alert_network_draws_no_random_number(string file)
    {
        Match m = Regex.Match(Code(file), @"\bRandom\b|\bRunSeed\b|\bGD\.Rand\w*|\bRandf\b|\bRandi\b");
        Assert.True(!m.Success, $"{file} uses {m.Value}");
    }
}

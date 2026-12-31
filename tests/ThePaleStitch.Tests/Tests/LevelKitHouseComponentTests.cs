using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ThePaleStitch.Tests.Framework;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>
/// M2.4, step 4: the components of the house (DoorLeaf, PeepHole, LevelExit)
/// and the two surfaces of the stairs (S4). The components need Godot, so their
/// behaviour is played by the scenarios of step 7; here the contracts that can
/// be read from the sources.
/// </summary>
public class LevelKitHouseComponentTests
{
    private static string Source(string file) => File.ReadAllText(Path.Combine(Repo.Project, "shared", "level_kit", file));

    [Fact]
    public void Stair_surfaces_are_appended_and_the_old_ones_keep_their_values()
    {
        // The scenes store the surface as its index: the existing values must not move (S4).
        string text = Source("SurfaceZone.cs");
        string body = Regex.Match(text, @"public enum SurfaceType\s*\{([^}]*)\}").Groups[1].Value;
        var names = Regex.Matches(body, @"^\s*(\w+),", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal("Cobble, Straw, Gravel, Wood, Mud, CreakingWood, WallWood, Tiles, Water", string.Join(", ", names));
    }

    [Theory]
    [InlineData("Straw", "0.45f")]
    [InlineData("Mud", "0.70f")]
    [InlineData("Cobble", "1.00f")]
    [InlineData("Wood", "1.25f")]
    [InlineData("Gravel", "1.60f")]
    [InlineData("CreakingWood", "1.60f")]
    [InlineData("WallWood", "0.70f")]
    [InlineData("Tiles", "1.00f")]
    [InlineData("Water", "1.50f")]
    public void Each_surface_has_its_loudness(string surface, string value)
    {
        Assert.True(Regex.IsMatch(Source("SurfaceZone.cs"), $@"SurfaceType\.{surface} => {Regex.Escape(value)},"), $"{surface} is not {value}");
    }

    [Theory]
    [InlineData("DoorLeaf.cs", @"class DoorLeaf : StaticBody3D, IDoor")]
    [InlineData("PeepHole.cs", @"class PeepHole : Interactable")]
    [InlineData("LevelExit.cs", @"class LevelExit : Interactable")]
    public void Components_have_their_base(string file, string declaration) =>
        Assert.Contains(declaration, Source(file));

    [Fact]
    public void The_keyhole_does_not_touch_the_camera_rig()
    {
        // ORDINE M2.4 §4.4: no change to CameraRig, the keyhole uses a camera of its own.
        Assert.False(Source("PeepHole.cs").Contains("CameraRig"), "PeepHole uses CameraRig");
    }

    [Fact]
    public void The_door_makes_no_noise()
    {
        // The sound of doors is M2.10's: the leaf only stops blocking.
        Assert.False(Source("DoorLeaf.cs").Contains("NoiseBus"), "DoorLeaf makes noise");
    }
}

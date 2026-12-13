using ThePaleStitch.Core;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>Rules of the checkpoint memory (M2.6, D-12, D-41).</summary>
public class CheckpointsTests
{
    private const string Yard = "res://dev/scenes/GroupYard.tscn";
    private const string Prologue = "res://levels/prologue/thepalestitch_prologue.tscn";
    private const string Menu = "res://frontend/menu/MainMenu.tscn";

    public CheckpointsTests() => Checkpoints.Clear();

    [Fact]
    public void Holds_nothing_at_first()
    {
        Assert.True(Checkpoints.Current is null);
        Assert.True(Checkpoints.For(Yard) is null);
    }

    [Fact]
    public void Records_a_reached_section()
    {
        Checkpoints.Reach(Yard, "middle", 0);
        Assert.Equal("middle", Checkpoints.For(Yard));
        Assert.Equal(new SectionStart(Yard, "middle", 0), Checkpoints.Current);
    }

    [Fact]
    public void Gives_nothing_for_another_scene()
    {
        Checkpoints.Reach(Yard, "middle", 0);
        Assert.True(Checkpoints.For(Prologue) is null);
    }

    [Fact]
    public void Moves_forward_to_a_later_section()
    {
        Checkpoints.Reach(Yard, "middle", 0);
        Checkpoints.Reach(Yard, "exit", 1);
        Assert.Equal("exit", Checkpoints.For(Yard));
    }

    [Fact]
    public void Does_not_regress_to_an_earlier_section()
    {
        Checkpoints.Reach(Yard, "middle", 0);
        Checkpoints.Reach(Yard, "exit", 1);
        Checkpoints.Reach(Yard, "middle", 0);
        Assert.Equal("exit", Checkpoints.For(Yard));
    }

    [Fact]
    public void Reaching_the_same_section_again_changes_nothing()
    {
        Checkpoints.Reach(Yard, "exit", 1);
        Checkpoints.Reach(Yard, "exit", 1);
        Assert.Equal(new SectionStart(Yard, "exit", 1), Checkpoints.Current);
    }

    [Fact]
    public void Another_scene_replaces_the_checkpoint()
    {
        Checkpoints.Reach(Yard, "exit", 1);
        Checkpoints.Reach(Prologue, "house", 0);
        Assert.Equal("house", Checkpoints.For(Prologue));
        Assert.True(Checkpoints.For(Yard) is null);
    }

    [Fact]
    public void Survives_a_restart_of_the_same_scene()
    {
        Checkpoints.Reach(Yard, "middle", 0);
        Checkpoints.SceneChanging(Yard);
        Assert.Equal("middle", Checkpoints.For(Yard));
    }

    [Fact]
    public void Is_cleared_when_the_scene_changes()
    {
        Checkpoints.Reach(Yard, "middle", 0);
        Checkpoints.SceneChanging(Menu);
        Assert.True(Checkpoints.Current is null);
        Checkpoints.SceneChanging(Yard);
        Assert.True(Checkpoints.For(Yard) is null);
    }

    [Fact]
    public void Changing_scene_with_nothing_held_is_harmless()
    {
        Checkpoints.SceneChanging(Menu);
        Assert.True(Checkpoints.Current is null);
    }

    [Fact]
    public void Clear_forgets_it()
    {
        Checkpoints.Reach(Yard, "middle", 0);
        Checkpoints.Clear();
        Assert.True(Checkpoints.Current is null);
    }

    [Theory]
    [InlineData(null, "middle")]
    [InlineData("", "middle")]
    [InlineData(Yard, null)]
    [InlineData(Yard, "")]
    public void Ignores_an_empty_scene_or_section(string scene, string section)
    {
        Checkpoints.Reach(scene, section, 0);
        Assert.True(Checkpoints.Current is null);
    }
}

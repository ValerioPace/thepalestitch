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

    // D-46: the event that makes the save store write the slot.

    private static System.Collections.Generic.List<SectionStart> Listen(out System.Action<SectionStart> handler)
    {
        var raised = new System.Collections.Generic.List<SectionStart>();
        handler = raised.Add;
        Checkpoints.Reached += handler;
        return raised;
    }

    [Fact]
    public void Reached_is_raised_once_for_each_new_start()
    {
        var raised = Listen(out var handler);
        try
        {
            Checkpoints.Reach(Prologue, "house", 0);
            Checkpoints.Reach(Prologue, "trap", 1);
            Assert.Equal(2, raised.Count);
            Assert.Equal(new SectionStart(Prologue, "house", 0), raised[0]);
            Assert.Equal(new SectionStart(Prologue, "trap", 1), raised[1]);
        }
        finally { Checkpoints.Reached -= handler; }
    }

    [Fact]
    public void Reached_is_not_raised_for_the_same_start_nor_an_earlier_one()
    {
        Checkpoints.Reach(Prologue, "trap", 1);
        var raised = Listen(out var handler);
        try
        {
            Checkpoints.SceneChanging(Prologue);       // a restart after a capture...
            Checkpoints.Reach(Prologue, "trap", 1);    // ...declares the same section again
            Checkpoints.Reach(Prologue, "house", 0);
            Assert.Empty(raised);
        }
        finally { Checkpoints.Reached -= handler; }
    }

    [Fact]
    public void Reached_is_raised_for_another_scene()
    {
        Checkpoints.Reach(Yard, "exit", 1);
        var raised = Listen(out var handler);
        try
        {
            Checkpoints.Reach(Prologue, "house", 0);
            Assert.Equal(1, raised.Count);
        }
        finally { Checkpoints.Reached -= handler; }
    }

    [Fact]
    public void Restore_does_not_raise_Reached()
    {
        var raised = Listen(out var handler);
        try
        {
            Checkpoints.Restore(new SectionStart(Prologue, "house", 0));
            Assert.Equal("house", Checkpoints.For(Prologue));
            Checkpoints.Reach(Prologue, "house", 0);   // the level declares the restored section on load
            Assert.Empty(raised);
            Checkpoints.Reach(Prologue, "trap", 1);    // a later one is new
            Assert.Equal(1, raised.Count);
        }
        finally { Checkpoints.Reached -= handler; }
    }

    [Fact]
    public void Ignored_starts_do_not_raise_Reached()
    {
        var raised = Listen(out var handler);
        try
        {
            Checkpoints.Reach(null, "house", 0);
            Checkpoints.Reach(Prologue, "", 0);
            Assert.Empty(raised);
        }
        finally { Checkpoints.Reached -= handler; }
    }

    // M2.7: LevelAttempt.LeaveTo goes on to another scene without deleting the
    // save; the section the new scene enters on load is a new start, so the
    // slot is overwritten and the save is never missing.

    private const string Rooftops = "res://levels/prologue/rooftops.tscn";

    [Fact]
    public void Leaving_for_another_scene_makes_its_first_section_a_new_start()
    {
        Checkpoints.Reach(Prologue, "trap", 2);
        var raised = Listen(out var handler);
        try
        {
            Checkpoints.SceneChanging(Rooftops);       // SceneRouter.ChangeScene: the prologue's start is forgotten...
            Assert.True(Checkpoints.Current is null);
            Checkpoints.Reach(Rooftops, "roofs", 0);   // ...and the roofs, at order 0, are new all the same
            Assert.Equal(1, raised.Count);
            Assert.Equal(new SectionStart(Rooftops, "roofs", 0), raised[0]);
            Checkpoints.SceneChanging(Rooftops);       // a fall restarts the roofs...
            Checkpoints.Reach(Rooftops, "roofs", 0);   // ...without a new write
            Assert.Equal(1, raised.Count);
        }
        finally { Checkpoints.Reached -= handler; }
    }
}

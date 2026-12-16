using System;
using ThePaleStitch.Core;
using Xunit;

namespace ThePaleStitch.Tests;

/// <summary>Rules of the save file and of restoring a checkpoint from it (M2.12, D-46).</summary>
public class SaveRulesTests
{
    private const string Yard = "res://dev/scenes/GroupYard.tscn";
    private const string Prologue = "res://levels/prologue/thepalestitch_prologue.tscn";

    public SaveRulesTests() => Checkpoints.Clear();

    private static SaveGame Sample() => new()
    {
        GameVersion = "0.2.12",
        SavedAt = new DateTime(2026, 12, 16, 10, 30, 0, DateTimeKind.Utc),
        ScenePath = Prologue,
        SectionId = "yard",
        Order = 2,
        TradeId = "thief",
        CostumeId = "coat",
        DyeId = "ash",
        VisageId = "v1",
        Alias = "Wren",
        DifficultyPath = "res://shared/core/difficulty/normal.tres",
        Progression = 0.25f,
    };

    private static bool AlwaysKnown(SaveGame s) => true;

    [Fact]
    public void Round_trips_every_field()
    {
        SaveGame save = Sample();
        Assert.True(SaveRules.TryRead(SaveRules.Write(save), AlwaysKnown, out SaveGame read));
        Assert.Equal(save, read);
    }

    [Fact]
    public void Written_json_has_no_seed()
    {
        Assert.False(SaveRules.Write(Sample()).Contains("seed", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Another_version_is_no_save()
    {
        string json = SaveRules.Write(Sample() with { Version = SaveGame.CurrentVersion + 1 });
        Assert.False(SaveRules.TryRead(json, AlwaysKnown, out SaveGame read));
        Assert.True(read is null);
    }

    [Fact]
    public void Truncated_file_is_no_save()
    {
        string json = SaveRules.Write(Sample());
        Assert.False(SaveRules.TryRead(json.Substring(0, json.Length / 2), AlwaysKnown, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("[1,2]")]
    [InlineData("not json at all")]
    [InlineData("{\"Version\":\"one\"}")]
    public void Empty_or_foreign_text_is_no_save(string json)
    {
        Assert.False(SaveRules.TryRead(json, AlwaysKnown, out SaveGame read));
        Assert.True(read is null);
    }

    [Fact]
    public void Null_text_is_no_save()
    {
        Assert.False(SaveRules.TryRead(null, AlwaysKnown, out SaveGame read));
        Assert.True(read is null);
    }

    [Fact]
    public void Empty_required_fields_are_no_save()
    {
        Assert.False(SaveRules.TryRead(SaveRules.Write(Sample() with { SectionId = "" }), AlwaysKnown, out _));
        Assert.False(SaveRules.TryRead(SaveRules.Write(Sample() with { ScenePath = "" }), AlwaysKnown, out _));
        Assert.False(SaveRules.TryRead(SaveRules.Write(Sample() with { TradeId = "" }), AlwaysKnown, out _));
        Assert.False(SaveRules.TryRead(SaveRules.Write(Sample() with { DifficultyPath = "" }), AlwaysKnown, out _));
    }

    [Fact]
    public void Negative_order_is_no_save()
    {
        Assert.False(SaveRules.TryRead(SaveRules.Write(Sample() with { Order = -1 }), AlwaysKnown, out _));
    }

    [Fact]
    public void Empty_alias_is_allowed()
    {
        Assert.True(SaveRules.TryRead(SaveRules.Write(Sample() with { Alias = "" }), AlwaysKnown, out _));
    }

    [Fact]
    public void Unknown_ids_are_judged_by_the_caller()
    {
        string json = SaveRules.Write(Sample());
        Assert.False(SaveRules.TryRead(json, s => s.TradeId != "thief", out SaveGame read));
        Assert.True(read is null);
        Assert.True(SaveRules.TryRead(json, s => s.TradeId == "thief", out _));
    }

    [Fact]
    public void A_throwing_check_is_no_save()
    {
        Assert.False(SaveRules.TryRead(SaveRules.Write(Sample()), s => throw new InvalidOperationException(), out _));
    }

    [Fact]
    public void Builds_the_section_start()
    {
        Assert.Equal(new SectionStart(Prologue, "yard", 2), SaveRules.ToSectionStart(Sample()));
    }

    [Fact]
    public void Restore_puts_the_start_in_memory()
    {
        Checkpoints.Restore(SaveRules.ToSectionStart(Sample()));
        Assert.Equal("yard", Checkpoints.For(Prologue));
    }

    [Fact]
    public void Restore_on_the_same_scene_does_not_go_back()
    {
        Checkpoints.Reach(Prologue, "exit", 5);
        Checkpoints.Restore(new SectionStart(Prologue, "yard", 2));
        Assert.Equal("exit", Checkpoints.For(Prologue));
    }

    [Fact]
    public void Restore_on_another_scene_replaces_it()
    {
        Checkpoints.Reach(Yard, "exit", 5);
        Checkpoints.Restore(new SectionStart(Prologue, "yard", 0));
        Assert.Equal(new SectionStart(Prologue, "yard", 0), Checkpoints.Current);
    }
}

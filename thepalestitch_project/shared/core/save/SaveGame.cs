using System;

namespace ThePaleStitch.Core;

/// <summary>
/// The single save of the game (D-46): what is written to disk when the player
/// reaches a section start. Plain values only (ADR-022): no nodes, no
/// resources, no Godot types. It holds <b>no seed</b> (D-10): a restart from
/// the save rolls a new run seed. Anything else to save is a decision of the
/// client, not an addition to this record.
/// </summary>
public sealed record SaveGame
{
    /// <summary>The version of the file format written by this build.</summary>
    public const int CurrentVersion = 1;

    /// <summary>The format version; a file with another version is ignored.</summary>
    public int Version { get; init; } = CurrentVersion;

    /// <summary>The version of the game that wrote the file (informative).</summary>
    public string GameVersion { get; init; } = "";

    /// <summary>When the save was written, in UTC.</summary>
    public DateTime SavedAt { get; init; }

    /// <summary>The scene of the section start (<c>res://</c> path).</summary>
    public string ScenePath { get; init; } = "";

    /// <summary>The id of the <c>LevelSection</c> reached.</summary>
    public string SectionId { get; init; } = "";

    /// <summary>The order of the section along the level.</summary>
    public int Order { get; init; }

    /// <summary>The id of the chosen trade.</summary>
    public string TradeId { get; init; } = "";

    /// <summary>The id of the chosen costume.</summary>
    public string CostumeId { get; init; } = "";

    /// <summary>The id of the chosen dye.</summary>
    public string DyeId { get; init; } = "";

    /// <summary>The id of the chosen visage.</summary>
    public string VisageId { get; init; } = "";

    /// <summary>The alias typed by the player (may be empty).</summary>
    public string Alias { get; init; } = "";

    /// <summary>The resource path of the chosen <c>DifficultyDef</c>.</summary>
    public string DifficultyPath { get; init; } = "";

    /// <summary>The progression value of the run.</summary>
    public float Progression { get; init; }
}

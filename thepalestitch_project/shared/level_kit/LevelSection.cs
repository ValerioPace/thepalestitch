using Godot;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A declared section of a level (M2.4, G-3, ADR-023): the marker where the
/// player stands when the section starts, with an id the level knows. The
/// state at the start of a section (doors open, objective) is the level's to
/// apply, on <see cref="LevelAttempt.SectionStarted"/>. Sections are the
/// children of the node <see cref="LevelAttempt.SectionsPath"/> points to, in
/// order of play: the index among them is their order along the level.
/// </summary>
[GlobalClass]
public partial class LevelSection : Marker3D
{
    /// <summary>Id of the section (e.g. "house", "trap"); unique in the level.</summary>
    [Export] public string Id = "";
}

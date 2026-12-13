using System;

namespace ThePaleStitch.Render;

/// <summary>
/// The palette of the engraving look, proposal of the visual bible v0
/// (Design n. 3 §2), as sRGB hex strings: 16 entries a material can name
/// (<see cref="HatchRules.PaletteSize"/>). Entries <see cref="FirstSelfLit"/>
/// and above are flames: the screen pass shows them as they are, without
/// strokes. No Godot types: the unit tests read it.
/// </summary>
public static class EngravingPalette
{
    /// <summary>First entry drawn as a light source (flames).</summary>
    public const int FirstSelfLit = 14;

    /// <summary>Entry names, for the scene files and the report.</summary>
    public static readonly string[] Names =
    {
        "stone_1", "stone_2", "stone_3", "stone_4",
        "wood_1", "wood_2", "wood_3", "wood_4",
        "bone", "dried_blood", "dull_brass", "sick_green",
        "moon", "night", "flame", "flame_deep",
    };

    /// <summary>sRGB colours, same order as <see cref="Names"/>.</summary>
    public static readonly string[] Hex =
    {
        "5a5650", "4a4742", "3b3935", "2d2c29",
        "5c4a36", "4b3c2c", "3b2f23", "2c231a",
        "d9d2c0", "6e1414", "8a7444", "6f8f4a",
        "7f8ea3", "1b1f26", "e0a050", "b8642a",
    };

    /// <summary>Night (background), moon, flame, bone: the fixed inks of the screen pass.</summary>
    public const string Night = "0d0f12", Moon = "7f8ea3", Flame = "e0a050", Bone = "d9d2c0";

    /// <summary>Red, green, blue of a hex colour, 0..1 (sRGB).</summary>
    public static (float R, float G, float B) Rgb(string hex) =>
        (Convert.ToInt32(hex[..2], 16) / 255f, Convert.ToInt32(hex[2..4], 16) / 255f, Convert.ToInt32(hex[4..6], 16) / 255f);

    /// <summary>
    /// The entry nearest to an sRGB colour among the non-flame entries: how a
    /// graybox material is given a place in the palette.
    /// </summary>
    public static int Nearest(float r, float g, float b)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < FirstSelfLit; i++)
        {
            var (pr, pg, pb) = Rgb(Hex[i]);
            float d = (pr - r) * (pr - r) + (pg - g) * (pg - g) + (pb - b) * (pb - b);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return best;
    }
}

using System;
using ThePaleStitch.Rules;

namespace ThePaleStitch.Render;

/// <summary>
/// The pure rules of the light-driven hatching (M2.1, D-23, D-42, R1): which
/// hatch level a given light shows, and how a material tells the screen pass
/// its palette entry. No Godot types, so the unit tests compile it.
///
/// The two thresholds are <b>read</b> from <see cref="PerceptionRules"/>, the
/// same numbers the guards use to tell a dark part from a lit one: below
/// <see cref="PerceptionRules.MinSalience"/> a part cannot be made out (dense
/// hatching), at or above <see cref="PerceptionRules.LitAt"/> it is caught in
/// the light (no hatching), in between it is half-seen (medium hatching).
/// </summary>
public static class HatchRules
{
    /// <summary>Hatch level: no strokes (lit).</summary>
    public const int None = 0;
    /// <summary>Hatch level: one family of strokes (half light).</summary>
    public const int Medium = 1;
    /// <summary>Hatch level: crossed strokes (dark).</summary>
    public const int Dense = 2;

    /// <summary>Below this light the hatching is dense: the sensor's "cannot be made out".</summary>
    public static float DarkBelow => PerceptionRules.MinSalience;

    /// <summary>At or above this light there is no hatching: the sensor's "caught in the light".</summary>
    public static float LitAt => PerceptionRules.LitAt;

    /// <summary>
    /// Half width of the cross-fade at each band edge, in units of light. A
    /// rendering number (not a game number): it keeps a flickering torch from
    /// popping the strokes on and off, and it is the tolerance of the pixel
    /// check A2 at the band edges.
    /// </summary>
    public const float EdgeBlend = 0.02f;

    /// <summary>Number of palette entries a material can name.</summary>
    public const int PaletteSize = 16;

    /// <summary>Hatch level of a summed light, 0..1 (the value the <c>LightSensor</c> measures).</summary>
    public static int Level(float light) => light < DarkBelow ? Dense : light < LitAt ? Medium : None;

    /// <summary>
    /// The light the <c>LightSensor</c> measures at a point, from the
    /// contributions of each light that reaches it: ambient floor plus the
    /// sum, clamped to 0..1.
    /// </summary>
    public static float Summed(float ambientFloor, ReadOnlySpan<float> contributions)
    {
        float sum = ambientFloor;
        foreach (float c in contributions) sum += c;
        return Math.Clamp(sum, 0f, 1f);
    }

    /// <summary>
    /// Candidate (a) of the technical trial (revision 3): a material's
    /// <c>light()</c> sees one light at a time, so the level can only come
    /// from the brightest single light (plus the floor). Kept to show why it
    /// was rejected (ADR-025): with overlapping lights it disagrees with the
    /// sensor, which sums.
    /// </summary>
    public static int PerLightLevel(float ambientFloor, ReadOnlySpan<float> contributions)
    {
        float best = 0f;
        foreach (float c in contributions) best = MathF.Max(best, c);
        return Level(Math.Clamp(ambientFloor + best, 0f, 1f));
    }

    /// <summary>
    /// Light of a lamp at <paramref name="distance"/>: the curve of
    /// <c>LightSensor</c> (energy × weight × (1 − d/r)², zero beyond the
    /// range). The world shader computes the same expression.
    /// </summary>
    public static float LampContribution(float energy, float weight, float distance, float range)
    {
        if (distance >= range) return 0f;
        float t = 1f - distance / range;
        return energy * weight * t * t;
    }

    /// <summary>
    /// Code a material writes in the blue channel: palette entry, plus 16 when
    /// the surface is a character (sparser strokes, outline, never the dense
    /// world hatching). Centred in its bucket so 8-bit buffers keep it.
    /// </summary>
    public static float EncodeCode(int paletteEntry, bool character)
    {
        int code = Math.Clamp(paletteEntry, 0, PaletteSize - 1) + (character ? PaletteSize : 0);
        return (code + 0.5f) / (2 * PaletteSize);
    }

    /// <summary>Inverse of <see cref="EncodeCode"/>.</summary>
    public static (int PaletteEntry, bool Character) DecodeCode(float blue)
    {
        int code = Math.Clamp((int)MathF.Floor(blue * 2 * PaletteSize), 0, 2 * PaletteSize - 1);
        return (code % PaletteSize, code >= PaletteSize);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// The ASCII stand-ins the card draws for the characters a font lacks (spec 4.4, F16): − ″ — → · become
/// "-", "\"", "-", "->" and "-".
/// </summary>
internal sealed class GlyphFallback
{
    private static readonly (char Glyph, string StandIn)[] StandIns =
    [
        ('\u2212', "-"),
        ('\u2033', "\""),
        ('\u2014', "-"),
        ('\u2192', "->"),
        ('\u00B7', "-"),
    ];

    private readonly (char Glyph, string StandIn)[] missing;

    private GlyphFallback((char Glyph, string StandIn)[] missing)
    {
        this.missing = missing;
    }

    /// <summary>The fallback for a font, given whether it has a character.</summary>
    public static GlyphFallback For(Func<char, bool> fontHas) =>
        new([.. StandIns.Where(standIn => !fontHas(standIn.Glyph))]);

    /// <summary>The characters the font lacks, for the log.</summary>
    public IEnumerable<char> Missing => missing.Select(standIn => standIn.Glyph);

    public string Apply(string text)
    {
        foreach ((char glyph, string standIn) in missing)
        {
            text = text.Replace(glyph.ToString(), standIn, StringComparison.Ordinal);
        }

        return text;
    }
}

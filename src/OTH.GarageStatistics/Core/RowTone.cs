using System;
using System.Globalization;

namespace OTH.GarageStatistics.Core;

/// <summary>How a data row's preview reads: better, worse, or just different (spec 6.10).</summary>
internal enum RowTone
{
    Neutral,
    Gain,
    Loss,
}

/// <summary>Which way a data row's number is better, and the tone of a preview text against the current one.</summary>
internal enum RowDirection
{
    /// <summary>A change is neither good nor bad: drivetrain, gears, tires.</summary>
    None,

    /// <summary>More is better: power, torque.</summary>
    Higher,

    /// <summary>Less is better: weight.</summary>
    Lower,
}

internal static class RowTones
{
    /// <summary>The tone of a preview text, from the leading number of each text; neutral when either has none.</summary>
    public static RowTone Of(RowDirection direction, string current, string preview)
    {
        if (direction == RowDirection.None
            || LeadingNumber(current) is not { } before
            || LeadingNumber(preview) is not { } after
            || before == after)
        {
            return RowTone.Neutral;
        }

        bool higher = after > before;
        return higher == (direction == RowDirection.Higher) ? RowTone.Gain : RowTone.Loss;
    }

    /// <summary>The number a text starts with: an optional "−" or "-", then digits and dots; null when there is none.</summary>
    public static double? LeadingNumber(string text)
    {
        int index = 0;
        bool negative = false;
        if (text.StartsWith(DisplayFormat.Minus, StringComparison.Ordinal) || text.StartsWith('-'))
        {
            negative = true;
            index = 1;
        }

        int start = index;
        while (index < text.Length && text[index] is (>= '0' and <= '9') or '.')
        {
            index++;
        }

        if (!double.TryParse(text.AsSpan(start, index - start), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double number))
        {
            return null;
        }

        return negative ? -number : number;
    }
}

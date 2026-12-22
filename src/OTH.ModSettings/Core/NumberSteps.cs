using System;
using System.Globalization;

namespace OTH.ModSettings.Core;

/// <summary>The steps a number moves by, and how it is written and read.</summary>
internal static class NumberSteps
{
    private const double StepsInRange = 25;
    // A range this narrow is walked one by one when the setting is a whole number.
    private const double UnitStepWidth = 40;
    // Absorbs the noise of a float setting: 0.7f is 0.699999988.
    private const double Tolerance = 1e-4;

    /// <summary>A round step (1, 2 or 5 times a power of ten) for the bounds, or for the default without bounds.</summary>
    public static double For(bool whole, (double Min, double Max)? range, double defaultValue)
    {
        double raw;
        if (range is { } bounds)
        {
            double width = bounds.Max - bounds.Min;
            if (whole && width <= UnitStepWidth)
            {
                return 1;
            }

            raw = width / StepsInRange;
        }
        else
        {
            raw = defaultValue == 0 ? 0.1 : Math.Abs(defaultValue) / StepsInRange;
        }

        double step = Round(raw);
        return whole ? Math.Max(1, step) : step;
    }

    /// <summary>The next multiple of the step above or below the value, kept in the bounds.</summary>
    public static double Move(double value, int direction, double step, (double Min, double Max)? range)
    {
        double position = value / step;
        double next = direction > 0 ? Math.Floor(position + Tolerance) + 1 : Math.Ceiling(position - Tolerance) - 1;
        // The product of a step such as 0.1 is not exact: 3 * 0.1 is 0.30000000000000004.
        return Clamp(Math.Round(next * step, Decimals(step)), range);
    }

    /// <summary>The multiple of the step nearest to a place on the bar, from 0 to 1; the ends give the bounds.</summary>
    public static double At(double fraction, double step, (double Min, double Max) range)
    {
        if (fraction <= 0)
        {
            return range.Min;
        }

        if (fraction >= 1)
        {
            return range.Max;
        }

        double raw = range.Min + (fraction * (range.Max - range.Min));
        return Clamp(Math.Round(Math.Round(raw / step) * step, Decimals(step)), range);
    }

    public static double Clamp(double value, (double Min, double Max)? range) =>
        range is { } bounds ? Math.Clamp(value, bounds.Min, bounds.Max) : value;

    public static string Format(double value, bool french)
    {
        // Four decimals: a float shows its own digits, not the noise of its double.
        string text = value.ToString("0.####", CultureInfo.InvariantCulture);
        return french ? text.Replace('.', ',') : text;
    }

    /// <summary>The number of a typed text, with a dot or a comma; null when it is none.</summary>
    public static double? Parse(string text) =>
        double.TryParse(
            text.Trim().Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
            out double value) && double.IsFinite(value)
            ? value
            : null;

    private static double Round(double raw)
    {
        double power = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double factor = raw / power;
        double nice = factor < 1.5 ? 1 : factor < 3.5 ? 2 : factor < 7.5 ? 5 : 10;
        return Math.Round(nice * power, 10);
    }

    private static int Decimals(double step) => Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9) + 1, 0, 10);
}

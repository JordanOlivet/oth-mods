using System;
using System.Globalization;

namespace OTH.GarageStatistics.Core;

internal enum Units
{
    Metric,
    Imperial,
}

/// <summary>
/// The card's texts for numbers (spec 6.11): the language's decimal separator, no thousands separator, rounding half away from
/// zero, the minus sign U+2212, −0 shown as 0, and "—" with no unit for a value that is not finite.
/// </summary>
internal sealed class DisplayFormat(Units units, CardTexts texts)
{
    public const string Unknown = "—";
    public const string Minus = "−";

    private const double KilowattToMetricHorsepower = 1.35962;
    private const double KilowattToHorsepower = 1.34102;
    private const double NewtonMetreToPoundFoot = 0.737562;
    private const double KilogramToPound = 2.20462;
    private const double KilometreToMile = 0.621371;
    private const double MetreToInch = 39.3701;
    private const double MetreToFoot = 3.28084;
    private const double NewtonsPerTonneForce = 9806.65;
    private const double NewtonToPoundForce = 0.224809;

    public Units Units { get; } = units;

    /// <summary>The words of the card's language.</summary>
    public CardTexts Texts { get; } = texts;

    private bool Imperial => Units == Units.Imperial;

    /// <summary>"Imperial" in any case gives imperial units; any other text metric (spec 5).</summary>
    public static Units ParseUnits(string? text) =>
        string.Equals(text?.Trim(), "Imperial", StringComparison.OrdinalIgnoreCase) ? Units.Imperial : Units.Metric;

    /// <summary>A number with the given decimals, or "—" when it is not finite.</summary>
    public string Number(double value, int decimals)
    {
        if (!double.IsFinite(value))
        {
            return Unknown;
        }

        double rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        if (rounded == 0)
        {
            rounded = 0; // −0 and the negatives that round to it read as 0
        }

        string text = rounded.ToString(decimals == 0 ? "0" : "0." + new string('0', decimals), CultureInfo.InvariantCulture);
        text = text.Replace('.', Texts.DecimalSeparator);
        return text.StartsWith('-') ? Minus + text[1..] : text;
    }

    public string Power(double kilowatts) => Imperial
        ? WithUnit(kilowatts * KilowattToHorsepower, 0, " hp")
        : WithUnit(kilowatts * KilowattToMetricHorsepower, 0, Texts.MetricHorsepower);

    public string Torque(double newtonMetres) => Imperial
        ? WithUnit(newtonMetres * NewtonMetreToPoundFoot, 0, " lb-ft")
        : WithUnit(newtonMetres, 0, " Nm");

    public string Weight(double kilograms) => Imperial
        ? WithUnit(kilograms * KilogramToPound, 0, " lb")
        : WithUnit(kilograms, 0, " kg");

    public string Speed(double kmh) => Imperial ? WithUnit(kmh * KilometreToMile, 0, " mph") : WithUnit(kmh, 0, " km/h");

    /// <summary>The speed's number alone, as a gear chip shows it.</summary>
    public string SpeedNumber(double kmh) => Number(Imperial ? kmh * KilometreToMile : kmh, 0);

    /// <summary>The speed unit's name, for the gear speeds heading.</summary>
    public string SpeedUnit => Imperial ? "mph" : "km/h";

    /// <summary>A short length: ground clearance, CoG height, tire width.</summary>
    public string Length(double metres) => Imperial
        ? WithUnit(metres * MetreToInch, 1, " in")
        : WithUnit(metres * 100, 0, " cm");

    public string TurningRadius(double metres) => Imperial
        ? WithUnit(metres * MetreToFoot, 1, " ft")
        : WithUnit(metres, 1, " m");

    public string WinchForce(double newtons) => Imperial
        ? WithUnit(newtons * NewtonToPoundForce, 0, " lbf")
        : WithUnit(newtons / NewtonsPerTonneForce, 1, " t");

    public string WinchRange(double metres) => Imperial
        ? WithUnit(metres * MetreToFoot, 0, " ft")
        : WithUnit(metres, 0, " m");

    public string Angle(double degrees) => WithUnit(degrees, 0, "°");

    /// <summary>The wheel diameter in inches and centimetres, the same in both unit systems: "31.5″ (80 cm)".</summary>
    public string Tires(double diameterMetres)
    {
        if (!double.IsFinite(diameterMetres))
        {
            return Unknown;
        }

        string inches = Number(diameterMetres * MetreToInch, 1);
        if (inches.EndsWith(Texts.DecimalSeparator + "0", StringComparison.Ordinal))
        {
            inches = inches[..^2];
        }

        return $"{inches}″ ({Number(diameterMetres * 100, 0)} cm)";
    }

    /// <summary>The Driving tab's tire row: the diameter, then the width when known.</summary>
    public string TiresWithWidth(double diameterMetres, double? widthMetres) =>
        widthMetres is { } width ? $"{Tires(diameterMetres)} · {Length(width)}" : Tires(diameterMetres);

    /// <summary>"—" without a winch, else its force, then its range when known.</summary>
    public string Winch(double maxTensionNewtons, double? rangeMetres)
    {
        if (!(maxTensionNewtons > 0))
        {
            return Unknown;
        }

        string force = WinchForce(maxTensionNewtons);
        return rangeMetres is { } range ? $"{force} · {WinchRange(range)}" : force;
    }

    /// <summary>"F 52% / R 48%" from the front share in percent, "—" when it is not finite.</summary>
    public string WeightSplit(double frontPercent)
    {
        if (!double.IsFinite(frontPercent))
        {
            return Unknown;
        }

        int front = (int)Math.Round(frontPercent, MidpointRounding.AwayFromZero);
        return Texts.WeightSplit(Number(front, 0), Number(100 - front, 0));
    }

    /// <summary>"4x4 part-time + low range", or its short form "4x4 PT + low" while comparing.</summary>
    public string Drivetrain(DriveKind drive, bool hasLowRange, bool shortForm)
    {
        string text = drive switch
        {
            DriveKind.FourWheelPartTime => Texts.PartTime(shortForm),
            DriveKind.FourWheelFullTime => Texts.FullTime(shortForm),
            _ => "4x2",
        };
        return hasLowRange ? text + Texts.LowRange(shortForm) : text;
    }

    public string Differential(DifferentialKind differential) => differential switch
    {
        DifferentialKind.Open => Texts.DifferentialOpen,
        DifferentialKind.Locked => Texts.DifferentialLocked,
        DifferentialKind.LimitedSlip => Texts.DifferentialLimitedSlip,
        _ => Unknown,
    };

    private string WithUnit(double value, int decimals, string unit)
    {
        string number = Number(value, decimals);
        return number == Unknown ? Unknown : number + unit;
    }
}

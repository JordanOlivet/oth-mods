using System;
using System.Globalization;

namespace OTH.GarageStatistics.Core;

/// <summary>A color with its alpha, 0..1 each.</summary>
internal readonly record struct Rgba(double R, double G, double B, double A = 1)
{
    /// <summary>"#RRGGBB" as an opaque color.</summary>
    public static Rgba FromHex(string hex) => new(
        Channel(hex, 1), Channel(hex, 3), Channel(hex, 5));

    public static Rgba White(double alpha) => new(1, 1, 1, alpha);

    public static Rgba Black(double alpha) => new(0, 0, 0, alpha);

    /// <summary>The perceived brightness, 0.299 r + 0.587 g + 0.114 b.</summary>
    public double Luminance => 0.299 * R + 0.587 * G + 0.114 * B;

    /// <summary>"#RRGGBB", the alpha left out: the form a rich text color tag takes.</summary>
    public string Hex => $"#{Byte(R):X2}{Byte(G):X2}{Byte(B):X2}";

    /// <summary>The color with each channel multiplied, opaque.</summary>
    public Rgba Scaled(double factor) => new(R * factor, G * factor, B * factor);

    private static int Byte(double channel) => (int)Math.Round(Math.Clamp(channel, 0, 1) * 255, MidpointRounding.AwayFromZero);

    private static double Channel(string hex, int start) =>
        int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
}

/// <summary>The card's fixed colors (spec 4.4).</summary>
internal static class CardColors
{
    public static readonly Rgba Accent = Rgba.FromHex("#F2CF3C");
    public static readonly Rgba GainFill = Rgba.FromHex("#73D36B");
    public static readonly Rgba LossFill = Rgba.FromHex("#E2614F");
    public static readonly Rgba GainText = Rgba.FromHex("#8BE083");
    public static readonly Rgba LossText = Rgba.FromHex("#EE7B69");
    public static readonly Rgba CompareFill = Rgba.FromHex("#6FB6FF");
    public static readonly Rgba CompareText = Rgba.FromHex("#8CC5FF");
    public static readonly Rgba Ink = Rgba.FromHex("#222222");
    public static readonly Rgba BarTrack = Rgba.White(0.13);
    public static readonly Rgba Divider = Rgba.White(0.18);
    public static readonly Rgba Pill = Rgba.White(0.14);
    public static readonly Rgba InactiveTab = Rgba.Black(0.32);
    public static readonly Rgba KeyCap = Rgba.White(0.24);
    public static readonly Rgba PlainPanel = new(0.07, 0.086, 0.11, 0.8);

    /// <summary>Drawn over the game's own panel background, which lets the garage's decorations show behind the texts.</summary>
    public static readonly Rgba Shade = new(0.05, 0.035, 0.025, 0.72);

    /// <summary>The text color the card uses when the game's own is too dark to read on the panel.</summary>
    public static readonly Rgba ReadableText = Rgba.FromHex("#ECEBE5");

    private const double DarkLuminance = 0.4;
    private const double DimShare = 0.85;

    /// <summary>A text color taken from the game's style: opaque, or the readable one when it is too dark.</summary>
    public static Rgba TextFrom(Rgba gameColor) =>
        gameColor.Luminance < DarkLuminance ? ReadableText : gameColor with { A = 1 };

    public static Rgba Dim(Rgba primary) => primary.Scaled(DimShare);
}

/// <summary>
/// The card's sizes, in the canvas's units, from the body font size fs (spec 4.4). Positions are from the card's
/// top-left corner, y downwards.
/// </summary>
internal sealed record CardMetrics
{
    public const double Width = 585;
    public const double Padding = 22;
    public const double InnerWidth = Width - 2 * Padding;
    public const double MaxHeight = 600;

    /// <summary>The card's top-right corner sits this far left of the menu's top-right corner.</summary>
    public const double OffsetLeft = 73;

    /// <summary>The card's top-right corner sits this far below the menu's top-right corner.</summary>
    public const double OffsetDown = 134;

    public const double DividerHeight = 2;

    private const double MinBodySize = 18;
    private const double MaxBodySize = 22;

    private CardMetrics(double bodySize)
    {
        Fs = bodySize;
    }

    /// <summary>The metrics for the game's body font size, clamped to 18..22; 18 for a size that is not a number.</summary>
    public static CardMetrics For(double bodyFontSize) =>
        new(double.IsFinite(bodyFontSize) ? Math.Clamp(bodyFontSize, MinBodySize, MaxBodySize) : MinBodySize);

    /// <summary>The body font size every other size derives from.</summary>
    public double Fs { get; }

    public double BarRow => Units(1.55);

    public double SpecRow => Units(1.4);

    public double PillHeight => Units(1.45);

    public double TitleBand => Units(1.25);

    public double NameBand => Units(1.5);

    public double Header => TitleBand + NameBand;

    public double Gap => Units(0.6);

    /// <summary>A multiple of fs rounded to whole units, half away from zero.</summary>
    public double Units(double multiple) => Math.Round(multiple * Fs, MidpointRounding.AwayFromZero);
}

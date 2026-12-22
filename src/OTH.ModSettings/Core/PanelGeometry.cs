using System;

namespace OTH.ModSettings.Core;

/// <summary>What of the panel is under the mouse.</summary>
internal enum HitZone
{
    None,
    Mod,

    /// <summary>A setting's name, or a line without a value.</summary>
    Label,
    LeftArrow,
    Value,
    RightArrow,
}

/// <summary>The line under the mouse, by its place in its whole list, and how far across its value's bar, from 0 to 1.</summary>
internal readonly record struct PanelHit(HitZone Zone, int Index = -1, double Fraction = 0);

/// <summary>
/// The panel's places, in units of a screen 1080 high, from its top left corner. They are the game's settings pages':
/// rows 42 apart from 141 down.
/// </summary>
internal static class PanelGeometry
{
    public const float ScreenHeight = 1080;
    public const float Top = 141;
    public const float RowHeight = 40;
    public const float RowPitch = RowHeight + 2;
    public const float ModsX = 78;
    public const float ModsWidth = 352;
    public const float SettingsX = 446;
    public const float SettingsWidth = 820;
    public const int ModSlots = 19;
    public const int SettingSlots = 14;

    /// <summary>Within a row: the value's place, its arrows at both ends, and the bar between them.</summary>
    public const float ValueWidth = 330;
    public const float ValueX = SettingsWidth - ValueWidth - 12;
    public const float ArrowSize = 18;
    public const float BarInset = 40;

    /// <summary>What is at that point, with the first line each list shows.</summary>
    public static PanelHit At(double x, double y, int firstMod, int firstRow)
    {
        double down = y - Top;
        int slot = (int)Math.Floor(down / RowPitch);
        // The gap between two rows belongs to none.
        if (down < 0 || down - (slot * RowPitch) >= RowHeight)
        {
            return default;
        }

        if (x >= ModsX && x < ModsX + ModsWidth && slot < ModSlots)
        {
            return new PanelHit(HitZone.Mod, firstMod + slot);
        }

        double across = x - SettingsX;
        if (across < 0 || across >= SettingsWidth || slot >= SettingSlots)
        {
            return default;
        }

        HitZone zone = across < ValueX ? HitZone.Label
            : across < ValueX + BarInset ? HitZone.LeftArrow
            : across < ValueX + ValueWidth - BarInset ? HitZone.Value
            : HitZone.RightArrow;
        return new PanelHit(zone, firstRow + slot, FractionAt(x));
    }

    /// <summary>How far across the values' bars that point is, held to their ends.</summary>
    public static double FractionAt(double x) =>
        Math.Clamp((x - SettingsX - ValueX - BarInset) / (ValueWidth - (2 * BarInset)), 0, 1);
}

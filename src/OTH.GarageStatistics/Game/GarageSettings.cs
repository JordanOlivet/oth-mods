using BepInEx.Configuration;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The mod's entries in <c>BepInEx/config/oth.garagestatistics.cfg</c> (spec 5, A.2): read at each use, so a change made
/// through a configurator applies at once; a hand edit of the file is read at the next start.
/// </summary>
internal sealed class GarageSettings(ConfigFile config)
{
    public const string DefaultKeyTabPerformance = "Digit1";
    public const string DefaultKeyTabDriving = "Digit2";
    public const string DefaultKeyCompare = "C";
    public const string DefaultKeyComparePrevious = "Comma";
    public const string DefaultKeyCompareNext = "Period";
    public const string DefaultKeyCogMarker = "B";
    public const string DefaultPadTab = "rightStickButton";
    public const string DefaultPadCompare = "selectButton";

    public ConfigEntry<bool> Enabled { get; } = config.Bind("Card", "Enabled", true, "Show the performance card in the mechanic menu.");

    public ConfigEntry<string> Units { get; } = config.Bind("Card", "Units", "Metric", "Metric or Imperial");

    public ConfigEntry<bool> CompareStockVsStock { get; } = config.Bind(
        "Card", "CompareStockVsStock", true, "While comparing, a car highlighted in the car selection is shown in stock form too.");

    public ConfigEntry<string> KeyTabPerformance { get; } = config.Bind(
        "Keys", "KeyTabPerformance", DefaultKeyTabPerformance, "Show the Performance tab of the card (Unity Key name)");

    public ConfigEntry<string> KeyTabDriving { get; } = config.Bind(
        "Keys", "KeyTabDriving", DefaultKeyTabDriving, "Show the Driving tab of the card (Unity Key name)");

    public ConfigEntry<string> KeyCompare { get; } = config.Bind(
        "Keys", "KeyCompare", DefaultKeyCompare, "Turn the car comparison on or off (Unity Key name)");

    public ConfigEntry<string> KeyComparePrevious { get; } = config.Bind(
        "Keys", "KeyComparePrev", DefaultKeyComparePrevious, "Previous car to compare with (Unity Key name)");

    public ConfigEntry<string> KeyCompareNext { get; } = config.Bind(
        "Keys", "KeyCompareNext", DefaultKeyCompareNext, "Next car to compare with (Unity Key name)");

    public ConfigEntry<string> KeyCogMarker { get; } = config.Bind(
        "Keys", "KeyCogMarker", DefaultKeyCogMarker, "Pin the center-of-gravity marker on the car (Unity Key name)");

    public ConfigEntry<string> PadTab { get; } = config.Bind(
        "Pad", "PadTab", DefaultPadTab,
        "Pad button: tap switches the card tab, hold pins the center-of-gravity marker (Unity Gamepad control name)");

    public ConfigEntry<string> PadCompare { get; } = config.Bind(
        "Pad", "PadCompare", DefaultPadCompare,
        "Pad button: tap picks the next car to compare with (off, every car, off), hold turns the comparison off (Unity Gamepad control name)");

    public ConfigEntry<float> HoldSeconds { get; } = config.Bind(
        "Pad", "HoldSeconds", 0.5f, "Seconds a pad button has to be held to count as a hold (0.2 to 3)");

    public ConfigEntry<string> LastCompareCarId { get; } = config.Bind(
        "Remembered", "LastCompareCarId", "", "The car last compared with, written by the mod when the menu closes.");

    public ConfigEntry<bool> CogMarkerPinned { get; } = config.Bind(
        "Remembered", "CogMarkerPinned", false,
        "Whether the center-of-gravity marker shows on both tabs, written by the mod when the menu closes.");
}

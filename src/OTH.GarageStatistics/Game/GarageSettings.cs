using BepInEx.Configuration;
using OTH.Settings;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The mod's entries in <c>BepInEx/config/oth.garagestatistics.cfg</c> (spec 5, A.2): read at each use, so a change made
/// in OTH.ModSettings' panel, which reads their tags (ADR-020), applies at once; a hand edit of the file is read at the next start.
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

    public ConfigEntry<bool> Enabled { get; } = config.Bind(
        "Card", "Enabled", true, Described(
            "Show the performance card in the mechanic menu.",
            new ModSettingTag
            {
                Name = "Performance card",
                NameFr = "Fiche de performances",
                SectionFr = "Fiche",
                DescriptionFr = "Affiche la fiche de performances dans le menu du mécanicien.",
            }));

    public ConfigEntry<string> Units { get; } = config.Bind(
        "Card", "Units", "Metric", Described(
            "Metric or Imperial",
            new ModSettingTag
            {
                NameFr = "Unités",
                DescriptionFr = "Unités de la fiche.",
                Choices = ["Metric", "Imperial"],
                ChoicesFr = ["Métriques", "Impériales"],
            }));

    public ConfigEntry<bool> CompareStockVsStock { get; } = config.Bind(
        "Card", "CompareStockVsStock", true, Described(
            "While comparing, a car highlighted in the car selection is shown in stock form too.",
            new ModSettingTag
            {
                Name = "Compare stock cars",
                NameFr = "Comparer les voitures d'origine",
                DescriptionFr = "Pendant une comparaison, la voiture surlignée dans le choix des voitures est montrée elle aussi sans ses améliorations.",
            }));

    public ConfigEntry<string> KeyTabPerformance { get; } = config.Bind(
        "Keys", "KeyTabPerformance", DefaultKeyTabPerformance, Described(
            "Show the Performance tab of the card (Unity Key name)",
            new ModSettingTag
            {
                Name = "Performance tab",
                NameFr = "Onglet Performance",
                SectionFr = "Touches",
                DescriptionFr = "Affiche l'onglet Performance de la fiche.",
                Kind = "key",
                Where = ["garage"],
            }));

    public ConfigEntry<string> KeyTabDriving { get; } = config.Bind(
        "Keys", "KeyTabDriving", DefaultKeyTabDriving, Described(
            "Show the Driving tab of the card (Unity Key name)",
            new ModSettingTag
            {
                Name = "Driving tab",
                NameFr = "Onglet Driving",
                DescriptionFr = "Affiche l'onglet Driving (conduite) de la fiche.",
                Kind = "key",
                Where = ["garage"],
            }));

    public ConfigEntry<string> KeyCompare { get; } = config.Bind(
        "Keys", "KeyCompare", DefaultKeyCompare, Described(
            "Turn the car comparison on or off (Unity Key name)",
            new ModSettingTag
            {
                Name = "Compare cars",
                NameFr = "Comparer",
                DescriptionFr = "Active ou arrête la comparaison avec une autre voiture.",
                Kind = "key",
                Where = ["garage"],
            }));

    public ConfigEntry<string> KeyComparePrevious { get; } = config.Bind(
        "Keys", "KeyComparePrev", DefaultKeyComparePrevious, Described(
            "Previous car to compare with (Unity Key name)",
            new ModSettingTag
            {
                Name = "Previous car",
                NameFr = "Voiture précédente",
                DescriptionFr = "Compare avec la voiture précédente.",
                Kind = "key",
                Where = ["garage"],
            }));

    public ConfigEntry<string> KeyCompareNext { get; } = config.Bind(
        "Keys", "KeyCompareNext", DefaultKeyCompareNext, Described(
            "Next car to compare with (Unity Key name)",
            new ModSettingTag
            {
                Name = "Next car",
                NameFr = "Voiture suivante",
                DescriptionFr = "Compare avec la voiture suivante.",
                Kind = "key",
                Where = ["garage"],
            }));

    public ConfigEntry<string> KeyCogMarker { get; } = config.Bind(
        "Keys", "KeyCogMarker", DefaultKeyCogMarker, Described(
            "Pin the center-of-gravity marker on the car (Unity Key name)",
            new ModSettingTag
            {
                Name = "Center of gravity marker",
                NameFr = "Repère du centre de gravité",
                DescriptionFr = "Garde le repère du centre de gravité affiché sur la voiture.",
                Kind = "key",
                Where = ["garage"],
            }));

    public ConfigEntry<string> PadTab { get; } = config.Bind(
        "Pad", "PadTab", DefaultPadTab, Described(
            "Pad button: tap switches the card tab, hold pins the center-of-gravity marker (Unity Gamepad control name)",
            new ModSettingTag
            {
                Name = "Tab (held: marker)",
                NameFr = "Onglet (maintenu : repère)",
                SectionFr = "Manette",
                DescriptionFr = "Un appui change l'onglet de la fiche ; maintenu, il garde le repère du centre de gravité affiché.",
                Kind = "button",
                Where = ["garage"],
            }));

    public ConfigEntry<string> PadCompare { get; } = config.Bind(
        "Pad", "PadCompare", DefaultPadCompare, Described(
            "Pad button: tap picks the next car to compare with (off, every car, off), hold turns the comparison off (Unity Gamepad control name)",
            new ModSettingTag
            {
                Name = "Compare (held: stop)",
                NameFr = "Comparer (maintenu : arrêter)",
                DescriptionFr = "Un appui passe à la voiture suivante à comparer ; maintenu, il arrête la comparaison.",
                Kind = "button",
                Where = ["garage"],
            }));

    public ConfigEntry<float> HoldSeconds { get; } = config.Bind(
        "Pad", "HoldSeconds", 0.5f, Described(
            "Seconds a pad button has to be held to count as a hold (0.2 to 3)",
            new ModSettingTag
            {
                Name = "Hold time (s)",
                NameFr = "Durée d'un appui maintenu (s)",
                DescriptionFr = "Temps à partir duquel un bouton de la manette compte comme maintenu.",
                Min = 0.2,
                Max = 3,
                Step = 0.1,
            }));

    public ConfigEntry<string> LastCompareCarId { get; } = config.Bind(
        "Remembered", "LastCompareCarId", "", Described(
            "The car last compared with, written by the mod when the menu closes.",
            new ModSettingTag { Hidden = true }));

    public ConfigEntry<bool> CogMarkerPinned { get; } = config.Bind(
        "Remembered", "CogMarkerPinned", false, Described(
            "Whether the center-of-gravity marker shows on both tabs, written by the mod when the menu closes.",
            new ModSettingTag { Hidden = true }));

    private static ConfigDescription Described(string description, ModSettingTag tag) => new(description, null, tag);
}

using BepInEx.Configuration;
using OTH.Settings;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The mod's entries in <c>BepInEx/config/oth.garagestatistics.cfg</c> (spec 5, A.2): read at each use, so a change made
/// in OTH.ModSettings' panel, which reads their tags (ADR-020), applies at once; a hand edit of the file is read at the next start.
/// </summary>
internal sealed class GarageSettings(ConfigFile config)
{
    public const string DefaultKeyTab = "V";
    public const string DefaultKeyCompare = "C";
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

    public ConfigEntry<string> KeyTab { get; } = config.Bind(
        "Keys", "KeyTab", DefaultKeyTab, Described(
            "Switch between the card's two tabs (Unity Key name)",
            new ModSettingTag
            {
                Name = "Switch tab",
                NameFr = "Changer d'onglet",
                SectionFr = "Touches",
                DescriptionFr = "Passe d'un onglet de la fiche à l'autre.",
                Kind = "key",
                Where = ["garage"],
            }));

    public ConfigEntry<string> KeyCompare { get; } = config.Bind(
        "Keys", "KeyCompare", DefaultKeyCompare, Described(
            "Compare with the car highlighted in the car list, or stop comparing (Unity Key name)",
            new ModSettingTag
            {
                Name = "Compare cars",
                NameFr = "Comparer",
                DescriptionFr = "Compare avec la voiture surlignée dans la liste, ou arrête la comparaison.",
                Kind = "key",
                Where = ["garage"],
            }));

    public ConfigEntry<string> KeyCogMarker { get; } = config.Bind(
        "Keys", "KeyCogMarker", DefaultKeyCogMarker, Described(
            "Show or hide the center-of-gravity marker on the car you drive (Unity Key name)",
            new ModSettingTag
            {
                Name = "Center of gravity marker",
                NameFr = "Repère du centre de gravité",
                DescriptionFr = "Affiche ou cache le repère du centre de gravité sur la voiture que vous conduisez.",
                Kind = "key",
                Where = ["garage"],
            }));

    public ConfigEntry<string> PadTab { get; } = config.Bind(
        "Pad", "PadTab", DefaultPadTab, Described(
            "Pad button: tap switches the card tab, hold shows or hides the center-of-gravity marker (Unity Gamepad control name)",
            new ModSettingTag
            {
                Name = "Tab (held: marker)",
                NameFr = "Onglet (maintenu : repère)",
                SectionFr = "Manette",
                DescriptionFr = "Un appui change l'onglet de la fiche ; maintenu, il affiche ou cache le repère du centre de gravité.",
                Kind = "button",
                Where = ["garage"],
            }));

    public ConfigEntry<string> PadCompare { get; } = config.Bind(
        "Pad", "PadCompare", DefaultPadCompare, Described(
            "Pad button: tap compares with the car highlighted in the car list or stops comparing, hold turns the comparison off (Unity Gamepad control name)",
            new ModSettingTag
            {
                Name = "Compare (held: stop)",
                NameFr = "Comparer (maintenu : arrêter)",
                DescriptionFr = "Un appui compare avec la voiture surlignée dans la liste, ou arrête la comparaison ; maintenu, il l'arrête toujours.",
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
            "Whether the center-of-gravity marker shows, written by the mod when the menu closes.",
            new ModSettingTag { Hidden = true }));

    private static ConfigDescription Described(string description, ModSettingTag tag) => new(description, null, tag);
}

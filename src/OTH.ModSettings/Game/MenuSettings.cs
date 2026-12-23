using BepInEx.Configuration;
using OTH.Settings;

namespace OTH.ModSettings.Game;

/// <summary>The panel's own settings, shown in it like any mod's.</summary>
internal sealed class MenuSettings(ConfigFile config)
{
    public ConfigEntry<string> OpenKey { get; } = config.Bind(
        "General", "OpenKey", "F9",
        new ConfigDescription(
            "Key that opens and closes this panel, a name of Unity's Key enumeration, after Ctrl+, Shift+ or Alt+ if wanted. Empty: only the Mods button of the game's settings opens it.",
            null,
            new ModSettingTag
            {
                Name = "Open the panel",
                NameFr = "Ouvrir le panneau",
                DescriptionFr = "Touche qui ouvre et ferme ce panneau. Sans touche, seul le bouton « Mods » des paramètres du jeu l'ouvre.",
                Kind = "keys",
                CanBeEmpty = true,
            }));

    /// <summary>The settings the player marked, as <see cref="Core.Favorites"/> writes them (ADR-026).</summary>
    public ConfigEntry<string> Favorites { get; } = config.Bind(
        "General", "Favorites", "",
        new ConfigDescription(
            "The settings marked as favorites in the panel, each as mod/section/key, separated by semicolons. The panel writes it.",
            null,
            new ModSettingTag { Hidden = true }));
}

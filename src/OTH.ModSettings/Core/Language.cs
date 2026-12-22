using System;

namespace OTH.ModSettings.Core;

/// <summary>French when the game is in French, else English.</summary>
internal enum Language
{
    English,
    French,
}

/// <summary>The panel's own texts.</summary>
internal sealed class Texts(Language language)
{
    public Language Language { get; } = language;

    public bool French => Language == Language.French;

    public string Mods => Pick("Mods", "Mods");

    public string On => Pick("On", "Oui");

    public string Off => Pick("Off", "Non");

    public string Advanced => Pick("Advanced", "Avancé");

    public string NoSettings => Pick("This mod has no settings", "Ce mod n'a pas de réglages");

    public string Disabled => Pick("off", "désactivé");

    public string By => Pick("by", "par");

    public string Default => Pick("Default", "Par défaut");

    public string NeedsRestart => Pick("Applies at the next start of the game", "S'applique au prochain démarrage du jeu");

    public string None => Pick("None", "Aucune");

    public string Choose => Pick("Choose", "Choisir");

    public string Change => Pick("Change", "Modifier");

    public string Settings => Pick("Settings", "Réglages");

    public string Close => Pick("Close", "Fermer");

    public string Back => Pick("Back", "Retour");

    public string OtherMod => Pick("Other mod", "Autre mod");

    public static Language FromCode(string? localeCode) =>
        localeCode is not null && localeCode.StartsWith("fr", StringComparison.OrdinalIgnoreCase) ? Language.French : Language.English;

    public string Pick(string english, string french) => French ? french : english;
}

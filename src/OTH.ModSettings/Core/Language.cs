using System;
using System.Collections.Generic;

namespace OTH.ModSettings.Core;

/// <summary>French when the game is in French, else English.</summary>
internal enum Language
{
    English,
    French,
}

/// <summary>The panel's own texts.</summary>
internal sealed class Texts(Language language, ControlLabels? controls = null)
{
    public ControlLabels Controls { get; } = controls ?? new ControlLabels();

    public Language Language { get; } = language;

    public bool French => Language == Language.French;

    public string Mods => Pick("Mods", "Mods");

    public string On => Pick("On", "Oui");

    public string Off => Pick("Off", "Non");

    public string Advanced => Pick("Advanced", "Avancé");

    public string NoSettings => Pick("This mod has no settings", "Ce mod n'a pas de réglages");

    public string SettingsWhenOn => Pick("Its settings show once the game starts with it", "Ses réglages s'affichent une fois le jeu démarré avec lui");

    public string ModEnabled => Pick("Mod enabled", "Mod activé");

    public string SwitchDetail => Pick(
        "Turns the whole mod on or off, at the next start of the game.", "Active ou désactive le mod entier, au prochain démarrage du jeu.");

    public string SwitchFailed => Pick(
        "A mod's file could not be renamed: the game's log says why",
        "Le fichier d'un mod n'a pas pu être renommé : le journal du jeu dit pourquoi");

    public string By => Pick("by", "par");

    public string Default => Pick("Default", "Par défaut");

    public string NeedsRestart => Pick("Applies at the next start of the game", "S'applique au prochain démarrage du jeu");

    public string None => Pick("None", "Aucune");

    public string Choose => Pick("Choose", "Choisir");

    public string Change => Pick("Change", "Modifier");

    public string Settings => Pick("Settings", "Réglages");

    public string Close => Pick("Close", "Fermer");

    public string Back => Pick("Back", "Retour");

    // The footer's French texts are short: seven hints share one line at the keyboard.
    public string OtherMod => Pick("Other mod", "Mod");

    public string TypeValue => Pick("Type", "Saisir");

    public string Confirm => Pick("Confirm", "Valider");

    public string Cancel => Pick("Cancel", "Annuler");

    public string Reset => Pick("Default", "Défaut");

    public string ResetMod => Pick("Reset the mod", "Réinitialiser le mod");

    public string Restore => Pick("Undo", "Annuler");

    public string Before => Pick("Before", "Avant");

    public string TypeAtKeyboard => Pick("Type the value at the keyboard", "Saisis la valeur au clavier");

    public string NotANumber => Pick("This is not a number", "Ce n'est pas un nombre");

    public string Keys => Pick("Keys", "Touches");

    public string Search => Pick("Search", "Recherche");

    public string ToSearch => Pick("Search", "Rechercher");

    public string Favorite => Pick("Favorite", "Favori");

    public string Favorites => Pick("Favorites", "Favoris");

    public string Modified => Pick("Modified", "Modifiés");

    public string KeysOfEveryMod => Pick("The keys of every mod", "Les touches de tous les mods");

    public string SearchInEveryMod => Pick("By name, in every mod", "Par le nom, dans tous les mods");

    public string NoSearch => Pick("Type a part of a setting's name (F3)", "Tape une partie du nom d'un réglage (F3)");

    public string NothingFound => Pick("No setting has that name", "Aucun réglage ne porte ce nom");

    public string FavoritesOfEveryMod => Pick("The settings you marked, of every mod", "Les réglages que tu as marqués, de tous les mods");

    public string NoFavorite => Pick("No favorite yet: mark a setting from its mod", "Aucun favori : marque un réglage depuis son mod");

    public string ModifiedInEveryMod => Pick("The settings of every mod that differ from their default", "Les réglages de tous les mods qui diffèrent de leur valeur par défaut");

    public string NothingModified => Pick("Every setting is at its default", "Tous les réglages sont à leur valeur par défaut");

    public string ResetKeys => Pick("Reset these keys", "Réinitialiser ces touches");

    public string PressAKey => Pick("Press a key", "Appuie sur une touche");

    public string PressAButton => Pick("Press a button", "Appuie sur un bouton");

    public string WithModifiers => Pick("Ctrl, Shift or Alt can be held with it", "Tu peux y ajouter Ctrl, Maj ou Alt");

    public string NoKey => Pick("No key", "Aucune touche");

    public string Game => Pick("the game", "le jeu");

    public string ClashesWith => Pick("Conflict with", "Conflit avec");

    public string UsedElsewhere => Pick("No conflict, used on another screen by", "Pas gênant, sert sur un autre écran");

    /// <summary>Whether a mod is off, or changes at the next start; null for one that runs and stays.</summary>
    public string? StateOf(ModPage mod) => (mod.Disabled, mod.StartsNext) switch
    {
        (true, false) => Pick("off", "désactivé"),
        (true, true) => Pick("on at the next start", "activé au prochain démarrage"),
        (false, false) => Pick("off at the next start", "désactivé au prochain démarrage"),
        _ => null,
    };

    /// <summary>What a view gathers.</summary>
    public string DetailOf(ViewKind view) => view switch
    {
        ViewKind.Search => SearchInEveryMod,
        ViewKind.Favorites => FavoritesOfEveryMod,
        ViewKind.Modified => ModifiedInEveryMod,
        _ => KeysOfEveryMod,
    };

    /// <summary>What stands in place of the settings of a page that has none.</summary>
    public string EmptyOf(ModPage? page, string query) => page?.View?.Kind switch
    {
        ViewKind.Search => string.IsNullOrWhiteSpace(query) ? NoSearch : NothingFound,
        ViewKind.Favorites => NoFavorite,
        ViewKind.Modified => NothingModified,
        _ => page?.Disabled == true ? SettingsWhenOn : NoSettings,
    };

    public string ConfirmTurnOff(string mod) => Pick($"Turn off {mod}?", $"Désactiver {mod} ?");

    public string ConfirmTurnOn(string mod) => Pick($"Turn on {mod}?", $"Activer {mod} ?");

    public string Needs(IReadOnlyList<string> mods) => Pick(
        $"It needs {string.Join(", ", mods)}, which {(mods.Count == 1 ? "is" : "are")} off: confirming turns {(mods.Count == 1 ? "both" : "them all")} on.",
        $"Il lui faut {string.Join(", ", mods)}, qui {(mods.Count == 1 ? "est désactivé" : "sont désactivés")} : valider {(mods.Count == 1 ? "active les deux" : "les active tous")}.");

    public string NeededBy(IReadOnlyList<string> mods) => Pick(
        $"{string.Join(", ", mods)} {(mods.Count == 1 ? "needs" : "need")} it and will not work without it.",
        $"{string.Join(", ", mods)} en {(mods.Count == 1 ? "a" : "ont")} besoin et ne {(mods.Count == 1 ? "marchera" : "marcheront")} pas sans lui.");

    public string ConfirmKeysReset(string mod) => Pick($"Reset the keys of {mod}?", $"Réinitialiser les touches de {mod} ?");

    public string KeysResetScope(int count) => Pick(
        count == 1 ? "1 key goes back to its default." : $"{count} keys go back to their defaults.",
        count == 1 ? "1 touche revient à sa valeur par défaut." : $"{count} touches reviennent à leur valeur par défaut.");

    public string ConfirmReset(string mod) => Pick($"Reset {mod}?", $"Réinitialiser {mod} ?");

    public string ResetScope(int count) => Pick(
        count == 1 ? "1 setting goes back to its default. The keys do not change." : $"{count} settings go back to their defaults. The keys do not change.",
        count == 1 ? "1 réglage revient à sa valeur par défaut. Les touches ne changent pas." : $"{count} réglages reviennent à leur valeur par défaut. Les touches ne changent pas.");

    public static Language FromCode(string? localeCode) =>
        localeCode is not null && localeCode.StartsWith("fr", StringComparison.OrdinalIgnoreCase) ? Language.French : Language.English;

    public string Pick(string english, string french) => French ? french : english;
}

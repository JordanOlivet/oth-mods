using System;
using System.Linq;
using System.Text;

namespace OTH.ModSettings.Core;

/// <summary>
/// Finds settings by what the player typed: each word is somewhere in the setting's name, its name in the file, its
/// section or its mod's name, whatever the case and the accents. The descriptions are left out: they name other settings.
/// </summary>
internal sealed class SettingSearch
{
    // By hand, so it does not depend on the culture data of the runtime the game hosts.
    private const string Accented = "àâäáãåçéèêëíìîïñóòôöõúùûüýÿÀÂÄÁÃÅÇÉÈÊËÍÌÎÏÑÓÒÔÖÕÚÙÛÜÝŸ";
    private const string Plain = "aaaaaaceeeeiiiinooooouuuuyyaaaaaaceeeeiiiinooooouuuuyy";

    private readonly string[] words;

    public SettingSearch(string query)
    {
        words = Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    public bool Finds(ModPage mod, Setting setting)
    {
        if (words.Length == 0)
        {
            return false;
        }

        string? section = mod.Settings.FirstOrDefault(other => other.Category == setting.Category && other.SectionFr is not null)?.SectionFr;
        string names = Fold(string.Join('\n', mod.Name, setting.Name, setting.Id, Setting.Humanize(setting.Category), section));
        return words.All(word => names.Contains(word, StringComparison.Ordinal));
    }

    internal static string Fold(string text)
    {
        var folded = new StringBuilder(text.Length);
        foreach (char character in text)
        {
            int accent = Accented.IndexOf(character, StringComparison.Ordinal);
            folded.Append(accent >= 0 ? Plain[accent] : char.ToLowerInvariant(character));
        }

        return folded.Replace("œ", "oe").Replace("Œ", "oe").Replace("æ", "ae").Replace("Æ", "ae").ToString();
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using MelonLoader;
using MelonLoader.Preferences;
using OTH.ModSettings.Core;

namespace OTH.ModSettings.Game;

/// <summary>
/// The MelonLoader mods MelonBridge runs, and their entries. Every reference to MelonBridge's MelonLoader.dll lives in this
/// file, behind methods never inlined, so the plugin runs without it.
/// </summary>
internal static class MelonMods
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static List<LoadedMod> Loaded() =>
        [.. MelonMod.RegisteredMelons.Select(melon => new LoadedMod(melon.Info.Name, melon.Info.Name, melon.Info.Version, melon.Info.Author)
        {
            Assembly = melon.GetType().Assembly.GetName().Name,
        })];

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static List<IEntry> Entries() =>
        [.. MelonPreferences.Categories.SelectMany(category => category.Entries, (category, entry) => new MelonEntry(category, entry))];

    // Equal by category: MelonLoader writes a file category by category.
    private sealed record MelonFile(MelonPreferences_Category Category) : ISettingsFile
    {
        public string Name => $"the preferences of {Category.Identifier}";

        public void Save() => Category.SaveToFile(false);
    }

    private sealed class MelonEntry(MelonPreferences_Category category, MelonPreferences_Entry entry) : IEntry
    {
        public string Category => category.Identifier;

        public string Key => entry.Identifier;

        public string? DisplayName => entry.DisplayName;

        public string Description => entry.Description ?? "";

        public Type ValueType => entry.GetReflectedType();

        // Only the typed entry holds its default.
        public object? DefaultValue { get; } = entry.GetType().GetProperty("DefaultValue")?.GetValue(entry);

        public object? Value
        {
            get => entry.BoxedValue;
            set => entry.BoxedValue = value;
        }

        public bool HiddenByMod => category.IsHidden || entry.IsHidden;

        public (double Min, double Max)? Range { get; } = entry.Validator is IValueRange range
            ? (Convert.ToDouble(range.MinValue, CultureInfo.InvariantCulture), Convert.ToDouble(range.MaxValue, CultureInfo.InvariantCulture))
            : null;

        public IReadOnlyList<object>? AcceptedValues => null;

        public SettingFacts Tag => SettingFacts.None;

        public ISettingsFile File { get; } = new MelonFile(category);
    }
}

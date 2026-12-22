using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using OTH.ModSettings.Core;

namespace OTH.ModSettings.Game;

/// <summary>A BepInEx configuration file.</summary>
internal sealed class PluginFile(ConfigFile config) : ISettingsFile
{
    public ConfigFile Config { get; } = config;

    public string Name => Config.ConfigFilePath;

    public void Save() => Config.Save();
}

/// <summary>An entry of a BepInEx plugin.</summary>
internal sealed class PluginEntry(ConfigEntryBase entry, PluginFile file, Action<string> warn) : IEntry
{
    public string Category => entry.Definition.Section;

    public string Key => entry.Definition.Key;

    public string? DisplayName => null;

    public string Description => entry.Description.Description;

    public Type ValueType => entry.SettingType;

    public object? DefaultValue => entry.DefaultValue;

    public object? Value
    {
        get => entry.BoxedValue;
        set
        {
            // BepInEx writes the file at every value set: the panel writes it once the player stops (PendingSaves).
            bool saveOnSet = file.Config.SaveOnConfigSet;
            file.Config.SaveOnConfigSet = false;
            try
            {
                entry.BoxedValue = value;
            }
            finally
            {
                file.Config.SaveOnConfigSet = saveOnSet;
            }
        }
    }

    public bool HiddenByMod => false;

    public (double Min, double Max)? Range { get; } = RangeOf(entry.Description.AcceptableValues);

    public IReadOnlyList<object>? AcceptedValues { get; } = ValuesOf(entry.Description.AcceptableValues);

    public SettingFacts Tag { get; } = TagReader.Read(entry.Description.Tags ?? [], entry.SettingType, problem => warn($"{entry.Definition}: {problem}"));

    public ISettingsFile File => file;

    // AcceptableValueRange<T> has no untyped view of its bounds.
    private static (double Min, double Max)? RangeOf(AcceptableValueBase? accepted)
    {
        Type? type = accepted?.GetType();
        if (type is null || !type.IsGenericType || type.GetGenericTypeDefinition() != typeof(AcceptableValueRange<>))
        {
            return null;
        }

        return (Bound("MinValue"), Bound("MaxValue"));

        double Bound(string name) => Convert.ToDouble(type.GetProperty(name)!.GetValue(accepted), CultureInfo.InvariantCulture);
    }

    private static List<object>? ValuesOf(AcceptableValueBase? accepted)
    {
        Type? type = accepted?.GetType();
        return type is not null && type.IsGenericType && type.GetGenericTypeDefinition() == typeof(AcceptableValueList<>)
            ? [.. ((Array)type.GetProperty("AcceptableValues")!.GetValue(accepted)!).Cast<object>()]
            : null;
    }
}

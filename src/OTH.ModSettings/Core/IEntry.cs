using System;
using System.Collections.Generic;

namespace OTH.ModSettings.Core;

/// <summary>
/// One entry of a mod's settings as its loader declares it, BepInEx's or MelonLoader's: the boundary between the panel
/// and the two libraries.
/// </summary>
internal interface IEntry
{
    /// <summary>BepInEx's section, or MelonLoader's category identifier.</summary>
    string Category { get; }

    string Key { get; }

    /// <summary>The name the mod shows for it, null when it gives none but the key.</summary>
    string? DisplayName { get; }

    string Description { get; }

    Type ValueType { get; }

    object? DefaultValue { get; }

    /// <summary>The value in memory: setting it tells the mod, and writes no file.</summary>
    object? Value { get; set; }

    bool HiddenByMod { get; }

    (double Min, double Max)? Range { get; }

    /// <summary>The only values the entry takes, null when it does not list them.</summary>
    IReadOnlyList<object>? AcceptedValues { get; }

    SettingFacts Tag { get; }

    /// <summary>The file the entry is saved in, with others.</summary>
    ISettingsFile File { get; }
}

/// <summary>A settings file: every change to its entries is written by one save.</summary>
internal interface ISettingsFile
{
    string Name { get; }

    void Save();
}

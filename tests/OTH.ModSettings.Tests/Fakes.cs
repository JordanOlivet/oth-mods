using System;
using System.Collections.Generic;
using System.IO;
using OTH.ModSettings.Core;

namespace OTH.ModSettings.Tests;

internal sealed class FakeFile(string name = "a.cfg") : ISettingsFile
{
    public string Name { get; } = name;

    public int Saves { get; private set; }

    public bool Locked { get; set; }

    public void Save()
    {
        if (Locked)
        {
            throw new IOException("locked");
        }

        Saves++;
    }
}

internal sealed class FakeEntry(string id, object? value) : IEntry
{
    private object? current = value;

    public string Category { get; } = id.Split('/')[0];

    public string Key { get; } = id.Split('/')[1];

    public string? DisplayName { get; init; }

    public string Description { get; init; } = "";

    public Type ValueType { get; init; } = value?.GetType() ?? typeof(string);

    public object? DefaultValue { get; init; } = value;

    /// <summary>What the mod's own validator makes of a value.</summary>
    public Func<object?, object?> Validator { get; init; } = kept => kept;

    public object? Value
    {
        get => current;
        set => current = Validator(value);
    }

    public bool HiddenByMod { get; init; }

    public (double Min, double Max)? Range { get; init; }

    public IReadOnlyList<object>? AcceptedValues { get; init; }

    public SettingFacts Tag { get; init; } = SettingFacts.None;

    public ISettingsFile File { get; init; } = new FakeFile();
}

internal sealed class FakeModFile(bool enabled = true) : IModFile
{
    public bool Enabled { get; private set; } = enabled;

    public bool Locked { get; set; }

    public bool TrySetEnabled(bool enabled)
    {
        // As the disk: a DLL already renamed has no file of its former name.
        if (Locked || Enabled == enabled)
        {
            return false;
        }

        Enabled = enabled;
        return true;
    }
}

internal static class Make
{
    public static readonly Texts English = new(Language.English);

    public static readonly Texts French = new(Language.French);

    public static Setting Setting(FakeEntry entry, SettingFacts? facts = null, Texts? texts = null) =>
        new(entry, facts ?? SettingFacts.None, texts ?? English);

    public static ModPage Page(string id, params FakeEntry[] entries) =>
        new(id, id, "1.0", null, false, [.. System.Linq.Enumerable.Select(entries, entry => Setting(entry, entry.Tag))]);
}

using System.Collections.Generic;

namespace OTH.ModSettings.Core;

/// <summary>What the player asks of the panel, whatever the device.</summary>
internal enum PanelAction
{
    Up,
    Down,
    Left,
    Right,
    Accept,
    Back,
    PreviousMod,
    NextMod,

    /// <summary>The setting back to its default, or the whole mod from the mods list.</summary>
    Reset,

    /// <summary>The setting back to its value from before the panel opened.</summary>
    Restore,

    /// <summary>Marks the setting as a favorite, or takes the mark off.</summary>
    Favorite,

    /// <summary>Goes to the search and types there.</summary>
    Search,
}

internal enum PanelColumn
{
    Mods,
    Settings,
}

internal enum RowKind
{
    /// <summary>A section's title, never selected.</summary>
    Heading,

    /// <summary>Turns the mod on or off at the next start.</summary>
    Switch,
    Setting,

    /// <summary>Folds or unfolds the advanced settings.</summary>
    AdvancedFold,

    /// <summary>In the Keys view, resets the keys of the mod above.</summary>
    KeysReset,
}

/// <summary>One line of the settings list.</summary>
internal sealed record Row(RowKind Kind, string Text, Setting? Setting = null, ModPage? Owner = null)
{
    public bool Selectable => Kind != RowKind.Heading;

    /// <summary>Whether left and right change it.</summary>
    public bool Moves => Kind == RowKind.Switch || Setting?.Moves == true;
}

/// <summary>What the panel asks before it resets several settings, or turns a mod on or off with an effect on others.</summary>
internal sealed record PanelQuestion(string Title, string Detail, IReadOnlyList<Setting> Settings)
{
    /// <summary>The mods a yes turns on or off, in that order.</summary>
    public IReadOnlyList<ModPage> Turned { get; init; } = [];

    public bool On { get; init; }
}

/// <summary>
/// The other uses of a setting's key, each as "owner (action)": those that fire on a screen where it does too, and those
/// that never meet it.
/// </summary>
internal sealed record OtherUses(IReadOnlyList<string> Clashing, IReadOnlyList<string> Elsewhere)
{
    public static readonly OtherUses None = new([], []);
}

/// <summary>What an action did, for the caller to act on.</summary>
internal readonly record struct PanelEffect(bool Redraw, bool Close = false, IReadOnlyList<Setting>? Changed = null, bool FavoritesChanged = false);

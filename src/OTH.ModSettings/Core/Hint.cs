using System.Collections.Generic;

namespace OTH.ModSettings.Core;

/// <summary>A key or a pad button of a hint: its text, and for a pad the button's name in the game's icons.</summary>
internal sealed record HintCap(string Text, string? PadIcon = null);

/// <summary>One hint of the panel's footer: what to press, what it does, and the action a click on it plays.</summary>
internal sealed record Hint(IReadOnlyList<HintCap> Caps, string Label, PanelAction? Action = null);

/// <summary>The footer's hints, for the list the player is in and the device used last.</summary>
internal static class Hints
{
    public static IReadOnlyList<Hint> For(PanelState state, bool pad, Texts texts)
    {
        if (state.Capturing is { } waiting)
        {
            // A button of the pad is the value waited for: the keyboard alone cancels it.
            pad = pad && waiting.Kind == SettingKind.Key;
            return waiting.CanBeEmpty ? [Reset(texts.NoKey), Back(texts.Cancel)] : [Back(texts.Cancel)];
        }

        if (state.Line is not null || state.Question is not null)
        {
            return [Accept(texts.Confirm), Back(texts.Cancel)];
        }

        var hints = new List<Hint>();
        if (state.Column == PanelColumn.Mods)
        {
            bool search = state.Mod?.View?.Kind == ViewKind.Search;
            if (state.RowIndex >= 0)
            {
                // At the keyboard, Enter types the search: the arrow goes to what it found.
                hints.Add(search && !pad ? new Hint([new(">")], texts.Settings, PanelAction.Right) : Accept(texts.Settings));
            }

            if (state.ResetByMod.Count > 0)
            {
                hints.Add(Reset(texts.ResetMod));
            }

            // Typing needs the keyboard: the pad's player is not sent there.
            if (!pad)
            {
                hints.Add(new Hint([new(search ? texts.Pick("Enter", "Entrée") : "F3")], texts.ToSearch, PanelAction.Search));
            }

            hints.Add(Back(texts.Close));
            return hints;
        }

        Setting? setting = state.SelectedRow?.Setting;
        if (state.SelectedRow?.Moves == true)
        {
            hints.Add(new Hint(pad ? [new("D-pad", "DpadLR")] : [new("<"), new(">")], texts.Change));
        }

        if (setting?.IsKey == true || state.SelectedRow?.Kind == RowKind.KeysReset)
        {
            hints.Add(Accept(texts.Choose));
        }

        // Typing needs the keyboard: the pad's player is not sent there.
        if (!pad && setting?.Kind is (SettingKind.Number or SettingKind.Text))
        {
            hints.Add(Accept(texts.TypeValue));
        }

        if (setting is { IsDefault: false } && setting.Kind != SettingKind.ReadOnly)
        {
            hints.Add(Reset(texts.Reset));
        }

        if (setting?.IsChanged == true)
        {
            hints.Add(new Hint([pad ? new("Y", "ButtonNorth") : new(texts.Pick("Backspace", "Ret. arr."))], texts.Restore, PanelAction.Restore));
        }

        if (setting is not null)
        {
            hints.Add(new Hint([pad ? new("L3", "LeftStickPress") : new(texts.Pick("Ins", "Inser"))], texts.Favorite, PanelAction.Favorite));
        }

        hints.Add(new Hint(
            pad ? [new("LB", "LeftShoulder"), new("RB", "RightShoulder")] : [new(texts.Pick("Pg Up", "Pg préc.")), new(texts.Pick("Pg Dn", "Pg suiv."))],
            texts.OtherMod));
        hints.Add(Back(texts.Back));
        return hints;

        Hint Accept(string label) => new([pad ? new("A", "ButtonSouth") : new(texts.Pick("Enter", "Entrée"))], label, PanelAction.Accept);
        Hint Back(string label) => new([pad ? new("B", "ButtonEast") : new(texts.Pick("Esc", "Échap"))], label, PanelAction.Back);
        Hint Reset(string label) => new([pad ? new("X", "ButtonWest") : new(texts.Pick("Del", "Suppr"))], label, PanelAction.Reset);
    }
}

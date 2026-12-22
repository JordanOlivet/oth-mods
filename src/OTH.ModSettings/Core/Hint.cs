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
        if (state.Typing is not null || state.ConfirmsReset)
        {
            return [Accept(texts.Confirm), Back(texts.Cancel)];
        }

        var hints = new List<Hint>();
        if (state.Column == PanelColumn.Mods)
        {
            if (state.RowIndex >= 0)
            {
                hints.Add(Accept(texts.Settings));
            }

            if (state.ResetByMod.Count > 0)
            {
                hints.Add(Reset(texts.ResetMod));
            }

            hints.Add(Back(texts.Close));
            return hints;
        }

        Setting? setting = state.SelectedRow?.Setting;
        if (setting?.Moves == true)
        {
            hints.Add(new Hint(pad ? [new("D-pad", "DpadLR")] : [new("<"), new(">")], texts.Change));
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
            hints.Add(new Hint([pad ? new("Y", "ButtonNorth") : new(texts.Pick("Backspace", "Retour arr."))], texts.Restore, PanelAction.Restore));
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

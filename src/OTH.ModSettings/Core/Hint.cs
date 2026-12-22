using System.Collections.Generic;

namespace OTH.ModSettings.Core;

/// <summary>A key or a pad button of a hint: its text, and for a pad the button's name in the game's icons.</summary>
internal sealed record HintCap(string Text, string? PadIcon = null);

/// <summary>One hint of the panel's footer: what to press, and what it does.</summary>
internal sealed record Hint(IReadOnlyList<HintCap> Caps, string Label);

/// <summary>The footer's hints, for the list the player is in and the device used last.</summary>
internal static class Hints
{
    public static IReadOnlyList<Hint> For(PanelState state, bool pad, Texts texts)
    {
        HintCap back = pad ? new("B", "ButtonEast") : new(texts.Pick("Esc", "Échap"));
        if (state.Column == PanelColumn.Mods)
        {
            var close = new Hint([back], texts.Close);
            HintCap accept = pad ? new("A", "ButtonSouth") : new(texts.Pick("Enter", "Entrée"));
            return state.RowIndex >= 0 ? [new Hint([accept], texts.Settings), close] : [close];
        }

        var hints = new List<Hint>();
        if (state.SelectedRow?.Setting?.Moves == true)
        {
            hints.Add(new Hint(pad ? [new("D-pad", "DpadLR")] : [new("<"), new(">")], texts.Change));
        }

        hints.Add(new Hint(
            pad ? [new("LB", "LeftShoulder"), new("RB", "RightShoulder")] : [new(texts.Pick("Pg Up", "Pg préc.")), new(texts.Pick("Pg Dn", "Pg suiv."))],
            texts.OtherMod));
        hints.Add(new Hint([back], texts.Back));
        return hints;
    }
}

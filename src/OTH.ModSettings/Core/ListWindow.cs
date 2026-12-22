using System;

namespace OTH.ModSettings.Core;

/// <summary>Which lines of a list fit on screen: the window moves only as far as the selected line needs.</summary>
internal sealed class ListWindow(int size)
{
    public int Size { get; } = size;

    public int First { get; private set; }

    /// <summary>Follows the selection; a list's first selectable line shows the headings above it too.</summary>
    public void Follow(int selected, int count, int firstSelectable)
    {
        int first = First;
        if (selected >= 0)
        {
            first = Math.Min(first, selected <= firstSelectable ? 0 : selected);
            first = Math.Max(first, selected - Size + 1);
        }

        First = Math.Clamp(first, 0, Math.Max(0, count - Size));
    }
}

using OTH.ModSettings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace OTH.ModSettings.Game;

/// <summary>A thin bar beside a list, shown when the list is longer than its window.</summary>
internal sealed class ScrollMark
{
    private const float Width = 4;

    private readonly Image track;
    private readonly Image thumb;
    private readonly float height;

    public ScrollMark(Transform parent, float x, float height)
    {
        this.height = height;
        track = Widgets.Box("Scroll", parent, x, 0, Width, height, null, PanelStyle.Row);
        thumb = Widgets.Box("Thumb", track.transform, 0, 0, Width, height, null, PanelStyle.Light);
    }

    public void Show(ListWindow window, int count)
    {
        track.gameObject.SetActive(count > window.Size);
        if (count > window.Size)
        {
            thumb.rectTransform.anchoredPosition = new Vector2(0, -height * window.First / count);
            thumb.rectTransform.sizeDelta = new Vector2(Width, height * window.Size / count);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using OTH.GarageStatistics.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The card's Unity objects under the mechanic menu (spec 4.4): a root at the menu's top-right corner, the
/// description panel's backgrounds cloned behind, and the display list drawn in front. It takes no input.
/// </summary>
internal sealed class CardView
{
    public const string RootName = "OTH.GarageStatistics.Card";

    private static readonly string[] KeptComponents = ["Transform", "RectTransform", "CanvasRenderer", "Mask", "RectMask2D"];
    private static readonly string[] KeptComponentParts = ["Rounded", "Translucent", "Blur"];

    private readonly GameObject root;
    private readonly RectTransform rootRect;
    private readonly Transform content;
    private readonly TextMeshProUGUI measurer;
    private readonly CardLook look;
    private readonly CardMetrics metrics;
    private readonly GlyphFallback glyphs;
    private readonly System.Func<string, Sprite?> sprites;
    private readonly CarIcons cars;
    private readonly ManualLogSource log;
    private readonly WarnOnce warnings;
    private bool schematic = true;

    private CardView(
        GameObject root, Transform content, TextMeshProUGUI measurer, CardLook look, System.Func<string, Sprite?> sprites, CarIcons cars,
        ManualLogSource log, WarnOnce warnings)
    {
        this.sprites = sprites;
        this.cars = cars;
        this.log = log;
        this.warnings = warnings;
        this.root = root;
        rootRect = root.GetComponent<RectTransform>();
        this.content = content;
        this.measurer = measurer;
        this.look = look;
        if (!double.IsFinite(look.Body.Size))
        {
            warnings.Warn($"The description panel's body text has no usable size ({look.Body.Size}); the card is laid out at size 18");
        }

        metrics = CardMetrics.For(look.Body.Size);
        glyphs = GlyphFallback.For(character => look.Body.Font.HasCharacter(character, true, true));
    }

    /// <summary>The game's body text style the card writes in.</summary>
    public GameTextStyle Body => look.Body;

    /// <summary>The ASCII stand-ins for the characters the body font lacks.</summary>
    public GlyphFallback Glyphs => glyphs;

    /// <summary>
    /// Builds the card under the menu; throws when the description panel gives no style. <paramref name="sprites"/>
    /// gives the sprite a footer icon names, <paramref name="cars"/> the cars' side views.
    /// </summary>
    public static CardView Create(
        ContextUIMerchantMenu context, System.Func<string, Sprite?> sprites, CarIcons cars, ManualLogSource log, WarnOnce warnings)
    {
        RectTransform panel = context.DescriptionPanel;
        CardLook look = CardStyleReader.Read(panel);
        var root = new GameObject(RootName);
        try
        {
            root.transform.SetParent(context.transform, false);
            RectTransform rect = root.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2((float)-CardMetrics.OffsetLeft, (float)-CardMetrics.OffsetDown);
            CanvasGroup group = root.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            List<string> backgrounds = CloneBackgrounds(panel, root.transform);
            if (backgrounds.Count == 0)
            {
                warnings.Warn("The description panel has no background to clone; the card uses a plain dark panel instead");
                Panel("Background.Plain", CardColors.PlainPanel, root.transform);
            }
            else
            {
                Panel("Background.Shade", CardColors.Shade, root.transform);
            }

            Transform content = Stretched(new GameObject("Content"), root.transform);
            TextMeshProUGUI measurer = Stretched(new GameObject("Measure"), root.transform).gameObject.AddComponent<TextMeshProUGUI>();
            measurer.raycastTarget = false;
            measurer.color = new Color(0, 0, 0, 0);
            var view = new CardView(root, content, measurer, look, sprites, cars, log, warnings);
            log.LogInfo(
                $"Card built under '{context.name}' from panel '{panel.name}': title style of '{look.Title.Source}', body style of "
                + $"'{look.Body.Source}' ({look.Body.Size:0.#}), backgrounds [{string.Join(", ", backgrounds)}], "
                + $"glyphs drawn in ASCII [{string.Join(" ", view.glyphs.Missing)}]");
            return view;
        }
        catch
        {
            // A card half built under the menu would stay on screen: the caller gets no view to destroy.
            Object.Destroy(root);
            throw;
        }
    }

    /// <summary>Draws a model, in place of the one shown before.</summary>
    public void Show(CardModel model)
    {
        for (int index = content.childCount - 1; index >= 0; index--)
        {
            Object.Destroy(content.GetChild(index).gameObject);
        }

        if (model.Tab == CardTab.Driving && schematic)
        {
            try
            {
                DrawnSpriteTextures.Ensure(log);
            }
            catch (System.Exception exception)
            {
                // The rest of the tab does not need the sprites: it shows without the side view for this menu visit.
                schematic = false;
                warnings.Warn($"The side-view schematic could not be drawn ({exception.Message}); the Driving tab goes on without it");
            }
        }

        CardDisplay display = CardLayout.Build(model, metrics, look.Body.Color, Measure, schematic);
        rootRect.sizeDelta = new Vector2((float)CardMetrics.Width, (float)display.Height);
        foreach (CardElement element in display.Elements)
        {
            Draw(element);
        }
    }

    public void SetVisible(bool visible)
    {
        if (root.activeSelf != visible)
        {
            root.SetActive(visible);
        }
    }

    /// <summary>The card's rectangle on the screen, in pixels from the bottom-left corner; null when it has no canvas.</summary>
    public ScreenRect? ScreenRect()
    {
        Canvas? canvas = root.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            return null;
        }

        Canvas top = canvas.rootCanvas;
        Camera? view = top.renderMode == RenderMode.ScreenSpaceOverlay ? null : top.worldCamera;
        var corners = new Il2CppStructArray<Vector3>(4);
        rootRect.GetWorldCorners(corners);
        float left = float.MaxValue, bottom = float.MaxValue, right = float.MinValue, upper = float.MinValue;
        foreach (Vector3 corner in corners)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(view, corner);
            left = Mathf.Min(left, point.x);
            right = Mathf.Max(right, point.x);
            bottom = Mathf.Min(bottom, point.y);
            upper = Mathf.Max(upper, point.y);
        }

        return new Core.ScreenRect(left, bottom, right - left, upper - bottom);
    }

    public void Destroy()
    {
        if (root != null)
        {
            Object.Destroy(root);
        }
    }

    private double Measure(string text, TextStyle style)
    {
        Apply(measurer, style);
        double width = measurer.GetPreferredValues(glyphs.Apply(text)).x;
        measurer.text = "";
        return width;
    }

    private void Draw(CardElement element)
    {
        var target = new GameObject(element.Name);
        RectTransform rect = target.AddComponent<RectTransform>();
        rect.SetParent(content, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2((float)element.Rect.X, (float)-element.Rect.Y);
        rect.sizeDelta = new Vector2((float)element.Rect.Width, (float)element.Rect.Height);
        switch (element)
        {
            case CardBox box:
                Image image = target.AddComponent<Image>();
                image.color = ToColor(box.Color);
                image.raycastTarget = false;
                break;
            case CardIcon icon:
                Image picture = target.AddComponent<Image>();
                picture.sprite = sprites(icon.Icon);
                picture.preserveAspect = true;
                picture.raycastTarget = false;
                break;
            case CardShape shape:
                Image drawn = target.AddComponent<Image>();
                drawn.sprite = DrawnSpriteTextures.Get(shape.Sprite);
                drawn.type = drawn.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
                drawn.color = ToColor(shape.Tint);
                drawn.raycastTarget = false;
                break;
            case CardCar car:
                Image side = target.AddComponent<Image>();
                side.sprite = cars.Picture(car.CarId);
                side.color = ToColor(car.Tint);
                side.raycastTarget = false;
                break;
            case CardText text:
                TextMeshProUGUI label = target.AddComponent<TextMeshProUGUI>();
                Apply(label, text.Style);
                label.raycastTarget = false;
                label.color = ToColor(text.Color);
                label.richText = text.Rich;
                label.alignment = text.Align switch
                {
                    TextAlign.Center => TextAlignmentOptions.Center,
                    TextAlign.Right => TextAlignmentOptions.Right,
                    _ => TextAlignmentOptions.Left,
                };
                label.overflowMode = text.AutoShrink ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
                label.enableAutoSizing = text.AutoShrink;
                label.fontSizeMax = (float)text.Style.Size;
                label.fontSizeMin = (float)(text.AutoShrink ? 0.6 * text.Style.Size : text.Style.Size);
                label.text = glyphs.Apply(text.Text);
                break;
        }
    }

    private void Apply(TextMeshProUGUI label, TextStyle style)
    {
        GameTextStyle source = style.Font == CardFont.Title ? look.Title : look.Body;
        label.font = source.Font;
        label.fontSharedMaterial = source.Material;
        label.fontStyle = source.FontStyle;
        label.fontSize = (float)style.Size;
        label.characterSpacing = (float)style.CharacterSpacing;
        label.textWrappingMode = TextWrappingModes.NoWrap;
    }

    /// <summary>
    /// Clones the panel's background children behind the card, stretched to it, keeping only what draws: the
    /// transforms, renderers, graphics and masks, and the game's own rounded, translucent or blur components.
    /// </summary>
    private static List<string> CloneBackgrounds(RectTransform panel, Transform card)
    {
        var kept = new List<string>();
        foreach (Transform background in CardStyleReader.Backgrounds(panel).ToList())
        {
            GameObject clone = Object.Instantiate(background.gameObject, card).Cast<GameObject>();
            clone.name = "Background." + background.name;
            Stretched(clone, card);
            bool draws = false;
            foreach (Component component in clone.GetComponentsInChildren<Component>(true))
            {
                string type = component.GetIl2CppType().Name;
                Graphic? graphic = component.TryCast<Graphic>();
                if (graphic != null)
                {
                    graphic.raycastTarget = false;
                    draws = true;
                }
                else if (!KeptComponents.Contains(type) && !KeptComponentParts.Any(part => type.Contains(part, System.StringComparison.Ordinal)))
                {
                    Object.Destroy(component);
                }
            }

            if (draws)
            {
                kept.Add(background.name);
            }
            else
            {
                Object.Destroy(clone);
            }
        }

        return kept;
    }

    private static void Panel(string name, Rgba color, Transform card)
    {
        Image panel = Stretched(new GameObject(name), card).gameObject.AddComponent<Image>();
        panel.color = ToColor(color);
        panel.raycastTarget = false;
    }

    private static RectTransform Stretched(GameObject target, Transform parent)
    {
        RectTransform rect = target.GetComponent<RectTransform>() ?? target.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Color ToColor(Rgba color) => new((float)color.R, (float)color.G, (float)color.B, (float)color.A);
}

using System.Collections.Generic;

namespace OTH.GarageStatistics.Core;

/// <summary>Which of the game's two text styles a text takes.</summary>
internal enum CardFont
{
    Title,
    Body,
}

internal enum TextAlign
{
    Left,
    Center,
    Right,
}

/// <summary>A text's font, size and character spacing: what its width depends on.</summary>
internal readonly record struct TextStyle(CardFont Font, double Size, double CharacterSpacing = 0);

/// <summary>A rectangle from the card's top-left corner, y downwards, in the canvas's units.</summary>
internal readonly record struct CardRect(double X, double Y, double Width, double Height)
{
    public double Bottom => Y + Height;
}

/// <summary>One object of the card. Its name is stable, so a test reads it in the game by that name.</summary>
internal abstract record CardElement(string Name, CardRect Rect);

/// <summary>A plain colored rectangle.</summary>
internal sealed record CardBox(string Name, CardRect Rect, Rgba Color) : CardElement(Name, Rect);

/// <summary>
/// A text on one line. <paramref name="AutoShrink"/> lets it shrink to 60 % of its size, then end with an ellipsis;
/// otherwise it overflows. <paramref name="Rich"/> reads color tags.
/// </summary>
internal sealed record CardText(
    string Name, CardRect Rect, string Text, TextStyle Style, Rgba Color, TextAlign Align, bool AutoShrink = false, bool Rich = false)
    : CardElement(Name, Rect);

/// <summary>One of the game's sprites, named as in its <c>InputIcons</c>, stretched to the rectangle.</summary>
internal sealed record CardIcon(string Name, CardRect Rect, string Icon) : CardElement(Name, Rect);

/// <summary>An image the mod draws itself (spec 4.8); <see cref="DrawnSprites"/> gives its pixels.</summary>
internal enum DrawnSprite
{
    /// <summary>The car's body: a rounded rectangle, nine-sliced.</summary>
    Body,

    /// <summary>The cab: a rounded rectangle open at the bottom, nine-sliced.</summary>
    Cab,

    Wheel,

    /// <summary>The center of gravity symbol.</summary>
    Cog,
}

/// <summary>A sprite the mod draws, stretched to the rectangle (nine-sliced when it has a border) and tinted.</summary>
internal sealed record CardShape(string Name, CardRect Rect, DrawnSprite Sprite, Rgba Tint) : CardElement(Name, Rect);

/// <summary>A car's side view, taken from its icon and stretched to the rectangle, tinted.</summary>
internal sealed record CardCar(string Name, CardRect Rect, string CarId, Rgba Tint) : CardElement(Name, Rect);

/// <summary>The card as a list of objects to draw, in drawing order, and the card's height.</summary>
internal sealed record CardDisplay(IReadOnlyList<CardElement> Elements, double Height);

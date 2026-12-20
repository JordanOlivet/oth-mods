using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using OTH.GarageStatistics.Core;
using UnityEngine;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The sprites the mod draws (spec 4.8), made once per game session from <see cref="DrawnSprites"/>' pixels and kept
/// across scenes. Their textures carry mipmaps, since the wheel and the symbol show smaller than they are drawn.
/// </summary>
internal static class DrawnSpriteTextures
{
    // At 100 pixels per unit, as the canvas's reference, a sprite's pixel is one canvas unit: the corners keep their radius.
    private const float PixelsPerUnit = 100;

    private static readonly Dictionary<DrawnSprite, Sprite> Sprites = [];

    /// <summary>Makes the four sprites, once; throws when Unity refuses one.</summary>
    public static void Ensure(ManualLogSource log)
    {
        if (Sprites.Count > 0)
        {
            return;
        }

        var made = new Dictionary<DrawnSprite, Sprite>();
        foreach (DrawnSprite sprite in new[] { DrawnSprite.Body, DrawnSprite.Cab, DrawnSprite.Wheel, DrawnSprite.Cog })
        {
            made[sprite] = Make(sprite, DrawnSprites.Of(sprite));
        }

        foreach (KeyValuePair<DrawnSprite, Sprite> pair in made)
        {
            Sprites[pair.Key] = pair.Value;
        }

        log.LogInfo($"Drawn sprites made: {string.Join(", ", made.Select(pair => $"{pair.Key} {pair.Value.texture.width} px"))}");
    }

    /// <summary>A sprite <see cref="Ensure"/> made.</summary>
    public static Sprite Get(DrawnSprite sprite) => Sprites[sprite];

    private static Sprite Make(DrawnSprite name, SpritePixels pixels)
    {
        var texture = new Texture2D(pixels.Size, pixels.Size, TextureFormat.RGBA32, true)
        {
            name = "OTH.GarageStatistics." + name,
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        var colors = new Il2CppStructArray<Color32>(pixels.Size * pixels.Size);
        for (int index = 0; index < colors.Length; index++)
        {
            int offset = index * 4;
            colors[index] = new Color32(pixels.Rgba[offset], pixels.Rgba[offset + 1], pixels.Rgba[offset + 2], pixels.Rgba[offset + 3]);
        }

        texture.SetPixels32(colors);
        texture.Apply(true, true);
        float border = pixels.Border;
        Sprite sprite = Sprite.Create(
            texture, new Rect(0, 0, pixels.Size, pixels.Size), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}

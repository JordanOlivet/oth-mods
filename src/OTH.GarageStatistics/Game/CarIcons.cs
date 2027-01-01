using System;
using System.Collections.Generic;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using OTH.GarageStatistics.Core;
using UnityEngine;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The cars' icons of the game's list, as the side views of the Driving tab: each read once per session, when its car
/// first shows there, a failed one included: the card is rebuilt several times a second after a part change. The game's textures cannot be read from the processor, so the icon is copied through a render
/// texture, in white, which the card tints.
/// </summary>
internal sealed class CarIcons(ManualLogSource log, WarnOnce warnings)
{
    private readonly Dictionary<string, (Silhouette Shape, Sprite Picture)?> icons = [];

    /// <summary>The car's side view, null when its icon gives none: the card then draws its box on wheels.</summary>
    public Silhouette? Shape(CatalogCar car)
    {
        if (icons.TryGetValue(car.Id, out var known))
        {
            return known?.Shape;
        }

        try
        {
            var icon = Read(car);
            icons[car.Id] = icon;
            return icon?.Shape;
        }
        catch (Exception exception)
        {
            warnings.Warn($"{car.Id}: its icon could not be read ({exception.GetType().Name}: {exception.Message}); the Driving tab draws a box in its place until the game restarts");
            icons[car.Id] = null;
            return null;
        }
    }

    /// <summary>The picture of a car <see cref="Shape"/> gave a side view for.</summary>
    public Sprite Picture(string carId) => icons[carId]!.Value.Picture;

    private (Silhouette Shape, Sprite Picture)? Read(CatalogCar car)
    {
        Sprite? sprite = car.Info.Icon;
        if (sprite == null)
        {
            warnings.Warn($"{car.Id}: the car has no icon; the Driving tab draws a box in its place");
            return null;
        }

        Rect area = sprite.textureRect;
        int width = (int)area.width, height = (int)area.height;
        Il2CppStructArray<Color32> pixels = Copy(sprite.texture, area, width, height);
        var alpha = new byte[width * height];
        for (int index = 0; index < alpha.Length; index++)
        {
            alpha[index] = pixels[index].a;
            pixels[index] = new Color32(255, 255, 255, alpha[index]);
        }

        if (Silhouette.Find(alpha, width, height) is not { } shape)
        {
            warnings.Warn($"{car.Id}: no two wheels found in its icon ({width}x{height}); the Driving tab draws a box in its place");
            return null;
        }

        log.LogInfo($"Side view of {car.Id} read from its icon: {width}x{height}, axles at {shape.RearAxleX:0.#} and {shape.FrontAxleX:0.#} of {shape.Left}..{shape.Right}");
        return (shape, Make(car.Id, pixels, width, height));
    }

    private static Il2CppStructArray<Color32> Copy(Texture source, Rect area, int width, int height)
    {
        RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        RenderTexture? before = RenderTexture.active;
        Texture2D? copy = null;
        try
        {
            Graphics.Blit(
                source, target, new Vector2(area.width / source.width, area.height / source.height),
                new Vector2(area.x / source.width, area.y / source.height));
            RenderTexture.active = target;
            copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            return copy.GetPixels32();
        }
        finally
        {
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            if (copy != null)
            {
                UnityEngine.Object.Destroy(copy);
            }
        }
    }

    private static Sprite Make(string carId, Il2CppStructArray<Color32> pixels, int width, int height)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            name = "OTH.GarageStatistics.Car." + carId,
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}

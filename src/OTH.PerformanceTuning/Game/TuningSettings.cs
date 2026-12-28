using System;
using BepInEx.Configuration;
using OTH.PerformanceTuning.Core;
using OTH.Settings;

namespace OTH.PerformanceTuning.Game;

/// <summary>The three settings. Each is turned off by the game's own value, at the end of its range.</summary>
internal sealed class TuningSettings
{
    private const float GameLodBias = 2;
    private const float GameGrassDistance = 200;

    private readonly ConfigEntry<float> resolution;
    private readonly ConfigEntry<float> grassDistance;
    private readonly ConfigEntry<float> lodBias;

    public TuningSettings(ConfigFile config)
    {
        resolution = Bind(config, "InternalResolution", 0.94f, 0.5f, 1, 0.01, "Internal resolution", "Résolution interne",
            "What the upscaler (DLSS, FSR) starts from, on each side, as a share of what its mode gives. 1 is the game's own. No effect with upscaling off, in native mode, and in Performance and Ultra Performance; never under half of the display.",
            "Ce dont part l'upscaler (DLSS, FSR), sur chaque côté, en proportion de ce que donne son mode. 1 : comme le jeu. Sans effet si l'upscaling est coupé, en mode natif, et en Performance et Ultra Performance ; jamais sous la moitié de l'écran.");
        grassDistance = Bind(config, "GrassDistance", 70, 20, GameGrassDistance, 5, "Full grass distance (m)", "Distance d'herbe dense (m)",
            "The distance up to which grass keeps its full density; it thins out beyond. 200 is the game's own.",
            "La distance jusqu'à laquelle l'herbe garde toute sa densité ; elle s'éclaircit au-delà. 200 : comme le jeu.");
        lodBias = Bind(config, "LodBias", GameLodBias, 0.5f, GameLodBias, 0.05, "Distant detail", "Détail au loin",
            "How far trees and objects keep their detailed models. 2 is the game's own at Ultra. Lower saves power, and distant trees turn into flat shapes. No effect in a preset already at or under this value (1 at High).",
            "Jusqu'où les arbres et les objets gardent leur modèle détaillé. 2 : comme le jeu en Ultra. Plus bas consomme moins, et les arbres lointains deviennent des aplats. Sans effet si le préréglage est déjà à cette valeur ou dessous (1 en High).");
    }

    public float Resolution => resolution.Value;

    public float GrassDistance => grassDistance.Value >= GameGrassDistance ? LoweredValue.NoLimit : grassDistance.Value;

    public float LodBias => lodBias.Value >= GameLodBias ? LoweredValue.NoLimit : lodBias.Value;

    public string Describe() => FormattableString.Invariant(
        $"internal resolution {resolution.Value}, full grass distance {grassDistance.Value} m, LOD bias {lodBias.Value}");

    private static ConfigEntry<float> Bind(
        ConfigFile config, string key, float usual, float min, float max, double step, string name, string nameFr, string description, string descriptionFr)
    {
        // For OTH.ModSettings (ADR-020).
        var tag = new ModSettingTag { Name = name, NameFr = nameFr, DescriptionFr = descriptionFr, Min = min, Max = max, Step = step };
        return config.Bind("General", key, usual, new ConfigDescription(description, new AcceptableValueRange<float>(min, max), tag));
    }
}

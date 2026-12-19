using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;

namespace OTH.GarageStatistics.Game;

/// <summary>A car the garage sells, with the id that matches it everywhere: its <c>CarInfo</c> asset name.</summary>
internal sealed record CatalogCar(CarInfo Info, string Id, string Name);

/// <summary>The cars of the game (spec 6.1), read once per session from the first answer that holds any.</summary>
internal sealed class Catalog(ManualLogSource log)
{
    private const string MissingTranslationPrefix = "No translation";

    private IReadOnlyList<CatalogCar>? cars;

    /// <summary>The usable cars sorted by id, or an empty list while the game has none to give.</summary>
    public IReadOnlyList<CatalogCar> Cars
    {
        get
        {
            cars ??= Read();
            return cars ?? [];
        }
    }

    private List<CatalogCar>? Read()
    {
        var items = InventoryUtility.GetAllVehicles();
        int count = items?.Count ?? 0;
        if (items is null || count == 0)
        {
            log.LogWarning("Catalog: GetAllVehicles() returned no item; the catalog is read again at the next use");
            return null;
        }

        var usable = new List<CatalogCar>();
        var skipped = new List<string>();
        foreach (InventoryItemScriptableObject item in items)
        {
            CarInfo? info = item?.TryCast<CarInfo>();
            if (info is null || info.carCategorySetup is null || info.tireAsset is null || info.suspensionSetup is null)
            {
                skipped.Add(item?.name ?? "null");
                continue;
            }

            usable.Add(new CatalogCar(info, info.name, DisplayName(info)));
        }

        usable.Sort((left, right) => string.Compare(left.Id, right.Id, StringComparison.OrdinalIgnoreCase));
        string skippedText = skipped.Count == 0 ? "" : $", skipped: {string.Join(", ", skipped)}";
        log.LogInfo($"Catalog: GetAllVehicles() returned {count} item(s), {usable.Count} usable{skippedText}");
        return usable;
    }

    public CatalogCar? Find(string id) =>
        Cars.FirstOrDefault(car => string.Equals(car.Id, id, StringComparison.OrdinalIgnoreCase));

    private static string DisplayName(CarInfo info)
    {
        string? name = info.Name?.GetLocalizedString();
        return string.IsNullOrWhiteSpace(name) || name.StartsWith(MissingTranslationPrefix, StringComparison.Ordinal) ? info.name : name;
    }
}

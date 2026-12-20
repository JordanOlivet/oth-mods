using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Logging;
using OTH.GarageStatistics.Core;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// Reads parts from the game: a part's effects, the parts the inventory has mounted on a car, the parts the live car
/// carries, and whether a car is owned (spec 6.6, 6.7 step 2, section 9's replacements of the gone members).
/// </summary>
internal sealed class PartsReader(ManualLogSource log, WarnOnce warnings)
{
    private readonly HashSet<string> placementsLogged = [];

    public static CarPart Of(VehiclePartSO part)
    {
        var effects = new List<PartEffect>();
        if (part.Effects is { } partEffects)
        {
            foreach (UpgradeEffect effect in partEffects)
            {
                if (effect is not null)
                {
                    effects.Add(EffectReader.Read(effect));
                }
            }
        }

        return new CarPart(part.ItemId.ToString(CultureInfo.InvariantCulture), effects);
    }

    /// <summary>The parts the inventory has mounted on a car, each once; null when they cannot be read.</summary>
    public List<CarPart>? Inventory(CarInfo car)
    {
        try
        {
            var placements = InventoryUtility.GetMountedPlacements(car);
            if (placements is null)
            {
                warnings.Warn($"{car.name}: the inventory gave no mounted parts; the card counts them as unreadable");
                return null;
            }

            var parts = new List<VehiclePartSO>();
            var described = new List<string>();
            foreach (var placement in placements)
            {
                if (placement.Key is { } part)
                {
                    parts.Add(part);
                    described.Add($"{part.name} [{placement.Value}]");
                }
            }

            // What the inventory counts as mounted (assumption A.3): logged once per car and set of parts.
            string line = $"Mounted parts of {car.name} in the inventory: {(described.Count == 0 ? "none" : string.Join(", ", described))}";
            if (placementsLogged.Add(line))
            {
                log.LogInfo(line);
            }

            return Distinct(parts);
        }
        catch (Exception exception)
        {
            warnings.Warn($"{car.name}: the inventory's mounted parts could not be read ({exception.GetType().Name}: {exception.Message}); the card counts them as unreadable");
            return null;
        }
    }

    /// <summary>The parts the live car carries, placed or upgrades, each once; null when they cannot be read.</summary>
    public List<CarPart>? Carried(LiveCar live)
    {
        try
        {
            VehicleCustomizationController? customization = LiveCarFinder.Customization(live.Vehicle);
            if (customization == null)
            {
                warnings.Warn("Live car: it has no customization controller; the parts it carries are unreadable");
                return null;
            }

            var parts = new List<VehiclePartSO>();
            if (customization.GetMountedPlacements() is { } placements)
            {
                foreach (var placement in placements)
                {
                    if (placement.Key is { } part)
                    {
                        parts.Add(part);
                    }
                }
            }

            if (customization.GetMountedUpgrades() is { } upgrades)
            {
                foreach (VehicleUpgrade upgrade in upgrades)
                {
                    if (upgrade is not null)
                    {
                        parts.Add(upgrade);
                    }
                }
            }

            return Distinct(parts);
        }
        catch (Exception exception)
        {
            warnings.Warn($"Live car: the parts it carries could not be read ({exception.GetType().Name}: {exception.Message}); the card follows the car as read");
            return null;
        }
    }

    /// <summary>Whether the player owns the car; null when the inventory cannot say.</summary>
    public bool? Owned(CarInfo car)
    {
        try
        {
            var owned = InventoryUtility.GetOwnedVehicles();
            if (owned is null)
            {
                return null;
            }

            uint id = car.ItemId;
            foreach (VehicleItem vehicle in owned)
            {
                if (vehicle is not null && vehicle.ItemId == id)
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception exception)
        {
            warnings.Warn($"{car.name}: the owned cars could not be read ({exception.GetType().Name}: {exception.Message}); the card shows it in stock form");
            return null;
        }
    }

    private static List<CarPart> Distinct(IEnumerable<VehiclePartSO> parts) =>
        [.. parts.GroupBy(part => part.ItemId).Select(group => Of(group.First()))];
}

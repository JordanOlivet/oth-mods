using System;
using System.Collections.Generic;
using OTH.GarageStatistics.Core;
using UnityEngine.Localization.Settings;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// A card model, or none with the seconds after which to try again (null: at the next event). <paramref name="Marker"/>
/// is the live car the card shows, which the center-of-gravity marker draws over; null for any other car.
/// <paramref name="ListedCarId"/> is the car shown while the menu's car list is open, null on its other pages.
/// </summary>
internal readonly record struct CardBuild(CardModel? Model, double? RetrySeconds, string Description, MarkerTarget? Marker = null, string? ListedCarId = null);

/// <summary>
/// Decides which car the card shows (spec 4.3) from the menu's state, and builds its model: the live car following
/// the parts the inventory mounted (6.7), a car off the live car in its owned configuration (6.6), and the preview of
/// a highlighted part (F5), with the car it is compared with (F7), in the units of the settings (F11) and the game's language.
/// </summary>
internal sealed class CardSource(
    Catalog catalog, ScaleBuilder scale, LiveCarReader liveReader, PartsReader parts, GarageSettings settings, CarIcons icons, WarnOnce warnings)
{
    private const string SelectVehicleSubMenu = "SelectVehicle";

    private DisplayFormat format = new(Units.Metric, CardTexts.English);
    private (CarSpec Spec, string Name)? compare;
    private string? comparedId;

    /// <summary>
    /// The model of the menu's state for a tab of the card; <paramref name="compareId"/> is the catalog car compared
    /// with, or null.
    /// </summary>
    public CardBuild Build(StateMerchantMenu menu, UIMerchantButtonSelector? highlighted, string? compareId, CardTab tab)
    {
        if (scale.Scale is not { } statScale)
        {
            return new CardBuild(null, null, "no stats scale");
        }

        string? language = LocalizationSettings.SelectedLocale?.Identifier.Code;
        if (language is null)
        {
            warnings.Warn("The game gives no language yet; the card is in English");
        }

        format = new DisplayFormat(DisplayFormat.ParseUnits(settings.Units.Value), CardTexts.ForLocale(language));
        comparedId = compareId;

        bool onCarSelection = menu.currentSubMenu.ToString() == SelectVehicleSubMenu;
        Highlight highlight = onCarSelection ? HighlightOf(menu, highlighted) : new Highlight.None();
        VehiclePartSO? part = onCarSelection ? null : ItemOf(menu, highlighted)?.TryCast<VehiclePartSO>();
        LiveCar? live;
        try
        {
            live = LiveCarFinder.Find();
        }
        catch (Exception exception)
        {
            warnings.Warn($"Live car: it could not be found ({exception.GetType().Name}: {exception.Message}); the card hides and retries in 5 s");
            return new CardBuild(null, CardSubject.UnresolvedRetrySeconds, "live car not found");
        }

        string? liveId = live?.Info is { } info ? catalog.Find(info.name)?.Id : null;
        string? menuCarId = menu.currentCar?.CarInfo?.name;
        CardSubject subject = CardSubject.Choose(highlight, liveId, live is not null, menu.isGarage, menuCarId);
        string? shownId = subject switch
        {
            CardSubject.Live shown => shown.Id,
            CardSubject.OffTheCar shown => shown.Id,
            _ => null,
        };
        compare = shownId is null || IsCompared(shownId) ? null : Compared(compareId, liveId, live);
        CardBuild build = subject switch
        {
            CardSubject.Live shown => LiveModel(shown.Id, live!, statScale, previewPossible: !onCarSelection, part),
            CardSubject.OffTheCar shown => OffTheCarModel(shown.Id, statScale),
            CardSubject.Hidden hidden => new CardBuild(null, hidden.RetrySeconds, $"hidden ({highlight.GetType().Name} highlighted, live car {liveId ?? "none"})"),
            _ => throw new InvalidOperationException($"unknown card subject {subject}"),
        };
        return build with
        {
            Model = build.Model is null || shownId is null ? build.Model : Finished(build.Model, shownId, tab),
            ListedCarId = onCarSelection ? shownId : null,
        };
    }

    // The side view is read for the tab that draws it only: reading an icon waits on the graphics card.
    private CardModel Finished(CardModel model, string shownId, CardTab tab)
    {
        model = model with { Tab = tab, IsComparedCar = IsCompared(shownId) };
        if (tab != CardTab.Driving || catalog.Find(shownId) is not { } car)
        {
            return model;
        }

        SchematicModel schematic = model.Driving.Schematic with { CarId = car.Id, Silhouette = icons.Shape(car) };
        return model with { Driving = model.Driving with { Schematic = schematic } };
    }

    private bool IsCompared(string id) => string.Equals(id, comparedId, StringComparison.OrdinalIgnoreCase);

    private static Highlight HighlightOf(StateMerchantMenu menu, UIMerchantButtonSelector? button)
    {
        if (button is null)
        {
            return new Highlight.None();
        }

        if (ItemOf(menu, button) is not { } item)
        {
            return new Highlight.Unreadable();
        }

        CarInfo? car = item.TryCast<CarInfo>();
        return car is null ? new Highlight.NotInCatalog() : new Highlight.Car(car.name);
    }

    private static InventoryItemScriptableObject? ItemOf(StateMerchantMenu menu, UIMerchantButtonSelector? button)
    {
        var items = menu.buttonByInventoryItemSO;
        return button is null || items is null || !items.ContainsKey(button) ? null : items[button];
    }

    private CardBuild LiveModel(string id, LiveCar live, StatScale statScale, bool previewPossible, VehiclePartSO? highlightedPart)
    {
        if (catalog.Find(id) is not { } car || scale.Stock(id) is not { } stock)
        {
            warnings.Warn($"{id}: the live car has no stock spec to build on; the card hides and retries in 5 s");
            return new CardBuild(null, CardSubject.UnresolvedRetrySeconds, "live car without stock spec");
        }

        if (Read(live, car, stock, "the card hides and retries in 5 s") is not { } read)
        {
            return new CardBuild(null, CardSubject.UnresolvedRetrySeconds, "live car unreadable");
        }

        PartContext context = stock.Parts;
        CarSpec spec = read.Spec;
        CarSpec? preview = null;
        bool effectUnknown = false;
        string previewText = "";
        if (previewPossible && highlightedPart is not null)
        {
            CarPart part = PartsReader.Of(highlightedPart);
            switch (PartDeltas.Preview(part, read.Inventory ?? parts.Carried(live), spec, context))
            {
                case PartPreview.Change change:
                    preview = Sanitized(change.Delta.ApplyTo(spec));
                    previewText = $", preview of {highlightedPart.name}";
                    break;
                case PartPreview.Unknown:
                    effectUnknown = true;
                    previewText = $", effect of {highlightedPart.name} unknown";
                    break;
            }
        }

        return new CardBuild(
            CardModels.Of(spec, statScale, format, car.Name, read.AsRead.DamagePercent, previewPossible, preview, effectUnknown, compare), null,
            $"{id} {read.Source} via {live.Route}{previewText}", new MarkerTarget(live.Vehicle, read.AsRead.Spec.CogHeightM));
    }

    /// <summary>The live car's sanitized spec following its mounted parts, with what it was read from; null when it cannot be read, <paramref name="otherwise"/> saying what the card does then.</summary>
    private (CarSpec Spec, string Source, LiveSpec AsRead, List<CarPart>? Inventory)? Read(LiveCar live, CatalogCar car, StockCar stock, string otherwise)
    {
        LiveSpec asRead;
        try
        {
            asRead = liveReader.Read(live, car, stock);
        }
        catch (Exception exception)
        {
            warnings.Warn($"{car.Id}: the live car could not be read ({exception.GetType().Name}: {exception.Message}); {otherwise}");
            return null;
        }

        List<CarPart>? inventory = parts.Inventory(car.Info);
        (CarSpec followed, string source) = Followed(car.Id, asRead.Spec, live, inventory, stock, stock.Parts);
        return (Sanitized(followed), source, asRead, inventory);
    }

    /// <summary>
    /// The live spec following the parts the inventory mounted (spec 6.7 steps 2 to 4): the car as read plus what
    /// differs from what it carries; else its owned configuration; else the car as read.
    /// </summary>
    private (CarSpec Spec, string Source) Followed(
        string id, CarSpec read, LiveCar live, List<CarPart>? inventory, StockCar stock, PartContext context)
    {
        if (inventory is null || parts.Carried(live) is not { } carried)
        {
            return (read, "live");
        }

        if (MountedGroups.CarriedToInventory(MountedGroups.Of(carried), MountedGroups.Of(inventory), context, read) is { } delta)
        {
            return delta.IsEmpty ? (read, "live") : (delta.ApplyTo(read), "live+delta");
        }

        if (PartDeltas.Owned(stock.Spec, inventory, context) is { } owned)
        {
            return (owned.ApplyTo(stock.Spec), "configured");
        }

        warnings.Warn($"{id}: neither the parts the car carries nor the inventory's give a known configuration; the card shows the car as read");
        return (read, "live as read");
    }

    /// <summary>A car off the live car (spec 4.3 step 5).</summary>
    private CardBuild OffTheCarModel(string id, StatScale statScale)
    {
        if (Configured(id) is not { } car)
        {
            warnings.Warn($"{id}: no stock spec for this car; the card stays off for it");
            return new CardBuild(null, null, $"{id} without stock spec");
        }

        return new CardBuild(CardModels.Of(car.Spec, statScale, format, car.Name, null, false, null, false, compare), null, $"{id} {car.Source}");
    }

    /// <summary>A car as the player has it: its owned configuration, else stock, said after its name; null without a stock spec.</summary>
    private (CarSpec Spec, string Name, string Source)? Configured(string id)
    {
        if (catalog.Find(id) is not { } car || scale.Stock(id) is not { } stock)
        {
            return null;
        }

        bool? isOwned = parts.Owned(car.Info);
        List<CarPart>? mounted = isOwned == true ? parts.Inventory(car.Info) : null;
        SpecDelta? owned = mounted is null ? null : PartDeltas.Owned(stock.Spec, mounted, stock.Parts);
        string source = isOwned switch
        {
            null => "ownership unknown",
            false => "not owned",
            true when mounted is null => "owned, mounted parts unreadable",
            true when owned is null => "owned, a part's effect unknown",
            _ => owned!.IsEmpty ? $"owned, {mounted!.Count} part(s) mounted, none changing it" : $"owned, configured from {mounted!.Count} mounted part(s)",
        };
        CarSpec spec = Sanitized(owned is null ? stock.Spec : owned.ApplyTo(stock.Spec));
        return (spec, owned is null ? car.Name + format.Texts.StockSuffix : car.Name, source);
    }

    // The compared car shows as the player has it, as the others do: the live car is read from the car itself, whose values
    // differ a little from its configuration's. One without a stock spec is not compared with.
    private (CarSpec Spec, string Name)? Compared(string? compareId, string? liveId, LiveCar? live)
    {
        if (compareId is null)
        {
            return null;
        }

        if (live is not null && liveId is not null && IsCompared(liveId) && catalog.Find(liveId) is { } liveCar
            && scale.Stock(liveId) is { } stock && Read(live, liveCar, stock, "it is compared with in its owned configuration") is { } read)
        {
            return (read.Spec, liveCar.Name);
        }

        if (Configured(compareId) is not { } car)
        {
            warnings.Warn($"{compareId}: no stock spec for the car to compare with; the card shows no comparison");
            return null;
        }

        return (car.Spec, car.Name);
    }

    private CarSpec Sanitized(CarSpec spec)
    {
        var fixes = new List<string>();
        CarSpec sanitized = SpecSanitizer.Sanitize(spec, fixes);
        warnings.WarnAll(fixes);
        return sanitized;
    }
}

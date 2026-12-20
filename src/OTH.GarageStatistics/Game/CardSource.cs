using System;
using System.Collections.Generic;
using OTH.GarageStatistics.Core;

namespace OTH.GarageStatistics.Game;

/// <summary>A card model, or none with the seconds after which to try again (null: at the next event).</summary>
internal readonly record struct CardBuild(CardModel? Model, double? RetrySeconds, string Description);

/// <summary>
/// Decides which car the card shows (spec 4.3) from the menu's state, and builds its model. A car off the live car
/// shows in stock form here: its owned configuration needs the inventory's mounted parts (E.7).
/// </summary>
internal sealed class CardSource(Catalog catalog, ScaleBuilder scale, LiveCarReader liveReader, WarnOnce warnings)
{
    private const string SelectVehicleSubMenu = "SelectVehicle";

    private readonly DisplayFormat format = new(Units.Metric);

    public CardBuild Build(StateMerchantMenu menu, UIMerchantButtonSelector? highlighted)
    {
        if (scale.Scale is not { } statScale)
        {
            return new CardBuild(null, null, "no stats scale");
        }

        bool onCarSelection = menu.currentSubMenu.ToString() == SelectVehicleSubMenu;
        Highlight highlight = onCarSelection ? HighlightOf(menu, highlighted) : new Highlight.None();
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
        CardSubject subject = CardSubject.Choose(highlight, liveId, live is not null, menu.isGarage, menuCarId, stockVsStock: false);
        return subject switch
        {
            CardSubject.Live shown => LiveModel(shown.Id, live!, statScale, previewPossible: !onCarSelection),
            CardSubject.OffTheCar shown => StockModel(shown.Id, statScale),
            CardSubject.Hidden hidden => new CardBuild(null, hidden.RetrySeconds, $"hidden ({highlight.GetType().Name} highlighted, live car {liveId ?? "none"})"),
            _ => throw new InvalidOperationException($"unknown card subject {subject}"),
        };
    }

    private static Highlight HighlightOf(StateMerchantMenu menu, UIMerchantButtonSelector? button)
    {
        if (button is null)
        {
            return new Highlight.None();
        }

        var items = menu.buttonByInventoryItemSO;
        if (items is null || !items.ContainsKey(button))
        {
            return new Highlight.Unreadable();
        }

        CarInfo? car = items[button]?.TryCast<CarInfo>();
        return car is null ? new Highlight.NotInCatalog() : new Highlight.Car(car.name);
    }

    private CardBuild LiveModel(string id, LiveCar live, StatScale statScale, bool previewPossible)
    {
        if (catalog.Find(id) is not { } car || scale.Stock(id) is not { } stock)
        {
            warnings.Warn($"{id}: the live car has no stock spec to build on; the card hides and retries in 5 s");
            return new CardBuild(null, CardSubject.UnresolvedRetrySeconds, "live car without stock spec");
        }

        LiveSpec read;
        try
        {
            read = liveReader.Read(live, car, stock);
        }
        catch (Exception exception)
        {
            warnings.Warn($"{id}: the live car could not be read ({exception.GetType().Name}: {exception.Message}); the card hides and retries in 5 s");
            return new CardBuild(null, CardSubject.UnresolvedRetrySeconds, "live car unreadable");
        }

        CarSpec spec = Sanitized(read.Spec);
        return new CardBuild(
            CardModels.Of(spec, statScale, format, car.Name, read.DamagePercent, previewPossible), null, $"{id} live via {live.Route}");
    }

    private CardBuild StockModel(string id, StatScale statScale)
    {
        if (catalog.Find(id) is not { } car || scale.Stock(id) is not { } stock)
        {
            warnings.Warn($"{id}: no stock spec for this car; the card stays off for it");
            return new CardBuild(null, null, $"{id} without stock spec");
        }

        CarSpec spec = Sanitized(stock.Spec);
        return new CardBuild(CardModels.Of(spec, statScale, format, car.Name + CardModels.StockSuffix, null, false), null, $"{id} stock");
    }

    private CarSpec Sanitized(CarSpec spec)
    {
        var fixes = new List<string>();
        CarSpec sanitized = SpecSanitizer.Sanitize(spec, fixes);
        warnings.WarnAll(fixes);
        return sanitized;
    }
}

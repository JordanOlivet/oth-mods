namespace OTH.GarageStatistics.Core;

/// <summary>What the car selection screen has highlighted, as far as the card can tell.</summary>
internal abstract record Highlight
{
    /// <summary>Nothing highlighted, or a sub-menu other than the car selection screen.</summary>
    public sealed record None : Highlight;

    /// <summary>A button is highlighted but its item cannot be read yet.</summary>
    public sealed record Unreadable : Highlight;

    /// <summary>The highlighted item is no car of the catalog.</summary>
    public sealed record NotInCatalog : Highlight;

    public sealed record Car(string Id) : Highlight;
}

/// <summary>Which car the card shows and how (spec 4.3), or why it hides.</summary>
internal abstract record CardSubject
{
    /// <summary>The card hides; it tries again after <paramref name="RetrySeconds"/>, or at the next event when null.</summary>
    public sealed record Hidden(double? RetrySeconds) : CardSubject;

    /// <summary>The car the local player drives, read from the car itself.</summary>
    public sealed record Live(string Id) : CardSubject;

    /// <summary>A catalog car shown from its data; in stock form, labelled so, when <paramref name="ForcedStock"/>.</summary>
    public sealed record OffTheCar(string Id, bool ForcedStock) : CardSubject;

    public const double UnreadableRetrySeconds = 1;
    public const double UnresolvedRetrySeconds = 5;

    /// <summary>
    /// The decision of spec 4.3, steps 1 to 4, over plain inputs. <paramref name="liveCarId"/> is the live car's
    /// catalog id, null when there is no live car or it has no catalog entry; <paramref name="liveCarExists"/> tells
    /// those two apart. <paramref name="stockVsStock"/> is on when a comparison runs with stock-vs-stock set.
    /// </summary>
    public static CardSubject Choose(
        Highlight highlight, string? liveCarId, bool liveCarExists, bool isGarage, string? menuCarId, bool stockVsStock)
    {
        switch (highlight)
        {
            case Highlight.Unreadable:
                return new Hidden(UnreadableRetrySeconds);
            case Highlight.NotInCatalog:
                return new Hidden(null);
            case Highlight.Car car:
                bool isLive = liveCarId is not null && string.Equals(car.Id, liveCarId, System.StringComparison.OrdinalIgnoreCase);
                return isLive && !stockVsStock ? new Live(liveCarId!) : new OffTheCar(car.Id, stockVsStock);
        }

        if (liveCarId is not null)
        {
            return new Live(liveCarId);
        }

        if (liveCarExists || !isGarage || menuCarId is null)
        {
            return new Hidden(UnresolvedRetrySeconds);
        }

        return new OffTheCar(menuCarId, false);
    }
}

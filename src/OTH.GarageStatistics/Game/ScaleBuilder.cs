using System;
using System.Collections.Generic;
using System.Diagnostics;
using BepInEx.Logging;
using OTH.GarageStatistics.Core;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// Builds the bars' shared scale once per session (spec 6.10), from the stock and maxed form of every catalog car,
/// and logs its ranges: the line to compare with the original's after a game update.
/// </summary>
internal sealed class ScaleBuilder(Catalog catalog, StockCarReader reader, ManualLogSource log, WarnOnce warnings)
{
    private readonly Dictionary<string, StockCar> stockCars = new(StringComparer.OrdinalIgnoreCase);

    public StatScale? Scale { get; private set; }

    /// <summary>A catalog car's stock form read for the scale, null when it could not be read.</summary>
    public StockCar? Stock(string id) => stockCars.GetValueOrDefault(id);

    /// <summary>Builds the scale unless it is built; a failure is logged and the next call tries again.</summary>
    public void EnsureBuilt()
    {
        if (Scale is not null)
        {
            return;
        }

        var clock = Stopwatch.StartNew();
        try
        {
            IReadOnlyList<CatalogCar> cars = catalog.Cars;
            var samples = new List<ScaleSample>();
            var notes = new List<string>();
            foreach (CatalogCar car in cars)
            {
                if (Sample(car, notes) is { } sample)
                {
                    samples.Add(sample);
                }
            }

            warnings.WarnAll(notes);
            Scale = StatScale.Build(samples);
            if (Scale is null)
            {
                log.LogWarning($"Stats scale: no car could be read out of {cars.Count}; the card stays off until it can be");
                return;
            }

            log.LogInfo($"Stats scale built from {samples.Count}/{cars.Count} car(s) in {clock.ElapsedMilliseconds} ms: {Scale.Describe()}");
        }
        catch (Exception exception)
        {
            log.LogWarning($"Stats scale could not be built ({exception.GetType().Name}: {exception.Message}); the card stays off until it can be, tried again at the next menu opening");
        }
    }

    private ScaleSample? Sample(CatalogCar car, List<string> notes)
    {
        try
        {
            StockCar stock = reader.Read(car);
            stockCars[car.Id] = stock;
            SpecDelta maxed = MaxedCar.Delta(stock.Spec, stock.PartEffects, stock.EngineTiers, stock.Tires, stock.PrefabWinchRangeM, notes);
            return ScaleSample.Of(stock.Spec, maxed, notes);
        }
        catch (Exception exception)
        {
            warnings.Warn($"{car.Id}: prefab '{PrefabReader.KeyOf(car.Id)}' could not be read ({exception.GetType().Name}: {exception.Message}); the scale leaves this car out");
            return null;
        }
    }
}

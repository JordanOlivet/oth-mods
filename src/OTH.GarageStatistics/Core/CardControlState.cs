using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>What a key or a pad gesture asks of the card (spec 4.11).</summary>
internal enum CardAction
{
    ShowPerformance,
    ShowDriving,
    SwitchTab,
    ToggleCompare,
    CompareOff,
    PreviousCompareCar,
    NextCompareCar,
    TogglePin,
}

/// <summary>
/// The card's tab and its comparison, kept for the game session (spec 4.11, F12). The comparison starts off; the car
/// last compared with is remembered apart, so turning the comparison on again picks it. The center-of-gravity marker's
/// pin is taken from the settings at each menu opening (spec 5).
/// </summary>
internal sealed class CardControlState
{
    public CardTab Tab { get; private set; }

    public bool Comparing { get; private set; }

    /// <summary>The car compared with, or last compared with: a catalog id, "" for none.</summary>
    public string CompareId { get; private set; } = "";

    /// <summary>The center-of-gravity marker shows on either tab (spec 4.12).</summary>
    public bool Pinned { get; private set; }

    /// <summary>
    /// Takes the remembered compare car and pin at a menu opening; an empty compare car also turns the comparison off.
    /// </summary>
    public void Remember(string? compareId, bool pinned)
    {
        Pinned = pinned;
        CompareId = compareId?.Trim() ?? "";
        if (CompareId.Length == 0)
        {
            Comparing = false;
        }
    }

    /// <summary>The compared car's id as the catalog spells it, null when not comparing or the car left the catalog.</summary>
    public string? ActiveCompareId(IReadOnlyList<string> carIds) => Comparing ? Find(carIds, CompareId) : null;

    /// <summary>
    /// Applies an action over the catalog's car ids; true when the card has to change. The pin changes the marker only,
    /// which reads it each frame.
    /// </summary>
    public bool Apply(CardAction action, IReadOnlyList<string> carIds)
    {
        switch (action)
        {
            case CardAction.ShowPerformance:
                return SetTab(CardTab.Performance);
            case CardAction.ShowDriving:
                return SetTab(CardTab.Driving);
            case CardAction.SwitchTab:
                return SetTab(Tab == CardTab.Performance ? CardTab.Driving : CardTab.Performance);
            case CardAction.CompareOff:
                return TurnOff();
            case CardAction.ToggleCompare:
                if (Comparing)
                {
                    return TurnOff();
                }

                return CompareWith(Find(carIds, CompareId) ?? Ring(carIds).FirstOrDefault());
            case CardAction.NextCompareCar:
                return Step(carIds, 1);
            case CardAction.PreviousCompareCar:
                return Step(carIds, -1);
            case CardAction.TogglePin:
                Pinned = !Pinned;
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, "unknown card action");
        }
    }

    private bool SetTab(CardTab tab)
    {
        bool changed = Tab != tab;
        Tab = tab;
        return changed;
    }

    private bool TurnOff()
    {
        bool changed = Comparing;
        Comparing = false;
        return changed;
    }

    private bool CompareWith(string? id)
    {
        if (id is null)
        {
            return TurnOff();
        }

        bool changed = !Comparing || CompareId != id;
        Comparing = true;
        CompareId = id;
        return changed;
    }

    // The ring is the cars sorted by id with "off" as one more position: off, first, ..., last, off.
    private bool Step(IReadOnlyList<string> carIds, int direction)
    {
        List<string> ring = Ring(carIds);
        if (ring.Count == 0)
        {
            return TurnOff();
        }

        string? current = ActiveCompareId(carIds);
        int position = current is null ? ring.Count : ring.IndexOf(current);
        int next = (position + direction + ring.Count + 1) % (ring.Count + 1);
        return next == ring.Count ? TurnOff() : CompareWith(ring[next]);
    }

    private static List<string> Ring(IReadOnlyList<string> carIds) =>
        [.. carIds.OrderBy(id => id, StringComparer.OrdinalIgnoreCase)];

    private static string? Find(IReadOnlyList<string> carIds, string id) =>
        id.Length == 0 ? null : carIds.FirstOrDefault(carId => string.Equals(carId, id, StringComparison.OrdinalIgnoreCase));
}

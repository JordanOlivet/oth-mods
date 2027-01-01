using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>What a key or a pad gesture asks of the card (spec 4.11).</summary>
internal enum CardAction
{
    SwitchTab,

    /// <summary>The compare key or a tap on the pad's compare button: <see cref="CompareStep"/> says what it does.</summary>
    Compare,

    CompareOff,
    ToggleMarker,
}

/// <summary>What the compare key does now, which the footer's hint says before it is pressed.</summary>
internal enum CompareStep
{
    /// <summary>Compares with the car highlighted in the menu's car list.</summary>
    Pin,

    /// <summary>Compares again with the last compared car.</summary>
    Resume,

    Stop,

    /// <summary>No car is highlighted and none is remembered.</summary>
    None,
}

/// <summary>
/// The card's tab and its comparison, kept for the game session (spec 4.11, F12). The compared car is pinned from the
/// menu's car list; on the menu's other pages the comparison is turned off, and on again with the same car. The
/// comparison starts off, with the last compared car remembered. Whether the center-of-gravity marker is on is taken from
/// the settings at each menu opening (spec 5).
/// </summary>
internal sealed class CardControlState
{
    public CardTab Tab { get; private set; }

    public bool Comparing { get; private set; }

    /// <summary>The car compared with, or last compared with: a catalog id, "" for none.</summary>
    public string CompareId { get; private set; } = "";

    /// <summary>The player asked for the center-of-gravity marker, on both tabs.</summary>
    public bool MarkerOn { get; private set; }

    /// <summary>The card shows the car being driven, the only one the marker can be drawn over: for another one its control does nothing, and has no hint.</summary>
    public bool LiveCarShown { get; set; }

    /// <summary>
    /// Takes the remembered compare car and marker at a menu opening; an empty compare car also turns the comparison off.
    /// </summary>
    public void Remember(string? compareId, bool markerOn)
    {
        MarkerOn = markerOn;
        CompareId = compareId?.Trim() ?? "";
        if (CompareId.Length == 0)
        {
            Comparing = false;
        }
    }

    /// <summary>The compared car's id as the catalog spells it, null when not comparing or the car left the catalog.</summary>
    public string? ActiveCompareId(IReadOnlyList<string> carIds) => Comparing ? Find(carIds, CompareId) : null;

    /// <summary>
    /// What the compare key does: over the menu's car list, <paramref name="listedCarId"/> is the car shown there; it is
    /// null on the menu's other pages.
    /// </summary>
    public CompareStep Step(IReadOnlyList<string> carIds, string? listedCarId)
    {
        string? active = ActiveCompareId(carIds);
        if (listedCarId is not null)
        {
            return string.Equals(active, listedCarId, StringComparison.OrdinalIgnoreCase) ? CompareStep.Stop : CompareStep.Pin;
        }

        if (active is not null)
        {
            return CompareStep.Stop;
        }

        return Find(carIds, CompareId) is null ? CompareStep.None : CompareStep.Resume;
    }

    /// <summary>
    /// Applies an action over the catalog's car ids, with <paramref name="listedCarId"/> as in <see cref="Step"/>; true
    /// when the card has to change. The marker's control changes the marker only, which reads it each frame.
    /// </summary>
    public bool Apply(CardAction action, IReadOnlyList<string> carIds, string? listedCarId)
    {
        switch (action)
        {
            case CardAction.SwitchTab:
                Tab = Tab == CardTab.Performance ? CardTab.Driving : CardTab.Performance;
                return true;
            case CardAction.CompareOff:
                return TurnOff();
            case CardAction.Compare:
                return Step(carIds, listedCarId) switch
                {
                    CompareStep.Pin => CompareWith(Find(carIds, listedCarId!)),
                    CompareStep.Resume => CompareWith(Find(carIds, CompareId)),
                    CompareStep.Stop => TurnOff(),
                    _ => false,
                };
            case CardAction.ToggleMarker:
                MarkerOn ^= LiveCarShown;
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, "unknown card action");
        }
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

    private static string? Find(IReadOnlyList<string> carIds, string id) =>
        id.Length == 0 ? null : carIds.FirstOrDefault(carId => string.Equals(carId, id, StringComparison.OrdinalIgnoreCase));
}

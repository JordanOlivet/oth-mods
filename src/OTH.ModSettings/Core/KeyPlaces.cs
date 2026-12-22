using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>Where a key does something. Two uses that share no place never meet.</summary>
[Flags]
internal enum KeyPlaces
{
    None = 0,
    Driving = 1,
    Map = 2,
    Garage = 4,
    Menus = 8,

    /// <summary>The photo mode, its free camera and the cutscenes.</summary>
    Photo = 16,

    /// <summary>Also what is assumed of a mod that says nothing.</summary>
    Everywhere = Driving | Map | Garage | Menus | Photo,
}

/// <summary>Reads the places a mod's tag or the completing file names, and those of the game's own actions.</summary>
internal static class KeyPlaceNames
{
    /// <summary>The places of a list such as "driving", "map"; everywhere for none, or for a name this version does not know.</summary>
    public static KeyPlaces Parse(IReadOnlyList<string>? names)
    {
        if (names is null || names.Count == 0)
        {
            return KeyPlaces.Everywhere;
        }

        return names.Aggregate(KeyPlaces.None, (places, name) => places | name.ToUpperInvariant() switch
        {
            "DRIVING" => KeyPlaces.Driving,
            "MAP" => KeyPlaces.Map,
            "GARAGE" => KeyPlaces.Garage,
            "MENUS" => KeyPlaces.Menus,
            "PHOTO" => KeyPlaces.Photo,
            _ => KeyPlaces.Everywhere,
        });
    }

    /// <summary>
    /// Where an action of the game works, by its map and its name. The game keeps its whole UI map on in every menu, the
    /// garage and the map screen included (read in the game on 2026-12-22): the actions of one screen are told by name.
    /// </summary>
    public static KeyPlaces OfGame(string map, string action) => map switch
    {
        "Universal" => KeyPlaces.Everywhere,
        "MapNavigation" => KeyPlaces.Map,
        "PhotoMode" or "FreeCameraMovement" or "Cutscene" => KeyPlaces.Photo,
        "FeedbackMenu" => KeyPlaces.Menus,
        "UI" => OfUi(action),
        "Driving" or "CameraOrbitAndZoom" or "RadialMenu" or "MusicMenu" or "Pause" => KeyPlaces.Driving,
        _ => KeyPlaces.Everywhere,
    };

    private static KeyPlaces OfUi(string action) => action switch
    {
        "CloseMap" => KeyPlaces.Map,
        "ObjectPlacementRotation" or "CancelCamping" => KeyPlaces.Driving,
        "ToggleUpgradeVisibility" => KeyPlaces.Garage,
        "GoToGarage" or "Unbind" or "Delete" or "CopyServerCode" or "OpenPauseMenu" or "ClosePauseMenu" => KeyPlaces.Menus,
        _ when action.StartsWith("Merchant", StringComparison.Ordinal) => KeyPlaces.Garage,
        _ when action.StartsWith("Mods", StringComparison.Ordinal) || action.StartsWith("ServerList", StringComparison.Ordinal) => KeyPlaces.Menus,
        _ => KeyPlaces.Map | KeyPlaces.Garage | KeyPlaces.Menus,
    };
}

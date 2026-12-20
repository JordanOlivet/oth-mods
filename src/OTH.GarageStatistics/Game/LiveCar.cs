using UnityEngine;
using VehiclePhysics;

namespace OTH.GarageStatistics.Game;

/// <summary>The local player's car, and its <c>CarInfo</c> when one is found.</summary>
internal sealed record LiveCar(VPVehicleController Vehicle, CarInfo? Info, string Route);

/// <summary>
/// Finds the car the local player drives (spec 10): through the network runner's local player object, else the
/// achievements' local vehicle status. Only the local player's car is ever read.
/// </summary>
internal static class LiveCarFinder
{
    /// <summary>The live car, or null when the local player has none.</summary>
    public static LiveCar? Find()
    {
        OverlandNetworkRunner? runner = OverlandNetworkRunner.Instance;
        VehicleBase? vehicle = null;
        string route = "";
        if (runner != null && OverlandNetworkRunner.IsLocalPlayerSpawned && runner.LocalPlayerNetworkObject != null)
        {
            vehicle = runner.LocalPlayerNetworkObject.GetComponent<FusionPlayer>()?.vehicleBase;
            route = "local player";
        }

        if (vehicle == null)
        {
            vehicle = AchievementCatalog.LocalVehicleStatus?.vehicle;
            route = "vehicle status";
        }

        VPVehicleController? controller = vehicle == null ? null : vehicle.TryCast<VPVehicleController>();
        if (controller == null)
        {
            return null;
        }

        VehicleCustomizationController? customization = Customization(controller);
        CarInfo? info = customization == null ? null : customization.CurrentCarInfo;
        if (info == null && runner != null)
        {
            info = runner.GetCarInfo(OverlandNetworkRunner.LocalPlayerRef);
        }

        return new LiveCar(controller, info, route);
    }

    public static VehicleCustomizationController? Customization(Component car) =>
        car.GetComponent<VehicleCustomizationController>()
        ?? car.GetComponentInChildren<VehicleCustomizationController>(true)
        ?? car.GetComponentInParent<VehicleCustomizationController>();
}

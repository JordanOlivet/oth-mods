using System;
using System.Collections.Generic;
using System.Linq;
using OTH.GarageStatistics.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using VehiclePhysics;

namespace OTH.GarageStatistics.Game;

/// <summary>What the card needs from a car's prefab, in the car's local frame (spec 6.3, 6.4).</summary>
internal sealed record PrefabData(
    AxleLayout Axles,
    LocalPoint CenterOfMass,
    double? BodyBottomY,
    double? WheelColliderRadiusM,
    double? TireWidthM,
    double? RigidbodyMassKg,
    double? WinchRangeM,
    bool DrivesSeveralAxles,
    double DrivelineEfficiency);

/// <summary>
/// Loads a car's prefab through Addressables, reads it and releases it at once (spec 6.4). The load is synchronous:
/// the first menu opening of a session stalls while every car is read, as the original did.
/// </summary>
internal static class PrefabReader
{
    private const string KeyPrefix = "Prefabs/Cars/Car_";
    private const string ColliderChildName = "Collider";
    private const string AxlesChildName = "Axles";

    public static string KeyOf(string carId) => KeyPrefix + carId;

    /// <summary>The prefab's data; throws when the prefab cannot be loaded or lacks what every car has.</summary>
    public static PrefabData Read(string carId)
    {
        string key = KeyOf(carId);
        var handle = Addressables.LoadAssetAsync<GameObject>(key);
        try
        {
            GameObject prefab = handle.WaitForCompletion()
                ?? throw new InvalidOperationException($"prefab '{key}' loaded as nothing");
            return Read(prefab);
        }
        finally
        {
            Addressables.Release(handle);
        }
    }

    private static PrefabData Read(GameObject prefab)
    {
        Transform root = prefab.transform;
        VPVehicleController controller = prefab.GetComponentInChildren<VPVehicleController>(true)
            ?? throw new InvalidOperationException("no VPVehicleController");
        var axles = controller.axles;
        if (axles is null || axles.Length < 2 || axles.Take(2).Any(axle => axle?.leftWheel is null || axle.rightWheel is null))
        {
            throw new InvalidOperationException("fewer than two axles with both wheels");
        }

        Transform centerOfMass = controller.centerOfMass ?? throw new InvalidOperationException("no center of mass transform");
        VPFunselektor3DWheelCollider? frontLeft = axles[0].leftWheel.TryCast<VPFunselektor3DWheelCollider>();
        Rigidbody? body = controller.GetComponent<Rigidbody>() ?? prefab.GetComponentInChildren<Rigidbody>(true);
        VehicleWinchSystem? winch = prefab.GetComponentInChildren<VehicleWinchSystem>(true);
        Driveline.Settings? driveline = controller.driveline;
        return new PrefabData(
            CarLayout.Axles(
                Local(root, axles[0].leftWheel.transform), Local(root, axles[0].rightWheel.transform),
                Local(root, axles[1].leftWheel.transform), Local(root, axles[1].rightWheel.transform)),
            Local(root, centerOfMass),
            BodyBottom(prefab, root),
            frontLeft?.radius,
            frontLeft?.tireWidth,
            body?.mass,
            winch?.maxWinchRange,
            driveline is not null && driveline.drivenAxles is not (Driveline.DrivenAxles.None or Driveline.DrivenAxles.SingleAxle),
            driveline?.efficiency ?? 0);
    }

    /// <summary>
    /// The lowest corner of the body's colliders: those under the root's own child named "Collider", or else every
    /// collider of the car outside its "Axles"; null when there is none. Only the root's child counts: cosmetic parts
    /// such as the spare wheel carry a "Collider" of their own deeper down.
    /// </summary>
    private static double? BodyBottom(GameObject prefab, Transform root)
    {
        Transform? colliderRoot = root.Find(ColliderChildName);
        GameObject searched = colliderRoot is null ? prefab : colliderRoot.gameObject;
        IEnumerable<LocalPoint> corners = searched.GetComponentsInChildren<Collider>(true)
            .Where(collider => !collider.isTrigger && (colliderRoot is not null || !UnderAxles(collider.transform, root)))
            .SelectMany(collider => Corners(collider, root));
        return CarLayout.LowestY(corners);
    }

    private static bool UnderAxles(Transform transform, Transform root)
    {
        for (Transform? current = transform; current is not null && current != root; current = current.parent)
        {
            if (current.name == AxlesChildName)
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<LocalPoint> Corners(Collider collider, Transform root)
    {
        Bounds? bounds = null;
        if (collider.TryCast<MeshCollider>() is { } mesh && mesh.sharedMesh is { } shared)
        {
            bounds = shared.bounds;
        }
        else if (collider.TryCast<BoxCollider>() is { } box)
        {
            bounds = new Bounds(box.center, box.size);
        }

        if (bounds is not { } local)
        {
            yield break;
        }

        Vector3 min = local.min, max = local.max;
        foreach (float x in new[] { min.x, max.x })
        {
            foreach (float y in new[] { min.y, max.y })
            {
                foreach (float z in new[] { min.z, max.z })
                {
                    Vector3 world = collider.transform.TransformPoint(new Vector3(x, y, z));
                    yield return ToLocal(root.InverseTransformPoint(world));
                }
            }
        }
    }

    private static LocalPoint Local(Transform root, Transform point) => ToLocal(root.InverseTransformPoint(point.position));

    private static LocalPoint ToLocal(Vector3 point) => new(point.x, point.y, point.z);
}

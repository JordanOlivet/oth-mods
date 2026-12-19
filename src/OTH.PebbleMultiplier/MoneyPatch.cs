using System;
using System.Reflection;
using System.Threading;
using BepInEx.Logging;
using HarmonyLib;

namespace OTH.PebbleMultiplier;

/// <summary>
/// Multiplies the pebbles the game adds to the player's inventory during play (ADR-005).
/// The game's types are found by name at run time, so the build needs no game assembly (ADR-002).
/// </summary>
internal static class MoneyPatch
{
    private static int multiplier = 1;

    /// <summary>Set from the configuration, on a thread pool thread when the file is reloaded.</summary>
    public static int Multiplier
    {
        get => Volatile.Read(ref multiplier);
        set => Volatile.Write(ref multiplier, value);
    }

    private static ManualLogSource? log;
    private static PropertyInfo? managerInstance;
    private static PropertyInfo? moneyItemId;

    public static void Apply(Harmony harmony, ManualLogSource logSource)
    {
        log = logSource;
        Type manager = GameType("PlayerInventoryManager");
        managerInstance = AccessTools.Property(manager, "Instance")
            ?? throw new MissingMemberException("PlayerInventoryManager", "Instance");
        moneyItemId = AccessTools.Property(manager, "MoneyItemId")
            ?? throw new MissingMemberException("PlayerInventoryManager", "MoneyItemId");
        // Pebble gains go through this overload: meteorites and point of interest rewards were seen
        // in the game, and UpgradeRefund calls it (journal 2026-12-04-pebble-multiplier-bootstrap).
        Type[] parameters = { typeof(uint), typeof(int), typeof(bool), typeof(bool), GameType("ProfileSave") };
        MethodInfo addItem = AccessTools.Method(GameType("PlayerInventory"), "AddItem", parameters)
            ?? throw new MissingMethodException("PlayerInventory", "AddItem(uint, int, bool, bool, ProfileSave)");
        harmony.Patch(addItem, prefix: new HarmonyMethod(typeof(MoneyPatch), nameof(AddItemPrefix)));
    }

    // Loading by assembly-qualified name lets BepInEx resolve the interop assembly on demand.
    private static Type GameType(string name) =>
        Type.GetType($"{name}, Assembly-CSharp", throwOnError: true)!;

    // Parameter names must match the game method's: Harmony binds them by name.
    private static void AddItemPrefix(uint itemId, ref int count, object? profile)
    {
        try
        {
            object? manager = managerInstance!.GetValue(null);
            if (manager is null)
            {
                log!.LogWarning($"Item {itemId} x{count} added with no PlayerInventoryManager: left unchanged");
                return;
            }
            uint money = (uint)moneyItemId!.GetValue(manager)!;
            int factor = Multiplier;
            int multiplied = PebbleMath.CountToAdd(itemId, money, profile is not null, count, factor);
            if (multiplied != count)
            {
                log!.LogInfo($"Pebbles +{count} x{factor} = +{multiplied}");
                count = multiplied;
            }
        }
        catch (Exception error)
        {
            // A throwing prefix would break the game's AddItem: the gain goes through unmultiplied.
            log!.LogError($"Item {itemId} x{count}: multiplier not applied, gain left unchanged: {error}");
        }
    }
}

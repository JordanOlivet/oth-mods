using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using OTH.GarageStatistics.Core;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The Harmony postfixes on the mechanic menu (spec 7). Each is looked up by name and parameter types on
/// <see cref="StateMerchantMenu"/> or its base types; if one is missing, none is installed and the card stays off
/// (F15). Each body runs under the mod's guard, so an exception never reaches the game's call.
/// </summary>
internal static class MerchantHooks
{
    private static readonly Type[] NoParameters = [];
    private static readonly Type[] ButtonParameter = [typeof(UIMerchantButtonSelector)];

    private static readonly (string Method, Type[] Parameters, string Postfix)[] Required =
    [
        (nameof(StateMerchantMenu.Open), NoParameters, nameof(OpenPostfix)),
        (nameof(StateMerchantMenu.Close), NoParameters, nameof(ClosePostfix)),
        (nameof(StateMerchantMenu.OnFocus), NoParameters, nameof(FocusPostfix)),
        (nameof(StateMerchantMenu.OnDefocus), NoParameters, nameof(DefocusPostfix)),
        (nameof(StateMerchantMenu.SelectContent), [typeof(int)], nameof(ChangedPostfix)),
        (nameof(StateMerchantMenu.OnSelectVehicleButtonSelected), ButtonParameter, nameof(SelectedPostfix)),
        (nameof(StateMerchantMenu.OnUpgradeButtonSelected), ButtonParameter, nameof(SelectedPostfix)),
        (nameof(StateMerchantMenu.OnCosmeticButtonSelected), ButtonParameter, nameof(SelectedPostfix)),
        (nameof(StateMerchantMenu.OnLiveryButtonSelected), ButtonParameter, nameof(SelectedPostfix)),
        (nameof(StateMerchantMenu.OnModLiveryButtonSelected), ButtonParameter, nameof(SelectedPostfix)),
        (nameof(StateMerchantMenu.OnToolButtonSelected), ButtonParameter, nameof(SelectedPostfix)),
        (nameof(StateMerchantMenu.OnMerchantButtonDeselected), ButtonParameter, nameof(DeselectedPostfix)),
    ];

    // Missing ones only warn: the card then refreshes at the next highlight instead of right after a purchase (F14).
    private static readonly (string Method, Type[] Parameters)[] PartChange =
    [
        (nameof(StateMerchantMenu.OnUpgradeButtonClickOrSubmit), ButtonParameter),
        (nameof(StateMerchantMenu.PlayMountingResultSound), [typeof(InventoryItemScriptableObject), typeof(MountingResult)]),
    ];

    private static CardController? controller;
    private static ScaleBuilder? scale;
    private static ModGuard? guard;

    /// <summary>Installs every hook or none; false when the card stays off, with the warning already logged.</summary>
    public static bool Install(Harmony harmony, CardController cardController, ScaleBuilder scaleBuilder, ModGuard modGuard, ManualLogSource log)
    {
        controller = cardController;
        scale = scaleBuilder;
        guard = modGuard;
        var targets = Required.Select(hook => (hook, Target: AccessTools.Method(typeof(StateMerchantMenu), hook.Method, hook.Parameters))).ToList();
        List<string> missing = [.. targets.Where(target => target.Target is null).Select(target => target.hook.Method)];
        if (missing.Count > 0)
        {
            log.LogWarning($"Merchant menu hooks not installed, StateMerchantMenu has no: {string.Join(", ", missing)}. The stats card stays off.");
            return false;
        }

        try
        {
            foreach (((string _, Type[] _, string postfix), MethodInfo? target) in targets)
            {
                harmony.Patch(target, postfix: new HarmonyMethod(typeof(MerchantHooks), postfix));
            }
        }
        catch (Exception exception)
        {
            harmony.UnpatchSelf();
            log.LogWarning($"Merchant menu hooks could not be installed ({exception.GetType().Name}: {exception.Message}). The stats card stays off.");
            return false;
        }

        log.LogInfo($"Merchant menu hooks installed: {targets.Count}");
        InstallPartChange(harmony, log);
        return true;
    }

    private static void InstallPartChange(Harmony harmony, ManualLogSource log)
    {
        var failed = new List<string>();
        foreach ((string method, Type[] parameters) in PartChange)
        {
            try
            {
                MethodInfo? target = AccessTools.Method(typeof(StateMerchantMenu), method, parameters);
                if (target is null)
                {
                    failed.Add(method);
                    continue;
                }

                harmony.Patch(target, postfix: new HarmonyMethod(typeof(MerchantHooks), nameof(PartChangedPostfix)));
            }
            catch (Exception exception)
            {
                log.LogWarning($"Part-change hook {method}: {exception.GetType().Name}: {exception.Message}");
                failed.Add(method);
            }
        }

        int installed = PartChange.Length - failed.Count;
        if (failed.Count > 0)
        {
            log.LogWarning($"Part-change hooks: {string.Join(", ", failed)} could not be patched; the card may not refresh right after a purchase ({installed}/{PartChange.Length} installed).");
        }
        else
        {
            log.LogInfo($"Part-change hooks installed: {installed}/{PartChange.Length}");
        }
    }

    private static void OpenPostfix(StateMerchantMenu __instance) => Guarded("StateMerchantMenu.Open", () =>
    {
        // The scale needs the game's inventory, ready once a menu can open: the first opening builds it.
        scale!.EnsureBuilt();
        controller!.Opened(__instance);
    });

    private static void ClosePostfix(StateMerchantMenu __instance) => Guarded("StateMerchantMenu.Close", () => controller!.Closed(__instance));

    private static void FocusPostfix(StateMerchantMenu __instance) =>
        Guarded("StateMerchantMenu.OnFocus", () => controller!.FocusChanged(__instance, true));

    // StateMerchantMenu overrides OnDefocus, so the patch runs for the menu only; the controller still keeps its own menu's.
    private static void DefocusPostfix(StateUIPoppableState __instance) =>
        Guarded("StateMerchantMenu.OnDefocus", () => controller!.FocusChanged(__instance, false));

    private static void ChangedPostfix(StateMerchantMenu __instance) => Guarded("StateMerchantMenu.SelectContent", () => controller!.Changed(__instance));

    private static void SelectedPostfix(StateMerchantMenu __instance, UIMerchantButtonSelector button) =>
        Guarded("a merchant button selection", () => controller!.Highlighted(__instance, button));

    private static void DeselectedPostfix(StateMerchantMenu __instance, UIMerchantButtonSelector button) =>
        Guarded("StateMerchantMenu.OnMerchantButtonDeselected", () => controller!.Unhighlighted(__instance, button));

    private static void PartChangedPostfix(StateMerchantMenu __instance) =>
        Guarded("a part purchase or mounting", () => controller!.PartChanged(__instance));

    private static void Guarded(string where, Action action) => guard?.Run(where, action);
}

using System;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using BepInEx.Logging;
using OverTheHillPlus.Api;
using OverTheHillPlus.Core.Manager;

namespace OTH.PebbleMultiplier;

/// <summary>
/// The multiplier's row in OTH Mod Manager's MODS menu (ADR-005). Every reference to OTH.Core lives here,
/// in methods never inlined into a caller, so the plugin runs when OTH Mod Manager is not installed.
/// </summary>
internal static class OthCoreMenu
{
    public const string CoreId = "com.oth.core";

    private const string ModId = "pebblemultiplier";

    private const string Hint = "Every pebble gain is multiplied by this number. Applies at once.";

    private const string SwitchedOffHint = "The mod is switched off: switch it on above, then restart the game.";

    private static ConfigEntry<int>? entry;
    private static ManualLogSource? log;
    private static bool rowEnabled = true;
    private static bool drawFailureLogged;

    /// <summary>
    /// Registers the mod and its row. Must be called directly, never through reflection: OTH Mod Manager
    /// identifies the registering DLL with <c>Assembly.GetCallingAssembly()</c>.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Register(ConfigEntry<int> multiplier, ManualLogSource logSource)
    {
        entry = multiplier;
        log = logSource;
        return Mods.Register(new ModInfo
        {
            Id = ModId,
            Name = "Pebble Multiplier",
            Description = "Multiplies every pebble gain, refunds included, by a whole number.",
            Version = Plugin.Version,
            DrawSimple = DrawRow,
        });
    }

    /// <summary>
    /// False when the user switched the mod off on the MODS page. The row then stays, greyed, since the
    /// switch applies only at the next start and nothing would follow a change.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool IsEnabled()
    {
        rowEnabled = Mods.IsEnabled(ModId);
        return rowEnabled;
    }

    // OTH Mod Manager calls this each time it draws the page, after Register returned: an API that changed
    // would fail here, inside its draw code. The failure is logged once in BepInEx's log, not every frame,
    // and rethrown: OTH Mod Manager catches a mod's draw failure and shows it on the page.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void DrawRow()
    {
        try
        {
            Page.Row.Choice(
                "Multiplier",
                rowEnabled ? Hint : SwitchedOffHint,
                PebbleMath.MenuPosition(entry!.Value),
                PebbleMath.MenuLabels,
                OnChosen,
                rowEnabled);
        }
        catch (Exception exception)
        {
            if (!drawFailureLogged)
            {
                drawFailureLogged = true;
                log!.LogWarning($"Cannot draw the Multiplier row on OTH Mod Manager's MODS page, the configuration file still sets it: {exception}");
            }
            throw;
        }
    }

    private static void OnChosen(int position)
    {
        if (!PebbleMath.IsMenuPosition(position))
        {
            log!.LogWarning($"OTH Mod Manager chose position {position} of the Multiplier row, which offers {PebbleMath.MenuLabels.Length}: ignored");
            return;
        }
        entry!.Value = PebbleMath.MultiplierAt(position);
    }
}

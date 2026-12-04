using System.Runtime.CompilerServices;
using BepInEx.Configuration;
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

    /// <summary>
    /// Registers the mod and its row. Must be called directly, never through reflection: OTH Mod Manager
    /// identifies the registering DLL with <c>Assembly.GetCallingAssembly()</c>.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Register(ConfigEntry<int> multiplier)
    {
        return Mods.Register(new ModInfo
        {
            Id = ModId,
            Name = "Pebble Multiplier",
            Description = "Multiplies every pebble gain, refunds included, by a whole number.",
            Version = Plugin.Version,
            DrawSimple = () => Page.Row.Choice(
                "Multiplier",
                "Every pebble gain is multiplied by this number. Applies at once.",
                PebbleMath.MenuPosition(multiplier.Value),
                PebbleMath.MenuLabels,
                position => multiplier.Value = PebbleMath.MultiplierAt(position)),
        });
    }

    /// <summary>False when the user switched the mod off on the MODS page.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool IsEnabled() => Mods.IsEnabled(ModId);
}

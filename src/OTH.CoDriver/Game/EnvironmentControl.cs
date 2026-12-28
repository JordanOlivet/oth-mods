using System;
using System.Collections.Generic;
using System.Linq;
using DistantLands.Cozy.Data;
using OTH.CoDriver.Core;
using UnityEngine;

namespace OTH.CoDriver.Game;

/// <summary>The weather and the time of day of the map: what <c>state</c> reads, what <c>weather</c> and <c>time</c> set.</summary>
internal static class EnvironmentControl
{
    // The terrain shader's global wetness: x is how wet the ground looks.
    private static readonly int WetnessParams = Shader.PropertyToID("_Global_WetnessParams");

    /// <summary>
    /// The fields under <c>environment</c>; <c>ready</c> is false outside a map, and when the read failed, with its
    /// <c>error</c>. Every <c>wait until</c> on the state reads this while a map loads: a failure here must not fail
    /// the waits on other fields.
    /// </summary>
    public static IReadOnlyDictionary<string, object?> State()
    {
        try
        {
            return Read();
        }
        catch (Exception exception)
        {
            return new Dictionary<string, object?> { ["ready"] = false, ["error"] = $"{exception.GetType().Name}: {exception.Message}" };
        }
    }

    private static Dictionary<string, object?> Read()
    {
        TimeManager? time = Manager();
        if (time == null)
        {
            return new Dictionary<string, object?> { ["ready"] = false };
        }
        var materials = UnityEngine.Object.FindObjectOfType<EnvironmentNetworkedMaterialManager>();
        return new Dictionary<string, object?>
        {
            ["ready"] = true,
            ["weather"] = time.GetCurrentProfile()?.name,
            ["hours"] = time.Hours,
            ["rainAmount"] = materials == null ? null : Math.Round(materials.GetRainAmount(), 3),
            ["groundWetness"] = Math.Round(Shader.GetGlobalVector(WetnessParams).x, 3),
        };
    }

    public static IReadOnlyDictionary<string, object?> SetWeather(string profileName)
    {
        TimeManager time = OwnManager("weather");
        List<WeatherProfile> profiles = Resources.FindObjectsOfTypeAll<WeatherProfile>().ToList();
        WeatherProfile? wanted = profiles.Find(profile => string.Equals(profile.name, profileName, StringComparison.OrdinalIgnoreCase));
        if (wanted == null)
        {
            string known = string.Join(", ", profiles.Select(profile => profile.name).Distinct().OrderBy(name => name, StringComparer.Ordinal));
            throw new InvalidOperationException($"no weather is named {profileName}; the game has: {known}");
        }
        time.SetWeatherImmediately(wanted);
        return new Dictionary<string, object?> { ["profile"] = wanted.name };
    }

    public static IReadOnlyDictionary<string, object?> SetTime(int hours)
    {
        TimeManager time = OwnManager("time of day");
        time.Cheat_SetTime(hours, 0);
        return new Dictionary<string, object?> { ["hours"] = hours };
    }

    // The weather and the hour are networked: a value set without the authority is not the map's.
    private static TimeManager OwnManager(string what)
    {
        TimeManager time = Manager() ?? throw new InvalidOperationException($"no {what} outside a map");
        return time.HasStateAuthority ? time : throw new InvalidOperationException($"only the host sets the {what}");
    }

    // Its networked values throw until its network object is spawned.
    private static TimeManager? Manager()
    {
        TimeManager? time = TimeManager.Instance;
        return time != null && time.Object != null && time.Object.IsValid ? time : null;
    }
}

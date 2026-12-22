using BepInEx;
using BepInEx.Unity.IL2CPP;
using OTH.ModSettings.Core;
using UnityEngine;

namespace OTH.ModSettings.Game;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "oth.modsettings";
    public const string Name = "OTH.ModSettings";
    public const string Version = "0.1.0";

    public override void Load()
    {
        Log.LogInfo($"{Name} {Version} loaded in game {Application.version}");
    }
}

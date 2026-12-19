using System.IO;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace OTH.CoDriver.Game;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "oth.codriver";
    public const string Name = "OTH.CoDriver";
    public const string Version = "0.1.0";

    public override void Load()
    {
        var mailbox = new Mailbox(Path.Combine(Paths.BepInExRootPath, "codriver"), Log);
        AddComponent<DriverComponent>().Driver = new Driver(mailbox, Log);
        Log.LogInfo($"{Name} {Version} loaded in game {Application.version}: reading {mailbox.InboxFolder}");
    }
}

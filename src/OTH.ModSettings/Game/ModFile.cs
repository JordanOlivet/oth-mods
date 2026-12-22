using System;
using System.IO;
using BepInEx.Logging;
using OTH.ModSettings.Core;

namespace OTH.ModSettings.Game;

/// <summary>A mod's DLL on the disk, named <c>*_disabled</c> when its loader is to pass over it.</summary>
internal sealed class ModFile(string path, ManualLogSource log) : IModFile
{
    public const string Suffix = "_disabled";

    public bool Enabled { get; private set; } = File.Exists(path);

    public bool TrySetEnabled(bool enabled)
    {
        try
        {
            // Windows renames a loaded DLL; a file of that name already there makes it fail rather than be lost.
            File.Move(enabled ? path + Suffix : path, enabled ? path : path + Suffix);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            log.LogWarning($"{path} could not be turned {(enabled ? "on" : "off")}: {exception.Message}");
            return false;
        }

        Enabled = enabled;
        log.LogInfo($"{Path.GetFileName(path)} turned {(enabled ? "on" : "off")} for the next start");
        return true;
    }
}

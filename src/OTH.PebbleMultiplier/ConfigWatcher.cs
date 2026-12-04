using System;
using System.IO;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace OTH.PebbleMultiplier;

/// <summary>
/// Reloads the plugin's configuration file when it is saved, so a change applies while the game
/// runs: BepInEx reads the file only at start. The reload raises each changed entry's
/// SettingChanged event.
/// </summary>
internal static class ConfigWatcher
{
    // Static: one watcher for the life of the game process, which BepInEx never unloads plugins from.
    private static FileSystemWatcher? watcher;

    public static void Start(ConfigFile config, ManualLogSource log)
    {
        string path = config.ConfigFilePath;
        watcher = new FileSystemWatcher(Path.GetDirectoryName(path)!, Path.GetFileName(path))
        {
            // Editors save by writing in place or by replacing the file: both are caught.
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
        };
        watcher.Changed += (_, _) => Reload(config, log);
        watcher.Created += (_, _) => Reload(config, log);
        watcher.Renamed += (_, _) => Reload(config, log);
        watcher.Error += (_, args) =>
            log.LogError($"Watching {path} failed, a change of the multiplier now needs a game restart: {args.GetException()}");
        watcher.EnableRaisingEvents = true;
    }

    // Runs on a thread pool thread. One save raises several events; a reload that finds no
    // change changes nothing, so the extra ones cost a file read each.
    private static void Reload(ConfigFile config, ManualLogSource log)
    {
        try
        {
            config.Reload();
        }
        catch (Exception error)
        {
            // Every exception stops here: one escaping a thread pool thread would end the game.
            // The usual one is the editor holding or replacing the file while it saves.
            log.LogWarning($"Cannot reload {config.ConfigFilePath}, the multiplier stays as it was until the next save: {error.Message}");
        }
    }
}

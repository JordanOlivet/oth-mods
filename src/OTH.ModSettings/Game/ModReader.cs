using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using OTH.ModSettings.Core;

namespace OTH.ModSettings.Game;

/// <summary>Reads every mod of the game and its settings, each time the panel opens.</summary>
internal sealed class ModReader(CompletingFile completing, ManualLogSource log, WarnOnce warnings)
{
    private readonly ModFiles modFiles = new(log, warnings);

    // One object per file through the session: a save pending on it is found again.
    private readonly Dictionary<ConfigFile, PluginFile> files = [];
    private bool logged;

    public List<ModPage> Read(Texts texts)
    {
        var mods = new List<LoadedMod>();
        var locations = new Dictionary<string, string>();
        var pluginEntries = new Dictionary<string, IReadOnlyList<IEntry>>();
        foreach (PluginInfo plugin in IL2CPPChainloader.Instance.Plugins.Values)
        {
            BepInPlugin metadata = plugin.Metadata;
            mods.Add(new LoadedMod(metadata.GUID, metadata.Name, metadata.Version.ToString(), null));
            locations[metadata.GUID] = plugin.Location;
            if (plugin.Instance is BasePlugin instance)
            {
                pluginEntries[metadata.GUID] = Entries(instance.Config);
            }
        }

        List<IEntry> categories = [];
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(ModCatalog.BridgeId))
        {
            try
            {
                mods.AddRange(MelonMods.Loaded());
                categories = MelonMods.Entries();
            }
            catch (Exception exception) when (exception is MissingMemberException or TypeLoadException or System.IO.FileNotFoundException)
            {
                warnings.Warn($"MelonBridge's preferences could not be read, its mods are not listed: {exception.Message}");
            }
        }

        mods = modFiles.Complete(mods, locations);
        List<ModPage> pages = ModCatalog.Build(mods, pluginEntries, categories, completing, texts);
        if (!logged)
        {
            logged = true;
            log.LogInfo($"Settings read: {string.Join(", ", pages.Select(page => $"{page.Name} {(page.Disabled ? "off" : page.Settings.Count)}"))}");
            List<string> unmatched = [.. ModCatalog.Unmatched(mods, pluginEntries.Values.SelectMany(entries => entries).Concat(categories), completing)];
            foreach (string setting in unmatched)
            {
                log.LogWarning($"The completing file names a setting that does not exist: {setting}");
            }

            if (unmatched.Count == 0)
            {
                log.LogInfo("Every setting the completing file names for a loaded mod exists");
            }
        }

        return pages;
    }

    /// <summary>A BepInEx entry as the panel changes it: its file is written later, with the others.</summary>
    public PluginEntry Entry(ConfigEntryBase entry) => new(entry, FileOf(entry.ConfigFile), warnings.Warn);

    private List<IEntry> Entries(ConfigFile config) => [.. config.Select(pair => Entry(pair.Value))];

    private PluginFile FileOf(ConfigFile config)
    {
        if (!files.TryGetValue(config, out PluginFile? file))
        {
            files[config] = file = new PluginFile(config);
        }

        return file;
    }
}

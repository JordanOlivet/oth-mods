using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;

namespace OTH.CoDriver.Game;

/// <summary>
/// The folder the scripts talk through (ADR-011): command files in <c>inbox/</c>, read in name order and deleted
/// once read, one reply line each in <c>outbox.jsonl</c>, captures in <c>shots/</c>.
/// </summary>
internal sealed class Mailbox
{
    private readonly ManualLogSource log;

    public Mailbox(string folder, ManualLogSource log)
    {
        this.log = log;
        Folder = folder;
        InboxFolder = Path.Combine(folder, "inbox");
        ShotsFolder = Path.Combine(folder, "shots");
        OutboxPath = Path.Combine(folder, "outbox.jsonl");
        Directory.CreateDirectory(InboxFolder);
        Directory.CreateDirectory(ShotsFolder);
    }

    public string Folder { get; }

    public string InboxFolder { get; }

    public string ShotsFolder { get; }

    public string OutboxPath { get; }

    /// <summary>
    /// The command files waiting, in name order, each deleted once read. A file that cannot be read or deleted
    /// stays for the next poll, so its commands run once.
    /// </summary>
    public List<(string File, string[] Lines)> Take()
    {
        if (!Directory.Exists(InboxFolder))
        {
            log.LogWarning($"The inbox {InboxFolder} was removed: made again");
            Directory.CreateDirectory(InboxFolder);
            Directory.CreateDirectory(ShotsFolder);
        }
        string[] paths = Directory.GetFiles(InboxFolder, "*.cmd");
        Array.Sort(paths, StringComparer.Ordinal);
        var files = new List<(string, string[])>(paths.Length);
        foreach (string path in paths)
        {
            try
            {
                string[] lines = File.ReadAllLines(path);
                File.Delete(path);
                files.Add((Path.GetFileName(path), lines));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                log.LogWarning($"Cannot take the command file {path}, tried again at the next poll: {exception.Message}");
            }
        }
        return files;
    }

    /// <summary>Appends one reply line. A reply that cannot be written is logged whole, since its script waits for it.</summary>
    public void Write(string line)
    {
        try
        {
            File.AppendAllText(OutboxPath, line + "\n");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            log.LogError($"Cannot write to {OutboxPath}: {exception.Message}. The reply was: {line}");
        }
    }
}

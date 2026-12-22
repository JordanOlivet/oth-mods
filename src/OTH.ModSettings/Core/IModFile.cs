namespace OTH.ModSettings.Core;

/// <summary>A mod's DLL, which its loader passes over once renamed: the game sees a change at its next start.</summary>
internal interface IModFile
{
    /// <summary>Whether the next start loads it.</summary>
    bool Enabled { get; }

    /// <summary>Renames the DLL. False when it could not be: nothing changed, and the reason is logged.</summary>
    bool TrySetEnabled(bool enabled);
}

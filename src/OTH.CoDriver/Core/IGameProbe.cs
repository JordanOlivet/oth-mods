using System.Collections.Generic;

namespace OTH.CoDriver.Core;

/// <summary>
/// What the commands read from the running game and ask of it: the platform boundary between the command
/// runner and Unity, so the runner is tested without the game.
/// </summary>
internal interface IGameProbe
{
    /// <summary>The fields of the <c>state</c> reply.</summary>
    IReadOnlyDictionary<string, object?> State();

    /// <summary>
    /// The fields of the <c>ui</c> reply for the object of that name: <c>exists</c>, and when it does,
    /// <c>active</c>, <c>rect</c>, <c>text</c> (its own text, or null) and <c>texts</c> (every active text under it).
    /// </summary>
    IReadOnlyDictionary<string, object?> Ui(string objectName);

    /// <summary>Asks for the next frame to be written to that PNG file, removing an older file of that name.</summary>
    void StartScreenshot(string path);

    /// <summary>Whether the capture asked for is written whole.</summary>
    bool ScreenshotWritten(string path);
}

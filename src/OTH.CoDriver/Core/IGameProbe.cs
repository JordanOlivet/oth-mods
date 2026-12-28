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
    /// The fields of the <c>ui</c> reply for the object at that path: <c>exists</c>, and when it does,
    /// <c>active</c>, <c>rect</c>, <c>path</c> (from its scene's root), <c>components</c> (their type names),
    /// <c>children</c> (the direct children's names),
    /// <c>text</c> (its own text, or null) and <c>texts</c> (every active text under it).
    /// </summary>
    IReadOnlyDictionary<string, object?> Ui(UiPath path);

    /// <summary>Asks for the next frame to be written to that PNG file, removing an older file of that name.</summary>
    void StartScreenshot(string path);

    /// <summary>Whether the capture asked for is written whole.</summary>
    bool ScreenshotWritten(string path);

    /// <summary>
    /// The fields of the <c>graphics</c> reply: the quality level, the LOD bias, the sizes the upscaler works with and
    /// the distances of the grass. Apart from <see cref="State"/>, which the waits read ten times a second.
    /// </summary>
    IReadOnlyDictionary<string, object?> Graphics();

    /// <summary>
    /// Applies a level of one of the game's graphics options, named as its settings do (<c>VolumetricLight</c>), without
    /// saving it to the player's settings, and gives the fields of the <c>graphics</c> reply. Throws an
    /// <see cref="System.InvalidOperationException"/> outside the game's benchmark, whose settings it uses, and for an
    /// unknown option.
    /// </summary>
    IReadOnlyDictionary<string, object?> ApplyGraphics(string option, int level);

    /// <summary>Starts keeping the time of each frame, from the next one on.</summary>
    void StartFrames();

    /// <summary>
    /// Ends the recording and writes its times to that file, one frame per line, in milliseconds. Gives the fields of
    /// the <c>frames</c> reply: the count of <c>frames</c>, the <c>path</c>, and when it started and ended
    /// (<c>startedAt</c>, <c>endedAt</c>, in seconds since 1970, to match another tool's readings).
    /// </summary>
    IReadOnlyDictionary<string, object?> StopFrames(string path);

    /// <summary>
    /// Plays a click on the active object at that path through the game's UI, and gives the fields of the
    /// <c>click</c> reply: the object's <c>path</c> and the <c>handler</c> that took the click. Throws an
    /// <see cref="System.InvalidOperationException"/> with the reason when the object cannot be clicked.
    /// </summary>
    IReadOnlyDictionary<string, object?> Click(UiPath path);

    /// <summary>Asks the game to quit once the replies of this frame are written.</summary>
    void Quit();

    /// <summary>
    /// Queues a press of the keyboard key of that name in the game's input, and gives the fields of the
    /// <c>key</c> reply: the key's <c>control</c> path. Throws an <see cref="System.InvalidOperationException"/>
    /// with the reason when the key cannot be pressed.
    /// </summary>
    IReadOnlyDictionary<string, object?> PressKey(string keyName);

    /// <summary>Queues the release of a key <see cref="PressKey"/> pressed.</summary>
    void ReleaseKey(string keyName);

    /// <summary>
    /// Queues the characters in the game's input as text typed at the keyboard, and gives the fields of the
    /// <c>type</c> reply: the count of <c>characters</c>. No key is pressed: only what listens to text hears it.
    /// </summary>
    IReadOnlyDictionary<string, object?> TypeText(string text);

    /// <summary>
    /// Queues the mouse moved over the active object at that path, <paramref name="across"/> of its width from its left
    /// edge (0 to 1) and half its height, with its left button pressed. Gives the fields of the <c>mouse</c> reply: the
    /// object's <c>path</c> and the <c>point</c> on the screen, or throws an
    /// <see cref="System.InvalidOperationException"/> with the reason.
    /// </summary>
    IReadOnlyDictionary<string, object?> PressMouse(UiPath path, double across);

    /// <summary>Queues the mouse moved over the middle of that object, no button pressed, with the same fields and failures.</summary>
    IReadOnlyDictionary<string, object?> MoveMouse(UiPath path);

    /// <summary>Queues the release of the button <see cref="PressMouse"/> pressed.</summary>
    void ReleaseMouse();

    /// <summary>
    /// Adds a virtual pad of that Input System layout to the game's input, in place of the one added before, and
    /// gives the fields of the <c>pad device</c> reply: its <c>device</c> path, <c>layout</c> and <c>type</c>.
    /// </summary>
    IReadOnlyDictionary<string, object?> AddPad(string layout);

    /// <summary>
    /// Makes the virtual pad the current one and queues a press of its button of that name (a property of
    /// <c>Gamepad</c>), and gives the fields of the <c>pad</c> reply: the button's <c>control</c> path. Throws an
    /// <see cref="System.InvalidOperationException"/> with the reason when the button cannot be pressed.
    /// </summary>
    IReadOnlyDictionary<string, object?> PressPadButton(string button);

    /// <summary>Queues the release of a button <see cref="PressPadButton"/> pressed.</summary>
    void ReleasePadButton(string button);

    /// <summary>
    /// Sets the weather of that profile name at once, without the game's transition, and gives the fields of the
    /// <c>weather</c> reply: the <c>profile</c> set. Throws an <see cref="System.InvalidOperationException"/> outside a
    /// map or on a client, which has no authority over it, and one that lists the known names when none is that one.
    /// </summary>
    IReadOnlyDictionary<string, object?> SetWeather(string profileName);

    /// <summary>Sets the time of day, with the fields of the <c>time</c> reply: <c>hours</c>. Throws as <see cref="SetWeather"/> outside a map or on a client.</summary>
    IReadOnlyDictionary<string, object?> SetTime(int hours);
}

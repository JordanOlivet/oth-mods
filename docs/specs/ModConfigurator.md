# ModConfigurator 0.9.0: specification for a clean-room rework

Written by the reading agent of ADR-010 from the decompiled DLL, the preferences library it runs on, the game's current interop (after the 2026-12-17 update) and the interop of the game version before it. It holds no code of the original. Game type and member names are the game's own, as BepInEx's interop names them (no `Il2Cpp` prefix). Nothing here was tried in the running game: what the player sees is deduced from the code, and "Inference" marks what the code alone does not prove. Each feature is described first as the need (what the player gets), then as the way the original happens to provide it, which a rework is free to change.

## 1. Overview

ModConfigurator lets the player change the settings of installed MelonLoader mods from inside the game, in the game's own settings menu and with the game's own look, instead of editing `.cfg` files. It adds a "Mods" entry to the Settings menu, which opens a page listing every mod's settings, and it adds each mod's keys and gamepad buttons at the bottom of the game's Controls page. The other mods need to do nothing: any setting they declare through MelonPreferences appears. It changes nothing in the gameplay, the save or the network.

## 2. Source and credit

- Name: ModConfigurator. Version 0.9.0. Author: Probastian.
- Nexus Mods page: https://www.nexusmods.com/overthehill/mods/62
- Public source: https://github.com/Probastian/oth-modconfigurator, which stops at 0.7.2 (MIT). It was not read; the installed 0.9.0 DLL is the only reference.
- Original platform: MelonLoader mod for "over the hill" by Funselektor. In this install it runs on BepInEx 6 IL2CPP through MelonBridge, whose own implementation of MelonPreferences it then reads.

## 3. Features

| ID | Feature |
|----|---------|
| F1 | A "Mods" button in the game's Settings menu |
| F2 | A Mods page: one mod at a time, chosen on a selector, its settings listed below, split in pages when they are many |
| F3 | A widget per setting type: Off/On, number steps, enumeration values, text choices |
| F4 | Key and gamepad button settings captured by pressing the key or button, shown with the game's icons |
| F5 | Clearing a binding with the game's own "unbind" input, with its prompt in the page's footer |
| F6 | "Reset this mod to defaults" |
| F7 | Every mod's bindings listed at the bottom of the game's Controls page, one heading per mod, following the page's device (keyboard or gamepad) |
| F8 | Changes applied at once and saved on their own shortly after |
| F9 | Hidden settings: a list of categories never shown, and respect of the hidden flag of the mods |
| F10 | Optional conventions for other mods: ranges, text choices, settings greyed out, live meters |
| F11 | Fallbacks: text instead of icons, a plain row instead of the game's row, a log line when a page cannot be built |

## 4. F1: the "Mods" button

- Need: reach the mods' settings from where the player looks for settings.
- The player sees one more button, "Mods", in the list of the Settings menu, styled like the others, after the last of the game's own entries. Mouse, keyboard and gamepad work as on the others.
- Clicking or submitting it opens the Mods page (section 5). Going back returns to the Settings menu, like any page of it.
- How the original does it: each time `StateSettingsMenu` opens, it copies the HUD button (`ContextUISettingsMenu.HUDButton`) once the menu's UI exists, puts the copy after the last of the eight known buttons of the same parent (Graphics, Audio, Controls, HUD, Interface, Camera, Language, Profile), adds it to `StateSettingsMenu.settingsMenuButtons`, and repairs the up/down navigation of the buttons that use explicit navigation.
- When the menu's UI does not appear within 8 s, it logs a warning and adds no button for that opening.
- There is no hotkey and no other way in.

## 5. F2: the Mods page

### 5.1 What the player sees

- A settings page with the game's look, titled "Mods". It holds at most 9 rows, plus the reset button.
- Row 1, "Mod": a left/right selector with the names of all the mods (in fact of all the setting categories, 5.2). Changing it shows the first page of that mod's settings; the selection stays on this row.
- Row 2, "Page", only when the mod has more than 8 settings: a selector with "1 / 3", "2 / 3" and so on. The page then holds 7 settings; without the "Page" row it holds 8. The selection stays on this row after a change.
- Then one row per setting (section 6), and last the button "Reset this mod to defaults" (section 8.3).
- When no mod declares a visible setting: a single greyed row "No mod settings found", without selector or reset button.
- The page always opens on the first mod of the list and its first page: the last mod visited is not remembered.
- The description each mod writes for its settings is never shown.
- Up and down move from row to row and stop at both ends (no wrap); left and right change the value of a selector row. The mouse uses the arrows of the game's selectors. The first row is selected when the page opens.

### 5.2 Which settings, in which order, under which name

- Source: MelonPreferences only, every category registered at the moment the page opens. BepInEx configuration entries (`BepInEx/config/*.cfg`) are not read, so native BepInEx plugins never appear.
- One entry of the "Mod" selector is one MelonPreferences category, not one mod: a mod that declares two categories appears twice (in this install, `PerfFix` and `PerfFixVisual`), and nothing says which mod a category belongs to.
- Category name: its display name, else its identifier. Categories are sorted by that name, case-insensitively.
- Setting name: its display name, else its identifier. Settings keep the order in which the mod declared them. There is no sub-heading, group or search.
- Left out: a category flagged hidden by its mod; a category whose identifier is in the `HiddenCategories` setting (case-insensitive); an entry flagged hidden; a category with no visible entry; an entry that cannot be analysed (a warning in the log, the others stay).
- ModConfigurator's own settings appear on the page like any other mod's, under "Mod Configurator".
- The list is read when the page opens. A setting registered while it is open appears at the next opening.

### 5.3 How the original builds the page

- It has no page of its own: it borrows the game's HUD settings page. The "Mods" button calls the game's own handler of the HUD button (`StateSettingsMenu.HUDButtonSelected`), and the HUD page that opens is transformed when it was asked for by "Mods" and left alone otherwise.
- It hides the nine HUD rows it knows and the page's reset button, retitles the page (the largest text that belongs to no row), and adds copies of `ShowTime` (selector rows) and `ResetToDefaultButton` (button rows). Rows are reused from one mod to the next.
- The game therefore still runs its HUD page underneath: its opening and closing logic apply to a page the player believes is another.
- When the HUD page's UI does not appear within 5 s, it logs a warning and the page stays the HUD page. When building fails, it logs an error and shows the hidden HUD rows again.

## 6. F3: setting types and widgets

### 6.1 Mapping

The type is decided once per entry, by the first line that matches:

| Setting | Widget | Value shown |
|---------|--------|-------------|
| float or double with the "meter" convention (section 10) | Read-only slider bar, updated live | 0 to 100 % |
| string with the "choices" convention (section 10) | Selector | The choices, as given |
| bool | Selector "Off" / "On" | |
| enumeration | Selector | The names of the enumeration, in its order, untranslated and unspaced |
| float, double, int, long, short, byte, uint | Selector over a list of numbers (6.2) | Number (6.3) |
| string whose identifier ends with "Key" (so also "Hotkey"), any case | Key capture (section 7) | Key icon |
| string whose identifier contains "Button" anywhere, any case | Gamepad button capture (section 7) | Button icon |
| any other string | Greyed, read-only row "NAME:  VALUE", "-" when empty | |
| any other type (lists, vectors, colors, ulong, ushort, sbyte, decimal and so on) | Greyed, read-only row, the value converted to text | |

- There is no text field: a free text can only be read.
- Flags enumerations are treated as plain ones: no combination can be chosen.

### 6.2 Number steps

- A number is never typed nor dragged on a slider: it is picked in a list of at most about 41 values (one more when the maximum has to be added).
- The range comes from the MelonPreferences range validator (minimum and maximum) when the mod gave one. No other validator is understood; a range written only in the description is unknown to the page.
- "Nice" step: the raw step rounded to 1, 2 or 5 times a power of ten (thresholds 1.5, 3.5 and 7.5), never below 0.001.
- Base step for an integer: 1; with a range wider than 100, the width divided by 50, rounded, at least 1.
- Base step for a decimal with a range: the nice step of the width divided by 50.
- Base step for a decimal without a range: the nice step of the larger of |default| and |current value| divided by 25; 0.1 when both are zero. It is computed when the page opens and does not change until it is opened again.
- List with a range: from the minimum to the maximum by the base step, the step being doubled until the list holds at most 41 values; the maximum is added when the steps miss it. The list always starts from the minimum, so the values offered are multiples of the step from there.
- List without a range: 20 steps on each side of the current value, rebuilt around the new value after each change. There is no lower or upper bound, negative values included.
- The row shows the list value nearest to the setting's value, not the value itself. Opening the page does not change the setting; the first press left or right moves from the nearest listed value.
- Examples worked out from these rules: a decimal from 0 to 1 has 26 values, 0.04 apart, so 0.5 cannot be picked; an integer from 0 to 100 has 26 values, 4 apart; an integer from 1 to 16 has all its 16 values; an integer without a range, such as a shadow map size of 4096, moves by 1; a decimal of 1000 without a range moves by 50 (raw step 40).

### 6.3 Number format

- Dot as decimal separator whatever the language. Integers without decimals; decimals with two digits, or three when the base step is below 0.01. No unit, no thousands separator.

### 6.4 Greyed settings

- A setting its mod declares not enabled (section 10) is shown greyed, not selectable, its text at 38 % opacity.
- The state is read when the rows are built. When a category has at least one such setting, changing any of its Off/On rows rebuilds the rows, so that a master switch greys or frees the others at once. A change of another type (number, choice) does not.

## 7. F4, F5: keys and gamepad buttons

### 7.1 What counts as a binding

- Only a string setting, recognized by its identifier (6.1), not by its value or its description. Settings named otherwise are read-only text even when they hold a key name (in this install, OTHCarStats' `KeyCompare`, `KeyTabDriving`, `PadTab` and so on), and a string that merely ends with "Key" or contains "Button" is taken for a binding.
- The value read and written is a name: for a key, a name of `UnityEngine.InputSystem.Key` ("F8", "Comma", "Digit1"); for a button, a name of `UnityEngine.InputSystem.LowLevel.GamepadButton` ("LeftShoulder", "DpadUp"). Reading ignores the case.
- `GamepadButton` has several names for the four face buttons. The name written is the one .NET returns; reproduced on .NET 6 with the same enumeration, that is "A", "B", "Y" and "Square". An owner mod that knows only the control names of the Input System ("buttonSouth") does not understand any of them.
- One single key or button: no modifier, no combination, no mouse button, no wheel, no stick direction, no steering wheel button.

### 7.2 What the row shows

- The game's own rebinding row: the setting's name on the left and the game's icon of the key or button on the right, PlayStation or Xbox icons according to the pad.
- No binding (empty text or "None"): the name alone, without an icon.
- A value that is not a known name, such as the "Shift+F2" and "Shift+F10" of two mods installed here, shows exactly like no binding: the player cannot see that a key is set.
- When no icon can be drawn: "NAME:  VALUE" in text.

### 7.3 Capturing

- Clicking or submitting the row starts the capture. The icon gives way to the game's circular progress image, filling over 5 s; when the row has no icon, the text "NAME:  Press a key..." or "NAME:  Press a button..." is shown.
- Key setting: the first key pressed on the keyboard is taken. Button setting: the first button pressed on any connected gamepad is taken.
- Escape cancels, and so does the end of the 5 s; for a button setting, Start on the pad cancels too. The old binding stays.
- Backspace or Delete clears the binding (the text "None" is written), for both kinds.
- So Escape, Backspace and Delete can never be bound to a key setting, nor Start to a button setting. On a pad alone, a key setting can only be left by waiting.
- A modifier pressed first is captured alone (Left Shift), so pressing Shift+F2 binds Shift.
- While capturing, the page cannot be left (the game's `CanPop` flag is turned off, and restored 0.3 s after the end), and on the Controls page the tabs cannot be switched. A new capture is refused for 0.3 s after the last one, so that the key just bound does not start it again. The other mods and the rest of the game still receive the key pressed. Inference: an arrow key or Enter also moves or submits in the menu, and a hotkey already used by another mod fires.
- The value is applied at the key press (section 8).

### 7.4 Clearing (F5)

- On a selected binding row, the game's "unbind" input (the `Unbind` action of the game's UI input map) clears the binding, as it does for the game's own bindings on the Controls page. The text "None" is written.
- The Mods page shows the game's prompt for it in the footer, only while a binding row is selected.
- "None" is written even for mods that document an empty text as "no key".

### 7.5 Conflicts

- None is detected or reported: neither with the game's bindings, nor with another mod's, nor inside the same mod. The same key can be given to several actions, and all of them fire. The game itself swaps two of its bindings in that case (`StateControlsSettingsMenu.SwapBindings`), and never sees those of the mods.

## 8. F6, F8: applying, saving, resetting

### 8.1 Applying

- A change is applied to the setting immediately, at each step of a selector: there is no Apply, Cancel or undo.
- The value goes through the validator of the owner mod, which can correct it. The row is not refreshed after a correction, except where the rows are rebuilt.
- The owner mod is told by MelonPreferences alone: the "value changed" event of the entry fires with the old and new values, when the value really changes. A mod that reads its entry each time it needs it follows at once; one that read it at start does not change until the game restarts, and nothing on the page says so.

### 8.2 Saving

- A changed category is written to its file 1.5 s after its last change on the Mods page (1 s on the Controls page), and when the page closes. Silent: no message to the player nor in the log.
- The file is the category's own when the mod chose one, else `UserData/MelonPreferences.cfg`.
- When a save throws, a warning is logged ("Could not save 'NAME': REASON") and the save is tried again every frame while the page is open. The preferences library catches write errors itself, so this is not expected in practice.

### 8.3 Reset to defaults (F6)

- "Reset this mod to defaults" sets every visible setting of the category shown to its default, bindings and greyed settings included, whatever the page shown. No confirmation, no undo. Hidden settings are not touched. It is saved at once.
- There is no reset for one setting, no mark on a changed setting, and the default is not shown anywhere.
- The Controls page offers no reset for the mods' bindings: the game's "reset to default" there does not touch them.

## 9. F7: the mods' bindings on the Controls page

- Need: see and change every key in one place, next to the game's.
- When `ControlsPageBindings` is on, the game's Controls page shows, at the bottom of its Basic list and after its reset button, a heading per category that has bindings (its name in capitals, in yellow, #FFD865), then its bindings. Categories follow the order of 5.2; bindings follow the order of the mod's declarations.
- They look, are captured and are cleared like the game's own bindings (section 7), and the list scrolls to the selected row. Navigation goes from the game's reset button into the mods' rows, and from the last of them back to the first row of the page.
- Pairs: a key setting and a button setting of the same category whose identifiers match once a final "Hotkey", "Key" or "Button" is removed are one action with one row. Its name is that of the first of the two, without a final " hotkey", " key" or " button".
- The row shows the key when the page is set to keyboard and mouse, and the button otherwise. An action without a setting for that device shows the game's lock icon and cannot be changed. The rows follow when the player changes the device on the page.
- Every other device than keyboard and mouse counts as the gamepad, so with the page on the steering wheel (`GameInput.ControlSchemeType.Wheel` in the current game) the gamepad buttons are listed.
- The rows appear about 0.5 s after the page opens. When the page's UI does not appear within 10 s, a warning is logged and no row is added.
- The setting is read at each opening of the page. A setting declared not enabled (6.4) is still shown here as an ordinary binding.

## 10. F10: conventions offered to other mods

- There is no API, no event and no registration: the mod exposes nothing public to call. A mod is supported by declaring MelonPreferences entries.
- Read from the standard declaration: display name, hidden flag, type, default value, and the range validator (`ValueRange`) for numbers.
- Four optional conventions, found by name on the entry's validator object, so that the owner mod needs no reference to ModConfigurator:

| Public member of the validator | Type | Effect |
|--------------------------------|------|--------|
| `Choices` | property, a sequence of strings | On a string setting: a selector of these texts. The current value is added first when it is not among them. Read again each time the rows are built, so the list can change |
| `IsEnabled` | property, bool | False: the setting is greyed (6.4) |
| `IsMeter` | property, bool | On a float or double: a live, read-only bar from 0 to 1 |
| `Touch` | method without parameter | Called every frame while the meter is on screen, so the owner knows that it is being watched |

- An error in one of these members is ignored (treated as enabled, as no choice, as 0), with a warning only for the choices.
- None of the MelonLoader mods in this install was found to use `Choices`, `IsEnabled` or `IsMeter` (a search of the names in their DLLs); one of them, disabled, uses the range validator.
- Inference: the meter was made for a microphone level or something like it, since its row is copied from the voice chat input volume.

## 11. Its own settings

MelonPreferences category `ModConfigurator`, display name "Mod Configurator", in its own file `UserData/ModConfigurator.cfg`.

| Key | Type | Default | Display name | Description in the file | When read |
|-----|------|---------|--------------|-------------------------|-----------|
| `HiddenCategories` | string | "MelonLoader,Loader,Il2CppAssemblyGenerator" | "Hidden categories" | "Comma-separated MelonPreferences category identifiers that are not shown in the Mods settings (edit in the .cfg file)." | At each opening of either page. Identifiers trimmed, case ignored. Hides the category from the Controls page too |
| `ControlsPageBindings` | bool | true | "Mod keys in Settings > Controls" | "List every mod's bindable keys / gamepad buttons at the bottom of the game's Controls page (one heading per mod)." | At each opening of the Controls page |

`HiddenCategories` is a free text, so its own page shows it read-only.

## 12. Texts on screen

- "Mods" (button and page title), "Mod", "Page", "N / M", "Off", "On", "Reset this mod to defaults", "No mod settings found", "Press a key...", "Press a button...", "NAME:  VALUE", "NAME:  N%" (meter fallback), "-" for an empty value, "?" for an unreadable one.
- Everything else comes from the mods: names of categories and settings, enumeration names, choices.
- All of it is in English whatever the game's language. The labels copied from the game are detached from its translation (`FunTextTMP`), or the game would write its own text back.

## 13. Game members used

### 13.1 Hooks

| Method | How | For |
|--------|-----|-----|
| `StateSettingsMenu.Open()` | postfix | F1: a menu to add the button to |
| `StateHUDSettingsMenu.Open()` | postfix | F2: the page to transform, when "Mods" asked for it |
| `StateHUDSettingsMenu.ClosingCallback()` | prefix | F2: save and release the page |
| `StateControlsSettingsMenu.Open()` | postfix | F7: add the rows |
| `StateControlsSettingsMenu.ClosingCallback()` | prefix | F7: save and release the rows |
| `StateControlsSettingsMenu.Unbind(InputAction.CallbackContext)` | prefix, skips the game's method when a mod's row is selected | F5 |
| `StateControlsSettingsMenu.SwitchMenuLeft` and `SwitchMenuRight` `(InputAction.CallbackContext)` | prefix, skips the game's method during a capture | F4 |

The eight methods still exist in the current game, and the log of the current install shows the eight patches applied.

### 13.2 Members read, called or written

| Game type | Member | For |
|-----------|--------|-----|
| `StateSettingsMenu` | `settingsMenuUIContext`, `settingsMenuButtons` (added to), `HUDButtonSelected(UIButtonSelector)` | F1 |
| `ContextUISettingsMenu` | `HUDButton` (copied); `GraphicsButton`, `AudioButton`, `ControlsButton`, `InterfaceButton` (gone), `CameraButton`, `LanguageButton`, `ProfileButton` (position) | F1 |
| `StateHUDSettingsMenu` | `hudSettingsMenuUIContext`, `menuControl` | F2 |
| `ContextUIHUDSettingsMenu` | `ShowTime` and `ResetToDefaultButton` (copied, hidden); `ShowEngineRPM`, `ShowCompass`, `ShowDrivetrainMode`, `InclineIndicatorMode`, `PingIndicatorMode`, `ShowPlayerNames`, `StreamerMode`, `ShowDebugLocation` (hidden) | F2 |
| `FunCore.UI.SimpleMenuControl` | `firstSelected` (written) | F2, first row selected |
| `UISelector`, `UIOptionSelector`, `CarouselOption` | `interactable`; `Initialize(List<string>, int)`, `carouselOption`; `SetOptions`, `SetSelected(int)`, `OnChanged`, `Option` (its value text) | F3 |
| `UIButtonSelector` | `OnPointerClickOrSubmit`, `OnSelectorSelected` | F1, F4, F6, F7 |
| `UISliderSelector` | `slider`, `text`, `UpdateText(float)` | Meter |
| `FunCore.Managers.ResourcesManager` (`HybridSingleton`) | `Load<GameObject>(string)` with `GameConstants.ADDRESSABLES.Menus.ControlsSettingsMenu` and `.AudioSettingsMenu` | Row models taken from the prefabs of two other pages, kept in a hidden object for the session |
| `ContextUIAudioSettingsMenu` | `VoiceChatInputVolume`, else `MasterVolume` | Model of the meter |
| `StateControlsSettingsMenu` | `controlsSettingsMenuUIContext`, `currentScheme`, `basicSelectables` (added to), `UpdateBaseSelectablesStatus()`, `ScrollToView(RectTransform)` | F7 |
| `ContextUIControlsSettingsMenu` | `ShiftUpButton` (copied: binding rows and headings), `ResetBasicToDefaultButton` (navigation) | F4, F7 |
| `UIRebindingButtonSelector` | `viewport` (written), `ShowLockIcon(bool)` | F7 |
| `ContextUIRebindingControlsButton` | `InputActionIcon`, `WaitingImage` | F4 |
| `UIInputActionIcon` | `useFixedControlScheme`, `fixedControlScheme`, `disableOnPC`, `disableOnPS4`, `disableOnXBOX`, `layoutElement`, `inputActionReference` (written); `UpdateIcon()`, `SetInvisible()`, `GetLocalisedBinding(string, string)`; `elements`, `inputIcons`, `displayStringOptions` | Icons |
| `UIInputActionIconElement` | `IconImage`, `IconText`, `IconLayoutElement`, `SeparatorText`, `HoldPanel` | Icons |
| `InputIcons` | `PC`, `PS`, `XBOX`, their `GetSprite`, `PC.DefaultKey`, `PC.LargeDefaultKey` | Icons, fallback |
| `GameInput`, `PlayerInputActions` | `GameInput.PlayerInputActions`, `controlSchemes`, `MouseandKeyboardScheme`, `GamepadScheme`, `m_UI_Unbind` | Icons, F5 |
| `ContextUILabelsGroup`, `ContextUIBindingWithLabel` | `Bindings`; `InputAction` | The unbind prompt of the Controls page, copied into the Mods page's footer |
| `StateUIPoppableState` | `CanPop` (written) | F4 |
| `FunTextTMP` | `ClearTextChangeHandler()`, `textLocalization` (cleared) | Own texts |
| Unity | `EventSystem.current`, `Selectable.navigation`, `LayoutRebuilder`, `Keyboard.current`, `Gamepad.all`, `Gamepad.current` | All |

- Icons: to have the game draw the icon of a mod's binding, the original gives the game's icon component an input action of its own, never enabled, whose only role is to carry the path of the key ("<Keyboard>/f8"). The game then picks the picture, the layout's key name and the pad family.
- The mod writes no game setting itself.

## 14. Errors, multiplayer, cost, languages

- Every hook and the per-frame work catch their errors and log them; the game's menu goes on. After an error while adding the button, the Settings menu gets none until it is opened again; an error while updating the Mods page does not stop the updates, so it can be logged again every frame; after an error on the Controls page, the rows are no longer updated until it is opened again.
- Log lines: at load "ModConfigurator 0.9.0 loaded - Settings > Mods, mod bindings in Settings > Controls"; warnings when a menu's UI never appears (8 s, 5 s, 10 s), when a row model cannot be loaded, when a value cannot be set or reset, when an icon cannot be drawn (once per session); errors when a page cannot be built. Nothing is logged on success after the load line: a log does not prove that the button or the rows were added.
- Fallbacks: no model for the binding rows, a button row in text; no model for the meter, a greyed row with a percentage; no native icon, an icon drawn from the game's `InputIcons`, then text.
- Multiplayer: nothing is read from or sent to the network, and nothing differs between host and client. The page does not know that some settings matter only to the host or must be the same for all; their descriptions say so, and are not shown.
- Per frame: a few null tests when no settings page is open. On the Mods page: the selected object is compared with the rows, the unbind input is polled, the meters are refreshed. On the Controls page: the device is compared, and the navigation is checked one frame in four because the game rewrites it. During a capture: every key, or every button of every pad, is tested. No measure exists.
- Opening a page: all the settings are analysed again and the rows created. The first Mods page showing a binding also loads the whole Controls page prefab, and the first meter the Audio page prefab, synchronously. The cost was not measured.
- Languages: section 12. Only the key names inside the icons follow the game's language and the keyboard layout.

## 15. Broken by the 2026-12-17 update

### 15.1 The missing member

- Gone: `ContextUISettingsMenu.InterfaceButton` (`get_InterfaceButton()`), read only to find the last button of the Settings menu, after which "Mods" is placed. `StateSettingsMenu.InterfaceButtonSelected(UIButtonSelector)` is gone too; the original did not use it.
- Effect. Inference: .NET refuses the whole routine that names a missing member, before its first instruction. So no "Mods" button is added at all, an error is logged at each opening of the Settings menu, and the Mods page, reached only through that button, cannot be opened. The current log holds the warning about the missing member at load, and no opening of the menu.
- The bindings on the Controls page do not use this member and every member they use is still there. Inference: they still work.

### 15.2 Likely replacement

- `ContextUISettingsMenu.AccessibilityButton : UIButtonSelector`, with `StateSettingsMenu.AccessibilityButtonSelected(UIButtonSelector)`: new in this version, same type, same naming. It opens the new `StateAccessibilitySettingsMenu` (`ContextUIAccessibilitySettingsMenu`: `ColorblindMode`, `ColorblindStrength`, `ThunderFX`). Confidence: high that it takes the place of `InterfaceButton`, whose page has no state class in the earlier interop, so it probably opened nothing; medium that it is the same object at the same position in the list.
- Also new: `ContextUISettingsMenu.DiscordAccountButton`, with `DiscordAccountButtonSelected` and `StateDiscordAccountSettingsMenu`. A list of the menu's buttons has nine today: Graphics, Audio, Controls, HUD, Accessibility, Camera, Language, Profile, DiscordAccount.
- The need (being last in the list) does not require naming any button: the children of `HUDButton`'s parent, or `StateSettingsMenu.settingsMenuButtons`, give it without depending on the next button added or removed. Whether every button has the same parent was not checked.

### 15.3 Other changes that matter

- `ContextUIHUDSettingsMenu.ShowOdometer` is new. The original hides the HUD rows by name and does not know it, so if only the button were repaired, the game's odometer row would stay, working, among the mods' settings. Inference: at the top of the page, since the mod's rows are placed after the others.
- `GameInput.ControlSchemeType` was KeyboardAndMouse, Gamepad, DirectInput; it is now KeyboardAndMouse, Gamepad, Wheel. The Controls page gained the wheel settings (`advancedWheelSelectables`, `SchemeFromOption(int)`, `OptionFromScheme(ControlSchemeType)`, `supportedSchemes`) and more bindings (movement, camera mode, free camera, pause, clutch, steering).

## 16. Facts about the game's menus useful to a rework

- Settings pages are states (`StateXxxSettingsMenu`, derived from `StateUIPoppableState`, itself with `Open()`, `Close()`, `ClosingCallback()`, `OnFocus()`, `OnDefocus()`, `IsInFocus`, `CanPop`), each with a UI context component (`ContextUIXxxSettingsMenu`) that holds the page's widgets as named members. The context is not there yet when `Open()` returns: the original waits for it frame by frame.
- `StateUIPoppableState.StateOpened` and `StateClosed` are static events carrying the state: a possible way to follow every page without a hook per page. Not used by the original, not tried.
- The game has a real slider row, `UISliderSelector`: `Initialize(MinMax<float> range, float defaultValue, float overrideStep)`, `SetValue(float)`, `step`, `valueRange`, `OnSliderValueChanged`, `displayRawValue` and `displayRawValueFormat`, with acceleration while held (its base is `UISelectorWithAcceleration`). The original uses it only for the read-only meter, never for the numbers.
- `UISelector` has static events for selection (`StaticOnSelectorSelected`, `StaticOnSelectorDeselected`) that could drive a description panel.
- The Controls page has two tabs, Basic and Advanced (`MultiTabMenuControl`, `basicSelectables`, and the advanced lists per device), in a `ScrollRect`. The HUD page's context has no such member, which is probably why the original splits its settings in pages instead of scrolling (inference).
- The game finds the row of an action with `StateControlsSettingsMenu.FindRebindingControlsButtonForAction(InputAction)` and announces a change of its own bindings with the static `BindingChanged`: a starting point to detect conflicts with the game's keys. Not used by the original, not tried.
- Row texts are `FunTextTMP`: writing `text` alone does not last, the translation handler has to be cleared first.

## 17. Limits and awkward points

For the player:

1. The descriptions written by the mods are never shown. In this install they hold the units, the ranges, the meaning of the values, "host only", "for testing": the page shows a name and a value.
2. Only MelonLoader mods appear. The mods of this repository, and every BepInEx plugin, are invisible.
3. Numbers are picked in a coarse list. Many values cannot be reached (0.5 between 0 and 1), and the value shown is the nearest of the list, which can differ from the real one.
4. Numbers without a declared range, by far the most common here, have no bounds: the page lets the player set a negative duration. Large integers move by 1, which makes them unusable (a shadow map size from 4096 to 8192).
5. Texts cannot be edited. Settings that are choices in fact but text in form ("Metric" or "Imperial", "Calm", "Normal" or "Wild") are read-only, unless their mod follows a convention that no mod installed here uses.
6. Keys are recognized by the name of the setting: some are missed (OTHCarStats' keys), and other texts can be mistaken for keys.
7. Combinations ("Shift+F2") are not supported: they show as if no key were set, and capturing one replaces it with a single key.
8. No conflict is reported, with the game or between mods.
9. The reset acts on the whole category, without confirmation, undo, or a reset of one setting. Nothing shows which settings differ from their default, nor what the default is.
10. Nothing tells a setting applied at once from one that waits for a restart.
11. Long lists are cut in pages of 7 behind a "Page" selector: to reach the next page, the player goes back to the top. WetWorld and Dynamic Weather have more than 20 settings each.
12. Mods are changed one step at a time on a left/right selector: no list, no search, and the last one visited is not remembered.
13. One mod can appear under several names, and settings meant for the mod itself (`SettingsVersion`, `KeysMigrationVersion`) are editable unless their mod hid them.
14. Hiding a category requires editing the `.cfg` file by hand, knowing its identifier; one setting cannot be hidden.
15. On a pad alone, a capture started on a key setting can only be left by waiting 5 s; Escape, Backspace, Delete and Start cannot be bound; mouse buttons and wheel buttons cannot either.
16. The Controls page lists the bindings without a reset, and shows the pad's buttons when the wheel is selected.
17. English only, inside a translated menu.

For its solidity:

18. The Mods page is the game's HUD page in disguise: each HUD row the game adds shows up in it, and the game's HUD logic runs underneath.
19. The hidden rows and the menu's buttons are listed by name: one button renamed by an update cost the whole page.
20. The title is found by its size, the labels by their order, and the images to hide by a part of their name: a change of layout breaks them without an error.
21. The request to open the Mods page is a flag read at the next opening of the HUD page: if that opening fails, the next real visit to the HUD page shows the mods instead.
22. The heading color is a fixed yellow; the part of the mod that reads the game's style sheet is never called.
23. Nothing is logged on success, so a log cannot tell a page that works from one that was never built.

## 18. Unknowns

- Nothing was observed in the game: the look of the rows, the position of the button and the exact behavior of the footer prompt are read from the code only.
- Whether the "Mods" button is fully absent in the current game, or present but misplaced: absent is the likely answer (15.1), not verified.
- Whether `AccessibilityButton` is the former `InterfaceButton` renamed, and where `DiscordAccountButton` sits.
- Whether the selectors of the game wrap from the last value to the first, or repeat while a direction is held: that is the game's `CarouselOption`, whose body the interop does not show.
- What the game's HUD page does when it closes after serving as the Mods page (it has `SaveToDisk()` and `LoadFromDisk()`): presumably it saves unchanged HUD values.
- Whether the Settings menu of the main menu and that of the pause menu are the same state; the original treats every `StateSettingsMenu` alike, so the button should appear in both.
- Whether the input pressed during a capture also acts in the menu or in other mods (7.3).
- The name written for a face button inside the game: the one given in 7.1 was reproduced outside it, on .NET 6.
- What the page looked like in the author's screenshots, and what the Nexus page promises: they were not consulted.
- Which mods, outside this install, use the conventions of section 10.

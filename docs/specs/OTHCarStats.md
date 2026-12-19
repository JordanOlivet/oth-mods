# OTHCarStats 1.0.1: specification for a clean-room rework

Written by the reading agent of ADR-010 from the decompiled DLL, its README, its changelog and the game's current interop. It holds no code of the original. Game type and member names are the game's own, as BepInEx's interop names them (no `Il2Cpp` prefix; `VehiclePhysics.` where the type lives in that namespace). Where the README and the code disagree, the code's behavior is given and the README's claim is noted.

## 1. Overview

OTHCarStats adds a "performance card" to the right side of the mechanic menu (the merchant / garage menu, `StateMerchantMenu`), styled after the game's own description panel. It reads the game's vehicle data and shows, for the car in question: a class letter (D to S) with a performance index (PI), five 0-100 bars (Top Speed, Acceleration, Climbing, Handling, Off-road), technical data, and on a second tab driving data (a side-view schematic with the center of gravity, tip-over angles, ground clearance, tires, top speed per gear, drivetrain, turning radius, winch). When a part is highlighted in the upgrade lists, the card previews the car after the purchase. Any stock car can be overlaid in blue for comparison. A center of gravity marker can be drawn over the 3D car. All values are theoretical, computed from physics data; the mod changes nothing in the game, the save or the network.

## 2. Source and credit

- Name: OTHCarStats. Version 1.0.1 (2026-10-25; 1.0.0 on 2026-10-24). Author: KoZi.
- Nexus Mods page: https://www.nexusmods.com/overthehill/mods/95
- License: MIT, in the `LICENSE` file shipped in the archive ("Copyright (c) 2026 KoZi"). No public source repository is known; the README mentions building from source, but no link.
- Original platform: MelonLoader 0.7.x mod (`MelonGame("Funselektor", "over the hill")`). In this install it runs on BepInEx 6 IL2CPP through MelonBridge.

## 3. Features

Each feature is a behavior the player sees. "README" says whether the README documents it.

| ID | Feature | README |
|----|---------|--------|
| F1 | Performance card in the mechanic menu: header with tab labels, car name, class letter badge and PI number | yes |
| F2 | Five performance bars (Top Speed, Acceleration, Climbing, Handling, Off-road), 0-100, on one scale shared by every car | yes, with the formulas in outline |
| F3 | Technical data rows: Power, Torque, Weight, Drivetrain, Gears, Tires | yes |
| F4 | Badges "Skid plates" and "Water resistant"; the line "Damage: −X% torque" for the damaged live car (bars stay undamaged) | yes |
| F5 | Upgrade preview: a highlighted, not yet mounted part shows the car after purchase (green / red bar segments and deltas, "current → after" in the data rows, PI delta with the new class letter); a part whose effect cannot be computed shows "effect unknown" | yes |
| F6 | Car selection screen: the highlighted car is shown in its owned configuration, or stock with " (stock)" after its name | yes |
| F7 | Comparison with any stock car, drawn in blue: marker on each bar, second column of numbers, its class and PI, a "vs … (stock)" line; the chosen car is remembered | yes |
| F8 | Driving tab: side-view schematic (wheels, body, CoG symbol, CoG height, front/rear weight split), tip-over angles, ground clearance, tires, max speed per gear (L and H ranges), drivetrain and differentials, turning radius, winch | yes |
| F9 | Center of gravity marker drawn over the 3D live car (checkered symbol, dashed line to the ground, height tag), shown on the Driving tab or when pinned | yes |
| F10 | Keyboard and gamepad controls (tap / hold on the pad), with hints in the card footer for the device used last, using the game's own button icons when found | yes |
| F11 | Metric or imperial units | yes |
| F12 | Remembered state: pinned marker and last compared car, saved in the preferences; tab and comparison on/off kept for the session | partly (the tab and the comparison state staying on within a session are not stated) |
| F13 | Data dump to CSV (`cars.csv`, `upgrades.csv`) and diagnostic log lines, behind a setting | yes |
| F14 | The card refreshes on its own right after a part is bought or mounted, and follows the parts the car really carries | changelog 1.0.1 only |
| F15 | Robustness: if the merchant hooks are missing, one warning and no card; any unexpected exception switches the whole mod off with one warning | yes in outline ("a single warning … the card hides") |
| F16 | Glyph fallback: when the game's font lacks a character (− ″ — → ·), an ASCII stand-in is drawn | no |
| F17 | One-time migration of old default key bindings | yes (the internal counter) |

## 4. On screen

### 4.1 When the card exists and when it shows

- The card is built when the mechanic menu opens and destroyed when it closes. The menu is `StateMerchantMenu`; "open" is the postfix of its `Open()` once its `merchantMenuUIContext` (`ContextUIMerchantMenu`) is non-null (checked again each frame until it is). "Closed" is the postfix of `Close()`, or the context becoming null (destroyed), or another `StateMerchantMenu` instance opening.
- It is visible only when all hold: the `Enabled` setting is true; the mod has not disabled itself; the menu is open; the menu is the top state of the game's state stack (`HybridSingleton<GameStateManager>.Instance.PeekState()` is this menu; checked every frame; if that call throws, it is treated as "not on top" and not retried for 1 s); the menu has focus (postfix of `OnFocus()` sets it, `OnDefocus()` clears it; becoming top again also restores focus); the context is alive; and a card model could be built (section 4.3). So a popup pushed over the menu hides the card, and it comes back when the popup closes.
- It is attached as a child of the menu context's transform (so it lives in the menu's UI canvas, drawn above the menu), takes no input (non-interactable, no raycast targets).
- The card model is rebuilt only when something marks it out of date: a selection change, a highlighted vehicle, a sub-menu (tab) change, a focus change, a card tab change, a comparison change, a part change (then also every 0.25 s for 1.5 s after it), or a retry timer (1 s while the highlighted car cannot be resolved, 5 s when a car or spec cannot be read). The marker and prompts update per frame without a rebuild.

### 4.2 Menu tabs

The game's sub-menu (`StateMerchantMenu.currentSubMenu`, enum `MerchantSubMenu`: None, SelectVehicle, PerformanceUpgrades, CosmeticUpgrades, Liveries, Tools in the current game) matters in one way only: on SelectVehicle (the car selection screen) the card follows the highlighted car; on every other sub-menu it follows the live car. Any change of sub-menu triggers a rebuild. (The original classified the sub-menu by its numeric value with one more value than the current enum has; see Unknowns.)

### 4.3 Which car the card shows

Inputs: the highlighted item (from the selection postfixes, section 7), the live car (the local player's car), the comparison car and the `CompareStockVsStock` setting.

1. On the car selection screen, if a car is highlighted: the highlighted item is looked up in `StateMerchantMenu.buttonByInventoryItemSO` (the selected `UIMerchantButtonSelector` → `InventoryItemScriptableObject`), cast to `CarInfo`, and matched by asset name in the catalog (section 6.1). If the item cannot be read yet, the card hides and retries every 1 s. If the car is not in the catalog, the card hides.
2. The live car is read (section 7, `LocalCar` routes). If reading throws, the card hides and retries in 5 s.
3. Stock-vs-stock is on when a comparison car is active and `CompareStockVsStock` is true.
4. Shown car and mode:
   - A highlighted car exists: show it. It is shown "live" only if it is the live car and stock-vs-stock is off. Otherwise it is shown "off the car" (step 5), forced stock when stock-vs-stock is on.
   - No highlighted car, a live car with a catalog entry exists: show the live car, "live".
   - No live car entry: if a live car object exists but has no catalog entry, or the menu is not a garage (`StateMerchantMenu.isGarage` false), the card hides and retries in 5 s. In a garage with no live car, show the menu's car (`StateMerchantMenu.currentCar.CarInfo`), "off the car".
5. "Off the car" view: if forced stock, the stock view with " (stock)" appended to the name. Otherwise ownership is checked (`InventoryUtility.GetOwnedVehicles()` contains an item whose `ItemId` equals the car's `CarInfo.ItemId`). Owned: the owned configuration (stock engine tier 0 plus the effects of every part the inventory lists as mounted on that car, section 6.6); if the car has no mounted part this is the plain stock view without the suffix. Not owned, ownership unreadable, mounted parts unreadable, or any part's effect unknown: the stock view with " (stock)".
6. "Live" view: section 6.7.
7. The upgrade preview (F5) is possible only for a "live" view on a sub-menu other than the car selection screen.
8. The comparison car, if any, is always its stock view (engine tier 0, no parts).
9. The damage line is computed only for a "live" view.

README note: the README says the marker is drawn only on the car being driven; the code agrees (marker only for "live" views).

### 4.4 Card frame and style

- Anchor: top-right corner of the menu context's rect; pivot top-right; offset 73 px left and 134 px down from that corner. Width 585. Height = bottom of the content + 22, capped at 600. Padding 22 on every side, so the inner width is 541. All positions below are from the card's top-left, y downwards, in the canvas's units.
- Style source: `ContextUIMerchantMenu.DescriptionPanel` (a `RectTransform`). Among its `TMP_Text` children (inactive included): the title style comes from the first whose GameObject name contains "Title", the body style from the first whose name contains "Description" (case-insensitive); missing body → the first text found; missing title → the body. Each style keeps font asset, shared material, font style and size; its color is kept (alpha forced to 1) unless its luminance 0.299 r + 0.587 g + 0.114 b is below 0.4, then #ECEBE5 is used. No text at all → the card fails (warning, see 8.4).
- Body size fs = body font size clamped to 18..22. Primary color = body color; dim color = primary × 0.72 (alpha 1).
- Background: each direct child of the description panel whose name contains "Back", "Blur" or "Opacity" (case-insensitive) is cloned under the card, stretched to fill it, placed behind the content in its original order, and stripped of every component except Transform, CanvasRenderer, Graphic, Mask, RectMask2D, and components whose class name contains "Rounded", "Translucent" or "Blur". Clones left with no Graphic are dropped. If none remains: a plain panel of color (0.07, 0.086, 0.11, 0.8) and the warning "The description panel has no background to clone; the card uses a plain dark panel instead".
- Derived sizes (all rounded to whole units): bar row = 1.55 fs; spec row = 1.4 fs; pill height = 1.45 fs; title band = 1.25 fs; name band = 1.5 fs; header = title band + name band; gap = 0.6 fs.
- Colors: accent #F2CF3C; gain fill #73D36B; loss fill #E2614F; gain text #8BE083; loss text #EE7B69; compare fill #6FB6FF; compare text #8CC5FF; ink (text on accent) #222222; bar track white α 0.13; dividers white α 0.18 (2 px high); pills and gear chips white α 0.14; inactive tab black α 0.32; key caps white α 0.24.
- Text: TextMeshPro, no wrapping; labels in data columns auto-shrink down to 60 % of their size and end with an ellipsis; others overflow. Alignments are middle-left, center or middle-right as stated.
- Glyph fallback (F16): at build, for each of − (U+2212), ″ (U+2033), — (U+2014), → (U+2192), · (U+00B7) missing from the body font, every displayed text replaces it with "-", "\"", "-", "->", "-" respectively.

### 4.5 Header (both tabs)

- Tab labels at the top-left: "PERFORMANCE" then "DRIVING", title font at 0.78 fs, character spacing 3, centered, at x = 22, y = 22, height = title band − 2, width = text width + fs (rounded up), 6 apart. Active tab: accent background, ink text. Inactive: black α 0.32 background, primary text.
- Car name: x = 22, y = 22 + title band, height = name band, title font 1.3 fs, primary, middle-left; width = badge x − 34 (minus PI-change width + 8 when a PI change shows).
- Class badge: accent rectangle, width and height = 1.9 fs (rounded), at x = 563 − PI width − 8 − badge width, vertically centered in the header (y = 22 + (header − badge height) / 2), with the class letter centered in ink, title font 1.3 fs.
- PI number: title font 1.55 fs, primary, middle-right, at x = 563 − PI width with PI width = 3.4 fs (rounded), same height as the badge.
- PI change (preview only, when the preview PI differs): title font 1.0 fs, middle-right, width 5 fs (rounded), right edge 8 left of the badge. Text "+N" or "−N" (N = preview PI − current PI), followed by " → L" when the preview class letter L differs. Gain text color if the PI rises, loss text color if it falls.

### 4.6 Comparison row (both tabs, only while comparing)

Placed at y = 22 + header + gap, height one spec row (scaled, 4.7): text "vs " + compare car name + " (stock)", body 0.95 fs, compare text color, middle-left, x = 22, width badge x − 34; a compare-fill square of side min(spec row, 1.2 fs) centered under the class badge with the compare car's class letter in ink (title font 0.95 fs); the compare PI in compare text color, title font 1.05 fs, middle-right, in the PI column.

### 4.7 Performance tab body

From top to bottom, starting under the header (and the comparison row):

1. Five bar rows, labels "Top Speed", "Acceleration", "Climbing", "Handling", "Off-road", each one bar row high:
   - Name: x 0 (relative to the inner area), width round(0.3 × 541) = 162, body 0.95 fs, primary, middle-left.
   - Columns from the right edge of the inner area: the compare number (only while comparing), width 2.2 fs, then a 6 gap; the change column (reserved whenever a preview is possible, even with nothing highlighted), width 2.4 fs, then a 6 gap; then the value column, width 2.2 fs. Value: body 0.95 fs, primary, middle-right. Change: "+N" / "−N" (preview − current), body 0.9 fs, gain or loss text color, shown only when the preview value differs. Compare: the compare car's value, body 0.95 fs, compare text color.
   - Track: x = 170, height max(8, 0.5 fs) vertically centered, width = max(60, value column x − 8 − 170), white α 0.13. Fill (primary) from 0 to min(current, preview) %, clamped 0..100. When a preview differs: a segment from min to max of (current, preview), at least 2 wide, gain fill if the preview is higher, loss fill if lower. Compare marker: a compare-fill tick, width max(3, 0.17 fs), height track + 8, centered at the compare value's position.
2. A divider, with 0.7 × gap of space above and below.
3. Six data rows, labels "Power", "Torque", "Weight", "Drivetrain", "Gears", "Tires", each one spec row high. Name column 0.38 × inner width (0.25 while comparing), body 0.9 fs, dim color, middle-left. Value column 0.62 × inner width (0.43 while comparing, minus a gap of round(fs)), body 0.95 fs, primary, middle-right, rich text, auto-shrink. Compare column: the rest of the width, compare text color, auto-shrink. With a preview whose text differs: "current → preview", the preview part colored #8BE083 (gain), #EE7B69 (loss) or #F2CF3C (neutral) per 6.10. While comparing, the Drivetrain texts use the short form (6.9).
4. The notice "effect unknown" (when the highlighted part's effect is unknown): body 0.9 fs, accent color, middle-left, one spec row, after 0.6 × gap.
5. Badges, after 0.6 × gap: pills "Skid plates" and/or "Water resistant" (of the preview car when there is one, else of the current car), white α 0.14 background, body 0.85 fs centered primary, width text width + fs (rounded up), 0.5 fs apart, pill height.
6. The damage line "Damage: −X% torque", after 0.6 × gap, body 0.9 fs, loss fill color, one spec row.
7. The footer (4.10).

Fitting: the height needed by the rows and gaps above is compared with the room left (600 − (44 + header + gap) − footer room). If it does not fit, row heights, pill height and gaps are scaled by room / need, clamped to 0.78..1.

### 4.8 Driving tab body

From top to bottom:

1. Comparison row (4.6), then the notice "effect unknown" if any (one spec row).
2. Side-view schematic (F8), full inner width, height round(5.5 fs), followed by 0.6 × gap. Content:
   - Ground line: 2 px, white α 0.35, from x 4 to width − 4, at the ground y.
   - Geometry (in meters, then scaled): wheelbase clamped 0.5..8 (non-finite → 2.6); wheel radius r clamped 0.1..1.2 (→ 0.4); CoG height clamped 0.05..5 (→ 0.8); CoG-to-rear clamped −0.25..1.25 × wheelbase (→ half the wheelbase); preview CoG height clamped likewise. Body from 1.1 r above the ground up to the belt line = max(2.9 r, highest CoG shown + 0.5 r); cab from the belt line up to belt + 1.3 r, spanning 0.1 to 0.88 of the wheelbase from the rear axle; rear overhang 0.28 × wheelbase, front overhang 0.3 × wheelbase. Scale = min((width − 12) / overall length, (height − 10) / cab top). Horizontally centered; ground at height − 6. Rear is on the left, front on the right.
   - Body and cab: rounded rectangles (sprite drawn by the mod, white, outline 1.6 px fully opaque, inside 22 % opacity, corner radius 10 for the body, 5 for the cab whose bottom edge is open), nine-sliced, tinted white α 0.55.
   - Wheels at both axles: round sprite with a light outer edge, dark tire and grey hub (sprite drawn by the mod).
   - CoG symbol, size round(fs), at (CoG-to-rear, CoG height): a disc with a light outer ring, thin dark ring and a checkered center (two opposite quadrants dark, two light), the usual center of gravity symbol. When a preview changes the CoG height, a second symbol at 50 % opacity at the preview height.
   - Dashed vertical line from the bottom of the (preview, else current) symbol to the ground: 2 thick, dashes 4, gaps 3, white α 0.9.
   - Height label right of the line (x = CoG x + 8, width 150, height round(1.1 × symbol)), midway between the symbol and the ground but kept above the ground: the CoG height text, or "current → <#F2CF3C>preview</color>". Body 0.85 fs, primary, rich text.
   - Top-left: the weight split "F a% / R b%" (width 170). Top-right: "FRONT →" (x = width − 112, width 110, middle-right). Both body 0.85 fs, primary.
3. The heading "TIP-OVER ANGLES (STATIC)" (body 0.78 fs, dim, character spacing 3), then three rows labelled "Side", "Uphill", "Downhill".
4. A divider, the heading "MAX SPEED PER GEAR (km/h)" (the unit taken from the first gear speed's text: "km/h" or "mph"; no parentheses if none), then the gear chips.
   - One chip per gear speed, L range first (if the car has a low range) then H range, labels "1L", "2L", …, "1H", "2H", …. Chip text: label, a space, the number without unit; with a differing preview " → <#F2CF3C>N</color>"; while comparing " · <#8CC5FF>N</color>" (the compare car's speed for the same label, if it has one). Pill background, body 0.85 fs centered, rich text, height round(1.2 fs), width text width + 0.8 fs (rounded up), 0.4 fs apart, wrapping to new lines across the inner width with 0.3 fs between lines.
5. A divider, then the rows "Ground clearance", "Tires", "Drivetrain", "Center diff", "Inter-axle diff", "Turning radius", "Winch".
- Driving rows: height round(1.2 fs); headings round(0.95 fs); name column 0.34 × inner width (0.27 while comparing), value column 0.66 (0.42 while comparing, minus round(fs)), the rest for the compare column; same fonts, colors and preview coloring as the Performance data rows.
- The same fitting rule as 4.7 applies, with the schematic's height also taken from the room.
- If the schematic cannot be drawn, it is dropped for the rest of the menu visit with the warning "The side-view schematic could not be drawn (…); the Driving tab goes on without it".

### 4.9 Texts shown (verbatim)

- Tabs: "PERFORMANCE", "DRIVING".
- Bars: "Top Speed", "Acceleration", "Climbing", "Handling", "Off-road".
- Data rows: "Power", "Torque", "Weight", "Drivetrain", "Gears", "Tires".
- Driving rows: "Side", "Uphill", "Downhill" (internally "Tip-over: side/uphill/downhill"), "Ground clearance", "Tires", "Drivetrain", "Center diff", "Inter-axle diff", "Turning radius", "Winch".
- Headings: "TIP-OVER ANGLES (STATIC)", "MAX SPEED PER GEAR (km/h)" or "MAX SPEED PER GEAR (mph)", "FRONT →".
- Badges: "Skid plates", "Water resistant".
- Lines: "effect unknown", "Damage: −X% torque", "vs NAME (stock)", " (stock)" after a car name.
- Drivetrain values: "4x2", "4x4 part-time", "4x4 full-time", each optionally followed by " + low range"; short form while comparing: "PT", "FT", "+ low" in place of "part-time", "full-time", "+ low range".
- Differential values: "Open", "Locked", "Limited-slip", "—".
- Marker tag: "Center of gravity · 52 cm" (with " → <#F2CF3C>…</color>" for a preview).
- Footer, keyboard: "Tabs", "Compare", "Car", "Pin CoG", separators "·" and "/". Footer, pad: "Switch tab", "Pin CoG", "Compare", "Off", the word "hold" before held actions.
- The card's texts are always English (README).

### 4.10 Footer (control hints, F10)

- Shown below the content when there are hints: 0.5 × gap, a divider line, 0.5 × gap, then a row of height round(1.25 fs). Built from left to right; if wider than the inner width, the whole row is scaled down uniformly to fit.
- Elements: hints separated by "·" with 0.3 fs on each side; a held hint starts with "hold"; key caps of one hint separated by "/"; then the hint's label. Text at 0.8 fs: separators and "hold" in the dim color, labels in primary. A key cap is either the game's button icon (height of the row, width by its aspect ratio clamped 0.8..2.4) or a box (white α 0.24, at least as wide as the row is high, text width + 0.7 fs) with the key or button name in primary.
- Keyboard set: "[1]/[2] Tabs · [C] Compare · [,]/[.] Car · [B] Pin CoG" with the configured keys. Key cap text: the keyboard layout's display name of the key when it is a single printable character (upper-cased), else a name table: Comma ",", Period ".", Slash "/", Backslash "\", Semicolon ";", Quote "'", Minus "-", Equals "=", LeftBracket "[", RightBracket "]", Backquote "`", arrows "Up" "Down" "Left" "Right", Shift, Ctrl, Alt (left and right), Escape "Esc", Backspace "Bksp"; "DigitN" → "N"; "NumpadX" → "Num X"; a one-letter name upper-cased; any other name as is.
- Pad set: "[tab button] Switch tab · hold [tab button] Pin CoG · [compare button] Compare · hold [compare button] Off".
- Device choice, re-checked every 0.25 s: the pad set when a gamepad exists and either `GameInput.LastInputSource` is Gamepad, or it is neither Keyboard nor Mouse and `GameInput.ControlScheme` is Gamepad; else the keyboard set. The pad is a PlayStation pad when its control class name contains "DualShock" or "DualSense".
- Pad icons: the game's `InputIcons` asset, looked for on the `UIInputActionIcon` components under the menu context (`inputIcons`), else among all loaded `InputIcons`; up to 5 attempts 2 s apart per menu visit. The sprite comes from its `PS` or `XBOX` set (`InputIcons.GamepadIcons`: ButtonSouth, ButtonEast, ButtonWest, ButtonNorth, LeftShoulder, RightShoulder, LeftTrigger, RightTrigger, LeftStickPress, RightStickPress, StartButton, SelectButton, DpadUp, DpadDown, DpadLeft, DpadRight). Without an icon, the cap shows the name: Xbox "A" "B" "X" "Y" "LB" "RB" "LT" "RT" "L3" "R3" "Menu" "View" "D-pad up/down/left/right"; PlayStation "Cross" "Circle" "Square" "Triangle" "L1" "R1" "L2" "R2" "L3" "R3" "Options" "Share" and the same D-pad names.

### 4.11 Controls (F10)

Read only while the card is visible with a model (polled each frame). Keyboard keys act on the frame they are pressed. When polling starts (card appears), both pad buttons are ignored until released, so a button held while opening the menu does nothing.

| Action | Keyboard (setting, default) | Pad |
|--------|------------------------------|-----|
| Performance tab | `KeyTabPerformance`, Digit1 | tab button tap toggles Performance ↔ Driving |
| Driving tab | `KeyTabDriving`, Digit2 | (same tap) |
| Pin / unpin the CoG marker | `KeyCogMarker`, B | tab button hold |
| Comparison on/off | `KeyCompare`, C: off if on; if off, on with the last compared car if it is still in the catalog, else the first catalog car | compare button hold: off |
| Previous compare car | `KeyComparePrev`, Comma | none |
| Next compare car | `KeyCompareNext`, Period | compare button tap |

- Pad buttons: `PadTab` (default rightStickButton, R3) and `PadCompare` (default selectButton, View).
- Tap and hold: a press shorter than `HoldSeconds` is a tap, fired on release. A press reaching `HoldSeconds` fires a hold once at that moment; its release does nothing. (If a release is seen after the time has already passed without the hold having fired, it counts as a hold.)
- Cycling: the catalog cars sorted by id (ordinal, case-insensitive) form a ring with "off" as an extra position: off → first car → … → last car → off. "Next" moves forward, "previous" backward; starting from "off" when not comparing.
- The card tab is kept for the whole game session (it is not reset when the menu reopens). The comparison on/off state is kept for the session too; at game start it is off, with the last compared car remembered from the preferences.

### 4.12 CoG marker on the 3D car (F9)

- Wanted when the card is visible with a model, the shown car is the "live" car, and either the Driving tab is shown or the marker is pinned.
- Drawn on its own screen-space overlay canvas (sorting order 32000, non-interactive), so it is visible through the bodywork. Unit u = max(0.5, screen height / 1080).
- Icon: the CoG symbol sprite (4.8), 44 u wide, centered on the screen projection of the CoG point.
- CoG point: the live car's `Rigidbody.worldCenterOfMass`, moved along the car's up axis by (preview CoG height − current CoG height) when a preview changes the CoG height.
- Ground point: the point straight under the CoG in the car's local frame, at the measured ground height (mean local height of grounded wheel contacts, 6.4; measured at most every 0.5 s) or, when that fails, at the CoG's local height minus the live car's own CoG height (before any parts correction), else the card's CoG height.
- Dashed line from the icon's edge (the icon radius 22 u along the direction) to the ground point, drawn only if that distance exceeds 1.5 × 22 u and the ground is in front of the camera: thickness 3 u, dashes 8 u, gaps 6 u, white α 0.95 with a black α 0.75 outline of 1 u; at most 120 dashes.
- Tag: a dark panel (0.07, 0.086, 0.11, 0.82), height 26 u, padding 7 u each side, text centered 18 u, color (0.93, 0.92, 0.9), rich text, the card's body font. Text "Center of gravity · " + CoG height text (+ " → <#F2CF3C>preview</color>"). Placed 6 u from the icon's edge, on the right by default; on the left if the right tag would leave the screen (margin 4 u) or overlap the card's screen rectangle (grown by the margin) while the left one fits and does not; if neither is clean, left only when the right one leaves the screen.
- Hidden when the CoG is behind the camera (depth ≤ 0.01) or outside the screen minus the margin.
- Camera: `Camera.main` if it is active, enabled, renders to the screen (no target texture), of type Game and its culling mask includes the car's layer; else the highest-depth camera meeting the same tests; else `Camera.main` if usable even without the layer; else none, looked for again every 1 s with the one-time warning "The center-of-gravity marker found no camera that draws the car; it stays hidden (it looks again every second)".
- Any exception in the marker switches the marker off until the menu reopens: "The center-of-gravity marker failed (…); it stays off until the menu is reopened".

## 5. Settings

MelonPreferences category `OTHCarStats` (in `UserData/MelonPreferences.cfg`). Saved once at load (after creating the entries and the key migration). Values are read from the entries each time they are used, so a change made in the game through a configurator applies live; a hand edit of the file is read at the next start (README: "Edit the file while the game is closed").

| Key | Type | Default | Range / parsing | Description text in the entry | When read | Live |
|-----|------|---------|-----------------|-------------------------------|-----------|------|
| `Enabled` | bool | true | | (none) | every frame | yes: false hides the card and stops the dump |
| `Units` | string | "Metric" | "Imperial" (case-insensitive) → imperial; anything else → metric | "Metric or Imperial" | each card rebuild | at the next rebuild |
| `CompareStockVsStock` | bool | true | | (none) | each rebuild | at the next rebuild |
| `KeyTabPerformance` | string | "Digit1" | Unity `Key` name | "Show the Performance tab of the card (Unity Key name)" | each poll (re-parsed when the text changes) | yes |
| `KeyTabDriving` | string | "Digit2" | as above | "Show the Driving tab of the card (Unity Key name)" | each poll | yes |
| `KeyCompare` | string | "C" | as above | "Turn the car comparison on or off (Unity Key name)" | each poll | yes |
| `KeyComparePrev` | string | "Comma" | as above | "Previous car to compare with (Unity Key name)" | each poll | yes |
| `KeyCompareNext` | string | "Period" | as above | "Next car to compare with (Unity Key name)" | each poll | yes |
| `KeyCogMarker` | string | "B" | as above | "Pin the center-of-gravity marker on the car (Unity Key name)" | each poll | yes |
| `PadTab` | string | "rightStickButton" | pad name or alias | "Pad button: tap switches the card tab, hold pins the center-of-gravity marker (Unity Gamepad control name)" | each poll | yes |
| `PadCompare` | string | "selectButton" | pad name or alias | "Pad button: tap picks the next car to compare with (off, every car, off), hold turns the comparison off (Unity Gamepad control name)" | each poll | yes |
| `HoldSeconds` | float | 0.5 | clamped 0.2..3; NaN, infinite or ≤ 0 → 0.5 | "Seconds a pad button has to be held to count as a hold (0.2 to 3)" | each poll | yes |
| `CogMarkerPinned` | bool | false | | (none) | at each menu open; written at menu close | written by the mod |
| `LastCompareCarId` | string | "" | a catalog car id (asset name), trimmed, case-insensitive | (none) | at each menu open; written when a compare car is chosen, saved at menu close | written by the mod |
| `EnableDataDump` | bool | false | | (none) | at menu open (dump), and for every diagnostic line | yes |
| `KeysMigrationVersion` | int | 0 | | "Internal: key-binding migrations already applied. Do not edit." | at load | no |

- Key names: trimmed, case-insensitive names of `UnityEngine.InputSystem.Key`. Rejected, falling back to the default: empty text, text containing a comma, text made only of digits and signs (a number), an unknown name, and the enum's zero value (None).
- Pad names: first the aliases (case-insensitive) A → buttonSouth, B → buttonEast, X → buttonWest, Y → buttonNorth, LB → leftShoulder, RB → rightShoulder, LT → leftTrigger, RT → rightTrigger, L3 → leftStickButton, R3 → rightStickButton, Start and Menu → startButton, Select and View → selectButton; else the control names buttonSouth, buttonEast, buttonWest, buttonNorth, leftShoulder, rightShoulder, leftTrigger, rightTrigger, leftStickButton, rightStickButton, startButton, selectButton, dpadUp, dpadDown, dpadLeft, dpadRight (case-insensitive), with the same rejections. Setting both pad entries to the same button makes both act (README).
- Key migration (F17): when `KeysMigrationVersion` < 1, a saved `KeyComparePrev` equal to "Z" becomes "Comma", `KeyCompareNext` "X" becomes "Period", `KeyCogMarker` "G" becomes "B" (comparison trimmed, case-insensitive; other values kept); then the version is set to 1.
- Preferences save at menu close: if `CogMarkerPinned` differs from the current pin state it is updated; if it or `LastCompareCarId` changed, the preferences are saved. A failed save logs once "The settings could not be saved (…); the pinned marker and the compare car will not be remembered".
- Settings are not reset on menu open except: the pin state is reloaded from `CogMarkerPinned`, the compare car id from `LastCompareCarId` (an empty id also turns comparing off).

## 6. Formulas

Notation: rounding is "half away from zero" everywhere. g = 9.81 m/s². Angles from atan / asin are converted to degrees.

### 6.1 Catalog

- Source: `InventoryUtility.GetAllVehicles()`. Kept: items that cast to `CarInfo` with non-null `carCategorySetup`, `tireAsset` and `suspensionSetup`. Id = the `CarInfo` asset name. Display name = `CarInfo.Name.GetLocalizedString()` (the inherited `InventoryItemScriptableObject.Name`) unless blank or starting with "No translation" (then the asset name). Sorted by id, ordinal case-insensitive. Built once per session on the first non-empty result. In the current game: 21 cars, all usable (log of 2026-12-17/18).
- Cars are matched everywhere by `CarInfo` asset name, case-insensitive.

### 6.2 Engine data (torque curve, rev limit, speed limit)

Inputs: an engine settings object (`VehiclePhysics.Engine.Settings`) and a speed control settings object (`VehiclePhysics.SpeedControl.Settings`).

- Stock engine of a car at tier k: `CarInfo.carCategorySetup.engineTiers[k]` (`EngineTier.engine`, `EngineTier.speedControl`). Live engine: `VPVehicleController.engine` and `.speedControl` of the live car.
- The engine settings are copied field by field (every public primitive or enum setting) into a fresh `Engine.Settings`; for a damaged live car (6.8) its `torqueCapLimit` is replaced by `CarDamageSystem.originalMaxTorque`.
- Effective max rpm = `maxRpm`, except when `rpmLimiter` is on, `rpmLimiterMax` > 0 and (`maxRpm` ≤ 0 or `rpmLimiterMax` < `maxRpm`): then `rpmLimiterMax`.
- Torque curve: a standalone `VehiclePhysics.Engine` is created with the copied settings (`settings` set), its `Initialize()` (from `Block`) called (a throw is logged once and ignored), then `CalculateTorque(rpm, 1)` (full throttle) sampled from start = `idleRpm` clamped to 0..max rpm, up to max rpm, step = max(100 rpm, (max − start) / 4095), plus a last sample exactly at max rpm. Non-finite samples are dropped. A curve with fewer than 3 points or whose largest torque is ≤ 0 is treated as empty (warning once). Curves are cached per (`carCategorySetup` name, tier) for the session; live curves are not cached.
- Speed limit (km/h): when `speedLimiter` is on, `speedLimit` (m/s; for a damaged live car `CarDamageSystem.originalSpeedLimit`) × 3.6; else none.

### 6.3 Drivetrain

- Forward gear ratios: `Gearbox.Settings.forwardGearRatios` (stock: `carCategorySetup.gearbox`; live: `VPVehicleController.gearbox`). Non-finite or non-positive ratios are dropped.
- Final drive: always 1 (the range ratios carry the axle ratio).
- High range ratio H: `HighLowGearsDifferentialSettings.highGearsGearRatio` if > 0; else the live `VPVehicleController.differential.gearRatio`, or 1 for a stock car.
- Low range ratio L (optional): `lowGearsGearRatio` when > 0 and differing from H by more than 0.0001; else none (no low range).
- Center and inter-axle differentials: `Differential.Settings.type` of `centerDifferential` / `interAxleDifferential` (stock from `carCategorySetup`, live from `VPVehicleController`): missing → none ("—"); Open → "Open"; Locked → "Locked"; Viscous, ClutchPack, TorqueBias → "Limited-slip".
- Drive type from `Driveline.Settings.drivenAxles` (stock: the prefab's `VPVehicleController.driveline`; live: the live one): None or SingleAxle → 4x2; otherwise 4x4 part-time when there is no center differential or its type is Locked, else 4x4 full-time.
- Driveline efficiency η: `driveline.efficiency` (prefab for stock, live for live; 0 if missing).

### 6.4 Geometry (wheelbase, track, CoG, clearance)

All positions are in the car's local frame (root transform), x sideways, y up, z forward.

- Wheel mount points: `VPVehicleController.axles[0]` and `[1]` (`VPAxle.leftWheel`, `.rightWheel`, each a `VehiclePhysics.WheelColliderBehaviour`), transform positions. Fewer than 2 axles or a missing wheel → the car cannot be read.
- Axle z = mean z of its two wheels. Wheelbase = |z₀ − z₁|. Rear axle z = the smaller of the two. Track = |x of axle 0 right − x of axle 0 left|.
- Center of mass: stock = the prefab's `VehicleBase.centerOfMass` transform position; live = `Rigidbody.worldCenterOfMass` (the `VehicleBase.cachedRigidbody`, else the car's Rigidbody).
- Wheel radius r: stock = `CarInfo.suspensionSetup.radius` (a warning once if the prefab's wheel collider radius differs by more than 0.001); live = the front-left wheel's `VPFunselektor3DWheelCollider.radius`, else its `WheelColliderBehaviour.tireRadius`.
- Ground height G (local y): live = the mean local y of the contact points (`VehicleBase.wheelState[i].wheelContact.point`, only wheels with `grounded`, only points within 6 m of the root), if at least 2 such points and their spread (max − min) ≤ 0.15 m; otherwise, and always for stock, G = mean y of the four wheel mount points − r.
- CoG height h = CoM y − G. CoG-to-rear d = CoM z − rear axle z.
- Body bottom B: the lowest local y among the 8 corners of the bounds of every non-trigger MeshCollider (its shared mesh bounds) and BoxCollider (center and size) under the child named "Collider" (inactive included); if there is no such child, under the whole car excluding anything under a transform named "Axles". If none found: `CarInfo.carColliderBoundsCenter.y` − `carColliderBounds.y` / 2 when `carColliderBounds.y` > 0. Else unknown.
- Ground clearance = B − G (0 when B is unknown).
- Suspension travel: stock = `CarInfo.suspensionSetup.suspensionTravel`; live = the front-left `VPFunselektor3DWheelCollider.suspensionTravel`, else the stock value.
- Tire width (optional): the front-left `VPFunselektor3DWheelCollider.tireWidth` (prefab for stock).
- Max steer angle: `Steering.Settings.maxSteerAngle` (stock `carCategorySetup.steering`, live `VPVehicleController.steering`), 0 if missing.
- Mass: stock `carCategorySetup.mass` (a warning once if the prefab Rigidbody mass differs by more than 0.5 kg); live `Rigidbody.mass`.
- Winch: max tension = `carCategorySetup.winchMaxTension` (N), both cases. Range (optional): stock = the prefab's `VehicleWinchSystem.maxWinchRange` (field; in children, inactive included); live = the live `VehicleWinchSystem.MaxWinchRange` (property).
- The stock prefab is loaded through Addressables with key "Prefabs/Cars/Car_" + car id, synchronously (`LoadAssetAsync<GameObject>` then `WaitForCompletion()`, falling back to `LoadAssetAsync<Object>`), read, and released at once. The extracted values are cached per car for the session; a failed car is not retried.

### 6.5 Tires

- Base friction: `TireDataStandardAsset.tireSettings` (`TireFrictionStandard.Settings`) `lateralPeakFriction` and `longitudinalPeakFriction`; asset = `CarInfo.tireAsset` (stock) or `VPVehicleController.tireData` (live).
- Tier modifier m(t): `tier1GripModifier` for t ≤ 0, `tier2GripModifier` for t = 1, `tier3GripModifier` for t ≥ 2.
- Lateral grip μ_lat = lateralPeakFriction + m(t); longitudinal grip μ_long = longitudinalPeakFriction + m(t). Stock uses t = 0. Live uses t = the highest `WheelUpgradeEffect.tier` among the effects of `VehicleCustomizationController.GetMountedUpgrades()` (0 when none).

### 6.6 Upgrade effects and their deltas

A part is a `VehiclePartSO` (its `Effects` list of `UpgradeEffect`). Each effect is classified by its runtime type:

| Effect type | Read | Delta |
|-------------|------|-------|
| `EngineUpgradeEffect` | `tier` | torque curve, max rpm and speed limit replaced by engine tier `tier` of the car (6.2). Unknown if the tier does not exist, its curve is empty, or the tier has no speed limiter while the current car has one |
| `WheelUpgradeEffect` | `tier` | μ_lat and μ_long replaced by base + m(tier) from `CarInfo.tireAsset` (diameter and width unchanged; README: an unconfirmed assumption) |
| `SuspensionLiftUpgradeEffect` | `suspensionModifier` | raise Δ = 0.75 × (target modifier − currently mounted lift modifier), added to both CoG height and ground clearance. The mounted lift modifier = the largest `suspensionModifier` among the mounted parts, 0 if none. Unknown if the mounted list cannot be read |
| `ProtectionUpgradeEffect` | | underbody protection on ("Skid plates") |
| `WaterResistanceUpgradeEffect` | | water resistance on ("Water resistant") |
| `WinchUpgradeEffect` | `MaxRangeModifier` | winch range = prefab `maxWinchRange` × modifier; unknown if the prefab has no winch or the result is not finite and positive |
| `LiveryAppliedEffect`, `HeadlightsMountedEffect`, `LightCoversAppliedEffect` | | neutral: no change, not unknown |
| any other type | | the whole part's effect is unknown |

- A part's delta merges its effects in order: later values replace earlier ones, except lift raise and mass change, which add up. A part with no effect, or only neutral ones, has an empty delta (no preview, no notice). Something that is not a `VehiclePartSO` (tools, vehicles) gives no preview.
- Applying a delta to a car: torque curve, max rpm, speed limit, tire grips, suspension travel, winch range and the two badge flags are replaced when given; mass adds the mass change (no effect sets it); a wheel radius change (no effect sets it) plus the lift raise is added to both CoG height and ground clearance.
- Maxed car (for the scale): the stock tier-0 car plus, from all parts in `CarInfo.UpgradesLists.Parts`: the highest engine tier (clamped to the last existing tier, with a warning), the highest wheel tier, the highest lift modifier (raise = 0.75 × modifier, mounted taken as 0), protection and water resistance if any part has them, the highest winch modifier. An effect that cannot be computed is left out, with a warning once.
- Owned configuration (6.3 step 5): the stock tier-0 car plus the merged deltas of every mounted part, each computed with the mounted lift taken as 0 (so lift raises of several lift parts add up). Any unknown part → unknown (stock with " (stock)").

### 6.7 The live car's spec

1. The live spec is read from the live car (6.2 to 6.5, plus badges from `VehicleCustomizationController.GetMountedUpgrades()`: any `ProtectionUpgradeEffect` / `WaterResistanceUpgradeEffect`).
2. Two lists of mounted parts are read, each without duplicates by `ItemId`: the inventory's (`InventoryUtility.GetAllMountedParts(CarInfo)`, gone in the current game, section 9) and the car's own (`VehicleCustomizationController.GetAllMountedParts()`, gone, plus `GetMountedUpgrades()`). "Mounted" for previews means the inventory's list when available, else the car's.
3. When both lists exist, the parts the car carries are compared with the inventory's, group by group (engine tier, wheel tier, lift modifier, protection, water resistance, winch modifier, each the best in its list). If a group present on the car is missing from the inventory's list → the comparison is unknown. Otherwise the groups that differ (engine or wheel tier different, lift modifier differing by more than 0.0001, protection or water resistance added, winch modifier different) give a delta, computed against the live spec (the lift raise relative to the carried lift); it is applied to the live spec ("live+delta"). This makes the card follow a part right after it is mounted, before the car itself has been rebuilt (changelog 1.0.1).
4. If the comparison is unknown, the owned configuration from the inventory's list is used ("configured"); if that is unknown too, the live spec as read (warning once).
5. The CoG height of the live spec as read (before step 3) is kept for the marker's ground fallback.

### 6.8 Damage

- Multiplier k = `CarDamageSystem.damageEffects.torqueMultiplier` (an AnimationCurve) evaluated at clamp(`DamageAmount` / `MaxDamageAmount`, 0, 1). Unknown when the component, the curve or a positive `MaxDamageAmount` is missing, or k is not finite.
- When k < 0.999, the live engine is read with `originalMaxTorque` as torque cap and `originalSpeedLimit` as speed limit (when both are > 0), so the bars show the undamaged car.
- Damage line, live view only: shown when k is finite and < 1 and X = round((1 − k) × 100) ≥ 1: "Damage: −X% torque".

### 6.9 Physical stats

From a spec (all values after sanitizing: non-finite fields → 0 or "unknown", torque curve points with non-finite values dropped and sorted by rpm, non-positive or non-finite max rpm → the last curve rpm or 1, max rpm above 100 000 clamped; each fix logs a warning once):

- Peak power and peak torque: sample the torque curve from its first rpm in steps of 10 rpm up to max rpm (at most 20 001 samples), with linear interpolation between curve points and the end values held outside them. Power (kW) = T (Nm) × rpm × π / 30 / 1000. Peak = the first largest value, with its rpm.
- Power-to-weight P/W (kW/t) = peak power / (mass / 1000).
- Gear speeds: for each range (L first if present, then H) and each forward gear i (ratio gᵢ): v = max rpm × π / 30 × r / (gᵢ × final drive × range ratio) × 3.6 km/h, capped at the speed limit when there is one. Labelled (i+1) followed by "L" or "H".
- Top speed = the largest H-range gear speed.
- Climb angle = min( asin(min(1, T_peak × g₁ × final drive × R × η / r / (mass × g))), atan(μ_long) ), in degrees, with R = L if present else H; 0 when there is no gear.
- Static stability factor SSF = track / (2 h).
- Front weight share (%) = clamp(d / wheelbase × 100, 0, 100). Displayed "F a% / R b%" with a = round(share), b = 100 − a; "—" if not finite.
- Tip-over angles (degrees, at least 0): side = atan((track / 2) / h); uphill = atan(d / h); downhill = atan((wheelbase − d) / h).
- Turning radius (m) = wheelbase / tan(max steer angle) + track / 2.
- Wheel diameter D = 2 r.
- Drivetrain factor: 4x2 → 0; otherwise 0.8 with a low range, 0.5 without; + 0.2 if the center or the inter-axle differential is Locked; capped at 1.

### 6.10 Bars, PI and class

- Normalization norm(v, [z, f]): 0 if v is NaN; 1 if f ≤ z; else clamp((v − z) / (f − z), 0, 1) (0 if that is NaN).
- Score(v, range) = round(norm × 100), an integer 0..100.
- Raw handling = 0.5 × norm(μ_lat, LatGrip range) + 0.5 × norm(SSF, SSF range).
- Raw off-road = 0.35 × norm(clearance, Clearance range) + 0.25 × norm(D, Diameter range) + 0.25 × norm(travel, Travel range) + 0.15 × drivetrain factor.
- Bars: Top Speed = Score(top speed), Acceleration = Score(P/W), Climbing = Score(climb angle), Handling = Score(raw handling), Off-road = Score(raw off-road), each against its bar range.
- Scale (built once per session, on the first menu open, about 0.8 s): for every catalog car, the stock tier-0 stats ("stock set") and the maxed stats (6.6). Sub-ranges LatGrip, SSF, Clearance, Diameter, Travel = [min, max] over stock ∪ maxed. Bar ranges for top speed, P/W, climb, raw handling and raw off-road (the raw ones computed with the sub-ranges) = [0.75 × min over the stock set, max over stock ∪ maxed]. Cars that cannot be read are left out (warning); no car at all → no scale, the card stays off. Reference values logged by the original after the 2026-12-17 update: top speed 14.85..36 km/h, power/weight 13.36..27.43 kW/t, climb 32.65..55.59 deg, handling 0.15..0.71, offroad 0.15..1, from 21/21 cars in 782 ms.
- PI = round(100 + 9 × (0.15 × Top Speed + 0.25 × Acceleration + 0.25 × Climbing + 0.15 × Handling + 0.20 × Off-road)), computed exactly in decimal; range 100..1000.
- Class: D below 500, C 500..579, B 580..649, A 650..759, S 760 and above. README: stock cars span PI 431 to 640, maxed 611 to 848 (at 1.0.1's game version).
- Data row tones (preview coloring): for Power and Torque a higher preview number is a gain, for Weight a lower one; any other row is neutral (accent color). The number compared is the leading number of each text (optional minus "−" or "-", digits and "."); equal or unparsable → neutral.

### 6.11 Display formats

Numbers use the invariant culture (dot decimal), no thousands separator; a negative number shows the minus sign "−" (U+2212); −0 shows as 0; NaN or infinity shows "—" (and the unit is dropped).

| Value | Metric | Imperial |
|-------|--------|----------|
| Power | kW × 1.35962, whole, " PS" | kW × 1.34102, whole, " hp" |
| Torque | whole, " Nm" | Nm × 0.737562, whole, " lb-ft" |
| Weight | whole, " kg" | kg × 2.20462, whole, " lb" |
| Speed (gear speeds) | whole, " km/h" | km/h × 0.621371, whole, " mph" |
| Length (ground clearance, CoG height, tire width) | m × 100, whole, " cm" | m × 39.3701, one decimal, " in" |
| Turning radius | one decimal, " m" | m × 3.28084, one decimal, " ft" |
| Winch force | N / 9806.65, one decimal, " t" | N × 0.224809, whole, " lbf" |
| Winch range | whole, " m" | m × 3.28084, whole, " ft" |
| Angle | whole + "°" | same |
| Tires (diameter) | D × 39.3701 with one decimal, a trailing ".0" removed, then "″ (" + D × 100 whole + " cm)", for example "31.5″ (80 cm)"; the same in both unit systems | same |

- Gears row: the number of forward gears.
- Driving "Tires" row: the tire text, then " · " and the tire width as a Length when the width is known.
- Winch row: "—" when the max tension is ≤ 0; else the force, then " · " and the range when known.
- Deltas: "+N", "−N", nothing for 0.
- A preview or compare text is shown only when it differs from the current text (data rows) or value (bars).

## 7. Game members used

| Game type | Member | How | When | For |
|-----------|--------|-----|------|-----|
| `StateMerchantMenu` | `Open()`, `Close()`, `OnFocus()`, `OnDefocus()`, `SelectContent(int)` | Harmony postfix | menu events | F1 open/close/visibility, tab sync |
| `StateMerchantMenu` | `OnSelectVehicleButtonSelected`, `OnUpgradeButtonSelected`, `OnCosmeticButtonSelected`, `OnLiveryButtonSelected`, `OnModLiveryButtonSelected`, `OnToolButtonSelected`, `OnMerchantButtonDeselected` (all `(UIMerchantButtonSelector)`) | Harmony postfix | highlight changes | F5, F6 |
| `StateMerchantMenu` | `OnUpgradeButtonClickOrSubmit(UIMerchantButtonSelector)`, `PlayMountingResultSound(InventoryItemScriptableObject, MountingResult)` | Harmony postfix (optional: missing ones only warn) | purchase / mount | F14 |
| `StateMerchantMenu` | `merchantMenuUIContext`, `buttonByInventoryItemSO`, `currentSubMenu`, `isGarage`, `currentCar` (`Car.CarInfo`) | read | on events, rebuilds | F1, F5, F6 |
| `StateMerchantMenu` | `dummyChosenCarGameObject`, `dummyCarPosition`, `contentCurrentlySelectedIx`, `StateUIPoppableState.IsInFocus` | read | diagnostics only | F13 |
| `ContextUIMerchantMenu` | `DescriptionPanel`, its transform; child `UIInputActionIcon.inputIcons` | read | card build; icon lookup | F1, F10 |
| `GameStateManager` (`HybridSingleton<GameStateManager>.Instance`) | `PeekState()`; `gameStateMachine.stateStack` (diagnostics) | called | every frame while the menu is open | visibility |
| `InventoryUtility` | `GetAllVehicles()` | called | once per session (catalog) | all |
| `InventoryUtility` | `GetOwnedVehicles()` (`VehicleItem.ItemId`) | called | rebuilds off the car | F6 |
| `InventoryUtility` | `GetAllMountedParts(CarInfo)` | called | rebuilds, previews | F5, F6, F14 (gone, section 9) |
| `VehicleCustomizationController` | `GetAllMountedParts()` | called | rebuilds, previews | F5, F14 (gone) |
| `VehicleCustomizationController` | `GetMountedUpgrades()`, `CurrentCarInfo` | called / read | rebuilds | badges, live tire tier, live car id |
| `CarInfo` (`InventoryItemScriptableObject`) | `carCategorySetup`, `tireAsset`, `suspensionSetup` (`radius`, `suspensionTravel`), `carColliderBounds`, `carColliderBoundsCenter`, `UpgradesLists.Parts`, `Name`, `ItemId` | read | catalog, scale, rebuilds | all |
| `VehicleControllerSetup` | `engineTiers`, `gearbox`, `highLowGearsDifferential`, `centerDifferential`, `interAxleDifferential`, `steering`, `mass`, `winchMaxTension`, asset name | read | scale, stock views | F2, F3, F8 |
| `EngineTier` | `engine`, `speedControl` | read | scale, engine previews | F2, F5 |
| `VehiclePhysics.Engine` | constructor, `settings` (set), `Initialize()`, `CalculateTorque(float, float)` | created, called | once per engine (cached), each live read | torque curve |
| `VehiclePhysics.Engine.Settings` | every primitive setting (copied); `maxRpm`, `rpmLimiter`, `rpmLimiterMax`, `idleRpm`, `torqueCapLimit` (written on the copy) | read, written on a copy | engine reads | F2, F3 |
| `VehiclePhysics.SpeedControl.Settings` | `speedLimiter`, `speedLimit` | read | engine reads | F2, F8 |
| `VehiclePhysics.Gearbox.Settings` | `forwardGearRatios` | read | spec reads | F2, F3, F8 |
| `HighLowGearsDifferentialSettings` | `highGearsGearRatio`, `lowGearsGearRatio` | read | spec reads | F2, F8 |
| `VehiclePhysics.Differential.Settings` | `type`, `gearRatio` | read | spec reads | F8 |
| `VehiclePhysics.Driveline.Settings` | `drivenAxles`, `efficiency` | read | spec reads | F2, F8 |
| `VehiclePhysics.Steering.Settings` | `maxSteerAngle` | read | spec reads | F8 |
| `VehiclePhysics.TireDataStandardAsset` | `tireSettings.lateralPeakFriction`, `.longitudinalPeakFriction`, `tier1GripModifier`, `tier2GripModifier`, `tier3GripModifier` | read | spec reads | F2 |
| `VehiclePhysics.VPVehicleController` | `engine`, `speedControl`, `gearbox`, `differential`, `highLowGearsDifferential`, `centerDifferential`, `interAxleDifferential`, `tireData`, `axles`, `driveline`, `steering` | read | live reads; prefab reads | all |
| `VehiclePhysics.VehicleBase` | `cachedRigidbody`, `centerOfMass`, `wheelState` (`grounded`, `wheelContact.point`, `wheelContact.wheelHubPosition`) | read | live reads; marker ground every 0.5 s | F8, F9 |
| `VehiclePhysics.VPAxle` | `leftWheel`, `rightWheel` | read | spec reads | F8 |
| `VehiclePhysics.WheelColliderBehaviour` / `VPFunselektor3DWheelCollider` | `tireRadius` / `radius`, `tireWidth`, `suspensionTravel` | read | spec reads | F3, F8 |
| `VehicleWinchSystem` | `maxWinchRange` (prefab), `MaxWinchRange` (live) | read | spec reads | F8 |
| `CarDamageSystem` | `damageEffects.torqueMultiplier`, `DamageAmount`, `MaxDamageAmount`, `originalMaxTorque`, `originalSpeedLimit`; `shouldApplyDriveabilityDebuffs` (diagnostics) | read | live rebuilds | F4 |
| Effect types | `EngineUpgradeEffect.tier`, `WheelUpgradeEffect.tier`, `SuspensionLiftUpgradeEffect.suspensionModifier`, `WinchUpgradeEffect.MaxRangeModifier`, `ProtectionUpgradeEffect`, `WaterResistanceUpgradeEffect`, `LiveryAppliedEffect`, `HeadlightsMountedEffect`, `LightCoversAppliedEffect` | type test, read | previews, scale | F5 |
| `VehiclePartSO` / `VehicleUpgrade` / `VehicleCosmetic` | `Effects`, `ItemId`, `LinkedParts`, `UpgradeType`, `CosmeticType`, `Price` (dump) | read | previews; dump | F5, F13 |
| `OverlandNetworkRunner` | `Instance`, `IsLocalPlayerSpawned`, `LocalPlayerNetworkObject`, `LocalPlayerRef`, `GetCarInfo(PlayerRef)` | read / called | each rebuild | live car |
| `FusionPlayer` | `vehicleBase` (on the local player's network object) | read | each rebuild | live car (first route) |
| `AchievementCatalog` | `LocalVehicleStatus` (`NetworkedVehicleStatus.vehicle`) | read | each rebuild | live car (second route) |
| `NetworkedVehicleStatus` | `GearboxIsLowTransferCase` | read | diagnostics only | F13 |
| `GameInput` | `LastInputSource`, `ControlScheme`; `CurrentMap`, `GetActiveMaps()` (diagnostics) | read | every 0.25 s while the card shows | F10 |
| `InputIcons` (`PS`, `XBOX`: `InputIcons.GamepadIcons`) | sprites per button | read | per menu visit | F10 |
| Unity | `Addressables.LoadAssetAsync` + `WaitForCompletion`, `Addressables.Release`; `Keyboard.current`, `Gamepad.current`; `Camera.main`, `Camera.allCameras`; TextMeshPro | called | as stated | F2, F9, F10 |

- Nothing is written to any game object except the copied engine settings of the standalone engine model. No prefix patch, nothing skipped.
- Hook installation: the 12 required postfixes are looked up by name and exact parameter types (declared on `StateMerchantMenu`, any visibility). If any is missing, none is installed, the warning "Merchant menu hooks not installed, StateMerchantMenu has no: NAMES. The stats card stays off." is logged and the mod does nothing else. If patching throws: "Merchant menu hooks could not be installed (…). The stats card stays off." and every patch of the mod is removed. The 2 optional hooks: "Part-change hooks: NAMES could not be patched; the card may not refresh right after a purchase (n/2 installed)."

## 8. Lifecycle and cost

### 8.1 Load

Creates the settings, migrates keys, saves the preferences, logs "OTHCarStats 1.0.1 loaded", installs the hooks, then logs the controls line, for example "Card controls - keyboard: tabs Digit1/Digit2, compare C, car Comma/Period, CoG B; pad: RightStickButton tap = switch tab, hold (0.5 s) = pin CoG; SelectButton tap = next compare car, hold = compare off" (the decimal separator of the hold time follows the system culture: "0,5 s" in the user's log). The menu-open event also arms the data dump (8.5).

### 8.2 Per frame

- Update: every frame, the card controller's tick and the dump's update. Outside the mechanic menu the tick does nearly nothing (two flag checks and hiding an absent card); the dump's update returns at once unless armed.
- While the menu is open: one `PeekState()` call per frame; the visibility tests; if a rebuild is pending, the rebuild (6.x, cached heavily); input polling (keyboard and pad reads); the prompt device check every 0.25 s.
- LateUpdate: only while the marker is wanted: two world-to-screen projections, positions of a few UI elements, the ground measurement at most every 0.5 s.
- The mod patches no per-frame game method; its own per-frame work is trivial outside the menu and small inside it. Rebuilds are event-driven.

### 8.3 Caches

- Session-long: the catalog; the stat scale (built on the first menu open, logged "Stats scale built from N/M car(s) in T ms: top speed a..b km/h, power/weight a..b kW/t, climb a..b deg, handling a..b, offroad a..b" and "Stats scale prewarmed on the first merchant menu open in T ms (top speed a..b km/h)"; on failure "Stats scale could not be prewarmed (…); the card stays off until it can be" and retried at the next open); prefab data per car; engine curves per (setup, tier); one-time warnings.
- Per menu visit (cleared at open): computed car views keyed by "car | sorted mounted part names | previewed part", previews, unknown owned configurations, retry timers. Cleared again after a part change.
- The first open of a session stalls the game about 0.8 s (synchronous prefab loads for 21 cars, README: about 1 s).

### 8.4 Errors and logs

- Every hook body and every tick runs under a guard: the first unexpected exception disables the whole mod for the session, hides the card and the marker, and logs "OTHCarStats disabled after error in WHERE: EXCEPTION".
- Card failures inside a rebuild: "The stats card failed (TYPE: MESSAGE); it stays off until the menu is reopened" followed by the stack trace; "The stats card could not be created (…); it stays off until the menu is reopened".
- Other one-time warnings, each logged once per distinct cause, in the form "<subject>: <what failed> (TYPE: MESSAGE); <consequence>". Consequences used: "the card hides and retries in 5 s", "retrying in 5 s", "the card stays off for it", "the card shows it in stock form", "the card says so instead of guessing", "no preview", "the effect is unknown", "lift effects are unknown", "the damage line stays off", "assuming no upgrades are mounted", "the card hides until it can", "the card's hints show the button names as text", "the hints show the key names", "it shows the keyboard hints", "the marker's tag does not avoid the card", "the card goes on without them" (footer).
- Prefab warnings: "ID: prefab 'Prefabs/Cars/Car_ID' could not be loaded (ERROR); no stock spec for this car", "… loaded but could not be read (…); no stock spec for this car".
- The catalog line "Catalog: GetAllVehicles() returned N item(s), M usable (expected 21)" plus ", skipped: …" when some are skipped.
- MelonLoader prefixes every line with the mod name ("[OTHCarStats]"; under MelonBridge the BepInEx log shows "[Info   :OTHCarStats]" / "[Warning:OTHCarStats]").

### 8.5 Data dump (F13)

- Armed when the menu opens with `Enabled` and `EnableDataDump` true ("Data dump armed by the mechanic menu opening"), once per session. Then it runs one car per frame from the next frames on. If it cannot start (empty catalog): "Data dump cannot start: REASON; it will try again when the menu is opened next".
- Start: "Data dump started: N catalog car(s), live car via ROUTE; output DIR". Output folder: `UserData/OTHCarStats/`. The live car (if any) gives a "live" row and the runtime checks T4, T5, T9, T10, T11, T13 (diagnostic log lines about engine settings, transfer case and range ratios, wheel radii, damage, geometry and ground measurement). No live car: "Data dump: no live car, so cars.csv has no 'live' row and T5/T9/T10/T11/T13 are skipped".
- Per car: one "stock" row per engine tier, one "maxed" row (EngineTierIndex = the maxed engine tier), and its parts' rows in `upgrades.csv`.
- `cars.csv` (UTF-8 without BOM, "\n" line ends, comma-separated, fields with a comma, quote or line break quoted with doubled quotes; floats in round-trip invariant form; lists joined by ";"), columns in order: Config, EngineTierIndex, Id, Name, MassKg, TorqueCurve (rpm:Nm pairs), MaxRpm, SpeedLimitKmh, ForwardGearRatios, FinalDrive, HighRangeRatio, LowRangeRatio, DrivelineEfficiency, Drive (TwoWD, FourWDPartTime, FourWDFullTime), CenterDiff, InterAxleDiff (None, Open, Locked, LimitedSlip), WheelRadiusM, TireWidthM, TireLateralGrip, TireLongitudinalGrip, WheelbaseM, TrackWidthM, CogHeightM, CogToRearAxleM, GroundClearanceM, SuspensionTravelM, MaxSteerAngleDeg, WinchMaxTensionN, WinchRangeM, HasUnderbodyProtection, HasWaterResistance, Stat_PeakPowerKw, Stat_PeakPowerRpm, Stat_PeakTorqueNm, Stat_PeakTorqueRpm, Stat_PowerToWeightKwPerT, Stat_TopSpeedKmh, Stat_GearSpeeds (label:km/h pairs), Stat_Speed2HKmh, Stat_ClimbAngleDeg, Stat_Ssf, Stat_WeightFrontPct, Stat_TipSideDeg, Stat_TipUphillDeg, Stat_TipDownhillDeg, Stat_TurningRadiusM, Stat_WheelDiameterM, Stat_LatGrip, Stat_GroundClearanceM, Stat_SuspensionTravelM, Stat_DrivetrainFactor, Bar_TopSpeed, Bar_Acceleration, Bar_Climbing, Bar_Handling, Bar_Offroad, PI, Class, GeometryNote ("ground=contact|wheel-model;clearance=body-collider|CarColliderBounds|none", plus the live notes; maxed rows "stock tier 0 + engine tier N; tire tier N; lift modifier X; protection; water resistance; winch xM").
- `upgrades.csv` columns: car_id, item_id, item_name, item_kind (VehicleUpgrade, VehicleCosmetic, VehiclePartSO), sub_type (`UpgradeType` or `CosmeticType`), price, linked_parts (names joined by ";"), effect_index, effect_type, effect_fields (every public readable property of the effect, sorted, "name=value" joined by ";"). One row per effect, or one row with an empty index for a part without effects.
- End: "Data dump finished in S s: cars with stock rows A/B (expected 21/21), cars.csv rows N (S stock + M maxed + 1 live), upgrades.csv rows U, cars without prefab P, failures F; prefab loads L (total T ms, slowest X ms)", "Data dump files: PATH and PATH", the sanity check line "Data dump expectations (mass 600-5000 kg, wheel 0.55-1.4 m, CoG 0.3-1.6 m, 0 < CoG-to-rear < wheelbase, 2H 15-200 km/h, no NaN, torque curve present): all rows OK" or "Data dump expectations broken in N row(s); first K:" with up to 12 rows, one line per car "ID PI stock N (L) -> maxed N (L); bars T/A/C/H/O stock a/b/c/d/e -> maxed …", "PI summary over N car(s): stock tier 0 classes [D n, C n, B n, A n, S n] PI a..b; maxed classes […] PI a..b", "PI check: maxed PI >= stock PI for every car" (or "PI check FAILED: …"), "Upgrade deltas: DeltaFor == null for N of M part(s) over C car(s): TYPE xN, …", and, with a live car, one "Live preview PART: …" line per upgrade part.
- With `EnableDataDump` on, the card also logs (deduplicated): "Card built: …" (style sources, cloned backgrounds, font glyph gaps), "Live car ID: mounted […] (source live|live+delta|configured); CoG height … m, CoG-to-rear … m, ground clearance … m; stock view: …; live minus stock: …; lift modifier used X (expected raise Y m)", "Card for ID (not the live car): stock vs stock is on|owned true|false|unknown -> shown in its owned configuration|in stock form, labelled (stock)", "Owned car ID configured from its mounted parts […]: DELTA; CoG height a -> b m, ground clearance a -> b m, PI a -> b", "State ID [REASON]: …", "CoG marker shown|hidden …", "CoG marker camera: …", "Card hints now for the pad (Xbox|PlayStation set, game icons found|not found)" or "… for the keyboard", "Prompt icon …", "Card text check (…)" and the merchant checks T1, T2, T3, T16 ("[frame N] T1 StateMerchantMenu.Open() done: …" and so on).

## 9. Broken by the 2026-12-17 update

Missing members tool on the current game folder (ADR-008), OTHCarStats.dll: 2 missing.

| Gone | Used for | Effect seen |
|------|----------|-------------|
| `InventoryUtility.GetAllMountedParts(CarInfo) : List<VehiclePartSO>` (static) | the inventory's list of parts mounted on a car: the owned configuration of a car shown off the car (F6), the mounted list for previews (whether the highlighted part is already installed, the currently mounted lift modifier) and the comparison with what the car carries (F14) | The game log shows "The stats card failed (MissingMethodException: Method not found: '… InventoryUtility.GetAllMountedParts(CarInfo)'.); it stays off until the menu is reopened", raised from the owned-car path of a rebuild. The scale still builds (21/21 cars), so the card fails for any owned car and any live car |
| `VehicleCustomizationController.GetAllMountedParts() : List<VehiclePartSO>` (instance) | the list of parts the live car carries (with `GetMountedUpgrades()`), for F14 and the installed test | same kind of failure on the live path |

Replacements in the current interop (names and signatures from the interop only):

- `InventoryUtility.GetMountedPlacements(CarInfo carInfo) : Dictionary<VehiclePartSO, PlacementFlags>` (public static). Its keys look like the old list: the parts mounted on that car in the inventory, with where they sit. `PlacementFlags` is a flags enum: None = 0, Primary = 1, Left = 2. Confidence: high that the key set replaces the old list (same input, same element type, "mounted" in the name); medium on whether it also holds cosmetics placed on two sides (a part appears once as a key, with both flags, which matches the old de-duplication by `ItemId`).
- `VehicleCustomizationController.GetMountedPlacements() : Dictionary<VehiclePartSO, PlacementFlags>` (public instance), and `GetMountedPlacementList() : IEnumerable<PartPlacement>` (private in IL2CPP; `PartPlacement` has `Part`, `Side` (`CosmeticSide`), `IsLeft`, `Flag`). Confidence: high for `GetMountedPlacements()` as the replacement of the car's own list; `GetMountedUpgrades() : List<VehicleUpgrade>` is still there and still covers the performance upgrades.
- Related members still present that may help: `InventoryUtility.GetMountedPlacements`, `IsInUse(VehiclePartSO, CarInfo)`, `IsInUse(VehiclePartSO, CarInfo, CosmeticSide)`, `GetInUsePlacements(VehiclePartSO, CarInfo) : PlacementFlags`; `VehicleCustomizationController.HasUpgradeOfTypeMounted(UpgradeType)` and its overload with `out int currentlyMountedLevel, out int totalLevels`, `MountedUpgradesChanged` event, `RefreshMountedUpgrades()`; `CarInfo.DefaultMountedUpgrades : List<VehiclePartSO>`.
- Every other member the mod touches is still present (the tool lists nothing else). The 14 hooked `StateMerchantMenu` methods all exist with the same signatures.
- `MerchantSubMenu` in the current game: None, SelectVehicle, PerformanceUpgrades, CosmeticUpgrades, Liveries, Tools (6 values). A rework should test for SelectVehicle by name.

## 10. Multiplayer

- The mod reads only the local player's car: first through `OverlandNetworkRunner.Instance.LocalPlayerNetworkObject` → `FusionPlayer.vehicleBase` (when `IsLocalPlayerSpawned`), else `AchievementCatalog.LocalVehicleStatus.vehicle`. Its catalog entry comes from `VehicleCustomizationController.CurrentCarInfo`, else `OverlandNetworkRunner.GetCarInfo(LocalPlayerRef)`.
- No code path differs between host and client; nothing is sent over the network; nothing reads or marks a remote player's car. Other players need nothing.
- README: multiplayer play "has not yet been systematically tested".

## 11. Unknowns

- The original classified `currentSubMenu` by numeric value assuming seven values (1 vehicles, 2 upgrades, 3 cosmetics, 4 and 5 liveries, 6 tools); the current enum has six (Tools = 5). Only the "car selection screen" test changes behavior, and SelectVehicle is still 1, so the visible effect is nil; the original's intent for the other values cannot be confirmed.
- Whether `GetMountedPlacements(CarInfo)` returns exactly what `GetAllMountedParts(CarInfo)` returned (cosmetics, horns, liveries included or not; default parts included or not) was not verified in the game.
- The behavior of the standalone `VehiclePhysics.Engine` model (`Initialize()` then `CalculateTorque`) is the game's; it still works after the update (the scale built from 21/21 cars on 2026-12-17/18), but whether it matches the driven car's real torque in every case is not known.
- The lift factor 0.75 (raise per unit of `suspensionModifier`) comes from one measurement by the original author (README); the tire tier preview assumes grip only (README: not confirmed).
- `CalculateTorque`'s second argument is taken as throttle (1 = full); its meaning is inferred from use, not checked.
- The exact look of the game's description panel backgrounds the card clones depends on the game's UI; a rework that cannot clone them falls back to the plain panel color given.
- The `Car` returned by `StateMerchantMenu.currentCar` and its `CarInfo` are only used in a garage without a live car; when that happens in play (garage in the main menu?) was not established.
- Diagnostic lines T1 to T16 are summarized, not all quoted: they are developer checks behind `EnableDataDump`, not player-facing.
- The README's statement that the comparison "starts off anyway" holds at game start only: within a session the comparison stays on across menu visits.

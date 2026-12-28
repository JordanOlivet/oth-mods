# Performance Fixes 0.3.1: specification for a reduced clean-room rework

Written by the reading agent of ADR-010 from the decompiled DLL, its public notice and the game's current interop (generated on 2026-12-22, game 26.12.22). It holds no code of the original. Game and library type and member names are their own, as BepInEx's interop names them (no `Il2Cpp` prefix). Nothing here was tried in the running game by the reading agent.

It covers three settings only, on the user's decision of 2026-12-28 (journal 2026-12-28-r8-performance-fixes): the upscaler's input size, the LOD bias and the grass distance. This departs from ADR-010's rule that a spec covers the whole mod.

Each statement about a cause is marked with where it comes from:

- **[mod]**: read in the mod's code, or in its public notice where the text says so.
- **[interop]**: read in the names and types of the game's interop. A name says that a member exists, not what it does.
- **[deduced]**: concluded from the two others or from general knowledge of Unity. To be checked in the game before relying on it.

Sections 2 to 7 describe the original, so an unmarked statement there is [mod].

## 1. Overview

The game at Ultra asks more of the graphics card than the eye gets back. The three settings lower that load a little: slightly fewer pixels given to the upscaler, simpler models a bit nearer, grass that thins out sooner. They change only the picture, on this machine: nothing here touches the save, the network or the driving.

### 1.1 Source and credit

- Name: Performance Fixes. Version 0.3.1. Author: Hansenbansen.
- Nexus Mods page: https://www.nexusmods.com/overthehill/mods/68
- License: none. The page asks before a fork.
- Platform: a MelonLoader mod, run here through MelonBridge on BepInEx 6 IL2CPP.

### 1.2 In scope

| ID | Setting | Original | Game | How it acts |
|----|---------|----------|------|-------------|
| U | Upscaler input | 0.94 of the upscaling mode's input | 1.0 | a Harmony postfix, for each camera and each frame |
| L | LOD bias | 1.5 in place of a higher value | 2.0 at Ultra, 1.0 at High (the author's figures) | a Harmony prefix and postfix on the quality preset, and a check every second |
| G | Grass distance | full density up to 70 m | 200 m (the author's figure) | a check every 2 seconds |

The measured gain of each is in the journal: U 6 to 8 W, L 6 W, G 3 to 6 W. L is the one whose effect was visible on the captures.

### 1.3 Out of scope

These exist in the original and are left out:

- Fog history swap: changes the game's code in memory.
- Water height pre-pass skip.
- TessOnce terrain renderer, off by default.
- Coarser volumetric fog grid: the game's own option does as much.
- Ambient occlusion at half resolution: the game's own option does as much.
- Other players' headlight shadows by distance: does not install on the current game.
- Target frame rate controller, with its lowest scale and its graphics card timings.
- Profiles (Off, Image unchanged, Tuned, Max FPS, Custom) and the page added to another mod's configuration menu.

## 2. Settings

| Original name | Type | Default | Range applied | Meaning |
|---------------|------|---------|---------------|---------|
| `Enabled` (visual tweaks) | on or off | on | | Master switch of the three settings, and of others out of scope |
| `DlssDynamicResolution` | on or off | on | | Turns U on |
| `DlssMaxScale` | number | 0.94 | 0.5 to 1 | Input size relative to the game's upscaling mode; 1 changes nothing |
| `LodBias` | on or off | on | | Turns L on |
| `LodBiasValue` | number | 1.5 | 0.5 to 2 | LOD bias used in place of a higher one |
| `GrassDensityFalloff` | on or off | on | | Turns G on |
| `GrassFalloffDistance` | number, metres | 70 | 20 to 200 | Distance up to which grass keeps its full density |

- A value out of its range is brought to the nearest bound when it is used. The file keeps what was typed, and nothing is logged.
- The original's menu moves the scale by 0.01, the LOD bias by 0.05 and the grass distance by 5 m.
- The stronger values of the original's "Max FPS" profile, as reference points: scale 0.85, LOD bias 1.25, grass 50 m.
- A setting is active when its own switch and the master switch are both on, and when its hooks were installed at the start.
- Live changes: a switch acts on the next frame. A new scale acts on the next rendered frame. A new LOD bias waits 0.3 s after the last change and a new grass distance 0.5 s, so that dragging a slider does not apply every step.
- A change made by hand in the configuration file while the game runs is not picked up: the notice says to edit it with the game closed.

## 3. U: the upscaler's input size

### 3.1 Need

The upscaler (DLSS, FSR 3 or SGSR 2) keeps the mode the player chose in the game (Quality, Balanced and so on) but gets a slightly smaller picture to work from. At 0.94 on each side, it has about 12 % fewer pixels to draw.

### 3.2 How the game does it

- The upscaling comes from the TND framework. The camera carries a `TNDUpscaler`, which is an `UpscalerController_URP`, and the renderer has an `UpscalingRendererFeature` [interop].
- `UpscalingRendererFeature` has a `BeginCameraRendering` and an `EndCameraRendering`, both taking the render context and the camera [interop].
- At the beginning of a camera, the framework writes the mode's ratio in the `renderScale` of the render pipeline asset, and the matching size in the controller's `_scaledRenderSize` [deduced, from what the original does right after it].
- At the end of the camera, it puts the asset's `renderScale` back [deduced, from the existence of `EndCameraRendering`; the original relies on it without checking].

### 3.3 What the original does

- When: just after the framework's `BeginCameraRendering`, for each camera and each frame.
- Reads the `renderScale` of the current pipeline asset, which then holds the mode's ratio.
- New ratio: the mode's ratio multiplied by the setting, never under 0.5.
- Writes it in the asset's `renderScale`, then reads it back, since the setter may correct it.
- Writes `_scaledRenderSize` with the camera's pixel width and height, each multiplied by the ratio read back, truncated to a whole number, 1 at least.
- The two values must agree: the first sizes what the pipeline draws, the second tells the upscaler what it receives [deduced].
- The upscaler's mode, preset, `_maxRenderSize` and history are left alone. The input only gets smaller than the maximum the upscaler was prepared for, so it is not created again [deduced].

### 3.4 When it does nothing

- The setting is off, or the scale is 0.999 or more.
- The camera has no `UpscalerController_URP`, or the controller is disabled: upscaling off, menus' or secondary cameras.
- The controller draws more than one view (`_viewCount` above 1, for virtual reality).
- The current pipeline asset is not a URP one.
- The mode's ratio is 0.95 or more: native anti-aliasing (DLAA).
- The mode's ratio is 0.5 or less: Performance and Ultra Performance.
- The floor: with a mode's ratio above 0.5, the result stops at half the display's size on each side. With Balanced (ratio about 0.59, the usual figure, to be checked) the floor is met at a scale of about 0.85, so any lower scale gives the same picture as 0.85.

### 3.5 Applied again, and restored

- Nothing is kept from one frame to the next: the values are computed again from what the framework just wrote. A change of upscaler, mode, resolution, window size, quality preset or scene is therefore followed on the next frame, without any event.
- The controller found on a camera is kept until the camera changes or the controller is destroyed.
- Turned off: it stops adjusting, and the framework's own values stand from the next frame. The original writes nothing to restore. That is exact only if the framework writes both values at every frame [deduced].
- If the framework did not write `renderScale` again at each frame, the scale would multiply itself, frame after frame, down to the floor of 0.5. The input size was not read in the measures of 2026-12-28, so this is still to be checked.

## 4. L: the LOD bias

### 4.1 Need

Distant trees and objects switch to simpler models a bit earlier. The bias multiplies the distance at which that happens: 1.5 in place of 2 makes every switch happen at three quarters of the distance [deduced, Unity's documented meaning].

### 4.2 What the original does

- Value: `QualitySettings.lodBias`, a global of the engine, held for each quality level [deduced].
- Rule: when the current bias is higher than the setting (by more than 0.001), it is remembered for the current quality level with the value put in its place, and the setting is written. A bias equal or lower is left alone: a preset at 1.0 is never raised.
- After each write, `GPUICoreAPI.UpdateParameterBufferData` is called, so that GPU Instancer Pro takes the new bias for the plants it draws. The bias alone is not enough for them [deduced].
- The memory is one pair per quality level: the game's value, and the one written.

### 4.3 When it is applied

- On the first frame after the start.
- Around `GraphicsSettingsState.ActivateQualityPreset` (the overload that takes one whole number): before it, the game's bias is put back for the level being left; after it, the rule is applied to the new level. So the game always changes level from its own values.
- Every second, as a safety net for whatever else writes the bias: when the current value is no longer the one written, the memory of that level is dropped and the rule is applied to the value found.
- 0.3 s after the setting's last change. A higher setting is computed from the remembered game's value: if it reaches it, the game's value is put back.
- It does not depend on the scene: nothing is done at a load.

### 4.4 Restored

- Turned off: when the current value is still the one written, the game's value is put back and GPU Instancer is told. When something else has written since, that value is left alone.
- Only the current quality level can be restored. A level lowered earlier and left without going through `ActivateQualityPreset` stays remembered, and is put back within a second of its return, even with the setting off.
- "Still ours" is judged by the value alone. If the game itself writes a bias equal to the setting, it is taken for the original's own, and the older value would be put back.

### 4.5 When it does nothing

- The setting is off, or the current bias is at the setting or under it: at 1.5, High (1.0) and the presets under it, by the author's figures.

## 5. G: the grass distance

### 5.1 Need

Grass keeps its full density near the camera and thins out gradually farther away, from 70 m in place of 200 m.

### 5.2 How the game does it

- The grass is drawn by GPU Instancer Pro: `SceneReferences.Instance` gives the map's `gpuiDetailManager`, whose `_prototypeDataArray` holds one `GPUIDetailPrototypeData` per kind of plant [interop].
- Each has `densityReduceDistance`, the distance where the thinning starts, next to `isUseDensityReduction`, `densityReduceMultiplier`, `densityReduceMaxScale` and `densityReduceHeightScale` [interop]. The original changes only the first.
- The notice says that this thinning is "unused by the game". Either the game draws no grass beyond 200 m, or the switch is off [deduced]. The power measured for G (3 to 6 W) shows that changing the distance has an effect, so the switch is on for at least some plants.

### 5.3 What the original does

- For each kind of plant whose `densityReduceDistance` is above the setting: remembers the game's value and the one written, writes the setting, and calls the plant's `SetParameterBufferData`. A plant at or under the setting is left alone.
- When at least one changed: asks the manager for an update with `RequireUpdate` (immediate, without reading the terrain's grass again), then calls `GPUICoreAPI.UpdateParameterBufferData`.
- A new setting is compared with the remembered game's value: if it reaches it, the game's value is put back; otherwise the new one is written.

### 5.4 When it is applied

- On the first frame after the start, and at the frame after a scene is unloaded; then every 2 s while it is on. The map's manager is not there yet at the menu: the check finds it within 2 s of its creation.
- When the manager is another one than before, the memory is emptied and the new one is treated from scratch.
- A kind of plant added later is caught by the next check.
- 0.5 s after the setting's last change.
- Not caught: when something else writes `densityReduceDistance` on a plant already treated, the original compares its memory with the setting, not with the plant. It neither sees it nor writes again, until the setting changes or the manager does.

### 5.5 Restored

- Turned off: each plant that still holds the value written gets the game's value back, and GPU Instancer is told as above. A plant that holds another value is left alone.
- Scene change: the memory is dropped without restoring once the manager is gone. The values live in the map's manager and go with it [deduced]; if they were shared with an asset kept in memory, the next map would start from 70 and the game's value would be lost. To be checked by loading a map twice.

### 5.6 When it does nothing

- The setting is off, no map is loaded, or every plant is already at or under the setting.
- Nothing visible changes when the game's vegetation distance stops the grass before the setting [deduced].

## 6. Work per frame

| Setting | Each frame | From time to time |
|---------|------------|-------------------|
| U | for each camera drawn, a lookup of its controller when the camera differs from the last one, then about ten reads and three writes of game values | none |
| L | a clock check | each second, reads the quality level and the bias |
| G | a clock check | every 2 s, walks the kinds of plants |

- The original does not measure its own time.
- With two cameras in turn, the kept controller is looked up again for each, each frame. A camera without a controller is looked up at every call.
- The immediate update of the grass, and the graphics parameters sent again, may cost one slow frame when L or G is applied [deduced, not measured].

## 7. Failures and log

- Each setting is installed apart: when a hooked member is missing, that setting stays off for the session with a warning, `<setting>: not installed (<error>); the game runs unchanged.`, and the others work.
- An error while running is caught, and logged once per setting and message. The setting is tried again at the next frame or check: it goes on failing without a word.
- An error in U between its two writes leaves the asset's ratio and the controller's size in disagreement for that camera and frame.
- G logs each time it changes plants: `GrassDensityFalloff: 'GPUI Detail Manager' full density up to 70 m`. That line is in the current game's log.
- L and U log nothing when they act, and no setting logs its restoration. The original's menu shows the upscaler's input size in its status line, read from `_scaledRenderSize`.

## 8. Members used

Checked by name and signature in the current interop. All are present. Assembly names are the interop's.

| Assembly | Type | Member | Used for | Present |
|----------|------|--------|----------|---------|
| TND.Upscaling.Framework.Runtime.URP | `UpscalingRendererFeature` | `BeginCameraRendering(ScriptableRenderContext, Camera)` | U: hooked, after it | yes |
| TND.Upscaling.Framework.Runtime.URP | `UpscalerController_URP` | the component itself, on the camera | U: finds the active upscaler | yes |
| TND.Upscaling.Framework.Runtime.URP | `UpscalerController_URP` | `_scaledRenderSize` (`Vector2Int`) | U: written; read for the status | yes |
| TND.Upscaling.Framework.Runtime.URP | `UpscalerController_URP` | `_viewCount` (int) | U: leaves virtual reality alone | yes |
| Unity.RenderPipelines.Universal.Runtime | `UniversalRenderPipelineAsset` | `renderScale` (float, read and write) | U: read and written | yes |
| UnityEngine.CoreModule | `GraphicsSettings` (namespace `UnityEngine.Rendering`) | `currentRenderPipeline` | U: the current asset | yes |
| UnityEngine.CoreModule | `Camera` | `pixelWidth`, `pixelHeight` | U: the size before scaling | yes |
| UnityEngine.CoreModule | `QualitySettings` | `lodBias` (float, read and write) | L: read and written | yes |
| UnityEngine.CoreModule | `QualitySettings` | `GetQualityLevel()` | L: the level the memory belongs to | yes |
| Assembly-CSharp | `GraphicsSettingsState` | `ActivateQualityPreset(int)` | L: hooked, before and after | yes |
| GPUInstancerPro.Core | `GPUICoreAPI` | `UpdateParameterBufferData()` (static) | L and G: sends the parameters to the graphics card | yes |
| Assembly-CSharp | `SceneReferences` | `Instance` (static), `gpuiDetailManager` | G: the map's grass manager | yes |
| GPUInstancerPro.Core | `GPUIManagerWithPrototypeData<T>` | `_prototypeDataArray` | G: the kinds of plants | yes |
| GPUInstancerPro.TerrainModule | `GPUIDetailPrototypeData` | `densityReduceDistance` (float) | G: read and written | yes |
| GPUInstancerPro.TerrainModule | `GPUIDetailPrototypeData` | `SetParameterBufferData()` | G: takes the plant's new values | yes |
| GPUInstancerPro.TerrainModule | `GPUIDetailManager` | `RequireUpdate(bool, bool)`: immediate, reload the terrain's grass | G: draws again with the new values | yes |

`GraphicsSettings` is also the name of a type of the game, in Assembly-CSharp: the two must be told apart. Two game members are hooked in all, one for U and one for L.

## 9. What the game may write over it

All names are [interop]; what they do is [deduced] unless said otherwise.

### 9.1 Upscaler input

- Options: anti-aliasing (`AntiAliasingChanged`, `ApplyAntiAliasing`), which also picks the upscaler, and upscaling quality (`UpscalingQualityChanged`, `ApplyUpscalingQuality`), both in `GraphicsSettingsState`. They go through `UpscalerManager` (`SetUpscaler`, `SetQuality`, `DisableUpscalers`, `EnableSupportedNativeAA`) to `TNDUpscaler`.
- Modes, `UpscalerQuality`: Off, Custom, NativeAA, UltraQuality, Quality, Balanced, Performance, UltraPerformance. `UpscalerController.GetScaleFactor` gives a mode's factor, and `TNDUpscaler` has `GetScaling` and `GetRenderScale`: the ratios can be read from the game rather than assumed.
- The framework has its own methods for the size: `CalculateMaxRenderSize`, `UpdateScaledRenderSize`, `CalculateDisplaySize`. Whether `UpdateScaledRenderSize` runs from `BeginCameraRendering` or from the controller's `Update` or `LateUpdate` is not known. The answer decides whether another hook, or none, would do.
- Both `UpscalingRendererFeature` and `UpscalerController_URP` keep a `_renderPipelineAsset` of their own. The original takes the current asset instead. After a quality change that swaps the asset, the two could differ.
- No member of the game named after `renderScale` was found in Assembly-CSharp.
- The game's benchmark can force the upscaling off (`BenchmarkBootConfig.NoUpscale`, `GraphicsSettingsState.ShouldForceStaticAAForBenchmark`): U does nothing there.

### 9.2 LOD bias

- The quality preset: `ActivateQualityPreset`, `ActivateQualityPresetAndApplyAdvanced`, `ApplyAllAdvancedDefaultsForQualityPreset`, and `SetQualityLevel` of the engine.
- `ApplyLightingQuality` takes a "quality level to copy from": it may go through another level and come back, without the preset's hook.
- The benchmark changes the quality too (`FPSBenchmarkTool.SetQuality`, `SetQualitySettings`).
- GPU Instancer has a component that writes the bias when it is enabled and puts it back when it is disabled: `GPUILODBiasModifier` (`lodBias`, `_previousLODBias`). Whether a map holds one is not known.
- GPU Instancer's profiles have a correction of their own, `GPUIProfile.lodBiasAdjustment`: the game's trees use one profile (`GraphicsSettingsState.gpuiTreeProfile`).
- `QualitySettings.activeQualityLevelChanged` is an engine event that tells of a level change, whoever makes it. The original does not use it.
- No option of the game's menu is named after the LOD bias.

### 9.3 Grass distance

- Vegetation distance (`VegetationDistanceChanged`, `ApplyVegetationDistance`): each option holds a `treeMaxDistance` and a `detailMaxDistance`. The second probably goes to the manager's `detailObjectDistance`, with `SetDetailObjectDistance`: how far grass is drawn at all, not where it thins out.
- Vegetation density (`VegetationDensityChanged`, `ApplyVegetationDensity`): each option holds one number. Where it is written is not known: candidates are the terrains' density, or each plant's `densityAdjustment`. If it makes the plants' data again, `densityReduceDistance` goes back to the game's value.
- `GPUIDetailManager.SetDistanceDensityReduction(bool)` turns the thinning on or off for the whole manager. If something calls it with "off", G has no effect.
- Terrain streaming and prototype changes: `OnNewPrototypeDataCreated`, `ReadFromDetailPrototypeData`, `CheckPrototypeChanges`, `ResetPrototypesFromTerrains`.

### 9.4 Between the three settings

- None reads or writes a value of another. L and G share only the call that sends GPU Instancer's parameters, which can be made twice without harm.
- The LOD bias acts on the plants GPU Instancer draws, so L may also change the grass when a kind of plant has several models [deduced].
- A lower LOD bias also makes small objects disappear sooner, since the last step of a LOD group is to draw nothing [deduced, general to Unity].
- Whether a smaller upscaler input changes the choice of models or the sharpness of distant textures is not known.
- Another mod that writes the same values fights with these: the original mod itself must be off when the rework runs. With both, U would apply twice (0.94 of 0.94), and L and G would each take the other's value for the game's.

## 10. Limits and awkward points

For the design discussion (ADR-018).

Fragile:

- G does not see that the game wrote its distance again on a plant already treated, while L checks it every second. The two follow different rules for the same need.
- U relies on private fields of the framework (`_scaledRenderSize`, `_viewCount`), on its order of work, and on its writing the ratio at every frame, without checking any of them.
- U reads the current pipeline asset, not the one the framework holds.
- L judges that a value is its own by its number only.
- L and G recognize game objects by their address or level number, not by an event of the game that says "new map" or "new level".
- A repeated error is logged once and tried forever: a broken setting costs an exception per frame, in silence.

Costly or late:

- L and G ask again every 1 and 2 seconds for things that change a few times per session. The grass can be seen thinning up to 2 s after a map appears.

Confusing:

- `DlssDynamicResolution` and `DlssMaxScale` are named after DLSS and a moving resolution; they rule every upscaler, at a fixed scale.
- Nothing tells the player that a setting has no effect: upscaling off, native or Performance mode, a preset with a lower bias, a floor already met, a vegetation distance too short.
- Scales under the floor look different in the menu and give the same picture.
- Two switches and a number for each setting. A value of 1 (scale), or one at the game's own level (LOD bias, grass), already means "off".
- L is called unnoticeable by its notice, but the captures of 2026-12-28 show distant trees becoming flat shapes at 1.5.

Not verifiable:

- L and U leave no trace in the log when they act, and nothing logs a restoration, so a log cannot prove that the settings work after a game update.
- A value out of range is corrected without a word.
- The defaults of the game (2.0, 1.0, 200 m) are the author's figures, written in the texts, never read and shown.

## 11. How to check each behavior in the game

The values can be read by the test mod once it exposes them. The members below are those of section 8.

| Behavior | What to read | Expected |
|----------|--------------|----------|
| U acts | `_scaledRenderSize` of the main camera's controller, setting at 1 then 0.94, in Quality and Balanced | the second is 0.94 of the first on each side, within a pixel |
| U does not add up | the same, 10 s apart | unchanged |
| U leaves the asset clean | `renderScale` of the pipeline asset outside of the rendering | the same with and without the setting |
| U floor | the same size, Balanced, setting 0.6 | half of the camera's pixel size |
| U does nothing | the same size, in NativeAA, Performance, upscaling off | the same with and without the setting |
| U follows a change | the same size after a change of mode, upscaler, window size and quality preset | right at once, no error in the log |
| U off | the same size | back to the mode's own at the next frame |
| L acts | `QualitySettings.lodBias` at Ultra | 1.5, where it was 2.0 without the mod |
| L leaves low presets alone | the same at High and under | the game's value |
| L after a preset change | the same, Ultra to High and back, then the lighting quality option changed | High's own value, then 1.5 again |
| L off | the same, at Ultra | exactly the value read without the mod |
| L on trees | a capture with the camera frozen, before and after a change of setting | distant trees change without a reload |
| G acts | `densityReduceDistance` of each plant, with `isUseDensityReduction` and the manager's `detailObjectDistance` | 70 where it was higher |
| G holds | the same after each vegetation option is changed, and after driving far | still 70 |
| G off | the same | each plant's own value read without the mod |
| G after a reload | with the setting off, the same after a map loaded, left and loaded again | the game's value, not 70 |

- The benchmark's frozen camera (`-benchmarkFreezePose`) makes captures comparable. Check first that upscaling is on in it, by reading the size.
- The look in motion (shimmer of the upscaler, models that switch while driving, the grass from high ground) is for the player's eye: a still capture does not show it.
- The saving is measured with `tools/bench.py`, one setting at a time, the original mod off.

## 12. Open questions

- Does the framework write `renderScale` and `_scaledRenderSize` at every `BeginCameraRendering`, and put `renderScale` back in `EndCameraRendering`? Everything U does without memory rests on it.
- Does each quality level have a pipeline asset of its own, and does the framework follow the change?
- What are the real ratios of the modes, and does the game offer Ultra Quality or Custom?
- What are the real LOD biases of the five or so presets, and does the engine keep a changed bias in a level that was left?
- Does something write the LOD bias outside of the preset: `ApplyLightingQuality`, a `GPUILODBiasModifier` in a map, the photo mode?
- Is `densityReduceDistance` 200 for every plant, is `isUseDensityReduction` on for all, and how far is grass drawn at each vegetation distance?
- Do the vegetation options, or the terrains loaded while driving, put `densityReduceDistance` back?
- Are the plants' data the map's own, or shared with an asset that survives the map?
- What does one application of L and of G cost, in the slowest frame?
- For the user: is L kept at 1.5 by default, now that its effect was seen on the captures?

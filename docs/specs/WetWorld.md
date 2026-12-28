# Wet World 0.31.2: specification for a clean-room rework

Written by the reading agent of ADR-010 from the decompiled DLL, the game's current interop (after the 2026-12-17 update), the interop of the game version before it, the strings of the game's metadata and this repository's notes. It holds no code of the original. Game type and member names are the game's own, as BepInEx's interop names them (no `Il2Cpp` prefix). Nothing here was tried in the running game: what the player sees is deduced from the code, and "Inference" marks what the code alone does not prove. Each feature is described first as the need, then as the way the original happens to meet it, which a rework is free to change (ADR-018).

Conventions: lerp(a, b, t) is the linear mix with t held in 0..1; ramp(a, b, x) is the position of x between a and b, held in 0..1; "random a..b" is uniform. Times are in seconds unless stated. "Wetness" values go from 0 (dry) to 1 (soaked).

## 1. Overview

When it rains, the game shows falling rain but the world hardly reacts. Wet World makes the rain leave a trace: the ground slowly gets wet and dries after the rain, plants, rocks, buildings and the player's car take a wet look, drops visibly land on what they hit, and the wheels throw up water in rivers and sand in the desert. It is only a look: it never touches the grip, the save or the network.

### 1.1 Source and credit

- Name: Wet World. Version 0.31.2. Authors: Winters, with code by SquidFromWish. The DLL's own author field gives another name than the Nexus page; the page's credit is the one to use.
- Nexus Mods page: https://www.nexusmods.com/overthehill/mods/100
- License: none. The page asks before reuse, and credit to both authors.
- Original platform: MelonLoader mod for "over the hill" by Funselektor. In this install it runs on BepInEx 6 IL2CPP through MelonBridge.
- Embedded resources: none. No shader, asset bundle, texture or sound ships with it. Its three small textures are drawn in memory at run time (section 5.7), and everything else is copied from objects of the running game.
- Hooks: none (no Harmony patch). Everything is polling, from the per-frame update and late update.

### 1.2 Features

| ID | Feature | State after the update (section 9) |
|----|---------|-------------------------------------|
| F1 | Rain detection: how hard it rains on screen, which way it falls, whether it is hail | read ten times a second until splashes start, then stuck |
| F2 | Soak and dry model: one ground wetness and one car wetness for the whole map | stops moving as soon as splashes land on terrain |
| F3 | Wet ground (terrain) | works, but shows a wetness that no longer moves |
| F4 | Wet grass and trees | same |
| F5 | Wet car (the local player's) | same |
| F6 | Wet rocks, cliffs, tents and buildings: shinier and darker | same |
| F7 | Raindrop splashes where drops land, hail stones in hail | broken on terrain |
| F8 | Ripples on water, and on soaked flat ground | mostly lost while rays also hit terrain |
| F9 | Drops splashing on the car | mostly lost |
| F10 | Drops lit by headlights and lamps, darker at night | goes with the splashes |
| F11 | Water thrown by the wheels in rivers and lakes, the game's mud spray fading out there | stops while splashes land on terrain |
| F12 | Sand thrown by the wheels, less on wet ground | same |
| F13 | "Fix" of the game's own wheel spray: its secondary effects are hidden | works |
| F14 | Soak test, "Dry now" and diagnostic buttons, a live status readout | soak test: wet look works, splashes do not |
| F15 | A settings menu shared by all of this author's mods (Shift+F10, or B + R3) | works |
| F16 | On-screen message for the soak test | works |

## 2. The effects

### 2.1 F3: wet ground

- Need: the ground darkens and shines little by little in the rain, and dries afterwards.
- How: the game's terrain shader (MicroSplat) already has a wetness parameter. The value written, called ground look below, is ground wetness x min(1, MaxWetness x Look scale), section 3.4.
- Global vector `_Global_WetnessParams` set to (ground look, 1, 0, 0). Global float `CZY_WetnessAmount` (Cozy, the weather package) set to ground look.
- Per material: for every terrain of `Terrain.activeTerrains`, its `materialTemplate`, when it has `_WetnessParams` (vector). x becomes ground look, y the greater of the game's own y and ground look, z and w stay the game's. The game's vector is remembered the first time a material is seen. Inference: x is the minimum wetness and y the maximum, as in MicroSplat, so raising x makes the whole terrain at least that wet.
- The weather package writes the same values itself. The mod turns off `CozyMicrosplatModule.updateWetness` while the mod is enabled (even on dry ground), and turns it back on when disabled, but only if it was on when it took over.
- Something else still writes these values at times (the original carries a "flicker" counter to find out what). So every frame, in late update, the global vector, the global float and each terrain material are read back, and rewritten if they differ from the wanted value by more than 0.001.
- Turned off: the terrain materials get their remembered vector back, the globals are set to zero wetness (not to what the game had), and the weather package takes over again.

### 2.2 F4: wet plants

- Need: grass and trees shine while the ground is wet.
- How: the game's own call `EnvironmentNetworkedMaterialManager.UpdateTVEWetness(amount)`, which feeds the vegetation shader package (The Visual Engine). Amount: max(ground wetness, rain) x min(1, PlantWetness x Look scale). So plants get wet at once with the rain, and dry with the ground.
- Written with the other looks (section 2.13). Nothing is written when WetPlants is off or when the mod is off, so the last value stays until the game writes its own. Inference: the game writes it when its own rain amount changes, so plants can stay wet after the setting is turned off.

### 2.3 F5: wet car

- Need: the player's car glistens in the rain, is soaked after a ford, and dries faster when driven.
- How: car wetness (section 3.5) x min(1, CarWetness x Look scale) goes to the shader float `_Wet_Amount`, per renderer, through a `MaterialPropertyBlock` (the existing block is read first, so its other values stay).
- Selection: every active renderer under the car whose first shared material has `_Wet_Amount`. The list is made when the car changes and again every 60 s.
- The value written is the greater of the shared material's own `_Wet_Amount` and the wanted value. It is rounded to steps of 0.02 and written only when the step changes or the list was made again, 40 renderers per frame.
- Turned off or dry: the material's own value is written; the property block is never removed.
- Trap: the game drives the car's wetness itself through property blocks (`PropertyBlockSetter.WetAmountPropertyID` and `RainAmountPropertyID`, fed by `CarNetworkedMaterialManager`), which the original ignores: it compares with the material, not with the block. Inference: the two overwrite each other, and the original can lower the game's own wetness after a ford.
- Only the local player's car.

### 2.4 F6: wet rocks and buildings

- Need: rocks, cliffs, tents and buildings get a wet sheen and darken a little.
- Selection: every loaded material (whole memory, not only the scene) whose shader is named exactly `Shader Graphs/EnvironmentRockShader` or `Shader Graphs/EnvironmentPropShader` and that has `_Smoothness`. Searched when a map is entered and every 120 s while something is wet. Their dry `_Smoothness` and `_Color` are remembered the first time a material is seen.
- Amount: surface wetness = max(ground wetness, rain), rounded to steps of 0.02.
- `_Smoothness` = lerp(dry value, max(dry value, S), surface wetness), where S = min(1, RockWetness x Look scale).
- `_Color` (when present): the dry color with red, green and blue multiplied by lerp(1, 1 - D, surface wetness), where D = RockDarken x Look scale, held in 0..0.9. Alpha is unchanged.
- Written on the shared materials, 20 materials per frame, only when the step changes.
- Dry or turned off: the same formula at wetness 0 gives the dry values back. On a scene change the list is forgotten without restoring. Inference: a material that stays in memory through the change is then remembered wet as if dry, and drifts darker and shinier with each such change.

### 2.5 F7: raindrop splashes

- Need: drops visibly land around the player, on what they really hit, as hard as it rains.
- When: RainImpacts and Enabled are on (or a soak test runs), the splash level is above 0, ImpactDensity is above 0, and the game time is not stopped.
- Splash level: from the rain strength R (section 3.1; 1 during a soak test), target = (R x ramp(0.03, 0.08, R)) to the power 0.8. The level glides to it at 0.2 per second up and 1/6 per second down: about 5 s to full, 6 s to stop.
- Rate: level x 3000 x ImpactDensity rays per second (2250 at the default 0.75 in full rain), at most 60 x max(1, ImpactDensity) per frame. All rays of a frame, car included, are capped at 224; the rest is dropped.
- Where the rays go, normally: 85 % in the view cone, at a bearing within half the horizontal field of view plus 10 degrees of the camera's heading, at a distance 110 m x u^0.8 (u random 0..1); 15 % all around, at 20 m x square root of u. In photo mode (`GameInput.instance.playerInputActions.PhotoMode.enabled`): all around, 60 m x u^0.85.
- Each ray starts 60 m above the camera, moved upwind by the rain's slant so that it lands around the chosen point, and follows the rain's direction (section 3.2). Its length is 180 m divided by the downward part of the direction (at least 0.3).
- So a roof, a bridge or a tunnel stops the drops by itself: they land on top. What is higher than 60 m above the camera is not seen, and gets no drops.
- What is hit: every layer, triggers ignored. A hit counts only on something visible: a terrain collider, a mesh collider, or an object that has a renderer itself. Anything else is taken for an invisible box and gives nothing. The answer is remembered per collider (up to 4000).
- Water: water often has no collider, so the point is compared with `WaterBodyRegistry.TryGetWaterSurface(point, out height)`. When the point is more than 2 cm under it, the splash is moved up to the surface, facing up. The answer is remembered for 10 s per 4 m square (up to 2000).
- Terrain: the sand and snow drawn stand above the collider. The splash is raised by the drawn height there (the game's lookup made for animals, now gone, section 9), plus TerrainDropLift. The lookup is remembered for 10 s per 1 m square (up to 4000); an answer that is not a number, below -1 m or above 2 m counts as 0.
- One splash is one larger droplet and two small ones thrown up and sideways, with gravity (section 5.3). In hail, one stone that bounces and, four times out of ten, a small splinter (section 5.4).
- Particle systems, in the order they are tried, all emitted by hand:
  - The game's own water effects, searched in the scene by object name (spaces and underscores removed, case ignored): `waterripplestrail` for ripples and `watersplashtrail` for splashes, leaving out those whose shader name starts with "Stylized Water". Searched at the start, twice more 10 s apart, then every 60 s until ripples are found.
  - Otherwise a copy of the car's wheel spray (section 2.9) with a hard square dot, tried every 2 s once the wheels are known: gravity x1.2, 12000 particles at most.
  - Otherwise a plain system built from nothing: 1500 particles at most, gravity x1.2, no shadow, a soft dot.
- Copies are stripped of their scripts, simulated in world space, with their own emission off. They live under one object, `OTH_WetWorld_RainImpacts`, kept through scene changes.

### 2.6 F8: ripples

- With the game's ripple effect found: one ripple per drop landing on water, or on ground that is nearly flat (upward part of the normal above 0.85) when ground wetness is above 0.3. Size (random 0.25..0.45) x RippleSize, life random 0.5..0.7 s, white, opacity 110 to 200 out of 255 as ground wetness goes from 0.3 to 1, 2 cm above the surface.
- Without it: flat rings on water only, drawn in four growing steps (section 5.5). Then soaked ground never shows a ripple, although the setting's text promises it.
- Since the 2026-12-17 update the game has a component of its own for this, `RainWaterRipples` (members `rippleParticles`, `waterCheckInterval`, `waterCheckMargin`, `emitterRadius`, `SetEmissionEnabled`), absent from the version before. Inference: the game now draws rain ripples on water by itself, and F8 on water may be redundant. To check in play before reworking it.

### 2.7 F9: drops on the car

- Need: drops patter on the car, even at a rate the general rain would rarely give it.
- Rate: level x CarDrops x ImpactDensity rays per second, at most 6 x max(1, ImpactDensity) per frame, spread over the box around the car's solid colliders and started 20 m above it. The box and the list of the car's colliders are made again every 5 s and when the car changes; without a collider, the box is 2.2 x 1.8 x 4.6 m.
- Parts without a collider (roof racks, tents, jerrycans): enabled mesh renderers under the car, first level of detail only, no side over 1.6 m, at least 5 cm high, no collider on them or below. A drop that hits the car is moved to the top of the first such box it crosses within the last 4 m of its path.
- The splash is half the size, thrown at 0.7 of the speed, and carries the car's velocity so that it does not trail behind.
- The start point is above any roof lower than 20 m over the car, so a covered car can still receive drops under a taller cover.

### 2.8 F10: light on the drops

- Need: drops are dim at night, except in a headlight or lamp beam, where they catch its color.
- Lights: at most 8 spot or point lights of the car (searched every 1 s), and the 8 nearest others of the scene (searched every 2 s) that are on, with a range over 1 m that reaches within 110 m of the camera. At most 16 in all. Lights whose name contains "Bounce" are left out. Inference: these are the game's `LightsController.fakeBounceLights`.
- Each drop takes the strongest light at its place (section 5.6), which raises its opacity and brightness and tints it by LightColour. The effect is full at night and a tenth of that in full day.
- The day brightness is worked out once a second from the ambient light and the height of the sun (section 5.6).

### 2.9 F11: water from the wheels

- Need: wheels turning in a river or a lake throw water behind them instead of mud.
- Which wheels: the game's `TerrainParticlesManager` components that belong to the local car (same root, or their `vehicleStatus` has the same root). Searched when the car changes and every 60 s.
- State read per wheel, from `NetworkedVehicleStatus`: `WheelsAngularVelocity`, `WheelsGroundMaterial` (the `MaterialLabel` flags), `WheelsGroundColor`, `TireWaterLevel`; and from the manager: `minAngularVelocity`, `maxAngularVelocity`, `rateOverTimeCurve`, `startSpeedCurve`, `currentParticleSystem`, `wheelIndex`.
- Source: a copy of the game's own spray for that wheel (the one for Mud, else Dirt, else the first), without its scripts and children, emitting by hand in world space from the same place and direction.
- In water means: the ground flags contain Water, or `TireWaterLevel` is above 0.02. Depth = max(3 x `TireWaterLevel`, 0.7 if the flag is set), held in 0..1.
- No spray when the wheel is more than 25 cm under the surface.
- Rate and speed: section 5.8. At most 20 particles per wheel and frame.
- While in water, the game's own spray of that wheel (`currentParticleSystem.emission.rateOverTime`) is lowered to (1 - depth) squared of its rate, and put back when the wheel leaves the water, the game changes spray, or the feature stops.
- SprayLook "Game": the copy keeps the game's lit material, copied with a white texture (`_BaseMap`, `_MainTex`) and a white color (`_BaseColor`, `_Color`), so only the particle's color shows. "Soft": a see-through round dot, unlit. A change applies at once.
- Water color: (0.8, 0.9, 1), opacity 0.6.

### 2.10 F12: sand from the wheels

- Need: wheels spinning in sand throw sand, which the game does not do.
- When: the ground flags contain Sand, DeepSand or QuickSand, the wheel is not in water, and the game has no spray of its own for sand on that wheel.
- Same copy as the water, particles at 0.9 of the size. Rate and speed: section 5.8. Wet sand flies less: down to a quarter.
- Color: section 5.8. In the "Game" look it is a fixed khaki, whatever the real color of the ground.

### 2.11 F13: the game's own spray

- Need, as the setting states it: the game's dirt, mud, gravel and snow spray should fly off the wheel and not around it.
- How: the only thing done is to turn off the renderers of the child particle systems under each of the game's sprays, on the local car. The main spray is not changed.
- Turned back on when the setting is turned off. Not turned back on when WheelSpray is turned off, when Enabled is turned off, or when the car changes.
- It only happens as part of the wheel search, so it does nothing when WheelSpray has been off since the start.

### 2.12 F14 to F16: test, readout, menu, message

- Soak test: for 30 s, ground and car wetness are 1, rain counts as full for the splashes only, even when Enabled is off; then the ground dries as after a rain. It shows the message "Soak test: 30 s" and logs the terrain's shader.
- "Dry now": ground wetness goes to 0 at once. The car's does not.
- "Test: splash on everything": splashes also on what is taken for an invisible box. Not saved.
- "Log terrain shader" and "Log nearby shaders": lists of shader properties written to the log (the second within 60 m of the car).
- No key belongs to the mod itself. The shared menu opens with Shift+F10, or with B held and the right stick pressed on a pad.
- The shared menu: the same menu is built into each of this author's mods; they agree through a table in the process on which copy draws it. It has tabs for status, performance, keys, notices and one page per mod, built from the game's HUD pieces, and moves by its title bar. Its settings are in the section `OTHMenu` (`OpenKey`, `MenuX`, `MenuY`, `KeysVersion`). While it is open it pushes the game's UI input map (`GameInput.PushMap`, `PopMap`) and frees the mouse cursor. It is not part of the subject of this mod: OTH.ModSettings (ADR-019 to ADR-021) already covers the need.
- The message goes through the game's own `HUDManager.ShowNotification`: cream text, 0.2 s in, 2.5 s shown, 0.4 s out. A message still on screen has its text replaced instead of a second one stacking up.

### 2.13 When the looks are written

- Ground, plants, car and rocks are written together, when one of the four values has moved by 0.002 or more, and at least once a second while any of them is above 0. All dry: nothing is written.
- Turning Enabled off runs the same writes with every value at 0.

## 3. Rain, soaking and drying

### 3.1 How hard it rains

- Need: follow the rain the player sees, and not the game's internal number, which lags behind it.
- Rain on screen: the particle systems of the scene that look like rain are followed by name: containing "rain", "thunderstorm", "thunderstom" (the game's own spelling, by the look of it) or "hail", and none of "mist", "drop", "splash", "impact", "ripple"; objects whose root name starts with "OTH_" are left out. Strength = the greatest particle count among them / 1000, held in 0..1.
- They are searched again when none is known or none is running: every 1 s when the game's rain number is above 0.01, else every 60 s.
- Without any such effect: the game's number, `EnvironmentNetworkedMaterialManager.GetRainAmount()`.
- With effects known but nearly nothing on screen (below 0.02): the game's number is used if it is above 0.05 and the weather's name contains rain, thunder, hail, "storm eye" or "imminent". The name comes from `TimeManager.CurrentWeatherProfileId` through `cozyWeatherProfileIds.IdToProfileName`.
- Hail: the weather's name contains "hail". The name is only read again (once a second) while rain effects are known and nearly nothing shows on screen, so it is held at what it was when the rain started: rain turning to hail, or hail to rain, goes unnoticed. Inference: not intended.
- Read every 0.1 s.
- Snow does not count as rain.

### 3.2 Which way it falls

- Every 1 s, from the running rain effect with the most particles (at least 8): the most downward of its forward, backward, up and down axes, times its start speed (8 m/s when under 1).
- If that is nearly vertical (less than 0.2 m/s sideways), the wind is added: `CozyWeather.instance.windModule`, `WindDirection` flattened x `windSpeed` x 2.
- Slant (sideways over downward speed) is held to 1.7, about 60 degrees. Splashes drift with a quarter of the sideways speed, at most 2.5 m/s.

### 3.3 Entering a map

- Entering is noticed by a new `EnvironmentNetworkedMaterialManager` (searched every 5 s). Everything goes back to dry, and a soak test ends.
- For the first 12 s the rain is ignored by the soaking, not by the splashes: the game's effects are not settled yet.
- After 15 s, if it is raining: ground wetness starts at lerp(0.35, 0.8, rain), and the car's at least as much, so a player who joins in the rain does not find dry ground.

### 3.4 Ground wetness

- Rain above 0.05: rises to 1 at lerp(0.4, 1.6, rain) / (SoakMinutes x 60) per second. At the default 2 minutes: 75 s in full rain, about 4.3 minutes in the lightest.
- Otherwise: falls to 0 at drying factor / (DryMinutes x 60) per second.
- Melting snow: when the game's snow amount (`GetSnowAmount`) goes down, four times the loss is added to ground wetness, and the ground does not dry for 20 s.
- Time stopped (pause): nothing moves. A step never counts for more than 1 s.
- One number for the whole map. Nothing is saved: a new session starts dry (or as in 3.3).

Drying factor, worked out every 5 s:

- Height of the day h = sine of ((hour - 6) / 12 x 180 degrees), held in 0..1; factor = lerp(0.5, 1.6, h). Night dries at half speed, noon at 1.6.
- The name of the current weather (`TimeManager.GetCurrentProfile()`) contains "fog": x0.5; else "cloud" or "overcast": x0.8.
- Sand or dust in the air (the greater of `GetSandAmount` and `GetDustAmount`) above 0.05: x(1 + 1.5 x amount).

Look scale: Light 0.65, Normal 1, Soaked 1.25. It multiplies MaxWetness, PlantWetness, CarWetness, RockWetness and RockDarken, each product then held in its range. It changes neither the timing, nor the splashes, nor the spray.

### 3.5 Car wetness

- Touching water (`VehicleWaterDetector.CarIsTouchingWater`): 1 at once.
- Rain above 0.05: rises at lerp(0.5, 2, rain) / 60 per second: 30 s in full rain, about 1 minute 45 in the lightest.
- Otherwise falls at drying factor x (1 + speed / 10, the added part held to 3) / (DryMinutes x 45) per second, with the speed in m/s: a third faster than the ground when parked, and up to four times that when driven at 30 m/s or more.

### 3.6 Interactions

- Dynamic Weather (same author): no direct link. It changes the game's weather, which Wet World then sees. Its `SnowLasts` slows the melting, so the ground gets as wet but over a longer time.
- Better Shadows: no link in the code but the shared menu.
- Any mod that writes the same shader values is overwritten every frame on the terrain and the global values.
- Cover: the splashes respect roofs and tunnels because they are real rays. Ground, plants, rocks and car do not: a car in a tunnel or a garage keeps getting wet, and so does the ground there.
- Snow: wet and snow are not told apart; the ground keeps its wetness under the snow.
- Photo mode: splashes all around rather than in the view.

## 4. Settings

In `UserData/MelonPreferences.cfg`, section `[WetWorld]`. All are read as they are used, so a change applies at once, except as noted. No range is enforced on the file: the values are held in range where they are used, as given here. The effects are described in this spec's words; the original's descriptions are not copied (ADR-021). "Menu" gives the range of its own menu when it has a line there.

| Key | Type | Default | Held to | Menu | Effect |
|-----|------|---------|---------|------|--------|
| Enabled | bool | true | | switch | Everything but the wheel spray (F11 to F13), which ignores it |
| SoakMinutes | float | 2 | at least 0.1 | none | Minutes of medium rain to soak the ground |
| DryMinutes | float | 7 | at least 0.5 | 1 to 30, step 1 | Minutes to dry, ground and car |
| MaxWetness | float | 0.7 | 0 to 1 after Look | none | Strongest ground look |
| WetPlants | bool | true | | switch | F4 |
| PlantWetness | float | 0.5 | 0 to 1 after Look | none | Strongest plant look |
| WetCarLook | bool | true | | switch | F5 |
| CarWetness | float | 0.7 | 0 to 1 after Look | none | Strongest car look |
| WetRocks | bool | true | | switch | F6 |
| RockWetness | float | 0.55 | 0 to 1 after Look | none | Smoothness of soaked rock |
| RockDarken | float | 0.2 | 0 to 0.9 after Look | none | How much darker soaked rock is |
| RainImpacts | bool | true | | switch | F7 to F10 |
| ImpactDensity | float | 0.75 | 0 to 3 | 0 to 3, step 0.1 | Amount of splashes, car drops, wheel water and sand |
| DropOpacity | float | 0.3 | 0.1 to 1.5 | step 0.05 | Opacity of the splashes |
| DropSize | float | 0.5 | 0.2 to 2 | step 0.05 | Size of the splashes |
| LightColour | float | 0.75 | 0 to 1 | step 0.05 | Tint taken from lights |
| TerrainDropLift | float | 0.02 | 0 to 0.6 m | step 0.02 | Extra height of splashes on terrain |
| CarDrops | float | 45 | 0 to 300 | none | Drops per second on the car in full rain, before ImpactDensity |
| RippleSize | float | 1 | 0.2 to 3 | none | Size of ripples and rings |
| WheelSpray | bool | true | | switch | F11 and F12 |
| FixGameSpray | bool | true | | switch | F13 |
| SprayLook | text | "Game" | "Soft", anything else is "Game" | choice | Material of wheel water and sand |
| SandColour | float | 1 | 0.6 to 1.3 | step 0.05 | Brightness of the sand, "Game" look only |
| Look | text | "Normal" | "Light", "Soaked", anything else is "Normal" | choice | Look scale (section 3.4) |
| Notifications | bool | true | | notices tab | The soak test's message |
| DetailedLog | bool | false | | switch | Diagnostic lines; set back to false at every start |
| SettingsVersion | int, hidden | 7 | | none | Migration step reached |

Traps in how they apply:

- DetailedLog, SprayLook, SandColour and FixGameSpray are only passed on by the rain impact code: with RainImpacts or Enabled off, changing them does nothing, and at start their built-in defaults are used.
- ImpactDensity at 0 also stops the wheel spray, and the game's mud is no longer lowered in water.
- A change of MaxWetness, PlantWetness, CarWetness or Look shows at the next write, 1 s at most while wet. A change of RockWetness or RockDarken shows only at the next 0.02 step of wetness, unless it was made in the mod's own menu.

Migration, once, by step: the original changed its defaults over time, and moved a player's value only when it was exactly the old default. Step 1: MaxWetness of 0.79 or more to 0.5. Step 2: MaxWetness 0.5 to 0.7. Step 3: DropOpacity 1.1 to 0.3. Step 4: LightColour 0.5 to 0.75. Step 5: TerrainDropLift 0 to 0.04. Step 6: DryMinutes 8 to 7, ImpactDensity 1 to 0.75, DropSize 1 to 0.5, TerrainDropLift 0.04 to 0.02. Step 7: ImpactDensity 3 to 0.75. A rework with a file of its own needs none of this.

## 5. Formulas of the look

### 5.1 Values used below

- L, the light on a drop: the light factor of 5.6 x the night factor of 5.6.
- C and A, the night's dimming of color and opacity: section 5.6.
- Scale: DropSize x (0.5 on the car, 1 elsewhere) x (1 with the game's own effects, 2.5 with the copied or plain ones).
- Kick: 0.7 on the car, 1 elsewhere. Drift: section 3.2. Car velocity: added on the car only.

### 5.2 Color and opacity of a splash

- Opacity (out of 255) = base x lerp(DropOpacity, max(DropOpacity, 0.8), L) x lerp(A, 1, L). Base: 170 on the car; elsewhere from 225 within 10 m of the camera to 75 at 110 m.
- Color = lerp(C, 1, L) x the mix from water blue (0.82, 0.9, 1) to the light's hue by L x LightColour.

### 5.3 A water splash

| | Main droplet | Two small droplets |
|---|---|---|
| Size (m, before scale) | random 0.06..0.09 | random 0.022..0.042 |
| Speed along the surface normal (m/s, x kick) | random 0.25..0.55 | random 0.8..1.7 |
| Sideways speed on each axis (m/s, x kick) | none | random -0.8..0.8 |
| Drift taken | half | all |
| Life (s) | random 0.10..0.16 | random 0.20..0.35 |

All start 3 cm off the surface, along its normal.

### 5.4 A hail stone

- Color: hail white (0.93, 0.96, 1) mixed with the light's hue by 0.3 x LightColour, times the brightness of 5.2; opacity of 5.2 plus 30.
- Stone: size random 0.11..0.18, speed 0.9..2.0 along the normal and -0.4..0.4 sideways, drift x0.3, life 0.3..0.5 s, 4 cm off the surface.
- Splinter, 40 % of the time: size 0.04..0.07, speed 0.6..1.4 along the normal, -1..1 sideways, no drift, life 0.25..0.40 s.

### 5.5 A ring on water

- Four steps, one every 0.08 s, each living 0.11 s, 1.5 cm above the water. Size of the drop: random 0.8..1.3 x RippleSize. Step n (0 to 3) is that size x (0.12 + 0.1 n) wide.
- Opacity 170 x (1 - 0.22 n) x A x max(DropOpacity, 0.5) out of 255. Color C x (0.85, 0.92, 1).
- At most 600 rings waiting, 6000 particles, no gravity, drawn flat (horizontal billboard).

### 5.6 Day, night and lights

- Ambient a = gray value of the ambient light (the sky color in trilight mode) x max(0.1, ambient intensity). From it: lerp(0.07, 1, ramp(0.02, 0.45, a)).
- Sun: lerp(0.15, 1, s), where s = ramp(-4, 10, height of `RenderSettings.sun` in degrees). Without a sun, by the hour: 1 from 8:00 to 17:00, falling to 0 at 20:00, rising from 0 at 5:00.
- Day level d = the smaller of the two. Night factor (how much lights count) = lerp(1, 0.1, d).
- C = max(0.494, lerp(0.5, 1, d) x min(1, d + 0.15)). A = lerp(0.3, 1, d).
- One light at distance r from the drop, of range R: f = 1 - r / R, 0 beyond R. For a spot, beam b goes from 0 at half its angle to 1 at 0.6 of that half angle, linear in the cosine; for a point light b = 1. Strength = b x (0.6 f squared + 0.4 f) x min(1, intensity).
- The strongest light wins. Light factor = 1.5 x its strength, held to 1. Its hue is its color with the largest channel brought to 1.

### 5.7 Materials and textures drawn in memory

- Shader `Universal Render Pipeline/Particles/Unlit`, set transparent: `_Surface` 1, `_Blend` 0, `_SrcBlend` 5, `_DstBlend` 10, `_SrcBlendAlpha` 1, `_DstBlendAlpha` 10, `_ZWrite` 0, keyword `_SURFACE_TYPE_TRANSPARENT`, render queue 3000, texture in `_BaseMap`, tint in `_BaseColor`. When the shader is not found by name, it is taken from a particle effect of the scene that uses it.
- Soft dot: 64 x 64, white, opacity (1 - distance to the center) squared. Used by the plain splashes and the "Soft" spray, in water blue or white.
- Ring: 64 x 64, white, opacity (1 - |distance - 0.8| / 0.12) squared, 0 outside.
- Hard dot: 16 x 16, white, opaque with a border of one pixel at 0.6, no smoothing. Used by the splashes on the copied system. Tint 0.85 gray.
- The night dims the soft water dot by C x 0.85 and A, and the dust dot by lerp(0.5, 1, d) and A. The drops on the copied system are dimmed by their own colors instead.

### 5.8 Wheel water and sand

- Water: s = ramp(half the minimum spin, the maximum spin, spin). Rate per second = max(the game's rate curve at s, 10 + 20 s) x ImpactDensity x lerp(1.3, 2.5, depth). Speed = the game's speed curve at s, or -(2 + 6 s) when it gives 0 (negative: away from the emitter's direction). Nothing at s = 0.
- Sand: s = ramp(the minimum spin, the maximum spin, spin). Rate = the game's rate curve at s x 2.5 x W x ImpactDensity. W = lerp(1, 0.25, w) with w = ramp(0.2, 0.8, ground wetness). Speed = the game's speed curve at s.
- Sand color, "Game": (0.84, 0.76, 0.56) x SandColour x lerp(1, 0.8, w), opaque, set every 0.25 s.
- Sand color, "Soft": 30 % of the ground's color brightened by 1.35 and 70 % of (0.97, 0.91, 0.79), times lerp(1, 0.7, w), opacity lerp(0.55, 0.65, w).

## 6. Texts

On screen, verbatim:

- Message: "Soak test: 30 s".
- Page title: "Wet World"; tab "Wet".
- Status readout, one line each, numbers live: "Rain now", "Ground wetness", "Car wetness" (with " (in water)"), "Drying: x1.0 (reasons)" with the reasons "sun", "low sun", "night", "fog", "cloud", "wind", "normal" and ", snow melting", "Wheel spray", "Rain impacts" ("… a second (…)", with "the game's water effects", "plain droplets, no ripples yet" or "not started"), "Terrain shader", and "Soak test: N s left".
- Switches: "Wet world on", "Wet plants", "Wet car look", "Wet rocks", "Rain impacts", "Wheel water spray", "Detailed log", "Fix game's spray", "Test: splash on everything". Choices: "Spray look" (Game, Soft), "Look" (Light, Normal, Soaked).
- Buttons: "Soak test (30 s)", "Dry now", "Log terrain shader", "Log nearby shaders".
- Sliders: "Dry time (min)", "Splash amount (x)", "Drop opacity (x)", "Drop size (x)", "Light colour on drops", "Sand colour (x)", "Drop height on terrain (m)".
- Shared menu: "OTH Mod Settings", "Settings menu: open it in a session" (when opened without a HUD), "Settings saved", "All at defaults", "N tuned values written to the log", "Changes apply at once. Save settings to keep them."

All in English, with no translation.

## 7. Game and Unity members used

| Member | When | Why |
|--------|------|-----|
| `EnvironmentNetworkedMaterialManager`: `GetRainAmount`, `GetSnowAmount`, `GetSandAmount`, `GetDustAmount`, `UpdateTVEWetness` | found every 5 s; read every 0.1 s (sand and dust every 5 s) | rain, melting, drying, plants |
| `TimeManager.Instance`: `Hours`, `Minutes`, `GetCurrentProfile()`, `CurrentWeatherProfileId`, `cozyWeatherProfileIds.IdToProfileName` | every 1 to 5 s | drying, day level, weather name. Hours are read only once its network object is valid |
| `CozyMicrosplatModule.updateWetness` | found every 0.5 s (30 times), then every 60 s | hold off the package's wetness |
| `CozyWeather.instance.windModule`: `WindDirection`, `windSpeed` | every 1 s | slant of the rain |
| `ControllerVibrationManager.Instance.vehicleAdapter.vehicle` | every frame, several times | the local player's car |
| `VehicleWaterDetector.CarIsTouchingWater`, the car's `Rigidbody.velocity` | every 0.1 s | car wetness, drops on the car |
| `TerrainParticlesManager`, its `particleSystems` (`ParticleSystemByMaterialLabel`: `ParticleSystem`, `MaterialLabel`), `GetTerrainParticleColor` (log only) | every 60 s, then each frame | wheel spray |
| `NetworkedVehicleStatus` (section 2.9) | every frame | wheel spray |
| `WaterBodyRegistry.TryGetWaterSurface(Vector3, out float)` | per drop, cached | drops on water |
| `MicroSplatDisplacementUtilities.GetAnimalVerticalOffset` | per drop on terrain, cached | drawn height; gone |
| `MicroSplatDisplacementUtilities.GetVerticalOffset`, `CameraTerrainOffset` (`FindNearbyTerrain`, `SampleDisplacement`, `snowDisplacementScale`), `FunselektorMicroSplatUtilities.GetMSTerrain` | detailed log only | comparison figures; the third is gone |
| `HUDManager.Instance`: `ShowNotification`, `uINotifications.PlayerNotificationsContexts` | on a message | F16 |
| `GameInput.instance.playerInputActions.PhotoMode` | every frame of rain | splashes around |
| `Terrain.activeTerrains`, `Shader` globals, `Resources.FindObjectsOfTypeAll<Material>`, `RaycastCommand.ScheduleBatch`, `Camera.main`, `RenderSettings` | as described | |

`MaterialLabel` values used: Mud 0x8, Dirt 0x20, Water 0x40, Sand 0x4000, DeepSand 0x8000, QuickSand 0x10000. A rework tests them by name.

## 8. Lifecycle and cost

- Start: the settings and the menu page are declared; nothing else. Log: "Wet world: starting", "Wet world: ready".
- Every frame, update: the menu, the splash rays chosen and handed to Unity's worker threads. Every frame, late update: the looks checked and written, the rays read, the splashes emitted, the wheels fed. The simulation proper (rain, soaking) runs every 0.1 s inside the late update.
- Rays: batches of 16, 32, 64, 128 or 224, written straight into Unity's native buffers at fixed offsets because the interop does not map these structures well. When the structures' sizes are not the expected ones, or on any error, the rays are cast on the main thread instead, with one warning.
- Scene-wide searches: every particle system (every 60 s dry, every 1 s when the game's rain number is up and no effect runs; and separately every 60 s until ripples are found), every light (every 2 s, rain or not, as long as RainImpacts is on and a camera is known), every loaded material (every 120 s while wet), every wheel manager (every 60 s), the environment manager (every 5 s), the weather module (until found).
- Allocations: each search builds an array; the names of the lights are joined into two texts in every frame that has rays, even with the detailed log off; the game's per-wheel lists are fetched once a frame.
- The mod times itself (its average per frame shows in the shared menu's performance tab, not in the log). No figure was available to this reading.
- Scene change: every list is dropped. The objects made for the splashes stay.
- Errors: an error in the late update logs "Wet world: MESSAGE" and stops the simulation, not the looks, for 5 s. An error in the update logs "Wet world: rain rays: MESSAGE". Neither is limited in number. The water and drawn height lookups are meant to turn themselves off after one warning.
- With the detailed log on: a cost line every 10 s, the surfaces hit, the lights used, the rain effects followed and a flicker trace every second.

## 9. Broken by the 2026-12-17 update

### 9.1 What happens

- `MicroSplatDisplacementUtilities.GetAnimalVerticalOffset(Vector3, Vector3, ref TerrainTextureCache)` is gone. It is called for each splash on terrain that is not in the cache.
- The original meant to survive this: one warning, then splashes on the collider. Inference, from how .NET treats a missing method: the failure comes when the function holding the call is prepared, before its own error handling exists, so the guard never trips and the error climbs to the late update every time. The session of 2026-12-19, with 86 719 warnings, one per frame, agrees with it.
- Each such error does three things: the rest of that frame's splashes are lost; the wheel spray is not run in that frame, since it comes after; and the simulation is put off for 5 s more. With rain falling on terrain, an error comes at nearly every frame, so the simulation never runs again.

### 9.2 What the player sees (Inference, from the above)

- The rain starts; the first splash on terrain freezes the simulation. The rain strength stays at the first value it read, often a weak one, and the ground, plants, car and rocks stop at nearly dry. The main feature is lost although nothing in it is broken.
- When the rain stops, the mod does not notice: weak splashes go on, on rocks and buildings only, with their warnings.
- Entering a map where it already rains: the splashes start before the 15 s of section 3.3 are over, so the ground stays dry.
- No splash on terrain. Those on meshes, water and the car are kept only when their ray comes before the first terrain hit of the frame; the car's rays come last, so almost none is left.
- Wheel water and sand stop in the rain, and work in dry weather.
- It recovers when 5 s pass without a splash on terrain: a pause that stops the game time, for example.
- The soak test still makes everything wet for its 30 s and lets it dry, since its value is normally set before the first splash lands; it shows no splash on terrain.
- A log line per frame, on disk, which costs time of its own.
- With RainImpacts off, none of this happens: ground, plants, car, rocks and wheel spray work as before the update. This is a stopgap for the players until the rework.

`CameraTerrainOffset.get_snowDisplacementScale()` is gone too. It only fed a figure of the detailed log, never reached since the other error comes first: no effect on the player.

### 9.3 Likely replacements

| Gone | Now | Confidence |
|------|-----|------------|
| `GetAnimalVerticalOffset(position, normal, ref cache)`, a height above the collider | `MicroSplatDisplacementUtilities.TryGetAnimalTerrainSurface(Vector3 worldPos, ref TerrainTextureCache cache, out float terrainHeight, out float displacement) : bool`, absent before the update. `displacement` should be the old answer | high for the member (same class, same cache, same animal use, one gone as the other came); medium for the meaning, to measure in the game: sign, unit, and whether it counts the slope, since the normal is no longer given |
| same | `GetVerticalOffset(Vector3 worldPos, Vector3 normal)`, there before and after: the snow's height only, no sand. A fallback | medium |
| `CameraTerrainOffset.snowDisplacementScale` | `MicroSplatDisplacementUtilities.GetSnowDisplacementScale(Vector3 worldPos)`, there before and after | medium; not needed by a rework |

Every other member the mod uses is still present (the missing members tool lists nothing else). Whether they still behave the same is not known.

## 10. Multiplayer

- Everything is local: nothing is sent, and the other players need nothing. Each player sees the wetness of their own simulation.
- The weather, the time and the environment's rain number come from the game, which shares them, so two players with the mod should see about the same ground, but for the time each has spent in the map. Inference: a player who joins late starts from 3.3.
- Only the local player's car gets the wet look, the drops and the wheel spray. The other cars keep the game's. Splashes land on other cars as on any mesh.
- `UpdateTVEWetness` is called on a networked object. Inference: it only sets shader values on this machine; to check, since its neighbors carry networked amounts.

## 11. How to test

### 11.1 Starting rain on demand

| Way | How | Notes |
|-----|-----|-------|
| Game member, for the test mod | `TimeManager.Instance.SetWeatherImmediately(WeatherProfile)` or `SetWeather(WeatherProfile)` (with the transition) | what OTH.CoDriver's `weather` command calls, added after this spec was first written. The profiles are at hand in `WeatherDetectorConfig.rainyWeatherProfiles`, and their names in `TimeManager.cozyWeatherProfileIds.IdToProfileName` |
| Game member | `CheatsManager.RPC_SetWeather(string nextWeatherProfileName, bool immediate)`, `TimeManager.RPC_SetWeather(int weatherProfileId)` | networked; host |
| The game's own terminal | `ListWeathers`, `SetWeather <index> <skipTransition>`, `GetCurrentWeather`, `SetTime`, `PauseTime`; `SetWetness <0 to 1>` acts on the car | the commands are in the released game's data; whether the terminal opens in it is not known (`TerminalManager`) |
| The game's benchmark start | command line `-benchmarkweather` and its neighbors (`BenchmarkBootConfig`, `BenchmarkBootRunner`) | not tried; it starts an area by itself |
| Photo mode | its weather choice, and its sliders for the rain on the environment and on the car (`StatePhotoModeMenu`) | by hand, without a tool. The photo mode changes the splash pattern, and may stop the time, which stops the simulation |
| Dynamic Weather | rain odds up (`OddsHeavyRain` 5), the others at 0, then its "decide now" key (Shift+F9 by default), host only | random, and a decision may be to stay |
| Wet World's soak test | its menu, "Soak test (30 s)" | gives the wet look without rain; a rework may keep an equivalent for its tests |

Weather names in the game's data that should rain: "Light Precipitation", "Heavy Precipitation", "Thunder Storm", "Hail Storm", "Imminent Storm", "Storm Eye", and older ones "Light Rain", "Heavy Rain". The index of each has to be read in the game.

### 11.2 Observing each effect

| Effect | Read by a tool | Judged by eye |
|--------|----------------|---------------|
| Rain strength | particle counts of the rain effects, `GetRainAmount()` | |
| Ground | global `_Global_WetnessParams`.x, `CZY_WetnessAmount`, `_WetnessParams` of `Terrain.activeTerrains[0].materialTemplate`; rising in the rain, falling after | capture before, after 2 minutes of rain, after drying |
| Plants | no value is read by the original; `TVE_` globals to be found | capture |
| Car | `_Wet_Amount` in a renderer's property block; 1 after a ford | capture |
| Rocks | `_Smoothness` and `_Color` of a material of the two shaders, back to the exact dry values after | capture |
| Splashes, ripples | the number emitted per second, and where they land | capture at day, at night in the headlights, on sand and on snow (splashes neither floating nor buried) |
| Wheels | particle count of the copied systems with `TireWaterLevel` above 0; the game's mud rate put back afterwards | capture in a river, and on sand |
| No leftover | same values as without the mod, after turning it off and after a scene change | |

Setting SoakMinutes and DryMinutes low makes these runs short.

## 12. Limits and awkward points

For the design discussion.

Fragile:

- One error in the drops stops the soaking, the main feature, and the wheels. The parts should fail apart from each other.
- Names decide a lot: rain effects by object name, a misspelling included; weather by name; materials by exact shader name; ripples by object name. A rename in an update silently turns a feature off. The game has data for some of it (`WeatherDetector.IsRaining`, `WeatherDetectorConfig.rainyWeatherProfiles`).
- The dry state is remembered from what is found, and dropped without being restored on a scene change (terrain, rocks): values may drift.
- The mod writes against the weather package and the game, and rechecks every frame, instead of having one owner per value. The car's wetness is written by both the game and the mod.
- Turning it off does not put everything back: plants keep their value, the globals go to 0, the game's hidden spray effects stay hidden, and the wheel spray goes on.
- Rays written at fixed places in native memory: fast, but tied to the Unity version.

Costly:

- Thousands of rays and up to 7000 droplets a second in full rain, at the defaults. The setting's text itself advises lowering it on a Steam Deck.
- Searches of the whole scene for lights every 2 s even in dry weather, and texts built every frame for a log that is off.

Confusing:

- 26 visible settings, many of them tuning left over from development (drop height, drop opacity, light color, car drops, ripple size, sand color, spray look). Five strengths of wetness overlap with Look.
- ImpactDensity rules both the rain splashes and the wheels, though its name says neither. Enabled does not cover the wheels. Four settings depend on RainImpacts without saying so.
- Ripples on soaked ground are promised but depend on an effect the scene may not hold.
- "Dry now" does not dry the car.
- FixGameSpray does not do quite what it says: it hides part of the spray.
- DetailedLog turns itself off at each start.

Out of place or duplicated:

- The wheel water, the sand and the game's spray have nothing to do with rain: another subject in the same mod.
- A whole settings menu, copied into each of the author's mods, next to ModConfigurator's and now OTH.ModSettings.
- Since the update, the game has rain ripples on water of its own.
- The game itself has a wetness for its car, its vegetation and its terrain. How much the game now does alone should be looked at first, with the mod off.

Missing:

- One wetness for the whole map: no dry ground under a bridge, no wetter hollows, no puddles. The weather package's module has puddles, streams and rain ripples on terrain (`updatePuddles`, `updateStreams`, `updateRainRipples`), which the original does not use.
- A car keeps getting wet in a tunnel or a garage.
- Other players' cars stay dry.
- Nothing kept from one session to the next.

## 13. Unknowns

- Whether section 9.2 is exactly what the players see: it is deduced, and one session's log agrees. Nothing was run.
- Whether `TryGetAnimalTerrainSurface` gives the same height as the member it replaces.
- What `RainWaterRipples` draws, where and when.
- What the game itself makes wet in the rain, now, without the mod: terrain, vegetation, car.
- What `GetRainAmount` measures: how hard it rains now, or how much has fallen. The original's mistrust of it suggests a delay.
- The real names of the rain effects and their usual particle counts, hence what a strength of 1 (1000 particles) stands for in light and heavy rain, and whether the game stops them under cover.
- Whether the game's own ripple and splash effects are ever found in a scene, hence which of the three splash looks the players actually had.
- What the mod costs per frame.
- What rewrites the terrain's wetness against the mod.
- Which of the game's sprays exist per wheel, and whether the current game has one for sand on some cars.
- Which weather indices rain, and whether the terminal opens in the released game.

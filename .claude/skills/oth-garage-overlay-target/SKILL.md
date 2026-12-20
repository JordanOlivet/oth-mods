---
name: oth-garage-overlay-target
description: Use when an overlay misses the OTH garage car copy.
category: game-modding
---

# Draw over the garage's copy of the car, not the live car

In the mechanic menu the car on screen is a copy, `Car_<Name>_Dummy(Clone)`, on layer 16, with a rigidbody and no `VPVehicleController`. The live car `Car_<Name>(Clone)` sits on layer 7, about 500 m away. The spec's `Rigidbody.worldCenterOfMass` of the live car therefore never shows in the garage.

- Take the target from `StateMerchantMenu.dummyChosenCarGameObject` while it is active. Map the live car's CoG and wheel ground into its frame and draw them at the same place on the copy: the wheels of both sit at the same positions.
- Choose a camera whose culling mask includes the copy's layer. In the garage `Main Camera` sees layer 16 and `Trax Camera` is unusable.
- When the spec names a different object than the one the menu shows, follow the screen and report the departure to the user; do not follow the spec silently.
- Draw the marker in `LateUpdate`, after the game's cameras have moved (spec 8.2); time it with `Update` if both run. Re-pick its camera when the target's layer changes (the garage's copy, then the live car), and do not allocate a closure each frame.
- Prove it in game with a command file: `ui OTH.GarageStatistics.CogMarker.active true` on the Driving tab, and the camera line of the log.

Unity-side rules for the copy and the camera: see `bepinex-il2cpp-patch`.

# MrDirty: Interactive Animation Demo

An interactive Unity demo of the game-animation toolchain, from a generated character through Blender rigging and clip creation to a Unity state machine with blend trees, meta channels and an interactive ragdoll.

MrDirty is a window cleaner. He walks and runs around the Starter Assets playground, waves, cleans with soap bubbles flying, and falls into a ragdoll when you throw a sponge at him.

![MrDirty cleaning, with soap bubbles driven by an animation curve](Docs/screenshots/05_clean_bubbles.png)

## Contents

1. [Running the demo](#running-the-demo)
2. [Deliverable 1: Character creation and rigging](#deliverable-1-character-creation-and-rigging)
3. [Deliverable 2: Unity import, clips and retargeting](#deliverable-2-unity-import-clips-and-retargeting)
4. [Deliverable 3: State machine, blend trees, meta channels and ragdoll](#deliverable-3-state-machine-blend-trees-meta-channels-and-ragdoll)
5. [Scripts](#scripts)
6. [Video clips](#video-clips)
7. [Problems solved](#problems-solved)
8. [References](#references)

## Running the demo

| | |
|---|---|
| Unity | **6000.4.0f1**, Universal Render Pipeline |
| Main scene | `Assets/Scenes/AnimationShowcase.unity`, the animation viewer |
| Bonus scene | `Assets/Scenes/AnimationDemo.unity`, MrDirty as a playable third-person character in the Starter Assets playground |
| Rebuild | Menu **MrDirty → Build Animation Demo** regenerates the controller, avatar mask, meta channels and both scenes from the source assets (`Assets/Editor/DemoBuilder.cs`) |

### Animation viewer (`AnimationShowcase`)

A front-facing studio stage with three-point lighting, in the style of old animation test tools. Every animation, blend-tree parameter and the ragdoll can be driven from a small panel or the keyboard.

![Animation viewer](Docs/screenshots/16_showcase_viewer.png)

| Input | Action |
|---|---|
| 1 / 2 / 3, ↑ / ↓, slider | Locomotion blend tree: Idle / Walk / Run, or any `Speed` in between |
| Space | Jump (JumpStart → InAir → JumpLand) |
| G | Toggle airborne (holds the InAir state) |
| E / F | Gesture layer on, at the Wave / Clean end of its blend tree (Blender clips, looping). Press again or **Stop** to turn it off |
| ← / →, slider | Gesture blend tree: blend continuously between Wave and Clean |
| K, or click the character | Ragdoll: knock down, or throw a sponge at the clicked point |
| R | Reset to the centre of the stage |
| P / . / slider, - / = | Pause / step one frame / playback speed |
| Right-drag, scroll, V | Orbit, zoom, reset camera |

### Playground (`AnimationDemo`)

| Input | Action |
|---|---|
| WASD / Mouse | Move / look (third-person camera) |
| Shift | Run |
| Space | Jump |
| E | Wave (Blender clip) |
| F | Toggle cleaning (Blender clip) |
| Left click | Throw a sponge. A hit turns MrDirty into a ragdoll |
| R | Get back up |

## Deliverable 1: Character creation and rigging

### Character creation

MrDirty was generated in **MakeHuman** (character generator) with clothes: the casual suit (t-shirt and jeans), shoes, eyebrows, eyes and tongue. The original MakeHuman textures are in `textures/`. The generated model was brought into Blender (`MrDirty.fbx` → `MrDirty.blend`), where the imported materials were fixed: texture wiring, colour spaces, and alpha for the eyes and eyebrows. The model was rescaled to 1.8 m with transforms applied.

### Rigging

The character was rigged in Blender (`MrDirty.blend`, armature `MrDirty_Rig`) with a 22-bone, Unity-Humanoid-compatible skeleton in an A-pose:

```
Hips
├─ Spine ─ Chest ─┬─ Neck ─ Head
│                 ├─ Shoulder.L ─ UpperArm.L ─ LowerArm.L ─ Hand.L
│                 └─ Shoulder.R ─ UpperArm.R ─ LowerArm.R ─ Hand.R
├─ UpperLeg.L ─ LowerLeg.L ─ Foot.L ─ Toes.L
└─ UpperLeg.R ─ LowerLeg.R ─ Foot.R ─ Toes.R
```

The mesh is skinned to this armature. The deformation was checked in a T-pose and in the extreme poses of every clip (arms raised for Wave, reaching for Clean, running, the ragdoll fall). One weighting problem was found and fixed: the jeans poked through the shirt when the legs swung (see [Problems solved](#problems-solved), item 2). The fix is scripted in `Blender/fix_waistband_weights.py`.

![MrDirty imported into Unity in T-pose](Docs/screenshots/00_unity_import_tpose.png)

## Deliverable 2: Unity import, clips and retargeting

### Animation clip creation (Blender)

Two actions were keyed in Blender on the MrDirty rig:

| Clip | Frames (30 fps) | Moving joints | Notes |
|---|---|---|---|
| **Wave** | 0–66 (2.2 s) | 7: Chest, Head, Shoulder.R, UpperArm.R, LowerArm.R, Hand.R, UpperArm.L | Raise arm, three side-to-side waves, lower arm. Loops (the playground plays it once) |
| **Clean** | 0–48 (1.6 s) | 8: Chest, Neck, Shoulder.R, UpperArm.R, LowerArm.R, Hand.R, UpperArm.L, LowerArm.L | Two circular window-wiping strokes per loop, in a braced stance (hips and legs held). Loops seamlessly |

They are exported to `Assets/Characters/MrDirty/MrDirty_Animations.fbx`. The clip settings (loop time, root transforms baked into the pose) are set on the importer:

![Clip import settings](Docs/screenshots/15_clip_import_settings.png)

### Unity import with correct mapping

`Assets/Characters/MrDirty/MrDirty_Rigged.fbx` is imported with **Animation Type: Humanoid** and **Create From This Model**. Unity's auto-mapping assigned every required bone. The optional **Chest** bone was mapped by hand, so the spine bends in two places. The avatar is valid.

Materials and textures import correctly as **URP/Lit**: diffuse maps on the clothes, shoes, eyes, eyebrows and tongue, the normal map on the suit, and the skin colour on the body.

The animation FBX uses **Copy From Other Avatar** (MrDirty's avatar). That is the standard Unity setup of one model file plus separate animation files. It was needed here because of the bind-pose problem described under [Problems solved](#problems-solved).

### Retargeting existing animations

The **Unity Starter Assets (Third Person Character Controller)** clips are authored for Unity's mannequin, not MrDirty. Because both rigs are Humanoid, Unity retargets them through the muscle space at runtime, with no changes to the clips:

| Starter Assets clip | Used for |
|---|---|
| `Idle`, `Walk_N`, `Run_N` | Locomotion blend tree |
| `JumpStart`, `InAir`, `JumpLand` | Jump states |

| Idle | Walk | Run | Jump |
|---|---|---|---|
| ![](Docs/screenshots/01_idle.png) | ![](Docs/screenshots/02_walk_footstep_dust.png) | ![](Docs/screenshots/03_run.png) | ![](Docs/screenshots/04_jump.png) |

## Deliverable 3: State machine, blend trees, meta channels and ragdoll

Everything in this section is generated by `Assets/Editor/DemoBuilder.cs`, so it can be rebuilt and inspected.

### Animation state machine

`Assets/Animation/MrDirty.controller` has **6 states in 2 layers**. The parameters `Speed`, `MotionSpeed`, `Grounded`, `Jump` and `FreeFall` are set by the Starter Assets `ThirdPersonController`. `Gesturing` and `GestureBlend` are set by `GestureController`. `BubbleRate` is a meta channel (see below).

**Base Layer** handles locomotion and jumping:

![Base layer](Docs/screenshots/11_animator_base_layer.png)

| From → To | Condition |
|---|---|
| Locomotion → JumpStart | `Jump` |
| Locomotion → InAir | `FreeFall` (walked off a ledge) |
| JumpStart → InAir | exit time 0.8 |
| InAir → JumpLand | `Grounded` |
| JumpLand → Locomotion | exit time 0.6 |

**Gestures layer** is an override layer limited by an **upper-body avatar mask** (`Assets/Animation/UpperBody.mask`: head, arms, fingers). MrDirty can clean while he walks: the legs come from the base layer and the arms from this layer.

![Gestures layer](Docs/screenshots/12_animator_gestures_layer.png)

| From → To | Condition |
|---|---|
| No Gesture → Gesture | `Gesturing` true (0.25 s blend) |
| Gesture → No Gesture | `Gesturing` false (0.3 s blend) |

![Walking (base layer) while cleaning (gestures layer)](Docs/screenshots/06_walk_and_clean_layers.png)

### Blend trees

| Blend tree | Parameter | Children (threshold) | Clips from |
|---|---|---|---|
| **Locomotion** | `Speed` (m/s) | Idle (0) · Walk_N (2) · Run_N (5.335) | Retargeted Starter Assets |
| **Gesture** | `GestureBlend` | Wave (0) · Clean (1) | **Blender (our own clips)** |

The thresholds are the controller's real speeds (`MoveSpeed` 2, `SprintSpeed` 5.335), so the feet match the ground speed. `MotionSpeed` scales playback for analogue input.

`GestureBlend` moves towards its target at 3 units/s rather than jumping. Pressing **E** while cleaning therefore visibly morphs the Clean motion into the Wave.

| Locomotion | Gesture |
|---|---|
| ![](Docs/screenshots/13_blendtree_locomotion.png) | ![](Docs/screenshots/14_blendtree_gesture.png) |

### Meta channels

Meta channels are data stored on the animation clips that drive non-animation effects. The demo uses both kinds Unity offers: **animation events** and **animation curves**. All of them are authored on the clip import settings (`ModelImporterClipAnimation.events` / `.curves`).

| Channel | Type | Clip (normalised time) | Effect |
|---|---|---|---|
| `OnFootstep` | Event | Walk_N, Run_N (Starter Assets) | Footstep sound **and** a dust puff at the lower foot |
| `OnLand` | Event | JumpLand (Starter Assets) | Landing sound **and** a dust ring |
| `OnWipe` | Event | Clean (0.25, 0.75), the turning points of each stroke | Squeak sound **and** a burst of soap bubbles |
| `OnWave` | Event | Wave (0.27, 0.64), the swings of the wave | Chime sound **and** sparkles from the hand |
| `BubbleRate` | **Curve** | Clean: 5 → 60 → 5 → 60 → 5 | Animator float of the same name drives the soap-bubble emission rate continuously |

The event times were found by sampling the right hand's path in Blender. The hand is furthest out at frames 12 and 36 of the 48-frame Clean loop, which is 0.25 and 0.75 normalised.

In a blend tree, every child clip fires its events, so `MetaChannelEffects` only reacts to the dominant clip (`animatorClipInfo.weight > 0.5`). This is the same rule the Starter Assets controller uses for its footstep sounds.

| Footstep dust | Soap bubbles (curve plus events) | Wave sparkles |
|---|---|---|
| ![](Docs/screenshots/03_run.png) | ![](Docs/screenshots/05_clean_bubbles.png) | ![](Docs/screenshots/07_wave_sparkles.png) |

### Ragdoll

The ragdoll was built with **Unity's ragdoll builder** (the *GameObject → 3D Object → Ragdoll…* wizard), driven from the build script. It has 11 rigid bodies, 10 character joints, colliders on the *Ragdoll* layer, and a total mass of 70 kg.

| State | Rigid bodies | Animator | CharacterController / movement |
|---|---|---|---|
| Animated | kinematic, following the bones | on | on |
| Ragdoll | dynamic | off | off |

**Transition caused by the user.** Left click throws a sponge from the camera. With a small aim assist, because the third-person camera looks past MrDirty's shoulder, the sponge flies at him. When it hits one of his bones, `RagdollController` switches to physics and applies an impulse to **that bone** at the contact point, along the sponge's direction. A hit to the head therefore knocks him backwards, and a hit to the legs sweeps them out from under him. **R** moves the character root under the fallen hips and hands control back to the Animator.

| Sponge hits | Ragdoll | Back up (R) |
|---|---|---|
| ![](Docs/screenshots/08_sponge_hit.png) | ![](Docs/screenshots/09_ragdoll.png) | ![](Docs/screenshots/10_recovered.png) |

## Scripts

| File | Purpose |
|---|---|
| `Assets/Scripts/GestureController.cs` | E/F input → `Gesturing` and a smoothly moving `GestureBlend` |
| `Assets/Scripts/MetaChannelEffects.cs` | Receives the animation events and the `BubbleRate` curve and plays particles and sound. The squeak and chime are synthesised in code |
| `Assets/Scripts/RagdollController.cs` | Sponge throwing, the animation ↔ physics switch, impulse at the hit bone, and recovery |
| `Assets/Scripts/AnimationShowcase.cs` | Viewer: buttons, sliders and keys that drive every state, both blend trees, playback and the ragdoll |
| `Assets/Scripts/OrbitCamera.cs` | Viewer turntable camera. It follows the hips, so it tracks a ragdoll fall |
| `Assets/Scripts/DemoHUD.cs` | Playground on-screen controls and crosshair |
| `Assets/Editor/DemoBuilder.cs` | Builds the meta channels, animator controller, avatar mask, ragdoll, particle systems and both scenes |

Movement, camera and input reuse the Starter Assets `ThirdPersonController`, `StarterAssetsInputs` and Cinemachine camera. MrDirty's mesh and rig replace the mannequin inside the `PlayerArmature` rig.

## Video clips

Recorded in the animation viewer at 30 fps. The panel on the left shows the blend-tree sliders moving. The GIFs are 15 fps previews with no sound; each links to a full-frame-rate MP4.

**1. Locomotion blend tree and jump** ([MP4](Docs/clips/locomotion.mp4)). `Speed` slides from Idle through Walk to Run and back down to Walk, then he jumps (JumpStart → InAir → JumpLand) and slows to Idle. The `OnFootstep` and `OnLand` events leave dust puffs.

![Locomotion blend tree](Docs/clips/locomotion.gif)

**2. Gesture layer and blend tree** ([MP4](Docs/clips/gestures.mp4)). He walks (base layer) while cleaning (upper-body gestures layer), with `BubbleRate`-driven bubbles. `GestureBlend` then slides from Clean (1) to Wave (0), where the `OnWave` sparkles appear, and back to Clean.

![Gesture blend tree over walking](Docs/clips/gestures.gif)

**3. Ragdoll** ([MP4](Docs/clips/ragdoll.mp4)). A sponge thrown at the head knocks him backwards; **R** stands him up. A second sponge aimed at the legs knocks him down again, then **R** again.

![Sponge hits and ragdoll](Docs/clips/ragdoll.gif)

## Problems solved

1. **Animation baked into the bind pose.** The first FBX export left MrDirty in a frame of the Clean animation, with his arm raised. Humanoid retargeting measures every clip against the model's default pose, so this would have bent every retargeted animation. The cause is that Blender's FBX exporter, when baking animation, writes the last evaluated animation frame as the default pose.

   **Fix:** export the model **without animation, in a T-pose**. The arms are posed horizontally at export only; the A-pose rest and the skin bind are unchanged. The clips go in a separate FBX that copies the avatar. Both exports are scripted in `Blender/export_for_unity.py`.

   ![Before: arm baked in from the Clean action](Docs/screenshots/00_broken_bind_pose.png)

2. **Jeans clipping through the shirt.** MakeHuman's casual suit is one mesh, and the jeans continue up underneath the shirt. That hidden waistband was skinned to the thigh bones, while the shirt hem above it follows the pelvis, so it poked through whenever a leg swung forward.

   **Fix** (`Blender/fix_waistband_weights.py`): the suit's vertices are split into shirt and trousers by the texture colour at their UVs and by their thigh weighting. The trouser faces completely hidden under the shirt are deleted, which is the same idea as MakeHuman's own delete groups. The trouser vertices left along the hem copy the skin weights of the nearest shirt vertex, so both layers move together.

3. **Avatar not updating after a re-export.** Unity stores the avatar's reference T-pose in the model's import settings and keeps it when the FBX is re-exported from Blender, so changes to the exported pose were silently ignored. `DemoBuilder` now regenerates the avatar on every build (Generic → Humanoid, then re-adds the Chest mapping).

4. **Blend tree thresholds.** Unity's *Automate Thresholds* had spread Idle, Walk and Run across 0, 0.5 and 1. At a walking speed of 2 m/s that played the run clip. Switching it off restores 0, 2 and 5.335.

5. **Ragdoll builder in Unity 6.** The ragdoll wizard's code moved to the `UnityEditor.PhysicsModule` assembly and is no longer a `ScriptableWizard`, so the build script creates it by reflection as a plain object.

6. **Ragdoll and character controller.** The ragdoll colliders sit inside the `CharacterController` capsule and would collide with it and with its ground check. They live on their own *Ragdoll* layer, and collisions with the capsule are ignored.

7. **Invisible sphere around the viewer's stage.** In the viewer, sponges bounced off thin air in front of MrDirty. The stage disc is a Unity cylinder primitive, whose collider is a capsule. Scaled to 4 × 0.01 × 4, that capsule becomes a sphere of radius 2 m centred on the character. The disc is only visual, so the build script now removes its collider and the floor plane underneath does the physics.

## References

- MakeHuman. Open-source character generator. https://static.makehumancommunity.org/
- Blender Foundation. *Blender* (rigging, weight painting, actions, FBX export). https://www.blender.org/
- Unity Technologies. *Starter Assets: First Person + Third Person Character Controllers* (Asset Store, Unity Companion License): retargeted clips, footstep sounds, ThirdPersonController, playground scene.
- Unity Manual: *Humanoid Avatars* and *Avatar Mapping*. https://docs.unity3d.com/Manual/AvatarCreationandSetup.html
- Unity Manual: *Animator Controllers*, *Animation Layers* and *Avatar Masks*. https://docs.unity3d.com/Manual/AnimationLayers.html
- Unity Manual: *Blend Trees*. https://docs.unity3d.com/Manual/class-BlendTree.html
- Unity Manual: *Animation events on imported clips* and *Curves on imported clips*. https://docs.unity3d.com/Manual/class-AnimationClip.html
- Unity Manual: *Ragdoll Wizard* and *Character Joints*. https://docs.unity3d.com/Manual/wizard-RagdollWizard.html
- Unity Input System and Universal Render Pipeline package documentation.

# Arcade Fishing System – Quick Start

Version 1.0.1 · Sunfish Creations

Arcade Fishing is a complete fishing loop for Unity: casting, bobber, bites, reeling mini-games, catch presentation and a tutorial. It comes with a third person character controller, mobile controls and a demo lake.

📚 Full online documentation: [sunfish-studios.gitbook.io/main/arcade-fishing-system](https://sunfish-studios.gitbook.io/main/arcade-fishing-system)

---

## 1. Requirements

| | |
|---|---|
| Unity | 6000.0 or newer |
| Render pipeline | Universal Render Pipeline 17. Built-in and HDRP through *Tools > Sunfish Creations > Arcade Fishing > Render Pipeline* |
| Packages | Input System, Cinemachine 3, Shader Graph, uGUI |
| Optional | Unity Starter Assets (Third Person / First Person), for the [Starter Assets integration](https://sunfish-studios.gitbook.io/main/arcade-fishing-system/integrations/integrations) |

Before opening a demo scene:

1. **Input System.** In *Project Settings > Player > Active Input Handling*, choose **Input System Package (New)** or **Both**.
2. **Underwater effect (optional).** Select your water object (the one with **Sunfish Water Surface**) and click **Add Underwater Effect** in its Inspector; the button only shows while the effect is missing. It adds the Sunfish Underwater renderer feature to every URP renderer the project uses, so the camera looks underwater when it dips below the water. Everything else works without it.

The demo cameras already request the Depth and Opaque textures the water shader needs, so they don't depend on your URP asset's settings.

## 2. Try the demo

Open `Arcade Fishing System/Demos/Demo - Arcade Fishing Lake.unity` and press Play.

- Walk up to the water and press **Use** (left mouse button) to start fishing.
- **Aimed cast** (default): hold Use to charge, aim with the camera, release to cast.
- Wait for a fish to nibble, then press Use when it bites.
- Win the reeling mini-game to land the fish.

The other demo scenes:

- `Demo - Arcade Fishing Basic` is a small pond, a minimal starting point for your own scenes.
- `Demo - Arcade Fishing Mobile` uses the on-screen touch controls.

## 3. Global Settings

Open *Tools > Sunfish Creations > Arcade Fishing > Global Settings*, or *Project Settings > Sunfish Creations > Arcade Fishing*. These four choices shape the whole game:

| Setting | Options |
|---|---|
| **Fishing Mode**: how a biting fish is landed | **Simple**: press Use during the bite. **Reeling**: hold to reel the bobber in. **Tug Of War**: reeling, but the fish fights back in bursts. **Fin Chase** (default): keep a catch zone over a moving fish until the meter fills. |
| **Cast Mode** | **Aimed** (default): charge and aim. **Fixed**: casts right away to water in front of the character. |
| **Start Mode** | **Equipped Rod** (default): the player picks up a rod item and uses it. **Spawned Rod**: inside a *Fishing Trigger Area* the player presses a prompt and a rod appears in hand. |
| **Bite Source** | **Swimming Fish** (default): visible fish swim to the bobber. **Fishable Water**: the water area picks a fish from its pool. |

The settings live in `Arcade Fishing System/Resources/Arcade Fishing Global Settings.asset`.

## 4. Add fishing to your scene

1. **Water.** Give your water a collider on the **Water** layer and add a **Fishable Area**. For *Fishable Water* bites, fill its Fish Pool with Fish Data assets.
2. **Fish.** For *Swimming Fish* bites, drop the fish prefabs (`Prefabs/Carp`, `Prefabs/Mackerel`) into the water. They wander and notice the bobber on their own.
3. **Player.** Drag `Prefabs/Player Fisher` into the scene, or create your own fisher (see below).
4. **UI.** Add `Prefabs/UI/Fishing Canvas` for the catch panel, strike bar and prompts.

Each Fish Data asset (*Create > Sunfish Creations > Fishing > Fish Data*) defines a fish: name, icon, rarity, weight range, fight strength and prefab. Use **Preview In Hand** on it to set how the character holds the fish.

To turn your own rigged fish model into a fish prefab, right-click it in the Project window or the Hierarchy and choose *Sunfish Creations > Create Fish Prefab*.

Several fishers, for example in split screen? Add a **Fishing UI Character** to each Fishing Canvas, turn on **Character Exclusive** and assign that canvas's fisher.

## 5. Use your own character

Choose *Tools > Sunfish Creations > Arcade Fishing > Create Player (Wizard)*. You can also right-click a character in the Hierarchy and choose *Sunfish Creations > Create Player (Wizard)*, or drag a model from the Project window into the wizard.

1. Pick any model whose Rig is set to **Humanoid**. The wizard tells you if something is missing.
2. Click **Create Fisher**.

The wizard saves `<Model> Fisher.prefab` in `Assets/Arcade Fishing Fishers`, outside the package, so updates never touch it. It fits the hand sockets, fish holder and capsule to the new body, and places the fisher in the open scene. If the scene already has a fisher, the new one takes over its camera and UI links, and the old one is disabled.

Every fishing animation is Humanoid, so it plays on any humanoid character.

### Your own Animator Controller

The fishing states live in a separate **Fishing** layer. Right-click your Animator Controller in the Project window and choose *Sunfish Creations > Install Fishing Layer*. It also installs a **Fishing Rod Hold** layer below it, which poses only the right arm while the rod is in hand (driven by the `HoldingRod` bool): a rod-up pose while strafing or in first person, and an arm-at-the-side pose in third person (switched by the `Strafe` bool), so your locomotion clips can swing the arm freely the rest of the time. Your base layers are not touched, and running it again updates both layers.

## 6. Other character controllers

The fishing system talks to the character only through `FishingCharacterBridge`. `Integrations/README.md` explains how to connect another controller.

Ready-made integrations, such as **Unity Starter Assets** (Third Person and First Person), are in the [online Integrations guide](https://sunfish-studios.gitbook.io/main/arcade-fishing-system/integrations/integrations).

## 7. Troubleshooting

| Problem | Fix |
|---|---|
| Pink materials | The package is set for a different render pipeline than your project. Open *Tools > Sunfish Creations > Arcade Fishing > Render Pipeline* and install the matching one. |
| Held fish spins or jitters in the hand | Turn off **Fish Collides With Character** on the character's **Fish Catch Presenter**. |
| Nothing happens when pressing Use near water | The water collider must be on the **Water** layer and have a **Fishable Area**. |
| Detailed logs of the fishing flow | Add the scripting define `SUNFISH_FISHING_VERBOSE` in *Project Settings > Player > Scripting Define Symbols*. |

## 8. Changelog

**1.0.1**
- New: *Create Fish Prefab* (right-click a fish model in the Project window or Hierarchy) builds a ready-to-use fish prefab. Jaw and UpperLip bones are optional.
- New: **Fishing UI Character** component gives each fisher its own fishing UI (split screen, several fishers). Without it the UI follows the first fisher, as before.
- New: **Fish Collides With Character** option on Fish Catch Presenter, for characters whose colliders make the held fish spin or jitter.
- New: wind-up clip for the Fixed cast.
- Changed: the catch panel, strike bar, Fin Chase window, tutorial and input icons find their fishing session and character on their own. Their Session and Character Bridge fields were removed.
- Changed: "No water detected" is always logged, to help when casting away from the water.
- Fixed: `FishingRodIK.SetIKActive` is no longer ignored after a cast that missed the water.
- Deprecated: `FishingRodIK.IsActivationBlocked` (use `AreAnimatorRequestsBlocked`) and `FishingRodIK.SetActivationBlocked` (no longer needed). Both will be removed in 1.0.3.
- Updated the Built-in, HDRP and URP support packages to the current demo scenes.

**1.0.0**: first release.

---

Support: join the [Discord](https://discord.gg/zGhhm5u8TC) or use the contact on the Asset Store page.

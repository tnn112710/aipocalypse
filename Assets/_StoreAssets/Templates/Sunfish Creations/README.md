# 🎣 Arcade Fishing System

Thank you for purchasing the **Arcade Fishing System**!  
I’ve put a lot of effort into creating this package, and it means a lot that you’ve chosen to include it in your project. I hope you enjoy adding fishing to your game!

Arcade Fishing is a **complete, standalone fishing loop** for Unity: casting, bobber, bites, reeling mini-games, catch presentation and a tutorial.  
It ships with its own **third person character controller**, **mobile touch controls** and a **demo lake**, so **no other asset is required** to start fishing.

Already using another character controller? The fishing system talks to the character through a single bridge component, so it can be connected to the controller you already have. Ready-made integrations, such as **Unity Starter Assets**, are covered in the [online Integrations guide](https://sunfish-studios.gitbook.io/main/arcade-fishing-system/integrations/integrations).

---

## 🧰 Requirements

| | |
|---|---|
| **Unity** | 6000.0 or newer |
| **Render pipeline** | Universal Render Pipeline 17 (URP only) |
| **Packages** | Input System, Cinemachine 3, Shader Graph, uGUI |
| **Optional** | Unity Starter Assets (Third Person / First Person), for the [Starter Assets integration](https://sunfish-studios.gitbook.io/main/arcade-fishing-system/integrations/integrations) |

---

## 🧭 Installation Guide

1. **Import the package:**  
   Download and import the Arcade Fishing System from the Asset Store into a URP project.

2. **Enable the Input System:**  
   In *Project Settings > Player > Active Input Handling*, choose **Input System Package (New)** or **Both**.

3. **Play a demo scene:**  
   Open `Arcade Fishing System/Demos/Demo - Arcade Fishing Lake.unity` and press Play — no extra setup is required!
   - Walk up to the water and press **Use** (left mouse button) to start fishing.
   - Hold Use to charge, aim with the camera, and release to cast.
   - Press Use when a fish bites, then win the mini-game to land it.

   The other demos are `Demo - Arcade Fishing Basic` (a small pond, a minimal starting point) and `Demo - Arcade Fishing Mobile` (on-screen touch controls).

4. **Underwater effect (optional):**  
   Select your water object (the one with **Sunfish Water Surface**) and click **Add Underwater Effect** in its Inspector.

---

## 📚 Documentation

- 🌐 **Online documentation:** [sunfish-studios.gitbook.io/main/arcade-fishing-system](https://sunfish-studios.gitbook.io/main/arcade-fishing-system) — the full, always up-to-date guide.
- 🌐 **Integrations:** [Integrations guide](https://sunfish-studios.gitbook.io/main/arcade-fishing-system/integrations/integrations) — ready-made setups for other character controllers.

Also included in the package:

- 👉 **Quick Start:** `Documentation/Arcade Fishing - Quick Start.md` — global settings, adding fishing to your scene, using your own character, and troubleshooting.
- 👉 **Other controllers:** `Integrations/README.md` — how to connect a third-party character controller through `FishingCharacterBridge`.
- 👉 **Global Settings:** *Tools > Sunfish Creations > Arcade Fishing > Global Settings* — choose the fishing, cast, start and bite modes for the whole game.
- 👉 **Your own character:** *Tools > Sunfish Creations > Arcade Fishing > Create Player (Wizard)* — turns any Humanoid model into a fisher in one click.

---

## 💬 Support & Community

Join our community for support, tips, and updates:

- **Discord:** [Join Here](https://discord.gg/zGhhm5u8TC)

Prefer email? No problem!  
📧 **sunfishgamestudio@gmail.com**

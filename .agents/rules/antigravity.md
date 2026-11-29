---
trigger: always_on
---

# Antigravity only

`AGENTS.md` is the project guide. This file holds what only Antigravity needs.

- Shell is PowerShell: translate the Git Bash examples (see `docs/technicals/EDITOR_GOTCHAS.md` → Shell).
- The Unity plugin's `using-unity` skill indexes reference guides. Ignore these guides, which conflict with this project:
  - `initialize-ai-navigation`: NavMesh; enemies use A* (`aipocalypse-enemy-ai`).
  - `route-audio-to-mixer-groups`, `optimize-audio`: BroAudio and `unity-audio-import-optimization` own audio.
  - `create-ui`: only its uGUI parts apply; game UI is uGUI (`aipocalypse-ui`), never UI Toolkit.
  - `localize-unity-project`: text lives in the CSVs (`docs/technicals/LOCALIZATION.md`).
  - `craft-game-floors`: AudioMixer, static palette, PlayerPrefs, lighting that overrides COZY; polish goes through Feel, BroAudio and the polish levels.
  - 2D, XR, multiplayer, IAP / ads, web, CAD and telemetry guides don't apply to this game.
- Generic user skills (oss-unity, oss-gamedev) yield to the project skills in `.agents/skills/` and to `AGENTS.md`.

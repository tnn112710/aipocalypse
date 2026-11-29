# CLAUDE.md

Project guidance is shared with other agents and lives in the root `AGENTS.md`. Edit that file, not this one.

@../AGENTS.md
@../docs/technicals/EDITOR_GOTCHAS.md
@../docs/technicals/CODE_STYLE.md

## Claude Code only

- A SessionStart hook (`.claude/hooks/check-undeclared-packs.sh`) reports vendor pack folders missing from ASSETS.md / PLUGINS.md. When it reports some, raise them with the user first and follow its instructions.
- Skills are discovered through `.claude/skills`, a symlink to `.agents/skills/`. If skills don't load, check that the symlink survived checkout (`git config core.symlinks true`, Windows Developer Mode).
- Plugin skills that conflict with this project, ignore them: `unity:initialize-ai-navigation` (NavMesh; enemies use A*), `unity:audio-setup-mixers` and `unity:optimize-audio` (BroAudio and `unity-audio-import-optimization` own audio), `unity:ui-uitk` (game UI is uGUI), `unity:craft-game-floors` (AudioMixer, static palette, PlayerPrefs, lighting that overrides COZY; polish goes through Feel, BroAudio and the polish levels), `unity:localization` (text lives in the CSVs, see LOCALIZATION.md). Generic `oss-unity` skills yield to the project and user skills.
- Behavior Designer via the Atlas MCP: `build-opsive-behavior`, `diagnose-opsive-problem`, `review-opsive-code`. Opsive's own BD Pro skills in `Packages/com.opsive.behaviordesigner/Skills/` are reference only (not registered); their facts are merged into `unity-behavior-designer-pro`.

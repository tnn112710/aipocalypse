#!/bin/bash
# Copies user-scope skills from Claude Code to the other agents' user skill folders: Antigravity
# (~/.gemini/config/skills) and Codex (~/.agents/skills). Copies the library skills AGENTS.md names
# (~/.claude/skills) and the oss-skills plugins enabled in Claude Code (oss-unity-libs is off by default).
# Copies, not links: Antigravity ignores symlinks and junctions there, and Windows symlinks need
# Developer Mode. Re-run after editing one of these skills.
set -e
dests=("$HOME/.gemini/config/skills" "$HOME/.agents/skills")
sources=()
for s in game-design open-world-design grilling unity-6-new-apis unity-astar unity-audio-import-optimization \
         unity-behavior-designer-pro unity-cozy-weather unity-messagepipe unity-microverse \
         unity-optimization-pc unity-unitask unity-vcontainer; do
  sources+=("$HOME/.claude/skills/$s")
done
for d in "$HOME"/.claude/oss-skills/{oss-unity,oss-gamedev,oss-blender}/skills/*/; do
  [ -f "$d/SKILL.md" ] && sources+=("${d%/}")
done
for dest in "${dests[@]}"; do
  mkdir -p "$dest"
  for src in "${sources[@]}"; do
    rm -rf "${dest:?}/$(basename "$src")"
    cp -r "$src" "$dest/"
  done
  echo "synced ${#sources[@]} skills to $dest"
done

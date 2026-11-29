#!/bin/bash
# Copies the user-scope library skills AGENTS.md names into Antigravity's global skills folder.
# Copies, not links: Antigravity does not follow symlinks or junctions there. Re-run after editing one.
set -e
dest="$HOME/.gemini/config/skills"
mkdir -p "$dest"
for s in game-design open-world-design unity-6-new-apis unity-astar unity-audio-import-optimization \
         unity-behavior-designer-pro unity-cozy-weather unity-messagepipe unity-microverse \
         unity-optimization-pc unity-unitask unity-vcontainer; do
  rm -rf "${dest:?}/$s"
  cp -r "$HOME/.claude/skills/$s" "$dest/$s"
  echo "synced $s"
done

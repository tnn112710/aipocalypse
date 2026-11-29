#!/bin/bash
# Copies user-scope skills into Antigravity's global skills folder: the library skills AGENTS.md names
# (~/.claude/skills) and every skill of the oss-skills plugin (~/.claude/oss-skills/*/skills).
# Copies, not links: Antigravity does not follow symlinks or junctions there. Re-run after editing one.
set -e
dest="$HOME/.gemini/config/skills"
mkdir -p "$dest"
copy() { rm -rf "${dest:?}/$(basename "$1")"; cp -r "$1" "$dest/"; echo "synced $(basename "$1")"; }
for s in game-design open-world-design unity-6-new-apis unity-astar unity-audio-import-optimization \
         unity-behavior-designer-pro unity-cozy-weather unity-messagepipe unity-microverse \
         unity-optimization-pc unity-unitask unity-vcontainer; do
  copy "$HOME/.claude/skills/$s"
done
for d in "$HOME"/.claude/oss-skills/oss-*/skills/*/; do
  [ -f "$d/SKILL.md" ] && copy "${d%/}"
done

#!/usr/bin/env bash
# Builds do projeto pela linha de comando (Linux / macOS / Git Bash).
#
#   ./Tools/build.sh dev      windows
#   ./Tools/build.sh release  linux
#   ./Tools/build.sh release  webgl
#   ./Tools/build.sh pages
#   ./Tools/build.sh all      all        # Windows e Linux (dev/release)
#
# Config:   dev (com cheats) | release (mercado, sem cheats) | pages (WebGL em docs/) | all
# Platform: windows | linux | webgl | all
# Saida em Builds/{Dev|Release}-{Windows|Linux|WebGL} ou docs/. O Unity precisa estar FECHADO neste projeto.
# Defina UNITY_PATH se o executavel do Unity nao estiver no caminho padrao.
set -euo pipefail

CONFIG="${1:-all}"
PLATFORM="${2:-all}"
PROJECT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

case "$CONFIG" in dev|release|pages|all) ;; *) echo "Config invalida: $CONFIG (dev|release|pages|all)"; exit 2;; esac
case "$PLATFORM" in windows|linux|webgl|all) ;; *) echo "Plataforma invalida: $PLATFORM (windows|linux|webgl|all)"; exit 2;; esac

if [[ -z "${UNITY_PATH:-}" ]]; then
  VERSION="$(grep -oP 'm_EditorVersion:\s*\K\S+' "$PROJECT/ProjectSettings/ProjectVersion.txt")"
  for candidate in \
    "$HOME/Unity/Hub/Editor/$VERSION/Editor/Unity" \
    "/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity" \
    "/c/Program Files/Unity/Hub/Editor/$VERSION/Editor/Unity.exe"; do
    if [[ -x "$candidate" ]]; then UNITY_PATH="$candidate"; break; fi
  done
fi
if [[ -z "${UNITY_PATH:-}" || ! -x "$UNITY_PATH" ]]; then
  echo "Unity nao encontrado. Defina UNITY_PATH com o caminho do executavel." >&2
  exit 1
fi

cap() {
  case "$1" in
    webgl) echo "WebGL" ;;
    *) echo "$(tr '[:lower:]' '[:upper:]' <<< "${1:0:1}")${1:1}" ;;
  esac
}
if [[ "$CONFIG" == "pages" ]]; then
  METHOD="BuildGitHubPages"
elif [[ "$CONFIG" == "all" && "$PLATFORM" == "all" ]]; then
  METHOD="BuildAll"
else
  PREFIX=$([[ "$CONFIG" == "dev" ]] && echo BuildDev || ([[ "$CONFIG" == "release" ]] && echo BuildRelease || echo Build))
  METHOD="$PREFIX$(cap "$PLATFORM")"
fi

LOG="$PROJECT/Logs/build-$CONFIG-$PLATFORM.log"
mkdir -p "$PROJECT/Logs"
echo "Unity: $UNITY_PATH"
echo "Metodo: BuildMenu.$METHOD   (log: $LOG)"

"$UNITY_PATH" -batchmode -nographics -quit -projectPath "$PROJECT" \
  -executeMethod "ProceduralHappy.EditorTools.BuildMenu.$METHOD" -logFile "$LOG" \
  || { echo "Build falhou. Veja $LOG" >&2; exit 1; }

echo "Build concluida. Saida em $PROJECT/Builds"

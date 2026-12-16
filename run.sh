#!/usr/bin/env bash
#
# Ultimate Football project helper.
#
# Usage:
#   ./run.sh              Semantic compilation + headless gameplay check (default)
#   ./run.sh check        Same as the default command
#   ./run.sh gameplay     Headless 11v11 / AI / substitution check only
#   ./run.sh unity-check  Open the project in Unity batch mode and compile it
#   ./run.sh test         check + Unity EditMode tests (when Unity is installed)
#   ./run.sh build-apk    Build Builds/Android/UltimateFootball.apk
#   ./run.sh open         Open the project in the Unity Editor
#   ./run.sh clean        Remove Unity and .NET build artefacts
#   ./run.sh all          check + unity-check + test + build-apk
#
# Set UNITY_EDITOR (or UNITY_EDITOR_PATH) to the Unity executable to override
# the automatic discovery. The .NET SDK is discovered from PATH or ~/.dotnet.

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT"

BLUE='\033[1;34m'
GREEN='\033[1;32m'
YELLOW='\033[1;33m'
RED='\033[1;31m'
NC='\033[0m'

log()  { printf '%b\n' "${BLUE}[run]${NC} $*"; }
ok()   { printf '%b\n' "${GREEN}[ok]${NC} $*"; }
warn() { printf '%b\n' "${YELLOW}[warn]${NC} $*"; }
fail() { printf '%b\n' "${RED}[error]${NC} $*" >&2; }

find_dotnet() {
    if command -v dotnet >/dev/null 2>&1; then
        command -v dotnet
        return 0
    fi

    if [ -x "$HOME/dotnet/dotnet" ]; then
        echo "$HOME/dotnet/dotnet"
        return 0
    fi

    return 1
}

find_unity_editor() {
    if [ -n "${UNITY_EDITOR:-}" ] && [ -x "$UNITY_EDITOR" ]; then
        echo "$UNITY_EDITOR"
        return 0
    fi

    if [ -n "${UNITY_EDITOR_PATH:-}" ] && [ -x "$UNITY_EDITOR_PATH" ]; then
        echo "$UNITY_EDITOR_PATH"
        return 0
    fi

    local candidate
    for candidate in \
        "/opt/unity/editor/Unity" \
        "/opt/unity/Editor/Unity" \
        "/usr/share/unity/editor/Unity" \
        "/Applications/Unity/Hub/Editor/"*/Unity.app/Contents/MacOS/Unity \
        "$HOME/Unity/Hub/Editor/"*/Editor/Unity \
        "/c/Program Files/Unity/Hub/Editor/"*/Editor/Unity.exe \
        "/c/Program Files/Unity/Editor/Unity.exe"; do
        if [ -x "$candidate" ]; then
            echo "$candidate"
            return 0
        fi
    done

    if command -v Unity >/dev/null 2>&1; then
        command -v Unity
        return 0
    fi

    if command -v unity >/dev/null 2>&1; then
        command -v unity
        return 0
    fi

    return 1
}

run_semantic_check() {
    local dotnet
    dotnet="$(find_dotnet)" || { fail ".NET SDK not found. Install .NET 8 SDK or set PATH to ~/.dotnet."; return 1; }

    log "Running Unity semantic compilation check..."
    "$dotnet" build "$ROOT/Tools/UnityCompilationCheck/UnityCompilationCheck.csproj" -t:Rebuild -v:minimal
    ok "Semantic compilation check passed."
}

run_gameplay_check() {
    local dotnet
    dotnet="$(find_dotnet)" || { fail ".NET SDK not found. Install .NET 8 SDK or set PATH to ~/.dotnet."; return 1; }

    log "Running headless 11v11 gameplay check (squads, AI, substitutions, data)..."
    "$dotnet" run --project "$ROOT/Tools/GameplayCheck/GameplayCheck.csproj" -c Release
    ok "Headless gameplay check passed."
}

run_unity_check() {
    local unity
    unity="$(find_unity_editor)" || { warn "Unity Editor not found. Skipping Unity batch compile."; return 0; }

    mkdir -p "$ROOT/Logs"
    log "Opening the project in Unity batch mode to compile scripts..."
    "$unity" -batchmode -nographics -projectPath "$ROOT" -quit -logFile "$ROOT/Logs/UnityCompile.log"
    ok "Unity batch compile finished."
}

run_unity_tests() {
    local unity
    unity="$(find_unity_editor)" || { warn "Unity Editor not found. Skipping Unity EditMode tests."; return 0; }

    mkdir -p "$ROOT/Logs"
    log "Running Unity EditMode tests..."
    "$unity" -batchmode -nographics -projectPath "$ROOT" \
        -runTests -testPlatform EditMode \
        -testResults "$ROOT/Logs/EditModeResults.xml" \
        -logFile "$ROOT/Logs/EditModeTests.log"
    ok "Unity EditMode tests finished."
}

build_apk() {
    local unity
    unity="$(find_unity_editor)" || { fail "Unity Editor not found. Install Unity 6000.0.61f1 with Android Build Support, or set UNITY_EDITOR."; return 1; }

    mkdir -p "$ROOT/Logs" "$ROOT/Builds/Android"
    log "Building Android APK (IL2CPP, ARM64)..."
    "$unity" -batchmode -nographics -projectPath "$ROOT" \
        -executeMethod UF.Editor.BuildCommands.BuildAndroid \
        -quit -logFile "$ROOT/Logs/AndroidBuild.log"

    if [ ! -f "$ROOT/Builds/Android/UltimateFootball.apk" ]; then
        fail "Unity finished but Builds/Android/UltimateFootball.apk was not created. Check Logs/AndroidBuild.log."
        return 1
    fi

    ok "Android APK: $ROOT/Builds/Android/UltimateFootball.apk"
}

open_project() {
    local unity
    unity="$(find_unity_editor)" || { fail "Unity Editor not found. Install Unity 6000.0.61f1 or set UNITY_EDITOR."; return 1; }

    log "Opening project in Unity Editor..."
    "$unity" -projectPath "$ROOT" >/dev/null 2>&1 &
    ok "Unity is starting. If it does not appear, open Unity Hub and add $ROOT."
}

clean_project() {
    log "Removing Unity and .NET build artefacts..."
    rm -rf "$ROOT/Library" "$ROOT/Temp" "$ROOT/Logs" "$ROOT/obj" "$ROOT/bin" "$ROOT/Builds"
    find "$ROOT/Tools" -type d \( -name bin -o -name obj -o -name out \) -prune -exec rm -rf {} + 2>/dev/null || true
    ok "Clean complete. Source files and meta files were kept."
}

show_help() {
    sed -n '2,17p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'
}

command="${1:-check}"

case "$command" in
    check)
        run_semantic_check
        run_gameplay_check
        ok "Project check passed."
        ;;
    gameplay)
        run_gameplay_check
        ;;
    unity-check)
        run_unity_check
        ;;
    test)
        run_semantic_check
        run_gameplay_check
        run_unity_tests
        ;;
    build-apk)
        build_apk
        ;;
    open)
        open_project
        ;;
    clean)
        clean_project
        ;;
    all)
        run_semantic_check
        run_gameplay_check
        run_unity_check
        run_unity_tests
        build_apk
        ;;
    help|-h|--help)
        show_help
        ;;
    *)
        fail "Unknown command: $command"
        show_help
        exit 2
        ;;
esac

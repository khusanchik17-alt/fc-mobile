#!/usr/bin/env bash
#
# Verifies the Android build configuration without needing Unity installed.
# It checks the project version, ARMv7/IL2CPP settings, the bootstrap scene and the
# GitHub Actions workflow that produces the APK.

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

fail() { printf '[build-config] FAIL: %s\n' "$*" >&2; exit 1; }
ok() { printf '[build-config] OK: %s\n' "$*"; }

require_file() { [ -f "$1" ] || fail "missing file $1"; }
require_contains() {
    local file="$1"; shift
    local pattern="$1"; shift
    grep -Fq "$pattern" "$file" || fail "$file does not contain '$pattern'"
}

require_not_contains() {
    local file="$1"; shift
    local pattern="$1"; shift
    if grep -Fq "$pattern" "$file"; then
        fail "$file must not contain '$pattern'"
    fi
}

require_file "ProjectSettings/ProjectVersion.txt"
require_file "ProjectSettings/ProjectSettings.asset"
require_file "ProjectSettings/EditorBuildSettings.asset"
require_file "Assets/_Project/Scenes/Main.unity"
require_file "Assets/_Project/Editor/BuildCommands.cs"
require_file "Assets/Plugins/Android/AndroidManifest.xml"
require_file ".github/workflows/android-apk.yml"
require_file "Assets/_Project/Editor/RuntimeMaterialBaker.cs"
require_file "Assets/_Project/Scripts/Presentation/UiFont.cs"
require_file "Assets/_Project/Resources/Fonts/DejaVuSans.ttf"
require_file "run.sh"

require_contains "ProjectSettings/ProjectVersion.txt" "m_EditorVersion: 6000.0.61f1"
require_contains "ProjectSettings/ProjectSettings.asset" "AndroidTargetArchitectures: 1"
require_contains "ProjectSettings/ProjectSettings.asset" "AndroidMinSdkVersion: 26"
require_contains "ProjectSettings/ProjectSettings.asset" "Android: 1"
require_contains "ProjectSettings/ProjectSettings.asset" "il2CppCompilerConfiguration: 1"
require_contains "ProjectSettings/EditorBuildSettings.asset" "Assets/_Project/Scenes/Main.unity"
require_contains "Assets/_Project/Editor/BuildCommands.cs" "AndroidArchitecture.ARMv7"
require_contains "Assets/_Project/Editor/BuildCommands.cs" "ScriptingImplementation.IL2CPP"
require_contains "Assets/_Project/Editor/BuildCommands.cs" "BuildTarget.Android"
require_contains "Assets/_Project/Editor/BuildCommands.cs" "GraphicsDeviceType.OpenGLES3"
require_contains "Assets/_Project/Editor/BuildCommands.cs" "SetMobileMTRendering(NamedBuildTarget.Android, false)"
require_not_contains "Assets/_Project/Editor/BuildCommands.cs" "GraphicsDeviceType.Vulkan"
require_contains "ProjectSettings/ProjectSettings.asset" "m_MobileMTRendering: 0"
require_contains "Assets/_Project/Editor/ProjectSetup.cs" "RuntimeMaterialBaker.Bake()"
require_contains "Assets/_Project/Editor/RuntimeMaterialBaker.cs" "Universal Render Pipeline/Lit"
require_contains "Assets/_Project/Editor/RuntimeMaterialBaker.cs" "Universal Render Pipeline/Unlit"
require_contains "Assets/_Project/Scripts/Presentation/FrontEndHud.cs" "UiFont.Resolve()"
require_contains "Assets/_Project/Scripts/Presentation/MatchHud.cs" "UiFont.Resolve()"
require_contains "Assets/Plugins/Android/AndroidManifest.xml" "com.unity3d.player.UnityPlayerActivity"
require_contains "Assets/Plugins/Android/AndroidManifest.xml" "android.intent.category.LAUNCHER"
require_contains ".github/workflows/android-apk.yml" "game-ci/unity-builder@v6.0.1"
require_contains ".github/workflows/android-apk.yml" "cliVersion: v0.1.82"
require_contains ".github/workflows/android-apk.yml" "targetPlatform: Android"
require_contains ".github/workflows/android-apk.yml" "unityVersion: 6000.0.61f1"
require_contains ".github/workflows/android-apk.yml" "buildMethod: UF.Editor.BuildCommands.BuildAndroid"
require_contains ".github/workflows/android-apk.yml" "UNITY_EMAIL"
require_contains ".github/workflows/android-apk.yml" "UNITY_PASSWORD"
require_contains ".github/workflows/android-apk.yml" "unzip -t"
require_contains ".github/workflows/android-apk.yml" "lib/armeabi-v7a/libil2cpp.so"
require_contains ".github/workflows/android-apk.yml" "actions/upload-artifact@v4"
require_contains "run.sh" "build-apk"

if grep -Fq "activeInputHandler: 1" "ProjectSettings/ProjectSettings.asset"; then
    fail "activeInputHandler=1 (Input System only) disables the legacy UnityEngine.Input APIs used by MatchInput and VirtualJoystick; use 0 (legacy) or 2 (both)"
fi

ok "Unity 6000.0.61f1 project version"
ok "Android ARMv7 (32-bit) + IL2CPP + minSdk 26"
ok "Bootstrap scene is in the build settings"
ok "Android launcher activity is declared"
ok "URP shaders are kept in the build through baked Resources materials"
ok "A bundled UI font replaces the editor-only builtin font"
ok "Android uses OpenGLES3 only and multithreaded rendering is off"
ok "GitHub Actions Android APK workflow is wired"
ok "Legacy Input Manager is enabled for MatchInput and VirtualJoystick"
printf 'ANDROID BUILD CONFIG CHECK PASSED\n'

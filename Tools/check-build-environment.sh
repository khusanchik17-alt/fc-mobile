#!/usr/bin/env bash
#
# Checks the local Unity + Android build environment. This is intentionally separate from
# check-android-build.sh: that script validates project configuration and can pass without Unity;
# this script reports the exact tools required to produce an APK on this machine.

set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

missing=0

ok() { printf '[build-env] OK: %s\n' "$*"; }
warn() { printf '[build-env] WARN: %s\n' "$*"; }
fail() { printf '[build-env] MISSING: %s\n' "$*" >&2; missing=$((missing + 1)); }

find_unity() {
    if [ -n "${UNITY_EDITOR:-}" ] && [ -x "${UNITY_EDITOR}" ]; then
        printf '%s\n' "$UNITY_EDITOR"
        return 0
    fi

    if [ -n "${UNITY_EDITOR_PATH:-}" ] && [ -x "${UNITY_EDITOR_PATH}" ]; then
        printf '%s\n' "$UNITY_EDITOR_PATH"
        return 0
    fi

    local candidate
    for candidate in \
        "/opt/unity/editor/Unity" \
        "/opt/unity/Editor/Unity" \
        "/usr/share/unity/editor/Unity" \
        "/Applications/Unity/Hub/Editor/"*/Unity.app/Contents/MacOS/Unity \
        "$HOME/Unity/Hub/Editor/"*/Editor/Unity \
        "/c/Program Files/Unity/Hub/Editor/"*/Editor/Unity.exe; do
        if [ -x "$candidate" ]; then
            printf '%s\n' "$candidate"
            return 0
        fi
    done

    if command -v Unity >/dev/null 2>&1; then
        command -v Unity
        return 0
    fi

    return 1
}

UNITY="$(find_unity)" || true
if [ -n "$UNITY" ]; then
    ok "Unity Editor: $UNITY"
else
    fail "Unity Editor not found. Install Unity 6000.0.61f1 or set UNITY_EDITOR."
fi

if [ -f ProjectSettings/ProjectVersion.txt ]; then
    expected="$(grep -F 'm_EditorVersion:' ProjectSettings/ProjectVersion.txt | head -1 | sed 's/.*: //')"
    ok "Project Unity version: $expected"
    if [ "$expected" != "6000.0.61f1" ]; then
        fail "Project expects 6000.0.61f1, found $expected."
    fi
else
    fail "ProjectSettings/ProjectVersion.txt not found."
fi

if command -v java >/dev/null 2>&1; then
    ok "Java runtime: $(command -v java)"
    java -version 2>&1 | head -2 | sed 's/^/[build-env]      /'
else
    fail "Java runtime not found. Unity Android Build Support includes OpenJDK, or install JDK 17."
fi

if command -v javac >/dev/null 2>&1; then
    ok "Java compiler: $(command -v javac) ($(javac -version 2>&1))"
else
    fail "JDK compiler javac not found. A JRE alone cannot build Android packages."
fi

if [ -n "${JAVA_HOME:-}" ]; then
    ok "JAVA_HOME: $JAVA_HOME"
else
    warn "JAVA_HOME is not set. Unity may still use its bundled OpenJDK."
fi

ANDROID_SDK=""
for candidate in "${ANDROID_HOME:-}" "${ANDROID_SDK_ROOT:-}" "$HOME/Android/Sdk" "/opt/android-sdk" "/usr/lib/android-sdk"; do
    if [ -n "$candidate" ] && [ -d "$candidate" ]; then
        ANDROID_SDK="$candidate"
        break
    fi
done

if [ -n "$ANDROID_SDK" ]; then
    ok "Android SDK: $ANDROID_SDK"
    [ -x "$ANDROID_SDK/platform-tools/adb" ] && ok "Android adb: $ANDROID_SDK/platform-tools/adb" || fail "Android platform-tools/adb not found in $ANDROID_SDK."
    [ -d "$ANDROID_SDK/platforms" ] && ok "Android platforms directory found" || fail "Android platforms directory not found in $ANDROID_SDK."

    latest_platform="$(find "$ANDROID_SDK/platforms" -maxdepth 1 -mindepth 1 -type d -name 'android-*' 2>/dev/null | sort -V | tail -1)"
    if [ -n "$latest_platform" ]; then
        ok "Latest Android platform: $latest_platform"
    else
        fail "No Android platform (android-26 or newer) installed in $ANDROID_SDK."
    fi

    latest_build_tools="$(find "$ANDROID_SDK/build-tools" -maxdepth 1 -mindepth 1 -type d 2>/dev/null | sort -V | tail -1)"
    if [ -n "$latest_build_tools" ]; then
        ok "Android build-tools: $latest_build_tools"
    else
        fail "Android build-tools not installed in $ANDROID_SDK."
    fi

    if [ -n "${ANDROID_NDK_HOME:-}" ] && [ -d "${ANDROID_NDK_HOME}" ]; then
        ok "Android NDK: $ANDROID_NDK_HOME"
    elif [ -n "${ANDROID_NDK_ROOT:-}" ] && [ -d "${ANDROID_NDK_ROOT}" ]; then
        ok "Android NDK: $ANDROID_NDK_ROOT"
    elif [ -d "$ANDROID_SDK/ndk" ]; then
        latest_ndk="$(find "$ANDROID_SDK/ndk" -maxdepth 1 -mindepth 1 -type d 2>/dev/null | sort -V | tail -1)"
        if [ -n "$latest_ndk" ]; then
            ok "Android NDK: $latest_ndk"
        else
            fail "Android NDK directory exists but no NDK version is installed."
        fi
    else
        fail "Android NDK not found. Set ANDROID_NDK_HOME or install it through Android Studio/SDK Manager."
    fi
else
    fail "Android SDK not found. Set ANDROID_HOME or ANDROID_SDK_ROOT."
    fail "Android platform-tools, build-tools and NDK cannot be checked without the SDK."
fi

if [ -n "$UNITY" ]; then
    unity_dir="$(cd "$(dirname "$UNITY")" && pwd)"
    android_player=""
    for candidate in \
        "$unity_dir/Data/PlaybackEngines/AndroidPlayer" \
        "$unity_dir/PlaybackEngines/AndroidPlayer" \
        "$unity_dir/../PlaybackEngines/AndroidPlayer" \
        "$unity_dir/Editor/Data/PlaybackEngines/AndroidPlayer"; do
        if [ -d "$candidate" ]; then
            android_player="$candidate"
            break
        fi
    done

    if [ -n "$android_player" ]; then
        ok "Unity Android Build Support: $android_player"
        [ -x "$android_player/SDK/sdkmanager" ] || warn "Unity Android SDK sdkmanager not found at the expected path."
        [ -d "$android_player/NDK" ] && ok "Unity Android NDK directory found" || warn "Unity Android NDK directory not found."
        [ -d "$android_player/OpenJDK" ] && ok "Unity OpenJDK directory found" || warn "Unity OpenJDK directory not found."
    else
        fail "Unity Android Build Support module not found next to the Unity Editor."
    fi
else
    fail "Unity Android Build Support cannot be checked because Unity Editor is not installed."
fi

if [ "$missing" -gt 0 ]; then
    printf '\nBUILD ENVIRONMENT CHECK FAILED: %d required component(s) missing.\n' "$missing" >&2
    exit 1
fi

printf '\nBUILD ENVIRONMENT CHECK PASSED\n'

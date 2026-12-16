# Unity Project Tooling

This folder contains the .NET SDK-based checks used to keep the Unity project healthy without
opening the Unity Editor.

## Contents

- `UnityApiStubs/` — a compile-time-only stub assembly that models the subset of `UnityEngine`,
  `UnityEngine.UI`, `UnityEngine.Rendering`, `UnityEngine.Rendering.Universal` and `UnityEditor`
  APIs used by the game scripts.
- `UnityCompilationCheck/` — references those stubs and compiles every `Assets/**/*.cs` file
  (excluding the NUnit EditMode tests) as one assembly with `UNITY_EDITOR` defined.
- `GameplayCheck/` — a headless console smoke test that compiles the gameplay assemblies with the
  stubs and exercises squad selection, formations, career/tournament data, the 11v11 match engine,
  AI passes/shots, crosses, substitutions, runtime HUD/front-end construction and the procedural
  3D stadium build.

## Run

From the repository root:

```bash
./run.sh check
```

Or directly:

```bash
Tools/run-unity-compilation-check.sh
dotnet run --project Tools/GameplayCheck/GameplayCheck.csproj -c Release
```

## What the checks catch

- Missing `using` directives, namespace conflicts (for example `System.Random` versus
  `UnityEngine.Random`), missing types/members, wrong argument counts and type mismatches.
- Formation slots that do not add up to 11 players.
- Clubs that cannot field a valid 11-man lineup or a seven-man bench.
- Career/tournament fixtures with missing clubs or an incorrect number of rounds.
- Match-engine runtime errors, missing passes/shots, failed substitutions and invalid player state.
- Runtime errors while building the match HUD, radar, statistics panel, front-end screens or the
  procedural stadium.

## Important limitation

These checks are **not** a real Unity build and do not prove that the project renders correctly or
runs on Android. The stubs are intentionally minimal and compile-time only; ball motion in the
gameplay check is integrated manually because the stubs have no physics engine. A real verification
still requires Unity Editor with the project's Unity version and, for an APK, Unity Android Build
Support plus an actual Android build and device/emulator test.

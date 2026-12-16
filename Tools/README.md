# Unity Semantic Compilation Check

This folder contains a .NET SDK-based semantic compilation check for the Unity project.

## What it does

- `UnityApiStubs/` is a small compile-time-only stub assembly that models the subset of
  `UnityEngine`, `UnityEngine.UI`, `UnityEngine.Rendering`, `UnityEngine.Rendering.Universal`
  and `UnityEditor` APIs used by the game scripts.
- `UnityCompilationCheck/` references those stubs and compiles every `Assets/**/*.cs` file
  (36 files) as one assembly with `UNITY_EDITOR` defined.
- The check catches missing `using` directives, namespace conflicts (for example `System.Random`
  versus `UnityEngine.Random`), missing types/members, wrong argument counts and type mismatches.

## Run

```bash
Tools/run-unity-compilation-check.sh
```

or directly:

```bash
dotnet build Tools/UnityCompilationCheck/UnityCompilationCheck.csproj -t:Rebuild
```

## Important limitation

This is **not** a real Unity build and does not prove that the project builds in Unity or runs on
Android. The stubs are intentionally minimal and compile-time only; they have no runtime behaviour.
A real verification still requires Unity Editor with the project's Unity version and, for an APK,
Unity Android Build Support plus an actual Android build and device/emulator test.

# Unity Project Tooling

This folder contains the .NET SDK-based checks used to keep the Unity project healthy without
opening the Unity Editor.

## Contents

- `UnityApiStubs/` — a compile-time-only stub assembly that models the subset of `UnityEngine`,
  `UnityEngine.UI`, `UnityEngine.Rendering`, `UnityEngine.Rendering.Universal` and `UnityEditor`
  APIs used by the game scripts.
- `UnityCompilationCheck/` — references those stubs and compiles every `Assets/**/*.cs` file
  (excluding the NUnit EditMode tests) as one assembly with `UNITY_EDITOR` defined.
- `TestApiStubs/` — compile-time NUnit and TestRunner attributes/assertions used to compile the EditMode and PlayMode test sources without Unity.
- `TestCompilationCheck/` — compiles every `Assets/**/*.cs` file, including `Assets/Tests`, against the UnityEngine and NUnit stubs.
- `GameplayCheck/` — a headless console smoke test that compiles the gameplay assemblies with the
  stubs and exercises squad selection, formations, career/tournament data, the 11v11 match engine,
  11v11 AI passes/shots, crosses and substitutions, plus offline 1v1 roster/AI/difficulty/controls,
  goal-side pressing, moving-carrier interception, animation actions, goalkeeper distribution,
  adaptive 1v1 player/ball camera focus and automatic FOV,
  runtime HUD/front-end construction, full-time result labels/team statistics, notch safe-area
  anchors, touch-control wiring,
  stamina/possession indicators, missing/null UI references, ball physics, 22 player rigs, independent
  movement of all 22 players, goal detection and kick-off restart, live MatchInput commands,
  multitouch joystick tracking, goal/replay camera behaviour, Low/Medium/High graphics tiers, the
  procedural 3D stadium build, procedural audio, network serialization, matchmaking, reconnect,
  snapshot interpolation and authoritative server/client movement.
- `HeadlessEditModeRunner/` — executes every `[Test]` method in `Assets/Tests/EditMode` against the
  same compile-time stubs. It is a source-level test runner, not a replacement for the Unity Test Runner.
- `check-android-build.sh` — validates the Unity version, Android ARMv7/IL2CPP/minSdk settings,
  the bootstrap scene and the GitHub Actions APK workflow without needing Unity installed.
- `check-build-environment.sh` — reports the local Unity Editor, JDK (`javac`), Android SDK,
  platform-tools, build-tools, NDK and Unity Android Build Support status so an APK build is not
  attempted with a half-installed toolchain.
- `../Server/UltimateFootballServer/` — standalone .NET 8 TCP lobby/relay host built from the same
  network protocol sources; run it with `./run.sh server`.

## Run

From the repository root:

```bash
./run.sh check        # semantic + gameplay + test compilation + headless EditMode tests
./run.sh build-check
./run.sh android-env  # local Unity/Android build prerequisites
./run.sh server       # real TCP lobby/relay server on port 7777
```

Or directly:

```bash
Tools/run-unity-compilation-check.sh
dotnet run --project Tools/GameplayCheck/GameplayCheck.csproj -c Release
dotnet run --project Tools/HeadlessEditModeRunner/HeadlessEditModeRunner.csproj -c Release
```

## What the checks catch

- Missing `using` directives, namespace conflicts (for example `System.Random` versus
  `UnityEngine.Random`), missing types/members, wrong argument counts and type mismatches.
- Formation slots that do not add up to 11 players.
- Clubs that cannot field a valid 11-man lineup or a seven-man bench.
- Career/tournament fixtures with missing clubs or an incorrect number of rounds.
- Match-engine runtime errors, missing passes/shots, failed substitutions and invalid player state.
- A 1v1 match that creates the wrong roster, lets the goalkeeper take kick-off, ignores difficulty,
  cannot shoot/pass/tackle, requires a network connection, loses its score on rematch or hides the
  required mobile controls.
- Runtime errors while building the match HUD, radar, statistics panel, touch controls, stamina and
  possession indicators, front-end screens or the procedural stadium.
- Incorrect VICTORY/DEFEAT/DRAW labels, full-time statistics that disagree with team state, a missing
  1v1 difficulty label, or HUD anchors that ignore or fail to restore from screen safe-area insets.
- Missing/null UI references, text without a font, buttons without click listeners and settings rows
  that are wired to the wrong option.
- Missing pitch/ground colliders, a ball that resets below the pitch, or a stadium without the
  expected goals, nets, stands, floodlights or crowd renderer.
- A player without a solid body capsule collider and kinematic body, or a deflection that does not
  update the last touch player/team attribution.
- Players that never move, positions that leave the stadium, or a goal that does not update the
  score/phase and restart with a kick-off.
- A joystick that steals a second finger, a mock joystick provider that cannot drive the live match,
  a goal camera that never zooms, or a replay camera that never returns control.
- Missing Android ARMv7/IL2CPP settings, a bootstrap scene missing from the build settings, or a
  GitHub Actions workflow without the APK artifact upload.
- Silent or out-of-range procedural audio clips, missing music/SFX separation, missing stadium audio
  tags, or a goal that triggers more than one crowd cheer.
- Malformed network packets, rooms that exceed capacity, reconnect attempts that never stop, snapshot
  interpolation that does not blend, fake online connections, stale client input, or a server that
  cannot assign two players to the same team for 2v2.

## Important limitation

These checks are **not** a real Unity build and do not prove that the project renders correctly,
sounds correct on a device, or runs on Android. `TestCompilationCheck` only compiles the NUnit
sources. `HeadlessEditModeRunner` executes their logic against the compile-time stubs, which is
useful for construction and pure logic but does not exercise real uGUI layout, physics, audio
hardware, renderers or coroutines. Running the full EditMode/PlayMode suites still needs the Unity
Test Runner. The stubs are intentionally minimal and compile-time only; ball motion in the gameplay
check is integrated manually because the stubs have no physics engine. A real verification still
requires Unity Editor with the project's Unity version and, for an APK, Unity Android Build Support
plus an actual Android build and device/emulator test.

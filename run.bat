@echo off
setlocal EnableExtensions
cd /d "%~dp0"

rem Ultimate Football project helper for Windows.
rem Usage: run.bat [check^|gameplay^|unity-check^|test^|build-check^|android-env^|server^|build-apk^|open^|clean^|all^|help]

set "COMMAND=%~1"
if "%COMMAND%"=="" set "COMMAND=check"

set "DOTNET="
where dotnet >nul 2>nul
if not errorlevel 1 set "DOTNET=dotnet"
if not defined DOTNET if exist "%USERPROFILE%\.dotnet\dotnet.exe" set "DOTNET=%USERPROFILE%\.dotnet\dotnet.exe"

set "UNITY="
if defined UNITY_EDITOR if exist "%UNITY_EDITOR%" set "UNITY=%UNITY_EDITOR%"
if not defined UNITY if defined UNITY_EDITOR_PATH if exist "%UNITY_EDITOR_PATH%" set "UNITY=%UNITY_EDITOR_PATH%"
if not defined UNITY if exist "%ProgramFiles%\Unity\Hub\Editor\6000.0.61f1\Editor\Unity.exe" set "UNITY=%ProgramFiles%\Unity\Hub\Editor\6000.0.61f1\Editor\Unity.exe"
if not defined UNITY if exist "%ProgramFiles%\Unity\Editor\Unity.exe" set "UNITY=%ProgramFiles%\Unity\Editor\Unity.exe"
if not defined UNITY for /d %%D in ("%ProgramFiles%\Unity\Hub\Editor\*") do if exist "%%D\Editor\Unity.exe" set "UNITY=%%D\Editor\Unity.exe"

if /i "%COMMAND%"=="help" goto :help
if /i "%COMMAND%"=="-h" goto :help
if /i "%COMMAND%"=="--help" goto :help

if /i "%COMMAND%"=="check" goto :check
if /i "%COMMAND%"=="gameplay" goto :gameplay
if /i "%COMMAND%"=="unity-check" goto :unitycheck
if /i "%COMMAND%"=="test" goto :test
if /i "%COMMAND%"=="build-check" goto :buildcheck
if /i "%COMMAND%"=="android-env" goto :androidenv
if /i "%COMMAND%"=="server" goto :server
if /i "%COMMAND%"=="build-apk" goto :buildapk
if /i "%COMMAND%"=="open" goto :open
if /i "%COMMAND%"=="clean" goto :clean
if /i "%COMMAND%"=="all" goto :all

echo [error] Unknown command: %COMMAND%
call :help
exit /b 2

:check
call :semantic
if errorlevel 1 exit /b 1
call :gameplay
if errorlevel 1 exit /b 1
call :testcompile
if errorlevel 1 exit /b 1
call :headlesstests
if errorlevel 1 exit /b 1
echo [ok] Project check passed.
exit /b 0

:semantic
if not defined DOTNET (
    echo [error] .NET SDK not found. Install .NET 8 SDK.
    exit /b 1
)
echo [run] Running Unity semantic compilation check...
"%DOTNET%" build "%CD%\Tools\UnityCompilationCheck\UnityCompilationCheck.csproj" -t:Rebuild -v:minimal
if errorlevel 1 exit /b 1
echo [ok] Semantic compilation check passed.
exit /b 0

:testcompile
if not defined DOTNET (
    echo [error] .NET SDK not found. Install .NET 8 SDK.
    exit /b 1
)
echo [run] Compiling EditMode and PlayMode test sources headlessly...
"%DOTNET%" build "%CD%\Tools\TestCompilationCheck\TestCompilationCheck.csproj" -t:Rebuild -v:minimal
if errorlevel 1 exit /b 1
echo [ok] Test compilation check passed.
exit /b 0

:headlesstests
if not defined DOTNET (
    echo [error] .NET SDK not found. Install .NET 8 SDK.
    exit /b 1
)
echo [run] Executing EditMode tests against the headless Unity API stubs...
"%DOTNET%" run --project "%CD%\Tools\HeadlessEditModeRunner\HeadlessEditModeRunner.csproj" -c Release
if errorlevel 1 exit /b 1
echo [ok] Headless EditMode test execution passed.
exit /b 0

:gameplay
if not defined DOTNET (
    echo [error] .NET SDK not found. Install .NET 8 SDK.
    exit /b 1
)
echo [run] Running headless 11v11 gameplay check...
"%DOTNET%" run --project "%CD%\Tools\GameplayCheck\GameplayCheck.csproj" -c Release
if errorlevel 1 exit /b 1
echo [ok] Headless gameplay check passed.
exit /b 0

:unitycheck
if not defined UNITY (
    echo [warn] Unity Editor not found. Skipping Unity batch compile.
    exit /b 0
)
if not exist "%CD%\Logs" mkdir "%CD%\Logs"
echo [run] Opening project in Unity batch mode...
"%UNITY%" -batchmode -nographics -projectPath "%CD%" -quit -logFile "%CD%\Logs\UnityCompile.log"
if errorlevel 1 exit /b 1
echo [ok] Unity batch compile finished.
exit /b 0

:test
call :semantic
if errorlevel 1 exit /b 1
call :gameplay
if errorlevel 1 exit /b 1
call :testcompile
if errorlevel 1 exit /b 1
call :headlesstests
if errorlevel 1 exit /b 1
call :unitytests
if errorlevel 1 exit /b 1
call :buildcheck
exit /b %errorlevel%

:unitytests
if not defined UNITY (
    echo [warn] Unity Editor not found. Skipping Unity EditMode and PlayMode tests.
    exit /b 0
)
if not exist "%CD%\Logs" mkdir "%CD%\Logs"
echo [run] Running Unity EditMode tests...
"%UNITY%" -batchmode -nographics -projectPath "%CD%" -runTests -testPlatform EditMode -testResults "%CD%\Logs\EditModeResults.xml" -logFile "%CD%\Logs\EditModeTests.log"
if errorlevel 1 exit /b 1
echo [ok] Unity EditMode tests finished.
echo [run] Running Unity PlayMode tests...
"%UNITY%" -batchmode -nographics -projectPath "%CD%" -runTests -testPlatform PlayMode -testResults "%CD%\Logs\PlayModeResults.xml" -logFile "%CD%\Logs\PlayModeTests.log"
if errorlevel 1 exit /b 1
echo [ok] Unity PlayMode tests finished.
exit /b 0

:buildcheck
if not exist "%CD%\Assets\_Project\Scenes\Main.unity" goto :buildcheckfail
findstr /C:"m_EditorVersion: 6000.0.61f1" "%CD%\ProjectSettings\ProjectVersion.txt" >nul || goto :buildcheckfail
findstr /C:"AndroidTargetArchitectures: 2" "%CD%\ProjectSettings\ProjectSettings.asset" >nul || goto :buildcheckfail
findstr /C:"AndroidArchitecture.ARM64" "%CD%\Assets\_Project\Editor\BuildCommands.cs" >nul || goto :buildcheckfail
findstr /C:"game-ci/unity-builder@v4" "%CD%\.github\workflows\android-apk.yml" >nul || goto :buildcheckfail
echo [ok] Android build configuration check passed.
exit /b 0

:androidenv
where bash >nul 2>nul
if errorlevel 1 (
    echo [error] bash not found. Run Tools\check-build-environment.sh from Git Bash or WSL.
    exit /b 1
)
bash "%CD%\Tools\check-build-environment.sh"
exit /b %errorlevel%

:server
if not defined DOTNET (
    echo [error] .NET SDK not found. Install .NET 8 SDK.
    exit /b 1
)
echo [run] Starting the dedicated TCP lobby/relay server...
"%DOTNET%" run --project "%CD%\Server\UltimateFootballServer" -c Release -- %2
exit /b %errorlevel%

:buildcheckfail
echo [error] Android build configuration check failed.
exit /b 1

:buildapk
if not defined UNITY (
    echo [error] Unity Editor not found. Install Unity 6000.0.61f1 with Android Build Support.
    exit /b 1
)
if not exist "%CD%\Logs" mkdir "%CD%\Logs"
if not exist "%CD%\Builds\Android" mkdir "%CD%\Builds\Android"
echo [run] Building Android APK...
"%UNITY%" -batchmode -nographics -projectPath "%CD%" -executeMethod UF.Editor.BuildCommands.BuildAndroid -quit -logFile "%CD%\Logs\AndroidBuild.log"
if errorlevel 1 exit /b 1
if not exist "%CD%\Builds\Android\UltimateFootball.apk" (
    echo [error] Unity finished but the APK was not created. Check Logs\AndroidBuild.log.
    exit /b 1
)
echo [ok] Android APK: %CD%\Builds\Android\UltimateFootball.apk
exit /b 0

:open
if not defined UNITY (
    echo [error] Unity Editor not found. Install Unity 6000.0.61f1.
    exit /b 1
)
echo [run] Opening project in Unity Editor...
start "" "%UNITY%" -projectPath "%CD%"
exit /b 0

:clean
echo [run] Removing Unity and .NET build artefacts...
for %%D in (Library Temp Logs obj bin Builds) do if exist "%CD%\%%D" rmdir /s /q "%CD%\%%D"
for /d /r "%CD%\Tools" %%D in (bin obj out) do if exist "%%D" rmdir /s /q "%%D"
echo [ok] Clean complete. Source and meta files were kept.
exit /b 0

:all
call :semantic
if errorlevel 1 exit /b 1
call :gameplay
if errorlevel 1 exit /b 1
call :testcompile
if errorlevel 1 exit /b 1
call :headlesstests
if errorlevel 1 exit /b 1
call :unitycheck
if errorlevel 1 exit /b 1
call :unitytests
if errorlevel 1 exit /b 1
call :buildcheck
if errorlevel 1 exit /b 1
call :buildapk
exit /b %errorlevel%

:help
echo Ultimate Football project helper.
echo.
echo Usage: run.bat [check^|gameplay^|unity-check^|test^|build-check^|android-env^|server^|build-apk^|open^|clean^|all^|help]
echo.
echo   check        Semantic compilation + gameplay + headless EditMode tests (default)
echo   gameplay     Headless 11v11 / AI / substitution check
echo   unity-check  Open the project in Unity batch mode and compile
echo   test         check + Unity EditMode/PlayMode tests
echo   build-check  Validate Android ARM64/IL2CPP build configuration
echo   android-env  Check local Unity/Android SDK/NDK/JDK prerequisites
echo   server       Run the standalone TCP lobby/relay server
echo   build-apk    Build Builds\Android\UltimateFootball.apk
echo   open         Open the project in Unity Editor
echo   clean        Remove Unity and .NET build artefacts
echo   all          check + unity-check + test + build-check + build-apk
exit /b 0

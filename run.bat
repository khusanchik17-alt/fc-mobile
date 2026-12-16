@echo off
setlocal EnableExtensions
cd /d "%~dp0"

rem Ultimate Football project helper for Windows.
rem Usage: run.bat [check^|gameplay^|unity-check^|test^|build-apk^|open^|clean^|all^|help]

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
call :unitytests
exit /b %errorlevel%

:unitytests
if not defined UNITY (
    echo [warn] Unity Editor not found. Skipping Unity EditMode tests.
    exit /b 0
)
if not exist "%CD%\Logs" mkdir "%CD%\Logs"
echo [run] Running Unity EditMode tests...
"%UNITY%" -batchmode -nographics -projectPath "%CD%" -runTests -testPlatform EditMode -testResults "%CD%\Logs\EditModeResults.xml" -logFile "%CD%\Logs\EditModeTests.log"
if errorlevel 1 exit /b 1
echo [ok] Unity EditMode tests finished.
exit /b 0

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
call :unitycheck
if errorlevel 1 exit /b 1
call :unitytests
if errorlevel 1 exit /b 1
call :buildapk
exit /b %errorlevel%

:help
echo Ultimate Football project helper.
echo.
echo Usage: run.bat [check^|gameplay^|unity-check^|test^|build-apk^|open^|clean^|all^|help]
echo.
echo   check        Semantic compilation + headless gameplay check (default)
echo   gameplay     Headless 11v11 / AI / substitution check
echo   unity-check  Open the project in Unity batch mode and compile
echo   test         check + Unity EditMode tests
echo   build-apk    Build Builds\Android\UltimateFootball.apk
echo   open         Open the project in Unity Editor
echo   clean        Remove Unity and .NET build artefacts
echo   all          check + unity-check + test + build-apk
exit /b 0

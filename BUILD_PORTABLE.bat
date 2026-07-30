@echo off
setlocal EnableExtensions
chcp 65001 >nul
title Build FH6 Car Unlock All

set "ROOT=%~dp0"
set "DOTNET_DIR=%ROOT%.tools\dotnet"
set "DOTNET_EXE=%DOTNET_DIR%\dotnet.exe"
set "CACHE=%ROOT%.cache"
set "TEMP_DIR=%ROOT%.temp"
set "HOME_DIR=%CACHE%\home"
set "NUGET_PACKAGES=%CACHE%\nuget-packages"
set "NUGET_HTTP_CACHE_PATH=%CACHE%\nuget-http"
set "NUGET_PLUGINS_CACHE_PATH=%CACHE%\nuget-plugins"
set "NUGET_SCRATCH=%CACHE%\nuget-scratch"
set "NUGET_CONFIG=%ROOT%NuGet.Config"
set "NUGET_SOURCE=https://api.nuget.org/v3/index.json"
set "DOTNET_CLI_HOME=%HOME_DIR%\dotnet-cli"
set "TEMP=%TEMP_DIR%"
set "TMP=%TEMP_DIR%"
set "HOME=%HOME_DIR%"
set "USERPROFILE=%HOME_DIR%"
set "APPDATA=%HOME_DIR%\AppData\Roaming"
set "LOCALAPPDATA=%HOME_DIR%\AppData\Local"
set "DOTNET_ROOT=%DOTNET_DIR%"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1"
set "DOTNET_MULTILEVEL_LOOKUP=0"
set "DOTNET_NOLOGO=1"
set "DOTNET_GENERATE_ASPNET_CERTIFICATE=false"
set "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0"
set "DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1"
set "NUGET_XMLDOC_MODE=skip"
set "MSBUILDDISABLENODEREUSE=1"

for %%D in (
  "%DOTNET_DIR%"
  "%CACHE%"
  "%TEMP_DIR%"
  "%HOME_DIR%"
  "%APPDATA%"
  "%LOCALAPPDATA%"
  "%DOTNET_CLI_HOME%"
  "%NUGET_PACKAGES%"
  "%NUGET_HTTP_CACHE_PATH%"
  "%NUGET_PLUGINS_CACHE_PATH%"
  "%NUGET_SCRATCH%"
) do if not exist "%%~D" mkdir "%%~D" >nul 2>&1

if not exist "%NUGET_CONFIG%" (
    echo ERREUR : fichier NuGet.Config introuvable :
    echo %NUGET_CONFIG%
    goto :error
)

if not exist "%DOTNET_EXE%" (
    echo Téléchargement du SDK .NET 10 portable...
    powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ^
      "$ProgressPreference='SilentlyContinue';" ^
      "Invoke-WebRequest 'https://dot.net/v1/dotnet-install.ps1' -OutFile '%TEMP_DIR%\dotnet-install.ps1';" ^
      "& '%TEMP_DIR%\dotnet-install.ps1' -Channel '10.0' -Architecture 'x64' -InstallDir '%DOTNET_DIR%' -NoPath"
    if errorlevel 1 goto :error
)

echo Vérification de la source NuGet...
"%DOTNET_EXE%" nuget list source --configfile "%NUGET_CONFIG%"
if errorlevel 1 goto :error

echo Restauration depuis nuget.org...
if exist "%ROOT%src\FH6CarUnlockAll\obj" rmdir /S /Q "%ROOT%src\FH6CarUnlockAll\obj"

"%DOTNET_EXE%" restore "%ROOT%src\FH6CarUnlockAll\FH6CarUnlockAll.csproj" ^
  --runtime win-x64 ^
  --packages "%NUGET_PACKAGES%" ^
  --configfile "%NUGET_CONFIG%" ^
  --source "%NUGET_SOURCE%" ^
  --force-evaluate

if errorlevel 1 (
    echo.
    echo La restauration NuGet a échoué.
    echo Vérifie que https://api.nuget.org n'est pas bloqué par ton DNS,
    echo ton pare-feu, ton antivirus ou un proxy.
    goto :error
)

echo Compilation...
if exist "%ROOT%dist" rmdir /S /Q "%ROOT%dist"

"%DOTNET_EXE%" publish "%ROOT%src\FH6CarUnlockAll\FH6CarUnlockAll.csproj" ^
  -c Release ^
  -r win-x64 ^
  --self-contained true ^
  --no-restore ^
  -o "%ROOT%dist\win-x64"

if errorlevel 1 goto :error

if not exist "%ROOT%dist\win-x64\FH6CarUnlockAll.exe" (
    echo ERREUR : FH6CarUnlockAll.exe est introuvable après compilation.
    goto :error
)

powershell.exe -NoProfile -Command ^
  "(Get-FileHash '%ROOT%dist\win-x64\FH6CarUnlockAll.exe' -Algorithm SHA256).Hash + '  FH6CarUnlockAll.exe' | Set-Content '%ROOT%dist\win-x64\SHA256SUMS.txt'"

if errorlevel 1 goto :error

echo.
echo Build terminé :
echo %ROOT%dist\win-x64\FH6CarUnlockAll.exe
start "" explorer.exe "%ROOT%dist\win-x64"
pause
exit /b 0

:error
echo.
echo Échec de la compilation.
echo Tous les outils et caches du build restent dans le dossier du projet.
pause
exit /b 1

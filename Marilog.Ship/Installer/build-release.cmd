@echo off
rem Builds Marilog Ship and its Velopack release: Setup.exe + update packages, in Releases\.
rem Run from this folder:  build-release.cmd 1.0.1
rem Needs: .NET SDK and vpk  (dotnet tool install -g vpk --version 1.2.161)
rem Keep the Releases folder between builds: vpk needs the previous version to make the small update.
cd /d "%~dp0"

set VERSION=%1
if "%VERSION%"=="" (
    echo Give the version, for example:  build-release.cmd 1.0.1
    goto :error
)

rem A clean publish folder: files removed from the project must not reach the release.
if exist ..\bin\Publish rmdir /s /q ..\bin\Publish

dotnet publish ..\Marilog.Ship.csproj -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -p:Version=%VERSION% -o ..\bin\Publish
if errorlevel 1 goto :error

rem packId MarilogShip must never change: installed ships find their updates by it.
vpk pack --packId MarilogShip --packVersion %VERSION% --packDir ..\bin\Publish --mainExe Marilog.Ship.exe --packTitle "Marilog Ship" --packAuthors Marilog --icon ..\Assets\marilog-ship.ico --framework webview2 --outputDir Releases
if errorlevel 1 goto :error

echo.
echo Done: %~dp0Releases
echo Upload from the Releases page: MarilogShip-win-Setup.exe, releases.win.json and the .nupkg files of %VERSION%.
goto :eof

:error
echo.
echo Build failed.
exit /b 1
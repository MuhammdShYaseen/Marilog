@echo off
rem Builds Marilog Ship (self-contained, no .NET needed on the ship PC) and its installer.
rem Run from this folder. Needs: .NET SDK, Inno Setup 6, and the WebView2 offline installer here.
cd /d "%~dp0"

if not exist MicrosoftEdgeWebView2RuntimeInstallerX64.exe (
    echo MicrosoftEdgeWebView2RuntimeInstallerX64.exe is missing in this folder.
    echo Download the "Evergreen Standalone Installer" x64 from Microsoft and put it here.
    goto :error
)

set ISCC="%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist %ISCC% set ISCC="%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
if not exist %ISCC% (
    echo Inno Setup 6 is not installed.
    goto :error
)

rem A clean publish folder: files removed from the project must not reach the installer.
if exist ..\bin\Publish rmdir /s /q ..\bin\Publish

dotnet publish ..\Marilog.Ship.csproj -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o ..\bin\Publish
if errorlevel 1 goto :error

%ISCC% MarilogShip.iss
if errorlevel 1 goto :error

echo.
echo Done: %~dp0Output
goto :eof

:error
echo.
echo Build failed.
exit /b 1
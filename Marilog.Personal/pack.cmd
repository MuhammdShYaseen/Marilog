@echo off
rem Builds the installer of Marilog Personal. Double-click it.
rem Output: Marilog.Personal\bin\releases (Setup.exe, the .nupkg files, releases.win.json)
rem         -> upload all of them on the license server, Releases page, product "Marilog Personal".
rem
rem Before a release:
rem   - VERSION below = <Version> in Marilog.Personal.csproj, higher than the last release.
rem   - personal.settings.json: Licensing:ServerUrl = the real license server.
rem   - PersonalUpdater.FeedUrl = the real license server + /updates/OfficePersonal.
rem   - Prerequisites\SqlLocalDB.msi is there.

set VERSION=1.0.0

cd /d "%~dp0.."

if exist Marilog.Personal\bin\publish rmdir /s /q Marilog.Personal\bin\publish

dotnet restore Marilog.slnx || goto :error
dotnet publish Marilog.Personal\Marilog.Personal.csproj -c Release -r win-x64 --self-contained true -o Marilog.Personal\bin\publish || goto :error

vpk pack --packId MarilogPersonal --packVersion %VERSION% --packTitle "Marilog Personal" ^
    --packDir Marilog.Personal\bin\publish --mainExe Marilog.Personal.exe ^
    --icon Marilog.Personal\Assets\marilog-personal.ico ^
    --outputDir Marilog.Personal\bin\releases || goto :error

echo.
echo Done: Marilog.Personal\bin\releases
pause
exit /b 0

:error
echo.
echo FAILED - see the messages above.
pause
exit /b 1
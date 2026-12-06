@echo off
:: Packs the Bastion Unity package into a .tgz tarball ready for submission
:: to the Unity Asset Store or local import via "Add package from tarball".
::
:: Usage:
::   scripts\pack.bat              (outputs to dist\)
::   scripts\pack.bat --out C:\tmp (custom output directory)
::
:: Requirements: Node.js / npm must be on PATH.
:: The resulting file is com.coderold.bastion-<version>.tgz.

setlocal EnableDelayedExpansion

:: Resolve repo root relative to this script's location
set "SCRIPT_DIR=%~dp0"
pushd "%SCRIPT_DIR%.."
set "REPO_ROOT=%CD%"
popd

set "PACKAGE_DIR=%REPO_ROOT%\Packages\com.coderold.bastion"
set "OUT_DIR=%REPO_ROOT%\dist"

:: Parse --out argument
:parse_args
if "%~1"=="" goto done_args
if /i "%~1"=="--out" (
    set "OUT_DIR=%~2"
    shift
    shift
    goto parse_args
)
echo Unknown argument: %~1
exit /b 1
:done_args

:: Clean dist folder
echo Cleaning dist folder...
if exist "%OUT_DIR%" (
    rmdir /s /q "%OUT_DIR%"
)
mkdir "%OUT_DIR%"
echo.

:: Pull latest changes
echo Pulling latest changes from git...
git pull
if errorlevel 1 (
    echo ERROR: git pull failed
    exit /b 1
)
echo.

:: Read version from package.json
for /f "delims=" %%v in ('node -p "require('%PACKAGE_DIR:\=/%/package.json').version"') do set "VERSION=%%v"
if "%VERSION%"=="" (
    echo ERROR: could not read version from package.json
    exit /b 1
)

set "EXPECTED=com.coderold.bastion-%VERSION%.tgz"

echo Packing com.coderold.bastion@%VERSION% ...
echo   Source : %PACKAGE_DIR%
echo   Output : %OUT_DIR%\%EXPECTED%
echo.

cd /d "%PACKAGE_DIR%"
npm pack --pack-destination "%OUT_DIR%" > nul

if not exist "%OUT_DIR%\%EXPECTED%" (
    echo ERROR: expected tarball not found at %OUT_DIR%\%EXPECTED%
    exit /b 1
)

:: Extract the tarball
echo Extracting tarball...
cd /d "%OUT_DIR%"
tar -xzf "%EXPECTED%"
if errorlevel 1 (
    echo ERROR: failed to extract tarball
    exit /b 1
)
echo Extracted to: %OUT_DIR%\package
echo.

echo Done.
echo.
echo   Tarball : %OUT_DIR%\%EXPECTED%
echo   Extracted : %OUT_DIR%\package
echo.
echo Next steps:
echo   1. Validate: import via Unity Package Manager ^> Add package from tarball
echo   2. Run the manual test checklist: Packages\com.coderold.bastion\Samples~\ManualTestChecklist.md
echo   3. Upload to the Asset Store publisher portal (see PUBLISHING.md)

endlocal

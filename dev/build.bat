@echo off
setlocal

for %%I in ("%~dp0..") do set "ROOT=%%~fI"
set "PROJECT=%ROOT%\Valyrian.csproj"
set "BUILD_ROOT=%ROOT%\builds"

pushd "%ROOT%" || exit /b 1

echo Publishing classic framework-dependent build...
dotnet publish "%PROJECT%" -c Release -r win-x64 --self-contained false -p:PublishSingleFile=false -o "%BUILD_ROOT%\classic\win-x64"
if errorlevel 1 goto :failed

echo Publishing portable self-contained build...
dotnet publish "%PROJECT%" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o "%BUILD_ROOT%\portable\win-x64"
if errorlevel 1 goto :failed

echo Creating Windows installer...
set "ISCC="
if exist "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" set "ISCC=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if exist "C:\Program Files\Inno Setup 6\ISCC.exe" set "ISCC=C:\Program Files\Inno Setup 6\ISCC.exe"
if exist "C:\Program Files (x86)\Inno Setup 7\ISCC.exe" set "ISCC=C:\Program Files (x86)\Inno Setup 7\ISCC.exe"
if exist "C:\Program Files\Inno Setup 7\ISCC.exe" set "ISCC=C:\Program Files\Inno Setup 7\ISCC.exe"
if not defined ISCC (
    echo Inno Setup Compiler not found. The installer was not created.
    echo Install Inno Setup 6 or 7 and run dev\build.bat again.
    popd
    exit /b 2
)
"%ISCC%" "%BUILD_ROOT%\installer.iss"
if errorlevel 1 goto :failed

echo.
echo Builds completed:
echo   Classic:  %BUILD_ROOT%\classic\win-x64
echo   Portable: %BUILD_ROOT%\portable\win-x64
echo   Installer: %BUILD_ROOT%\output\Valyrian-v0.2.0-Setup.exe
popd
exit /b 0

:failed
set "BUILD_ERROR=%ERRORLEVEL%"
echo Build failed with exit code %BUILD_ERROR%.
popd
exit /b %BUILD_ERROR%

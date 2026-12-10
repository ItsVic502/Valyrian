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

echo.
echo Builds completed:
echo   Classic:  %BUILD_ROOT%\classic\win-x64
echo   Portable: %BUILD_ROOT%\portable\win-x64
popd
exit /b 0

:failed
set "BUILD_ERROR=%ERRORLEVEL%"
echo Build failed with exit code %BUILD_ERROR%.
popd
exit /b %BUILD_ERROR%

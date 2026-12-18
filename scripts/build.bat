@echo off
rem Builds both Windows variants:
rem   builds\classic\win-x64   needs the .NET runtime on the target machine
rem   builds\portable\win-x64  self-contained, includes the .NET runtime
setlocal
set ROOT=%~dp0..
set CLI=%ROOT%\src\Valyrian.Cli\Valyrian.Cli.csproj

dotnet publish "%CLI%" -c Release -r win-x64 --self-contained false -o "%ROOT%\builds\classic\win-x64" || exit /b 1
dotnet publish "%CLI%" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o "%ROOT%\builds\portable\win-x64" || exit /b 1
echo.
echo Done. See builds\classic and builds\portable.

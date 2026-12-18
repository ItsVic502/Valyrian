$ErrorActionPreference = "Stop"

$installerDirectory = $PSScriptRoot
$projectDirectory = Split-Path -Parent $installerDirectory
$projectFile = Join-Path $projectDirectory "src\Valyrian.Cli\Valyrian.Cli.csproj"
$publishDirectory = Join-Path $projectDirectory "src\Valyrian.Cli\bin\Release\net8.0\win-x64\publish"
$setupFile = Join-Path $installerDirectory "setup.iss"

Push-Location $projectDirectory
try {
    & dotnet publish $projectFile --configuration Release --runtime win-x64 --self-contained false --output $publishDirectory --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE."
    }

    $applicationExecutable = Join-Path $publishDirectory "valyrian.exe"
    if (-not (Test-Path $applicationExecutable)) {
        throw "The published application executable was not found at '$applicationExecutable'."
    }

    $compilerCommand = Get-Command "ISCC.exe" -ErrorAction SilentlyContinue
    $compilerPath = if ($compilerCommand) { $compilerCommand.Source } else { $null }

    if (-not $compilerPath) {
        $innoDirectories = @(
            (Join-Path $env:ProgramFiles "Inno Setup 6"),
            (Join-Path $env:ProgramFiles "Inno Setup 7")
        )
        if (${env:ProgramFiles(x86)}) {
            $innoDirectories += Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6"
            $innoDirectories += Join-Path ${env:ProgramFiles(x86)} "Inno Setup 7"
        }

        foreach ($directory in $innoDirectories) {
            $candidate = Join-Path $directory "ISCC.exe"
            if (Test-Path $candidate) {
                $compilerPath = $candidate
                break
            }
        }
    }

    if (-not $compilerPath) {
        throw "Inno Setup Compiler (ISCC.exe) was not found. Install Inno Setup or add ISCC.exe to PATH, then run this script again."
    }

    & $compilerPath $setupFile
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup compilation failed with exit code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}

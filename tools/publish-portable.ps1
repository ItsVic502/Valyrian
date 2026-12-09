$ErrorActionPreference = "Stop"

$rids = @("win-x64", "linux-x64", "osx-x64")

foreach ($rid in $rids) {
    dotnet publish -c Release -r $rid --self-contained true `
        -p:PublishSingleFile=true `
        -p:DebugSymbols=false `
        -p:DebugType=None `
        -o "publish/$rid"

    if ($LASTEXITCODE -ne 0) {
        throw "Publishing failed for $rid"
    }
}

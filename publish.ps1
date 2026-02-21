# Publish WlanInfo to single-file exe for GitHub Release
$ErrorActionPreference = "Stop"
$project = "WlanInfo\WlanInfo.csproj"
$outBase = "publish"

foreach ($rid in @("win-x64", "win-x86")) {
    $out = "$outBase\$rid"
    Write-Host "Publishing $rid -> $out"
    dotnet publish $project -c Release -r $rid --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=none `
        -o $out
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Get-ChildItem $out -Filter "*.exe" | ForEach-Object { Write-Host "  -> $($_.FullName)" }
}
Write-Host "Done. Exe files are in $outBase\win-x64 and $outBase\win-x86"

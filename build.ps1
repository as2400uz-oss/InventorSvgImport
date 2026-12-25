param(
    [ValidateRange(2026, 2100)][int]$InventorYear = 2026,
    [string]$InventorRoot = "",
    [switch]$Install
)
$ErrorActionPreference = 'Stop'
if ($Install -and (Get-Process Inventor -ErrorAction SilentlyContinue)) {
    throw 'Close Inventor before installing.'
}
if (-not $InventorRoot) {
    $InventorRoot = Join-Path $env:ProgramFiles "Autodesk\Inventor $InventorYear"
}
$interop = Join-Path $InventorRoot 'Bin\Public Assemblies\Autodesk.Inventor.Interop.dll'
if (-not (Test-Path -LiteralPath $interop)) {
    $interop = Join-Path $InventorRoot 'Bin\Autodesk.Inventor.Interop.dll'
}
if (-not (Test-Path -LiteralPath $interop)) { throw "Inventor interop not found under $InventorRoot" }
$project = Join-Path $PSScriptRoot 'src\InventorSvgImport.csproj'
$output = Join-Path $PSScriptRoot 'out'
dotnet build $project -c Release -o $output "-p:InventorInterop=$interop" "-p:InventorYear=$InventorYear"
if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
if ($Install) {
    $destination = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins\InventorSvgImport'
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Copy-Item -Path (Join-Path $output '*') -Destination $destination -Force
    Write-Host "Installed into $destination"
}
Write-Host "Build output: $output"

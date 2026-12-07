# Costruisce l'installer MSI di ManhwaReader.
# Requisiti: .NET SDK 10, WiX Toolset v7 (wix.exe nel PATH).
#   .\build-msi.ps1            -> out\ManhwaReader-1.0.0.msi
#   .\build-msi.ps1 -Version 1.0.1   (ricordarsi di aggiornare anche Version nel .wxs)

param(
    [string]$Version = '1.0.0',
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = Split-Path -Parent $root
$publish = Join-Path $root 'publish'
$out = Join-Path $root 'out'

Write-Host "Pubblicazione dell'app ($Configuration, win-x64, framework-dependent)..."
dotnet publish (Join-Path $repo 'src\ManhwaReader.App\ManhwaReader.App.csproj') `
    -c $Configuration -r win-x64 --self-contained false -o $publish --nologo -m:1 -nr:false

# I simboli di debug non servono nel pacchetto (libSkiaSharp.pdb pesa decine di MB).
Get-ChildItem $publish -Recurse -Filter *.pdb -ErrorAction SilentlyContinue | Remove-Item -Force

New-Item -ItemType Directory -Force -Path $out | Out-Null
Remove-Item (Join-Path $out "ManhwaReader-$Version.msi") -ErrorAction SilentlyContinue
Remove-Item (Join-Path $out "ManhwaReader-$Version.wixpdb") -ErrorAction SilentlyContinue

Write-Host 'Compilazione MSI...'
Push-Location $root
try {
    wix build -arch x64 -acceptEula wix7 -o "out\ManhwaReader-$Version.msi" 'ManhwaReader.wxs'
}
finally {
    Pop-Location
}

$msi = Join-Path $out "ManhwaReader-$Version.msi"
$file = Get-Item $msi
Write-Host ("Creato: {0} ({1:N1} MB)" -f $file.FullName, ($file.Length / 1MB))

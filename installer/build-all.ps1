# Crea entrambi gli installer: quello leggero (framework-dependent) e quello autonomo.
#
#   .\build-all.ps1                  -> installer\out\ManhwaReader-1.0.0.msi
#                                       installer\out\ManhwaReader-1.0.0-standalone.msi
#   .\build-all.ps1 -Version 1.0.1
#
# Il pacchetto autonomo richiede i runtime pack di .NET 10 x64 nel NuGet cache
# (oppure usare build-msi.ps1 -SelfContained -PacksFolder <cartella>).

param(
    [string]$Version = '1.0.0',
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$script = Join-Path $root 'build-msi.ps1'

& $script -Version $Version -Configuration $Configuration
& $script -Version $Version -Configuration $Configuration -SelfContained

Write-Host ''
Write-Host 'Installer creati:'
Get-ChildItem (Join-Path $root 'out') -Filter '*.msi' |
    Sort-Object Name |
    ForEach-Object { '  {0,-40} {1,7:N1} MB' -f $_.Name, ($_.Length / 1MB) }

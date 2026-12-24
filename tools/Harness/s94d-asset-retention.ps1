[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Commit,
    [Parameter(Mandatory)][string]$RunId,
    [switch]$DryRun,
    [switch]$SmokeOnly
)
$ErrorActionPreference = 'Stop'

& (Join-Path $PSScriptRoot 's94a-streaming-stats.ps1') -Commit $Commit -RunId $RunId -DryRun:$DryRun -AssetRetention -SmokeOnly:$SmokeOnly
exit $LASTEXITCODE

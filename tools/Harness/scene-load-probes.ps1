[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Commit,
    [Parameter(Mandatory)][string]$RunId,
    [string]$UnityRoot = '',
    [string]$UnityExe = '',
    [switch]$DryRun
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$driver = Join-Path $PSScriptRoot 's94a-streaming-stats.ps1'
& $driver -Commit $Commit -RunId $RunId -DryRun:$DryRun -LoadProbes -UnityRoot $UnityRoot -UnityExe $UnityExe
exit $LASTEXITCODE

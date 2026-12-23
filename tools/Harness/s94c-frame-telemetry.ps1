[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Commit,
    [Parameter(Mandatory)][string]$RunId,
    [switch]$DryRun
)
$ErrorActionPreference = 'Stop'

# Reuse the installed Built Play scenario and its process and rolling-file ownership checks.
& (Join-Path $PSScriptRoot 's94a-streaming-stats.ps1') -Commit $Commit -RunId $RunId -DryRun:$DryRun -FrameIntervals
exit $LASTEXITCODE

[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidatePattern('^[0-9a-fA-F]{40}$')] [string]$Commit,
    [Parameter(Mandatory)] [string]$RunId,
    [Parameter(Mandatory)] [string]$CheckoutPlace,
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot '../Harness/Scenario.psm1')

function Invoke-CompilerProbe($Context) {
    if (-not $Context.DryRun -and $Context.Case -eq 'normal') {
        $library = Join-Path $Context.CheckoutRoot 'unity/Library'
        if (Test-Path -LiteralPath $library) { throw 'The normal case requires a fresh Unity Library.' }

        $dll = Join-Path $Context.CheckoutRoot 'unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll'
        $stream = [IO.File]::OpenRead($dll)
        try {
            if ($stream.ReadByte() -ne 0x4d -or $stream.ReadByte() -ne 0x5a) {
                throw 'Restore the analyzer DLL with Git LFS before compiling.'
            }
        }
        finally {
            $stream.Dispose()
        }

        (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash |
            Set-Content -LiteralPath (Join-Path $Context.Attempt.BaseDirectory 'analyzer.sha256.txt') -Encoding utf8
    }

    $filter = 'OneStarMaker.Tests.Rendering.Vfx.VfxSystemAdoptTests.Adopt_RegistersOnly_ThenStartsAtFirstReflectionPoint'
    $result = Invoke-ScenarioTests -Context $Context -WithGraphics -Filter $filter
    if (-not $Context.DryRun) {
        $bee = Join-Path $Context.CheckoutRoot 'unity/Library/Bee/artifacts'
        if (Test-Path -LiteralPath $bee -PathType Container) {
            # Preserve the response files before the next case recompiles either assembly.
            foreach ($name in 'OneStarMaker.Runtime.rsp', 'SampleGame.Common.rsp') {
                foreach ($rsp in Get-ChildItem -LiteralPath $bee -Recurse -File -Filter $name) {
                    $relative = [IO.Path]::GetRelativePath($bee, $rsp.FullName)
                    $destination = Join-Path $Context.Attempt.BaseDirectory "bee/$relative"
                    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $destination))
                    Copy-Item -LiteralPath $rsp.FullName -Destination $destination
                }
            }
        }
    }
    return $result
}

$scenario = New-Scenario -Name unity-null -Checkout E
Add-ScenarioCase -Scenario $scenario -Name normal -Checkout E -Body { param($Context) Invoke-CompilerProbe $Context }
Add-ScenarioCase -Scenario $scenario -Name positive -Checkout E -Patches 'tools/UnityNullAnalyzer/positive.patch' -Body {
    param($Context)
    Invoke-CompilerProbe $Context
}
Add-ScenarioCase -Scenario $scenario -Name fixed -Checkout E -Patches 'tools/UnityNullAnalyzer/fixed.patch' -Body {
    param($Context)
    Invoke-CompilerProbe $Context
}
$result = Invoke-Scenario -Scenario $scenario -Commit $Commit -RunId $RunId -CheckoutPlace $CheckoutPlace -DryRun:$DryRun
if ($result.RunRoot) { Write-Host "Scenario results: $($result.RunRoot)" }
exit $result.ExitCode

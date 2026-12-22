Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$driver = Join-Path $PSScriptRoot '../s94a-streaming-stats.ps1'
$errors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($driver, [ref]$null, [ref]$errors)
if ($errors.Count) { throw ($errors -join "`n") }
$validator = $ast.Find({
    param($node)
    $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq 'Assert-FrameCaptureReport'
}, $true)
. ([scriptblock]::Create($validator.Extent.Text))

Assert-FrameCaptureReport '{"status":"complete","comparison":{"status":"comparable","loadStartFrame":100,"loadEndFrame":101}}'
Write-Host 'PASS complete comparable capture'

$cases = @(
    @{ Json = '{"status":"incomplete","comparison":{"status":"comparable"}}'; Message = '*status=incomplete, comparison=comparable*' }
    @{ Json = '{"status":"unknown"}'; Message = '*status=unknown, comparison=*' }
    @{ Json = '{"status":"complete","comparison":{"status":"no-before"}}'; Message = '*status=complete, comparison=no-before*' }
    @{ Json = '{"status":"complete","comparison":{"status":"no-after"}}'; Message = '*status=complete, comparison=no-after*' }
    @{ Json = '{"status":"complete","comparison":{"status":"unknown"}}'; Message = '*status=complete, comparison=unknown*' }
    @{ Json = '{"status":"complete","comparison":{"status":"comparable","loadStartFrame":100,"loadEndFrame":100}}'; Message = '*start=100, end=100*' }
)
foreach ($case in $cases) {
    $message = $null
    try { Assert-FrameCaptureReport $case.Json }
    catch { $message = $_.Exception.Message }
    if ($message -cnotlike $case.Message) { throw "Expected rejection ($($case.Message)). Actual: $message" }
    Write-Host "PASS rejected $($case.Json)"
}

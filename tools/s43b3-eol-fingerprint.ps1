<#
.SYNOPSIS
    S4-3b-3（改行の違いで Player の入力の指紋を食い違わせない）の T3 の case の列を実行する。
.DESCRIPTION
    判定 C の実行担当が 1 回だけ呼ぶ driver（S4-3b-3 の T3。結果は docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md「Player の入力の指紋と改行」）。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の
    scenario `s43b3` で、同じ head の検証用の checkout X・Y を使う。
      eol-x  : X（core.autocrlf=true の取り出しのまま）で batch の probe を流す。
      eol-y  : Y で、指紋に入り改行の設定で bytes が変わる 3 file を消してから core.autocrlf=false で取り出し直し（LF）、同じ probe を流す。
               消してから取り出すのは、消さないと stat の一致する file を git が書き直さないため。
      compare: 2 つの probe の記録を比べ、3 file の生の hash の違い・指紋の一致・違いの一覧（PlayerCompatibility.Compare と同じ規則）を書く。
    probe は file ごとの生の SHA-256・正規化した SHA-256・指紋の digest を、外部 root（eol/<case>.json）に書く。
    checkout の用意と事前確認、process の起動と終了の確認、復元、証拠の置き場は基盤が持つ（tools/Harness/README.md の「実機の検証の scenario」）。

    この driver は合否を判定しない。答えは判定の担当が evidence の compare.json と 2 つの probe の記録から §5.3 の規則で読む
    （3 file の生の hash が X と Y で同じなら前提不成立で、合格にしない）。exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。省けば UTC の時刻から作る（止まった run を続ける時は同じ値と -Only を渡す）。
.PARAMETER Only
    走らせる case（既定は全て）。
.PARAMETER DryRun
    Unity も外部 command も起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Head
    対象の commit。省くと driver のある checkout の HEAD になる。
.PARAMETER XRoot
    checkout X（core.autocrlf=true の取り出し）。省けば基盤が `<主の worktree の親>\osm-v\s43b3-X` を用意する。
.PARAMETER YRoot
    checkout Y。省けば基盤が `<主の worktree の親>\osm-v\s43b3-Y` を用意する。
#>
[CmdletBinding()]
param(
    [string]$RunId = '',
    [string[]]$Only = @(),
    [switch]$DryRun,
    [Alias('Commit')][string]$Head = '',
    [string]$XRoot = '',
    [string]$YRoot = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

if (-not $RunId) { $RunId = 'r' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss', [Globalization.CultureInfo]::InvariantCulture) }

$probeMethod = 'SampleGame.DependOnAll.Editor.Verification.PlayerInputFingerprintProbe.Write'
# 指紋に入り、core.autocrlf で bytes が変わる file（A1 の実測。HANDOFF §1 の現況）。project の root（unity/）からの相対 path。
$eolFiles = @('Packages/manifest.json', 'Packages/packages-lock.json', 'ProjectSettings/ProjectVersion.txt')

# Y の 3 file を LF で取り出し直す外部 command の本文（Y の checkout の root で走る）。
$checkoutLf = '$ErrorActionPreference = ''Stop''; $paths = @(' + (($eolFiles | ForEach-Object { "'unity/$_'" }) -join ', ') + '); ' +
    'foreach ($p in $paths) { Remove-Item -LiteralPath $p -Force }; ' +
    '& git -c core.autocrlf=false checkout -- @paths; exit $LASTEXITCODE'

function Invoke-Probe([psobject]$Context) {
    $root = Get-ScenarioDirectory $Context -Purpose 'eol'
    $out = Join-Path $root "$($Context.Case).json"
    $batch = Invoke-ScenarioBatch $Context -Method $script:probeMethod -Arguments '-osmFingerprintOut', $out -TimeoutMs 3600000 -KillOnTimeout
    $saved = $null
    if (-not $Context.DryRun) {
        if (Test-Path -LiteralPath $out) { $saved = Save-ScenarioArtifact $Context -Name 'fingerprint.json' -Path $out }
        else { [void](Save-ScenarioArtifact $Context -Name 'fingerprint.json.missing.txt' -Content "not written: $out") }
    }
    return [ordered]@{ batch=[ordered]@{ status=$batch.Status; exitCode=$batch.ExitCode; forced=$batch.Forced; logPath=$batch.LogPath }; record=$out; saved=($null -ne $saved) }
}

$eolX = {
    param($context)
    return Invoke-Probe $context
}

$eolY = {
    param($context)
    $y = $context.Roots['Y']
    $command = Invoke-ScenarioCommand $context -Executable 'pwsh' -Arguments '-NoProfile', '-Command', $script:checkoutLf -WorkingDirectory $y -TimeoutMs 120000
    $probe = Invoke-Probe $context
    return [ordered]@{ checkoutLf=[ordered]@{ status=$command.Status; exitCode=$command.ExitCode; output="$($command.Output)" }; probe=$probe }
}

# X の記録を Player の記録、Y の記録を手元の entry として、PlayerCompatibility.Compare と同じ規則で違いを並べる。
function Compare-Fingerprints($player, $local) {
    $recorded = @{}; foreach ($f in $player.files) { $recorded[$f.path] = $f.sha256 }
    $current = @{}; foreach ($f in $local.files) { $current[$f.path] = $f.sha256 }
    $differences = [Collections.Generic.List[string]]::new()
    foreach ($path in $current.Keys) {
        if (-not $recorded.ContainsKey($path)) { $differences.Add("$path (added)") }
        elseif (-not [string]::Equals($recorded[$path], $current[$path], [StringComparison]::OrdinalIgnoreCase)) { $differences.Add("$path (changed)") }
    }
    foreach ($path in $recorded.Keys) { if (-not $current.ContainsKey($path)) { $differences.Add("$path (removed)") } }
    return @($differences | Sort-Object -CaseSensitive)
}

$compare = {
    param($context)
    $root = Get-ScenarioDirectory $context -Purpose 'eol'
    $xPath = Join-Path $root 'eol-x.json'
    $yPath = Join-Path $root 'eol-y.json'
    if ($context.DryRun) { return [ordered]@{ dryRun=$true } }
    if (-not (Test-Path -LiteralPath $xPath) -or -not (Test-Path -LiteralPath $yPath)) {
        $missing = [ordered]@{ error='probe record missing'; x=(Test-Path -LiteralPath $xPath); y=(Test-Path -LiteralPath $yPath) }
        [void](Save-ScenarioArtifact $context -Name 'compare.json' -Content ($missing | ConvertTo-Json -Depth 5))
        return $missing
    }
    $x = Get-Content -Raw -LiteralPath $xPath | ConvertFrom-Json
    $y = Get-Content -Raw -LiteralPath $yPath | ConvertFrom-Json
    [object[]]$eol = foreach ($path in $script:eolFiles) {
        $fx = @($x.files | Where-Object { $_.path -ceq $path }) | Select-Object -First 1
        $fy = @($y.files | Where-Object { $_.path -ceq $path }) | Select-Object -First 1
        [ordered]@{ path=$path; inX=($null -ne $fx); inY=($null -ne $fy)
            rawX=$(if ($fx) { $fx.rawSha256 } else { $null }); rawY=$(if ($fy) { $fy.rawSha256 } else { $null })
            rawDiffers=($null -ne $fx -and $null -ne $fy -and $fx.rawSha256 -cne $fy.rawSha256)
            normalizedX=$(if ($fx) { $fx.sha256 } else { $null }); normalizedY=$(if ($fy) { $fy.sha256 } else { $null }) }
    }
    # 違いが無い時も空の配列で書く（null だと「欄が無い」と区別できない）。
    $differences = [Collections.Generic.List[object]]::new()
    foreach ($d in @(Compare-Fingerprints $x $y)) { $differences.Add($d) }
    $result = [ordered]@{
        digestX=$x.digest; digestY=$y.digest; digestEqual=($x.digest -ceq $y.digest)
        eolFiles=$eol; allEolRawDiffer=(@($eol | Where-Object { -not $_.rawDiffers }).Count -eq 0)
        differences=$differences.ToArray()
    }
    [void](Save-ScenarioArtifact $context -Name 'compare.json' -Content ($result | ConvertTo-Json -Depth 6))
    return $result
}

$scenario = New-Scenario -Name 's43b3' -Checkout 'X', 'Y'
Add-ScenarioCase $scenario -Name 'eol-x' -Checkout 'X' -Body $eolX
Add-ScenarioCase $scenario -Name 'eol-y' -Checkout 'Y' -Body $eolY
Add-ScenarioCase $scenario -Name 'compare' -Body $compare

$checkoutRoots = @{}
if ($XRoot) { $checkoutRoots.X = $XRoot }
if ($YRoot) { $checkoutRoots.Y = $YRoot }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Head
if ($result.RunRoot) { Write-Host "[s43b3] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode

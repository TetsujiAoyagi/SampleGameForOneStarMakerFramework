param([string]$Filter = '')
# s94a-streaming-stats.ps1 の listener 照合の offline test。driver は実行せず、関数だけを AST から取り出す。
# Unity・DebugStudio・netsh は起動しない（snapshot・時計・待ちは差し替える）。
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$driver = Join-Path $PSScriptRoot '../s94a-streaming-stats.ps1'
$ast = [Management.Automation.Language.Parser]::ParseFile($driver, [ref]$null, [ref]$null)
foreach ($name in 'Get-StatsListenerState', 'Wait-StatsListeners', 'Close-StatsHelper') {
    $def = $ast.Find({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }, $true)
    . ([scriptblock]::Create($def.Extent.Text))
}
$script:saved = @{}
function Save-ScenarioArtifact($context, $Name, $Content) { $script:saved[$Name] = $Content; return $Name }

function New-Snapshot($p5011, $p5012, [string]$separator = ", image:") {
    $block = {
        param($port, $ids, $sep)
        $o = "HTTP://+:$port/`r`n    Request queue name: Request queue is unnamed.`r`n"
        $o = "Request queue name: unnamed`r`n    Version: 2.0`r`n    URL groups:`r`n        URL group ID: 12000001ABCDEF00`r`n            Registered URLs:`r`n                HTTP://+:$port/`r`n    Processes:`r`n"
        foreach ($i in $ids) { $o += "        ID: $i$sep DebugStudio.App.exe`r`n" }
        $o
    }
    $text = "HTTP Service state snapshot`r`n"
    if ($null -ne $p5011) { $text += (& $block 5011 $p5011 $separator) }
    if ($null -ne $p5012) { $text += (& $block 5012 $p5012 $separator) }
    $text
}
function Invoke-Wait($snapshots, [bool[]]$alive = @(), [int]$timeout = 30) {
    $script:saved = @{}
    $script:i = 0; $script:clock = [DateTime]'2026-01-01'; $script:alive = $alive; $script:j = 0
    $snap = { $s = $snapshots[[math]::Min($script:i, $snapshots.Count - 1)]; $script:i++; $s }
    $pause = { $script:clock = $script:clock.AddMilliseconds(500) }
    $now = { $script:clock }
    $up = { if ($script:alive.Count -eq 0) { return $true }; $v = $script:alive[[math]::Min($script:j, $script:alive.Count - 1)]; $script:j++; $v }
    try { Wait-StatsListeners @{} 100 -Snapshot $snap -Pause $pause -Now $now -HelperAlive $up -TimeoutSeconds $timeout; return @{ ok = $true; polls = $script:i } }
    catch { return @{ ok = $false; message = $_.Exception.Message; polls = $script:i } }
}

$failures = 0

function Check($name, [bool]$condition) {
    if ($Filter -and $name -notlike "*$Filter*") { return }
    if ($condition) { Write-Host "PASS $name" } else { Write-Host "FAIL $name"; $script:failures++ }
}

$own = New-Snapshot @(100) @(100)
$r = Invoke-Wait @($own)
Check 'normal: both owned at once' ($r.ok -and $r.polls -eq 1 -and ($script:saved['listener-owners.json'] | ConvertFrom-Json).Count -eq 2)

# 実機（日本語 locale）の process 行は「ID: 123、イメージ: ...」。区切りの違いに依存しない。
$jp = [string][char]0x3001 + 'image:'
$r = Invoke-Wait @((New-Snapshot @(100) @(100) $jp))
Check 'locale: ideographic comma separator is read' ($r.ok -and $r.polls -eq 1)
$r = Invoke-Wait @((New-Snapshot @(100) @(999) $jp))
Check 'locale: foreign is still rejected with ideographic comma' (!$r.ok -and $r.message.Contains('port 5012.'))
$r = Invoke-Wait @((New-Snapshot @(100) @(100) ' '))
Check 'URL group hex ID beginning with digits is not an owner' ($r.ok)

$r = Invoke-Wait @($null, (New-Snapshot $null @()), (New-Snapshot @() @(100)), (New-Snapshot @(100) @(100)))
Check 'transient: absent, queue-without-owner then owned' ($r.ok -and $r.polls -eq 4)

# 同じ観測で両方が揃う必要がある: 別々の poll で 1 つずつ見えても受容しない。
$r = Invoke-Wait @((New-Snapshot $null @(100)), (New-Snapshot @(100) $null)) -timeout 3
Check 'no splicing across polls' (!$r.ok -and $r.message -like '*did not listen*' -and $r.polls -gt 2)

$r = Invoke-Wait @((New-Snapshot @(100) @(999)))
Check 'foreign owner is rejected immediately' (!$r.ok -and $r.message -like '*Unexpected owner for HTTP.sys port 5012*' -and $r.polls -eq 1)

$r = Invoke-Wait @((New-Snapshot @(100) @(100, 999)))
Check 'mixed own+foreign is rejected' (!$r.ok -and $r.message.Contains('port 5012.') -and $r.message.Contains('5012:foreign owners=[100,999]'))

$r = Invoke-Wait @((New-Snapshot @(999) @(100)))
Check 'foreign on 5011 is rejected' (!$r.ok -and $r.message -like '*port 5011*')

$r = Invoke-Wait @((New-Snapshot @() @())) -timeout 5
Check 'timeout keeps queue-without-owner as pending, not foreign' (!$r.ok -and $r.message.Contains('did not listen') -and $r.message.Contains('5011:pending owners=[]') -and $r.polls -ge 10)

$d = $script:saved['listener-diagnostic.json'] | ConvertFrom-Json
Check 'failure saves timeline and raw snapshot' ($d.timeline.Count -ge 10 -and $d.helperPid -eq 100 -and $script:saved['listener-last-snapshot.txt'] -like '*5012*')

$r = Invoke-Wait @($null) @($true, $false)
Check 'helper exit stops the wait early' (!$r.ok -and $r.message -like '*exited before listening*' -and $r.polls -eq 2)

$r = Invoke-Wait @('')
Check 'missing observation (empty output) times out without owner' (!$r.ok -and $r.message.Contains('5011:absent'))

# Close-StatsHelper: 例外にならず、終了確認を記録する。
$script:saved = @{}
$fake = [pscustomobject]@{ Id = 7; ExitCode = 0 }
$fake | Add-Member -MemberType ScriptProperty -Name HasExited -Value { $script:closed }
$fake | Add-Member -MemberType ScriptMethod -Name CloseMainWindow -Value { $script:closed = $true; $true }
$fake | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value { param($ms) $script:closed }
$script:closed = $false
Close-StatsHelper @{} $fake
$e = $script:saved['helper-exit.json'] | ConvertFrom-Json
Check 'close: closes and records confirmed exit' ($script:closed -and $e.exited -and $e.exitCode -eq 0)
$stuck = [pscustomobject]@{ Id = 8; ExitCode = $null; HasExited = $false }
$stuck | Add-Member -MemberType ScriptMethod -Name CloseMainWindow -Value { $true }
$stuck | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value { param($ms) $false }
Close-StatsHelper @{} $stuck
Check 'close: unexited helper is recorded, not thrown' (-not ($script:saved['helper-exit.json'] | ConvertFrom-Json).exited)

if ($failures) { Write-Host "$failures failed"; exit 1 }
Write-Host 'all passed'

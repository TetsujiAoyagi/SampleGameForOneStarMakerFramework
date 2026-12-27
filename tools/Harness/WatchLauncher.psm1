Set-StrictMode -Version Latest

# この関数の定義を別 process の launcher にも渡す。module の他の関数や変数に依存させない。
function Save-WatchStatusFile {
    param([string]$Path, $Value,
        [scriptblock]$Move = { param($from, $to) [IO.File]::Move($from, $to, $true) },
        [scriptblock]$Wait = { param($ms) Start-Sleep -Milliseconds $ms },
        [ref]$Stage)
    if ($Stage) { $Stage.Value = 'write' }
    $tmp = "$Path.tmp"
    [IO.File]::WriteAllText($tmp, ($Value | ConvertTo-Json -Compress), [Text.UTF8Encoding]::new($false))
    if ($Stage) { $Stage.Value = 'move' }
    # Windows では Delete を共有した読み手がいても置換が拒否される。旧版を消さず同じ tmp で再試行する。
    for ($attempt = 1; $attempt -le 20; $attempt++) {
        try { & $Move $tmp $Path; return }
        catch {
            $hr = $_.Exception.GetBaseException().HResult
            if ($attempt -eq 20 -or $hr -notin 0x80070005, 0x80070020, 0x80070021) { throw }
            & $Wait 50
        }
    }
}

function New-WatchLauncherCommand {
    param([string]$Arguments, [string]$RepoRoot, [string]$StatusPath, [string]$Stdout, [string]$Stderr)
    function Format-Literal([string]$Value) { "'" + $Value.Replace("'", "''") + "'" }
    $settings = @"
`$ErrorActionPreference = 'Stop'
`$arguments = $(Format-Literal $Arguments)
`$root = $(Format-Literal $RepoRoot)
`$statusPath = $(Format-Literal $StatusPath)
`$stdout = $(Format-Literal $Stdout)
`$stderr = $(Format-Literal $Stderr)
function Save-WatchStatusFile { ${function:Save-WatchStatusFile} }
"@
    $settings + [Environment]::NewLine + @'
function Write-Status($value) {
    $stage = 'write'
    try { Save-WatchStatusFile $statusPath $value -Stage ([ref]$stage) }
    catch {
        # 診断の組み立て・追記も失敗し得る。runner を待つ責任と終了コードを守る。
        try {
            $cause = $_.Exception.GetBaseException()
            $detail = [ordered]@{ at = [DateTimeOffset]::UtcNow.ToString('o'); state = $value.state; stage = $stage
                type = $cause.GetType().FullName; hresult = '0x{0:X8}' -f $cause.HResult; message = $cause.Message }
            $path = [IO.Path]::Combine([IO.Path]::GetDirectoryName($statusPath), 'launcher-error.jsonl')
            [IO.File]::AppendAllText($path, ($detail | ConvertTo-Json -Compress) + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
        } catch { }
    }
}
try {
    $p = Start-Process -FilePath 'pwsh' -ArgumentList $arguments -WorkingDirectory $root `
        -NoNewWindow -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
} catch { Write-Status @{ state = 'launch-failed'; error = $_.Exception.Message }; exit 90 }
$null = $p.Handle
Write-Status @{ state = 'running'; runnerPid = $p.Id }
$p.WaitForExit()
Write-Status @{ state = 'exited'; runnerPid = $p.Id; runnerExitCode = $p.ExitCode }
exit $p.ExitCode
'@
}

function Read-WatchLauncherStatus([string]$Text) {
    # 変換で文字列や小数を PID・終了コードと誤認しない。監視中の PID 固定にも同じ読み口を使う。
    $doc = $null
    try {
        $doc = [Text.Json.JsonDocument]::Parse($Text)
        $root = $doc.RootElement
        if ($root.ValueKind -ne 'Object') { return $null }
        $status = @{ state = $null; runnerPid = $null; runnerExitCode = $null }
        $field = [Text.Json.JsonElement]::new()
        if ($root.TryGetProperty('state', [ref]$field) -and $field.ValueKind -eq 'String') { $status.state = $field.GetString() }
        foreach ($key in 'runnerPid', 'runnerExitCode') {
            $value = 0
            if ($root.TryGetProperty($key, [ref]$field) -and $field.ValueKind -eq 'Number' -and $field.TryGetInt32([ref]$value)) {
                if ($key -eq 'runnerExitCode' -or $value -gt 0) { $status[$key] = $value }
            }
        }
        return $status
    } catch {
        # 不完全なサロゲートは Parse が通っても GetString で失敗する。終了記録には使えない。
        return $null
    } finally { if ($null -ne $doc) { $doc.Dispose() } }
}

function Get-WatchLauncherResult {
    param([string]$StatusText, [string]$ErrorText, [bool]$LauncherExited, $RunnerPid, [bool]$StopConfirmed)
    $status = Read-WatchLauncherStatus $StatusText
    $state = if ($null -ne $status) { $status.state }
    # 状態名は完全一致に限る。PowerShell の -ceq は文字列中の NUL を無視する。
    $verified = $LauncherExited -and [string]::Equals($state, 'exited', [StringComparison]::Ordinal) -and $null -ne $status.runnerPid -and
        ($null -eq $RunnerPid -or $RunnerPid -eq $status.runnerPid) -and $null -ne $status.runnerExitCode
    # 改行の手前までが追記済みの行。診断が壊れていても状態の判定は変えない。
    $lines = $ErrorText.Split("`n")
    $errors = @(for ($i = 0; $i -lt $lines.Length - 1; $i++) {
        try {
            $entry = ConvertFrom-Json -InputObject $lines[$i] -AsHashtable -NoEnumerate -ErrorAction Stop
            if ($entry -is [Collections.IDictionary]) { $entry }
        } catch { }
    })
    [pscustomobject]@{
        launcherState = $state; launcherErrors = $errors
        runnerExitCode = $(if ($verified) { $status.runnerExitCode })
        runnerExitedAfterStop = $(if ($StopConfirmed) { if (-not $LauncherExited) { $false } elseif ($verified) { $true } })
    }
}

function Get-WatchCompletion {
    param($Result, [int]$WatchExit, [string]$WatchReason, [bool]$StepPresent, $StepReadError, $PostStopNoteError)
    if ($WatchExit -eq 0) {
        if ([string]::Equals($Result.launcherState, 'launch-failed', [StringComparison]::Ordinal)) { $WatchExit = 2; $WatchReason = 'launcher-failed' }
        elseif ($null -eq $Result.runnerExitCode) { $WatchExit = 2; $WatchReason = 'launcher-exit-unrecorded' }
        elseif (-not $StepPresent) { $WatchExit = 2; $WatchReason = 'runner-exited-without-step' }
        elseif ($null -ne $StepReadError) { $WatchExit = 2; $WatchReason = 'step-unreadable' }
        elseif ($null -ne $PostStopNoteError) { $WatchExit = 2; $WatchReason = 'post-stop-note-failed' }
        elseif ($Result.runnerExitedAfterStop) { $WatchReason = 'runner-exited-after-forced-stop' }
        else { $WatchReason = 'runner-exited' }
    }
    [pscustomobject]@{ watchExit = $WatchExit; watchReason = $WatchReason }
}

Export-ModuleMember -Function Save-WatchStatusFile, New-WatchLauncherCommand, Read-WatchLauncherStatus, Get-WatchLauncherResult, Get-WatchCompletion

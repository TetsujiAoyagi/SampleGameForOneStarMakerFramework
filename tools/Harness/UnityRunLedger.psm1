Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# run-tests.ps1 が Unity を起動した試行の記録。記録の形、番号、書込み、元の版の採取、一巡の ID の検査だけを持ち、
# いつ書くかと終わり方の判断は run-tests.ps1 が持つ。順番待ち（UnityRunSlot.psm1）と test の合否は知らない。
# 置き場は <UserProfile>\OneStarMaker\UnityRunAttempts\v1（AppData の外なので、host の書込み仮想化で分かれない）。
#   <8 桁の番号>.start.json    : 起動の直前。これを書けなければ起動しない。
#   <8 桁の番号>.launched.json : 起動の呼び出しが返った直後。
#   <8 桁の番号>.end.json      : step の保存を試みた後。無ければ、終わりを確かめていない試行と読む。
# どれも CreateNew で 1 度だけ書く。上書き・追記・改名・削除をしない（読み手が、書いた時のままの記録だと信じられるように）。

$script:RecordPattern = '\A([0-9]{8})\.(?:start|launched|end)\.json\z'

function Get-UnityRunLedgerDefaultRoot {
    # UserProfile を得られなければ空を返す。空の置き場は New-UnityRunAttempt が拒み、起動しない step に理由が残る。
    $userProfile = [Environment]::GetFolderPath('UserProfile')
    if (-not $userProfile) { return '' }
    return [IO.Path]::Combine($userProfile, 'OneStarMaker', 'UnityRunAttempts', 'v1')
}

function ConvertTo-UnityRunRound([AllowNull()] [AllowEmptyString()] [string]$Text) {
    # 一巡の ID（OSM_UNITY_ROUND）の形の検査。無いか空なら $null。
    # -match は大小文字を無視し、ASCII でない文字も英字に当てるので使わない。\z は末尾の改行を許さない。
    if ([string]::IsNullOrEmpty($Text)) { return $null }
    if (-not [regex]::IsMatch($Text, '\A[A-Za-z0-9][A-Za-z0-9._-]{0,63}\z')) {
        throw 'OSM_UNITY_ROUND は英数字で始まる 64 文字以内の英数字・「.」・「_」・「-」にしてください'
    }
    return $Text
}

function Invoke-UnityRunSourceGit {
    # Git を 1 回流し、標準出力の byte 列を返す（Hash を渡した時は溜めずに hash へ足し、長さだけを返す）。
    # 文字列に戻さないのは、UTF-8 でない byte の違いが消えるため。終了を待つ前から読むのは、出力の多い Git が pipe で止まるため。
    param([string]$GitExecutable, [string]$CheckoutRoot, [string[]]$Arguments, [Diagnostics.Stopwatch]$Clock, [int]$TimeoutMilliseconds, [AllowNull()] $Hash = $null)
    $remaining = { [int][Math]::Max(0, $TimeoutMilliseconds - $Clock.ElapsedMilliseconds) }
    $expired = "git $($Arguments[0]) が期限（合計 $TimeoutMilliseconds ms）までに終わりません"
    $info = [Diagnostics.ProcessStartInfo]::new($GitExecutable)
    $info.WorkingDirectory = $CheckoutRoot
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.StandardErrorEncoding = [Text.UTF8Encoding]::new($false)
    foreach ($argument in @('--no-optional-locks') + $Arguments) { [void]$info.ArgumentList.Add($argument) }
    # 親の GIT_DIR などが残ると、CheckoutRoot でない repo の版を答える。
    foreach ($name in @($info.Environment.Keys)) {
        if ($name.StartsWith('GIT_', [StringComparison]::OrdinalIgnoreCase)) { [void]$info.Environment.Remove($name) }
    }
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $info
    $started = $false
    $finished = $false
    try {
        $started = $process.Start()
        $errorText = $process.StandardError.ReadToEndAsync()
        $stream = $process.StandardOutput.BaseStream
        $buffer = [byte[]]::new(65536)
        $collected = [IO.MemoryStream]::new()
        $length = [long]0
        while ($true) {
            $read = $stream.ReadAsync($buffer, 0, $buffer.Length)
            if (-not $read.Wait((& $remaining))) { throw $expired }
            $count = $read.Result
            if ($count -eq 0) { break }
            $length += $count
            if ($null -ne $Hash) { $Hash.AppendData($buffer, 0, $count) } else { $collected.Write($buffer, 0, $count) }
        }
        if (-not $process.WaitForExit((& $remaining))) { throw $expired }
        $finished = $true
        if ($process.ExitCode -ne 0) {
            $detail = if ($errorText.Wait((& $remaining))) { $errorText.Result.Trim() } else { '' }
            throw "git $($Arguments[0]) が終了コード $($process.ExitCode) で失敗しました: $detail"
        }
        return [pscustomobject]@{ Length=$length; Bytes=$collected.ToArray() }
    } finally {
        if ($started -and -not $finished) {
            # PATH の git は本体を子として起こす wrapper の事があり、親だけを止めると本体が残る。止めるのは自分が起こした
            # process とその子孫だけ。止めた後の待ちにも上限を置き、出力の終わりは待たない（読みを捨てて閉じる）。
            # 止められなくても、呼び手は既に「分からない」と書くので、理由は伝えない。
            try { $process.Kill($true); [void]$process.WaitForExit(5000) } catch { }
        }
        $process.Dispose()
    }
}

function Get-UnityRunSource {
    # 起動の時点の checkout の版。1 つでも確かめられなければ全体を unavailable にし、部分の値を残さない
    # （差分だけを採れなかった時に「差分なし」と読まれないため）。失敗しても投げない。起動は続けてよい。
    # GitExecutable と TimeoutMilliseconds は offline test の差し替え口。
    param([Parameter(Mandatory)] [string]$CheckoutRoot, [string]$GitExecutable = 'git', [int]$TimeoutMilliseconds = 30000)
    $common = @{ GitExecutable=$GitExecutable; CheckoutRoot=$CheckoutRoot; Clock=[Diagnostics.Stopwatch]::StartNew(); TimeoutMilliseconds=$TimeoutMilliseconds }
    $hash = [Security.Cryptography.IncrementalHash]::CreateHash([Security.Cryptography.HashAlgorithmName]::SHA256)
    try {
        $lines = [Text.Encoding]::UTF8.GetString((Invoke-UnityRunSourceGit @common -Arguments @('rev-parse', '--show-prefix', 'HEAD')).Bytes) -split "`n"
        if ($lines.Count -ne 3 -or $lines[1] -cnotmatch '\A[0-9a-f]{40}(?:[0-9a-f]{24})?\z' -or $lines[2] -cne '') { throw 'git rev-parse の出力を読めません' }
        # Git は上位の directory の .git も探す。prefix が空でなければ、答えたのは CheckoutRoot を含む別の repo。
        if ($lines[0] -cne '') { throw "checkout の root が repo の最上位ではありません（上位の repo の $($lines[0])）" }
        $head = $lines[1]
        # HEAD ではなく得た SHA と比べる。間に commit が入っても、head と差分が同じ版を指す。
        $diff = Invoke-UnityRunSourceGit @common -Hash $hash -Arguments @('diff', $head, '--binary', '-U3', '--no-color', '--no-ext-diff', '--no-textconv', '--no-renames')
        $digest = if ($diff.Length -gt 0) { [Convert]::ToHexString($hash.GetHashAndReset()).ToLowerInvariant() } else { $null }
        $untracked = Invoke-UnityRunSourceGit @common -Arguments @('ls-files', '--others', '--exclude-standard', '-z')
        $count = [Text.Encoding]::Latin1.GetString($untracked.Bytes).Split([char]0).Length - 1
        # 残り 0 の待ちも、済んだ読み取りと終了には成功を返す。期限を過ぎて揃った値は、ここで捨てる。
        if ($common.Clock.ElapsedMilliseconds -gt $TimeoutMilliseconds) { throw "git の採取が期限（合計 $TimeoutMilliseconds ms）を過ぎました" }
        return [ordered]@{ status='observed'; head=$head; trackedDiffSha256=$digest; untrackedCount=$count; failure=$null }
    } catch {
        return [ordered]@{ status='unavailable'; head=$null; trackedDiffSha256=$null; untrackedCount=$null; failure=$_.Exception.Message }
    } finally { $hash.Dispose() }
}

function Test-FileExistsFailure($Exception) {
    # ERROR_FILE_EXISTS（80）と ERROR_ALREADY_EXISTS（183）。PowerShell は .NET の例外を包むので内側も見る。
    for ($e = $Exception; $null -ne $e; $e = $e.InnerException) {
        if ($e -is [IO.IOException] -and @(80, 183) -contains ($e.HResult -band 0xFFFF)) { return $true }
    }
    return $false
}

function Write-UnityRunRecord([string]$Root, [int]$Number, [string]$InvocationId, [string]$Event, [Collections.IDictionary]$Fields) {
    $record = [ordered]@{ schemaVersion=1; recordKind='unity-run-attempt'; event=$Event; attempt=$Number; invocationId=$InvocationId; at=[DateTimeOffset]::UtcNow.ToString('o') }
    foreach ($key in $Fields.Keys) { $record[$key] = $Fields[$key] }
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes((ConvertTo-Json -InputObject $record -Depth 8) + "`n")
    $path = [IO.Path]::Combine($Root, ('{0:D8}.{1}.json' -f $Number, $Event))
    $stream = [IO.FileStream]::new($path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
    try { $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) } finally { $stream.Dispose() }
}

function New-UnityRunAttempt {
    # 番号を決めて開始の記録を書き、試行を返す。書けなければ投げる（呼び手は Unity を起動しない）。
    param(
        [Parameter(Mandatory)] [AllowEmptyString()] [string]$Root, [Parameter(Mandatory)] [string]$InvocationId, [AllowNull()] $Round,
        [string]$OutputDirectory, [string]$CheckoutRoot, [string]$Filter, [string]$Platform, [bool]$WithGraphics,
        [string]$Executable, [string[]]$Argv, [Parameter(Mandatory)] [Collections.IDictionary]$Source
    )
    if (-not $Root) { throw '試行の記録の置き場の path を得られません' }
    $createdAt = ([DateTimeOffset][Diagnostics.Process]::GetCurrentProcess().StartTime.ToUniversalTime()).ToString('o')
    $fields = [ordered]@{ round=$Round; outputDirectory=$OutputDirectory; checkoutRoot=$CheckoutRoot; filter=$Filter; platform=$Platform; withGraphics=$WithGraphics
        executable=$Executable; argv=@($Argv); runner=[ordered]@{ pid=$PID; createdAt=$createdAt }; source=$Source }
    [void][IO.Directory]::CreateDirectory($Root)
    # 番号の一意は CreateNew の衝突だけで守る。同時の書き手に先を越されたら最大を採り直す。
    # 件数でなく最大から決め、3 種の全部を見る（一部が外から消えても、使った番号へ戻らない）。
    for ($try = 0; $try -lt 50; $try++) {
        $last = 0
        foreach ($path in [IO.Directory]::EnumerateFiles($Root)) {
            $match = [regex]::Match([IO.Path]::GetFileName($path), $script:RecordPattern)
            if ($match.Success) { $last = [Math]::Max($last, [int]$match.Groups[1].Value) }
        }
        try { Write-UnityRunRecord $Root ($last + 1) $InvocationId 'start' $fields }
        catch { if (Test-FileExistsFailure $_.Exception) { continue }; throw }
        return [pscustomobject]@{ Root=$Root; Number=($last + 1); InvocationId=$InvocationId }
    }
    throw "試行の番号を 50 回で決められません: $Root"
}

function Write-UnityRunLaunched {
    param([Parameter(Mandatory)] [psobject]$Attempt, [AllowNull()] $UnityPid, [AllowNull()] $StartedAt)
    Write-UnityRunRecord $Attempt.Root $Attempt.Number $Attempt.InvocationId 'launched' ([ordered]@{ unityPid=$UnityPid; startedAt=$StartedAt })
}

function Write-UnityRunEnd {
    # StepPath は保存できた step の path。保存できなかった時は $null で、step の他の欄も $null にする。
    # 保存した step を読み直せなければ投げ、終端を書かない（保存は成功しているので「保存できなかった」とも書けない）。
    param([Parameter(Mandatory)] [psobject]$Attempt, [Parameter(Mandatory)] [ValidateSet('not-launched', 'exited', 'exit-unconfirmed')] [string]$Outcome,
        [AllowNull()] $Failure, [Parameter(Mandatory)] [psobject]$Process, [AllowNull()] $StepPath, [AllowNull()] $StepStatus, [AllowNull()] $StepExitCode)
    $step = [ordered]@{ saved=$false; path=$null; sha256=$null; status=$null; exitCode=$null }
    if ($null -ne $StepPath) {
        $sha256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes($StepPath))).ToLowerInvariant()
        $step = [ordered]@{ saved=$true; path=$StepPath; sha256=$sha256; status=$StepStatus; exitCode=$StepExitCode }
    }
    Write-UnityRunRecord $Attempt.Root $Attempt.Number $Attempt.InvocationId 'end' ([ordered]@{ outcome=$Outcome; failure=$Failure
        process=[ordered]@{ id=$Process.Id; startedAt=$Process.StartedAt; endedAt=$Process.EndedAt; durationMs=$Process.DurationMs; exitCode=$Process.ExitCode }
        step=$step })
}

Export-ModuleMember -Function Get-UnityRunLedgerDefaultRoot, ConvertTo-UnityRunRound, Get-UnityRunSource, New-UnityRunAttempt, Write-UnityRunLaunched, Write-UnityRunEnd

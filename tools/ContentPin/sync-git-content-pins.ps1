#requires -Version 7.4
<#
.SYNOPSIS
    HEAD に合う Content を取得元の対応の file（.git-commits/<commit>.json）から選び、pin の file を書いて取得を依頼する。
.DESCRIPTION
    HEAD から `git rev-list --date-order` の順に最大 MaxCommits 件を見て、最初に対応が在る commit の物を使う。取得元は
    UserSettings/OSMContentOrigin.json の originRoot（手元の directory）と lanBaseUrl（HTTP）で、commit ごとに両方を見てから次へ進む。
    片方だけの設定なら、その 1 つを見る（ゲームの登録にある既定の root は、ここからは見えないので見ない）。
    対応が見つからない・確かめられない時は、合う版が不明だと pin の file に書いて非 0 で終わる（前の版の pin を残さない）。

    照会の前に「同期中」の不明状態を書き、最後に置き換える。照会の間に HEAD が変わったら結果を捨てる。
    checkout ごとの lock を HEAD を読む前に取るので、重なった同期が古い HEAD の結果で上書きしない。

    hook（git-hook.sh）から呼ぶほか、hook の動かない操作（git reset --hard、衝突を手で直した merge）の後に手で動かす。
.PARAMETER CheckoutRoot
    対象の checkout の root。省けば、今の directory の checkout。
.PARAMETER ProjectPath
    Unity project の directory。省けば CheckoutRoot の unity。
.PARAMETER RequestTimeoutSeconds
    HTTP の 1 件の期限。
.PARAMETER TotalTimeoutSeconds
    照会の全体の期限。
.PARAMETER LockTimeoutSeconds
    別の同期の終わりを待つ上限。
.PARAMETER MaxCommits
    HEAD を含めて見る commit の数の上限。
#>
[CmdletBinding()]
param(
    [string]$CheckoutRoot = '',
    [string]$ProjectPath = '',
    [ValidateRange(1, 3600)] [int]$RequestTimeoutSeconds = 5,
    [ValidateRange(1, 3600)] [int]$TotalTimeoutSeconds = 15,
    [ValidateRange(0, 3600)] [int]$LockTimeoutSeconds = 30,
    [ValidateRange(1, 100000)] [int]$MaxCommits = 200
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'ContentPin.psm1')

# 失敗の理由は英語で書く。hook の標準エラーを UTF-8 として読む側（Git の GUI など）では、console の code page で出る日本語が化ける。
$syncAgain = 'run tools/ContentPin/sync-git-content-pins.ps1 again'

function Invoke-Git {
    # 出力の行を返す。失敗は例外（標準エラーの本文を入れる）。
    param([string[]]$Arguments)
    $result = Invoke-Utf8Command 'git' (@('-C', $root) + $Arguments)
    if ($result.ExitCode -ne 0) { throw "git $($Arguments[0]) failed: $($result.ErrorText)" }
    return $result.Lines
}

function Get-Head { return [string](@(Invoke-Git @('rev-parse', '--verify', 'HEAD^{commit}'))[0]) }

function Write-Pins {
    # pin の file を書く唯一の口。書けなければ例外。
    param([hashtable]$Arguments)
    & (Join-Path $PSScriptRoot 'set-content-pins.ps1') -ProjectPath $project @Arguments
    if ($LASTEXITCODE -ne 0) { throw 'the pin file or the acquire request could not be written.' }
}

function Read-Origins {
    # 取得元の設定。無い・読めない・使えない値は例外（理由は pin の file に入る）。設定の無い時の既定の root は
    # ゲームの登録にしか無く、ここからは見えないので、推測しない。
    param([string]$SettingsPath)
    $how = "Write {`"originRoot`":`"<absolute directory>`",`"lanBaseUrl`":`"<http(s) URL>`"} (either may be empty) to $SettingsPath and $syncAgain."
    try { $bytes = [IO.File]::ReadAllBytes($SettingsPath) }
    catch {
        $cause = $_.Exception.GetBaseException()
        if ($cause -is [IO.FileNotFoundException] -or $cause -is [IO.DirectoryNotFoundException]) { throw "the content origin settings do not exist. $how" }
        throw "the content origin settings cannot be read ($($cause.Message)). $how"
    }
    $document = $null
    try {
        $document = ConvertFrom-StrictJson $bytes
        $values = foreach ($name in 'originRoot', 'lanBaseUrl') {
            if ($null -eq (Find-JsonProperty $document.RootElement $name)) { '' } else { (Get-JsonString $document.RootElement $name 'the JSON').Trim() }
        }
    }
    catch { throw "the content origin settings cannot be read ($($_.Exception.GetBaseException().Message)). $how" }
    finally { if ($null -ne $document) { $document.Dispose() } }

    if ($values[0]) {
        if (-not [IO.Path]::IsPathFullyQualified($values[0])) { throw "originRoot is not an absolute path: $($values[0]). $how" }
        [pscustomobject]@{ Kind='directory'; Name=$values[0]; Base=[IO.Path]::GetFullPath($values[0]) }
    }
    if ($values[1]) {
        $uri = $null
        if (-not [Uri]::TryCreate($values[1], [UriKind]::Absolute, [ref]$uri) -or $uri.Scheme -cnotin 'http', 'https') { throw "lanBaseUrl is not an absolute http(s) URL: $($values[1]). $how" }
        $builder = [UriBuilder]::new($uri)
        $builder.Path = $uri.AbsolutePath.TrimEnd('/') + '/.git-commits/'
        $builder.Query = ''
        $builder.Fragment = ''
        [pscustomobject]@{ Kind='http'; Name=$values[1]; Base=$builder.Uri }
    }
    if (-not $values[0] -and -not $values[1]) { throw "the content origin settings have neither originRoot nor lanBaseUrl. $how" }
}

function Read-Record {
    # 1 つの取得元の、1 つの commit の対応の bytes。無いと分かった時だけ $null。確かめられない時は例外。
    param([psobject]$Origin, [string]$Commit)
    if ($Origin.Kind -ceq 'directory') {
        try { return , [IO.File]::ReadAllBytes([IO.Path]::Combine($Origin.Base, '.git-commits', "$Commit.json")) }
        catch {
            $cause = $_.Exception.GetBaseException()
            if ($cause -is [IO.FileNotFoundException] -or $cause -is [IO.DirectoryNotFoundException]) { return $null }
            throw "the content record of commit $Commit in $($Origin.Name) cannot be read ($($cause.Message)). Check access to the directory and $syncAgain."
        }
    }

    $remaining = [TimeSpan]::FromSeconds($TotalTimeoutSeconds) - $clock.Elapsed
    $limit = [TimeSpan]::FromSeconds($RequestTimeoutSeconds)
    if ($remaining -lt $limit) { $limit = $remaining }
    if ($limit -le [TimeSpan]::Zero) { throw (Get-TimeoutReason $Origin.Name) }
    $cancel = [Threading.CancellationTokenSource]::new($limit)
    $response = $null
    try {
        # 本文の受信まで含めて期限を掛ける。
        $response = $http.GetAsync([Uri]::new($Origin.Base, "$Commit.json"), [Net.Http.HttpCompletionOption]::ResponseContentRead, $cancel.Token).GetAwaiter().GetResult()
        $status = [int]$response.StatusCode
        if ($status -eq 404) { return $null }
        if ($status -eq 200) { return , $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult() }
    }
    catch {
        $cause = $_.Exception.GetBaseException()
        if ($cancel.IsCancellationRequested) { throw (Get-TimeoutReason $Origin.Name) }
        throw "the content origin $($Origin.Name) cannot be reached ($($cause.Message)). Check the network and the server, then $syncAgain."
    }
    finally {
        if ($null -ne $response) { $response.Dispose() }
        $cancel.Dispose()
    }
    throw "the content origin $($Origin.Name) answered HTTP $status for commit $Commit (200 or 404 is expected). Check the server, then $syncAgain."
}

function Get-TimeoutReason {
    param([string]$Name)
    return "the content origin $Name did not answer in time ($RequestTimeoutSeconds s per file, $TotalTimeoutSeconds s in total). Check the network and the server, then $syncAgain."
}

function ConvertFrom-Record {
    # 対応の本文を検査し、-Contents に渡す JSON の本文を返す。
    param([byte[]]$Bytes, [psobject]$Origin, [string]$Commit)
    $document = $null
    try {
        $document = ConvertFrom-StrictJson $Bytes
        $record = $document.RootElement
        if ((Get-JsonInteger $record 'version') -ne 1) { throw 'its version is not 1' }
        $owner = Get-JsonString $record 'commit' 'the JSON'
        if ($owner -cne $Commit) { throw "it is for commit $owner" }
        $contents = Find-JsonProperty $record 'contents'
        if ($null -eq $contents) { throw 'the JSON has no "contents"' }
        if (@(ConvertTo-ContentPinList $contents 'contents').Count -eq 0) { throw '"contents" is empty' }
        return $contents.GetRawText()
    }
    catch {
        throw "the content record of commit $Commit in $($Origin.Name) is not usable ($($_.Exception.GetBaseException().Message)). Have CI record the commit again, then $syncAgain."
    }
    finally { if ($null -ne $document) { $document.Dispose() } }
}

function Find-Record {
    # 使う commit と、そこまでに見た件数（HEAD が 1 件目）。1 つでも確かめられなければ例外で、次の祖先へ進まない。
    param([string]$Head, [psobject[]]$Origins)
    $commits = @(Invoke-Git @('rev-list', '--date-order', "--max-count=$MaxCommits", $Head))
    for ($index = 0; $index -lt $commits.Count; $index++) {
        foreach ($origin in $Origins) {
            $bytes = Read-Record $origin $commits[$index]
            if ($null -eq $bytes) { continue }
            return [pscustomobject]@{ Commit=$commits[$index]; Searched=$index + 1; Origin=$origin.Name; Contents=(ConvertFrom-Record $bytes $origin $commits[$index]) }
        }
    }
    throw "no content is recorded for commit $Head or its ancestors ($($commits.Count) commits searched). Check that CI has published and recorded the content, then $syncAgain."
}

$lock = $null
$http = $null
try {
    $root = Resolve-FullPath $(if ($CheckoutRoot) { $CheckoutRoot } else { '.' })
    $root = [IO.Path]::GetFullPath([string](@(Invoke-Git @('rev-parse', '--show-toplevel'))[0]))
    $project = if ($ProjectPath) { Resolve-FullPath $ProjectPath } else { Join-Path $root 'unity' }
    $pinPath = Get-ContentPinPath $project

    # lock は worktree ごとの git の directory に置く。HEAD を読むより先に取る。
    $lockPath = Join-Path ([string](@(Invoke-Git @('rev-parse', '--absolute-git-dir'))[0])) 'osm-content-pin.lock'
    $waiting = [Diagnostics.Stopwatch]::StartNew()
    $announced = $false
    while ($null -eq $lock) {
        try { $lock = [IO.FileStream]::new($lockPath, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None) }
        catch {
            if ($_.Exception.GetBaseException() -isnot [IO.IOException]) { throw }
            if ($waiting.Elapsed.TotalSeconds -ge $LockTimeoutSeconds) {
                throw "another sync did not finish within $LockTimeoutSeconds s, so nothing was changed. When it has finished, $syncAgain. Lock: $lockPath"
            }
            if (-not $announced) { Write-Host '[content-pin] lock: 別の同期の終わりを待っています。'; $announced = $true }
            Start-Sleep -Milliseconds 100
        }
    }

    # 前の同期が書いた宣言。今回の対応に無ければ、最後に名前を出す。
    $previous = @()
    try {
        $before = Read-ContentPinDocument $pinPath
        if ($null -ne $before) { try { $previous = @(Get-ContentPinEntryKeys $before -Owned) } finally { $before.Dispose() } }
    }
    catch { $previous = @() } # 壊れた file は、次の書き込みが理由つきで止まる。

    Write-Pins @{ Source='git'; NoRequest=$true; Unresolved="a sync of the content pins with the checked-out commit has started and not finished. If no sync is running, $syncAgain." }

    $head = ''
    $found = $null
    $reason = ''
    try {
        $head = Get-Head
        $origins = @(Read-Origins ([IO.Path]::Combine($project, 'UserSettings', 'OSMContentOrigin.json')))
        $handler = [Net.Http.HttpClientHandler]::new()
        $handler.AllowAutoRedirect = $false
        $http = [Net.Http.HttpClient]::new($handler)
        $http.Timeout = [Threading.Timeout]::InfiniteTimeSpan
        $http.MaxResponseContentBufferSize = 4MB
        $clock = [Diagnostics.Stopwatch]::StartNew()
        $found = Find-Record $head $origins
    }
    catch { $reason = $_.Exception.GetBaseException().Message }

    # Git はこの lock を取らないので、照会の間に HEAD が変わりうる。置き換えの直前に読み直し、違えば結果を捨てる。
    $now = try { Get-Head } catch { '' }
    if ($head -and $now -cne $head) {
        Write-Pins @{ Source='git'; NoRequest=$true; Unresolved="HEAD changed while the content pins were being synced (from $head to $(if ($now) { $now } else { 'unknown' })). Unless another sync is running, $syncAgain." }
        throw "HEAD changed during the sync, so the result was discarded. Unless another sync is running, $syncAgain."
    }

    if ($null -eq $found) {
        Write-Pins @{ Source='git'; Unresolved=$reason; RequestSource="git:$(if ($head) { $head } else { 'unknown' }) unresolved" }
        throw "the content for this commit could not be determined: $reason"
    }

    Write-Pins @{ Source="git:$($found.Commit)"; Contents=$found.Contents; RequestSource="git:$($found.Commit) searched=$($found.Searched)" }
    Write-Host "[content-pin] HEAD $head に、commit $($found.Commit) の Content を使います（searched=$($found.Searched)、取得元 $($found.Origin)）"
    $after = Read-ContentPinDocument $pinPath
    try { $kept = @(Get-ContentPinEntryKeys $after -Owned) + @(Get-ContentPinEntryKeys $after) } finally { $after.Dispose() }
    foreach ($key in $previous) { if ($kept -cnotcontains $key) { Write-Host "[content-pin] pin が無くなりました: $key（commit $($found.Commit) の対応に載っていません）" } }
}
catch {
    Write-Error "[content-pin] $($_.Exception.GetBaseException().Message)" -ErrorAction Continue
    exit 1
}
finally {
    if ($null -ne $http) { $http.Dispose() }
    if ($null -ne $lock) { $lock.Dispose() }
}
exit 0

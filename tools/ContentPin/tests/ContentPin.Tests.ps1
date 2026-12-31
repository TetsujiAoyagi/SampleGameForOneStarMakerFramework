#requires -Version 7.4
<#
.SYNOPSIS
    tools/ContentPin の道具を、一時の git の repo と loopback の HTTP で検証する。Unity を使わない。
.DESCRIPTION
    case の名前は、対応する受け入れ条件の番号で始まる。待つのは合図（server に request が届いた、process の出力の行、process の終わり）だけで、
    時間では待たない。上限の時間は、合図が来ない時に test を失敗にするためだけに使う。
#>
[CmdletBinding()]
param([string]$Only = '')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$toolRoot = Split-Path -Parent $PSScriptRoot
$toolsRoot = Split-Path -Parent $toolRoot
$setScript = Join-Path $toolRoot 'set-content-pins.ps1'
$syncScript = Join-Path $toolRoot 'sync-git-content-pins.ps1'
$recordScript = Join-Path $toolRoot 'record-git-content.ps1'
$pwshPath = (Get-Process -Id $PID).Path
$fixtureBase = Join-Path ([IO.Path]::GetTempPath()) ('osm-content-pin-tests-' + [Guid]::NewGuid().ToString('N'))
$waitMilliseconds = 60000
$target = 'StandaloneWindows64-Player'
$names = [Collections.Generic.List[string]]::new()
$failures = [Collections.Generic.List[string]]::new()

# 開発者や CI の git の設定（署名、hook の場所、既定の branch）を持ち込まない。
$gitEnvironment = @{
    GIT_CONFIG_GLOBAL = (Join-Path $fixtureBase 'gitconfig'); GIT_CONFIG_NOSYSTEM = '1'
    GIT_AUTHOR_NAME = 'test'; GIT_AUTHOR_EMAIL = 'test@example.invalid'; GIT_COMMITTER_NAME = 'test'; GIT_COMMITTER_EMAIL = 'test@example.invalid'
}
$savedEnvironment = @{}
# 子の process の日本語は console の code page で化けうるので、別の process の出力は ASCII の部分だけで確かめる。
foreach ($name in @($gitEnvironment.Keys) + 'GIT_AUTHOR_DATE', 'GIT_COMMITTER_DATE') { $savedEnvironment[$name] = [Environment]::GetEnvironmentVariable($name) }

if (-not ('OsmContentPinTestServer' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// /.git-commits/<name> への GET に、登録した status と本文を返す。Hold した名前は、届いた事を Arrived で知らせ、Release まで答えない。
public sealed class OsmContentPinTestServer : IDisposable
{
    private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
    private readonly ConcurrentDictionary<string, (int Status, byte[] Body, string Extra)> _answers = new ConcurrentDictionary<string, (int, byte[], string)>();
    private volatile string _held;
    public readonly ManualResetEventSlim Arrived = new ManualResetEventSlim(false);
    public readonly ManualResetEventSlim Release = new ManualResetEventSlim(false);
    public readonly ConcurrentQueue<string> Requests = new ConcurrentQueue<string>();
    public string Url { get; }

    public OsmContentPinTestServer()
    {
        _listener.Start();
        Url = "http://127.0.0.1:" + ((IPEndPoint)_listener.LocalEndpoint).Port + "/base/";
        _ = Task.Run(async () =>
        {
            while (true)
            {
                TcpClient client;
                try { client = await _listener.AcceptTcpClientAsync(); }
                catch (Exception) { return; }
                _ = Task.Run(() => Answer(client));
            }
        });
    }

    public void Set(string name, int status, string body, string extra) { _answers[name] = (status, Encoding.UTF8.GetBytes(body ?? ""), extra ?? ""); }
    public void Hold(string name) { Arrived.Reset(); Release.Reset(); _held = name; }

    private void Answer(TcpClient client)
    {
        try
        {
            using (client)
            {
                var stream = client.GetStream();
                var reader = new StreamReader(stream, Encoding.ASCII);
                var line = reader.ReadLine() ?? "";
                while (!string.IsNullOrEmpty(reader.ReadLine())) { }
                var path = line.Split(' ')[1];
                Requests.Enqueue(path);
                const string prefix = "/base/.git-commits/";
                var name = path.StartsWith(prefix, StringComparison.Ordinal) ? path.Substring(prefix.Length) : "";
                if (name == _held) { Arrived.Set(); Release.Wait(); }
                var answer = _answers.TryGetValue(name, out var found) ? found : (404, new byte[0], "");
                var head = Encoding.ASCII.GetBytes("HTTP/1.1 " + answer.Item1 + " X\r\nContent-Length: " + answer.Item2.Length + "\r\n" + answer.Item3 + "Connection: close\r\n\r\n");
                stream.Write(head, 0, head.Length);
                stream.Write(answer.Item2, 0, answer.Item2.Length);
                stream.Flush();
            }
        }
        catch (Exception) { }
    }

    public void Dispose() { Release.Set(); _listener.Stop(); }
}
'@
}

function Assert([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }

function Test-Case([string]$Name, [scriptblock]$Body) {
    if ($Only -and $Name -notmatch $Only) { return }
    $names.Add($Name)
    try { & $Body; Write-Host "PASS $Name" }
    catch { $failures.Add($Name); Write-Host "FAIL ${Name}: $($_.Exception.Message) ($($_.ScriptStackTrace -split "`n" | Select-Object -First 3))" }
}

function Write-Text([string]$Path, [string]$Text) {
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path))
    [IO.File]::WriteAllText($Path, $Text, [Text.UTF8Encoding]::new($false))
}

function Get-Digest([string]$Text) { return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($Text))).ToLowerInvariant() }

function Invoke-Script([string]$Path, [hashtable]$Arguments = @{}, [string[]]$Rest = @()) {
    # 同じ process で動かす（起動の時間を省く）。script の exit はその script だけを終える。
    $output = & $Path @Arguments @Rest *>&1
    return [pscustomobject]@{ ExitCode=$LASTEXITCODE; Output=(@($output) -join "`n") }
}

function Start-Script([string]$Path, [string[]]$Arguments, [string]$WorkingDirectory = '') {
    $start = [Diagnostics.ProcessStartInfo]::new($pwshPath)
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    if ($WorkingDirectory) { $start.WorkingDirectory = $WorkingDirectory }
    foreach ($argument in @('-NoProfile', '-File', $Path) + $Arguments) { $start.ArgumentList.Add($argument) }
    $process = [Diagnostics.Process]::Start($start)
    return [pscustomobject]@{ Process=$process; Error=$process.StandardError.ReadToEndAsync(); Read=[Text.StringBuilder]::new() }
}

function Wait-ScriptLine([psobject]$Run, [string]$Text) {
    # Text を含む行が標準出力に出るまで待つ。
    while ($true) {
        $line = $Run.Process.StandardOutput.ReadLineAsync()
        if (-not $line.Wait($waitMilliseconds)) { throw "output did not contain: $Text" }
        if ($null -eq $line.Result) { throw "the process ended before: $Text ($($Run.Error.Result))" }
        [void]$Run.Read.AppendLine($line.Result)
        if ($line.Result.Contains($Text)) { return }
    }
}

function Complete-Script([psobject]$Run) {
    $rest = $Run.Process.StandardOutput.ReadToEndAsync()
    if (-not $Run.Process.WaitForExit($waitMilliseconds)) { $Run.Process.Kill($true); throw 'the process did not end' }
    return [pscustomobject]@{ ExitCode=$Run.Process.ExitCode; Output=$Run.Read.ToString() + $rest.Result + $Run.Error.Result }
}

function Invoke-TestGit([string]$Root, [string[]]$Arguments, [switch]$AllowFailure) {
    $output = & git -C $Root @Arguments 2>&1
    if ($LASTEXITCODE -ne 0 -and -not $AllowFailure) { throw "git $($Arguments -join ' ') failed: $(@($output) -join ' ')" }
    return [pscustomobject]@{ ExitCode=$LASTEXITCODE; Text=(@($output | ForEach-Object { "$_" }) -join "`n") }
}

function Add-Commit([string]$Root, [string]$Message) {
    # 日時は呼んだ順に 1 時間ずつ進む（--date-order の順を固定する）。
    $script:hour++
    $env:GIT_AUTHOR_DATE = $env:GIT_COMMITTER_DATE = [DateTime]::new(2026, 1, 1, 0, 0, 0, [DateTimeKind]::Utc).AddHours($script:hour).ToString('yyyy-MM-ddTHH:mm:ssZ')
    [void](Invoke-TestGit $Root @('commit', '-q', '--allow-empty', '-m', $Message))
    return (Invoke-TestGit $Root @('rev-parse', 'HEAD')).Text
}

function Merge-Commit([string]$Root, [string]$Other) {
    $script:hour++
    $env:GIT_AUTHOR_DATE = $env:GIT_COMMITTER_DATE = [DateTime]::new(2026, 1, 1, 0, 0, 0, [DateTimeKind]::Utc).AddHours($script:hour).ToString('yyyy-MM-ddTHH:mm:ssZ')
    [void](Invoke-TestGit $Root @('merge', '-q', '--no-ff', '-m', 'merge', $Other))
    return (Invoke-TestGit $Root @('rev-parse', 'HEAD')).Text
}

function New-Project([string]$Root) {
    Write-Text (Join-Path $Root 'ProjectSettings/ProjectVersion.txt') "m_EditorVersion: 6000.6.9f1`n"
    return $Root
}

function New-Fixture([string]$Name, [string]$LanUrl = '', [switch]$NoSettings) {
    # 1 つの commit（First）がある checkout と、空の取得元の root。
    $root = Join-Path $fixtureBase $Name
    $repo = Join-Path $root 'repo'
    $origin = Join-Path $root 'origin'
    [void][IO.Directory]::CreateDirectory($origin)
    $project = New-Project (Join-Path $repo 'unity')
    Write-Text (Join-Path $repo '.gitignore') "UserSettings/`n"
    Write-Text (Join-Path $repo 'file.txt') "1`n"
    [void](Invoke-TestGit $repo @('init', '-q', '-b', 'main'))
    [void](Invoke-TestGit $repo @('add', '-A'))
    $fx = [pscustomobject]@{ Repo=$repo; Project=$project; Origin=$origin; Pin=(Join-Path $project 'UserSettings/OSMContentPin.json')
        Request=(Join-Path $project 'UserSettings/OSMContentAcquireRequest.json'); Settings=(Join-Path $project 'UserSettings/OSMContentOrigin.json'); First=(Add-Commit $repo 'first') }
    if (-not $NoSettings) { Set-Origin $fx $origin $LanUrl }
    return $fx
}

function Set-Origin([psobject]$Fx, [string]$Root, [string]$Lan) {
    Write-Text $Fx.Settings (ConvertTo-Json @{ originRoot=$Root; lanBaseUrl=$Lan } -Compress)
}

function New-RecordText([string]$Commit, [string]$Revision, [string[]]$Sets = @('spring-full')) {
    $contents = @($Sets | ForEach-Object { [ordered]@{ contentSet=$_; target=$target; revision=$Revision; manifestSha256=(Get-Digest $Revision) } })
    return ConvertTo-Json ([ordered]@{ version=1; commit=$Commit; contents=$contents }) -Depth 5
}

function Add-Record([psobject]$Fx, [string]$Commit, [string]$Revision, [string[]]$Sets = @('spring-full')) {
    Write-Text (Join-Path $Fx.Origin ".git-commits/$Commit.json") (New-RecordText $Commit $Revision $Sets)
}

function Read-Pin([psobject]$Fx) { return Get-Content -Raw -LiteralPath $Fx.Pin | ConvertFrom-Json }

function Set-OldPin([psobject]$Fx) {
    # 前の版の同期が書いた pin。
    Write-Text $Fx.Pin (ConvertTo-Json -Depth 5 ([ordered]@{ version=1; pins=@([ordered]@{ contentSet='spring-full'; target=$target; revision='old'; manifestSha256=(Get-Digest 'old'); source='git:old' }) }))
}

function Assert-Pinned([psobject]$Fx, [psobject]$Result, [string]$Commit, [string]$Revision, [int]$Searched) {
    Assert ($Result.ExitCode -eq 0) "exit $($Result.ExitCode): $($Result.Output)"
    $pin = Read-Pin $Fx
    Assert ($pin.version -eq 1 -and @($pin.pins).Count -eq 1 -and -not $pin.PSObject.Properties['unresolved']) "pin $(ConvertTo-Json $pin -Compress -Depth 5)"
    $entry = $pin.pins[0]
    Assert ($entry.revision -ceq $Revision -and $entry.manifestSha256 -ceq (Get-Digest $Revision) -and $entry.source -ceq "git:$Commit") "pin $(ConvertTo-Json $entry -Compress), expected $Revision from $Commit"
    Assert ($Result.Output.Contains("commit $Commit") -and $Result.Output.Contains("searched=$Searched")) "output does not show the commit and count ${Searched}: $($Result.Output)"
    $request = Get-Content -Raw -LiteralPath $Fx.Request | ConvertFrom-Json
    Assert ($request.source -ceq "git:$Commit searched=$Searched") "request source $($request.source)"
}

function Assert-Unresolved([psobject]$Fx, [psobject]$Result, [string]$Reason, [switch]$NoRequest) {
    Assert ($Result.ExitCode -ne 0) "exit 0: $($Result.Output)"
    $pin = Read-Pin $Fx
    Assert ($pin.version -eq 2 -and @($pin.pins).Count -eq 0) "pin $(ConvertTo-Json $pin -Compress -Depth 5)"
    Assert ($pin.unresolved -match $Reason) "reason: $($pin.unresolved)"
    Assert ($pin.unresolved -match 'sync-git-content-pins\.ps1 again') "the reason has no next action: $($pin.unresolved)"
    Assert ((Test-Path -LiteralPath $Fx.Request) -ne [bool]$NoRequest) "request exists: $(Test-Path -LiteralPath $Fx.Request)"
}

function New-Publish([psobject]$Fx, [string]$Revision, [string]$ContentSet = 'spring-full', [switch]$Units, [string]$Origin = '') {
    # publish 済みの revision の directory と、batch の結果の file。
    if (-not $Origin) { $Origin = $Fx.Origin }
    $text = ConvertTo-Json ([ordered]@{ contentSet=$ContentSet; target=$target; revision=$Revision; schemaVersion=1 })
    $directory = Join-Path $Origin $Revision
    $entry = Join-Path $directory $(if ($Units) { 'revision.json' } else { 'transport.json' })
    Write-Text $entry $text
    $result = if ($Units) { [ordered]@{ revision=$Revision; indexSha256=(Get-Digest $text); originRoot=$Origin; exitCode=0 } }
        else { [ordered]@{ identity=$Revision; publishPath=$directory; manifestSha256=(Get-Digest $text); exitCode=0 } }
    $path = Join-Path (Split-Path -Parent $Fx.Repo) "result-$([Guid]::NewGuid().ToString('N')).json"
    Write-Text $path (ConvertTo-Json $result)
    return [pscustomobject]@{ Result=$path; Entry=$entry; Digest=(Get-Digest $text); Revision=$Revision }
}

function Edit-Json([string]$Path, [string]$Name, $Value) {
    $json = Get-Content -Raw -LiteralPath $Path | ConvertFrom-Json
    $json.$Name = $Value
    Write-Text $Path (ConvertTo-Json $json -Depth 5)
}

function Get-RecordPath([psobject]$Fx, [string]$Commit) { return Join-Path $Fx.Origin ".git-commits/$Commit.json" }

function Assert-RecordRefused([psobject]$Fx, [string]$Reason, [string[]]$Results, [hashtable]$More = @{}) {
    # 前からある対応の bytes が変わらない事まで見る。
    $path = Get-RecordPath $Fx $Fx.First
    Write-Text $path 'previous bytes'
    $result = Invoke-Script $recordScript (@{ CheckoutRoot=$Fx.Repo } + $More) $Results
    Assert ($result.ExitCode -ne 0 -and $result.Output -match $Reason) "exit $($result.ExitCode): $($result.Output)"
    Assert ([IO.File]::ReadAllText($path) -ceq 'previous bytes') 'the previous record changed'
    Assert (@(Get-ChildItem -LiteralPath (Split-Path -Parent $path) -Filter '*.tmp').Count -eq 0) 'a temporary file remains'
}

function Invoke-WithCodePage932([scriptblock]$Body) {
    # 日本語の Windows の既定の code page の console で動かす。子の process は同じ console を継ぐ。Windows 以外の子は console の code page を持たない。
    # 前後で子から code page を読む: 前は、この条件で確かめている事の、後は、道具が console の設定を変えたまま残さない事の確認。
    $assertCodePage = {
        param([string]$When)
        if (-not $IsWindows) { return }
        $seen = (& $pwshPath -NoProfile -Command '[Console]::OutputEncoding.CodePage') -join ''
        Assert ($seen -ceq '932') "the console code page $When is $seen"
    }
    $saved = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [Text.Encoding]::GetEncoding(932)
        & $assertCodePage 'before the tool'
        & $Body
        & $assertCodePage 'after the tool'
    }
    finally { [Console]::OutputEncoding = $saved }
}

$hour = 0
try {
    [void][IO.Directory]::CreateDirectory($fixtureBase)
    Write-Text $gitEnvironment.GIT_CONFIG_GLOBAL "[advice]`n`tdetachedHead = false`n"
    foreach ($name in $gitEnvironment.Keys) { [Environment]::SetEnvironmentVariable($name, $gitEnvironment[$name]) }

    # --- AC1: 対応を書く道具 ---
    Test-Case 'AC1 records both result shapes in one file, with the values of the entry files' {
        $fx = New-Fixture 'ac1-ok'
        $content = New-Publish $fx 'r-content'
        $units = New-Publish $fx 'r-units' 'spring-units' -Units
        $result = Invoke-Script $recordScript @{ CheckoutRoot=$fx.Repo; Commit=$fx.First } @($content.Result, $units.Result)
        Assert ($result.ExitCode -eq 0) "exit $($result.ExitCode): $($result.Output)"
        $record = Get-Content -Raw -LiteralPath (Get-RecordPath $fx $fx.First) | ConvertFrom-Json
        Assert ($record.version -eq 1 -and $record.commit -ceq $fx.First -and @($record.contents).Count -eq 2) (ConvertTo-Json $record -Compress -Depth 5)
        Assert ($record.contents[0].contentSet -ceq 'spring-full' -and $record.contents[0].target -ceq $target -and $record.contents[0].revision -ceq 'r-content' -and $record.contents[0].manifestSha256 -ceq $content.Digest) 'content entry'
        Assert ($record.contents[1].contentSet -ceq 'spring-units' -and $record.contents[1].revision -ceq 'r-units' -and $record.contents[1].manifestSha256 -ceq $units.Digest) 'units entry'
    }

    Test-Case 'AC1 a rebuild of the same commit replaces its record' {
        $fx = New-Fixture 'ac1-rebuild'
        [void](Invoke-Script $recordScript @{ CheckoutRoot=$fx.Repo } @((New-Publish $fx 'r1').Result))
        $result = Invoke-Script $recordScript @{ CheckoutRoot=$fx.Repo } @((New-Publish $fx 'r2').Result)
        Assert ($result.ExitCode -eq 0) $result.Output
        Assert ((Get-Content -Raw -LiteralPath (Get-RecordPath $fx $fx.First) | ConvertFrom-Json).contents[0].revision -ceq 'r2') 'the record is not the later build'
    }

    Test-Case 'AC1 refuses a failed result' {
        $fx = New-Fixture 'ac1-failed'
        $one = New-Publish $fx 'r1'
        Edit-Json $one.Result 'exitCode' 1
        Assert-RecordRefused $fx 'exitCode' @($one.Result)
    }

    Test-Case 'AC1 refuses a missing entry file' {
        $fx = New-Fixture 'ac1-noentry'
        $one = New-Publish $fx 'r1'
        [IO.File]::Delete($one.Entry)
        Assert-RecordRefused $fx '入口の file がありません' @($one.Result)
    }

    Test-Case 'AC1 refuses an entry file whose digest differs from the result' {
        $fx = New-Fixture 'ac1-digest'
        foreach ($units in $false, $true) {
            $one = New-Publish $fx "r-$units" -Units:$units
            [IO.File]::AppendAllText($one.Entry, ' ')
            Assert-RecordRefused $fx 'SHA-256' @($one.Result)
        }
    }

    Test-Case 'AC1 refuses a commit that is not HEAD' {
        $fx = New-Fixture 'ac1-commit'
        $one = New-Publish $fx 'r1'
        $second = Add-Commit $fx.Repo 'second'
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', '--detach', $fx.First))
        Assert-RecordRefused $fx 'HEAD と違います' @($one.Result) @{ Commit=$second }
    }

    Test-Case 'AC1 refuses two results for the same content set and target' {
        $fx = New-Fixture 'ac1-twice'
        Assert-RecordRefused $fx '2 件' @((New-Publish $fx 'r1').Result, (New-Publish $fx 'r2').Result)
    }

    Test-Case 'AC1 refuses a revision that another commit already has' {
        $fx = New-Fixture 'ac1-stale'
        $one = New-Publish $fx 'r1'
        $other = 'a' * 40
        Add-Record $fx $other 'r1'
        Assert-RecordRefused $fx "別の commit の対応に在ります.*$other" @($one.Result)
    }

    Test-Case 'AC1 refuses results in different origin roots' {
        $fx = New-Fixture 'ac1-roots'
        $away = New-Publish $fx 'r2' 'spring-units' -Units -Origin (Join-Path $fixtureBase 'ac1-roots/other')
        Assert-RecordRefused $fx 'root が違います' @((New-Publish $fx 'r1').Result, $away.Result)
    }

    Test-Case 'AC1 refuses a publish directory that is not named after the revision' {
        $fx = New-Fixture 'ac1-leaf'
        $one = New-Publish $fx 'r1'
        $staging = Join-Path $fx.Origin 'staging'
        [IO.Directory]::Move((Split-Path -Parent $one.Entry), $staging)
        Edit-Json $one.Result 'publishPath' $staging
        Assert-RecordRefused $fx 'directory の名前が revision と違います' @($one.Result)
    }

    Test-Case 'AC1 refuses origin roots that differ only in case, even if the first root has the entry file' {
        $fx = New-Fixture 'ac1-case'
        $base = Join-Path $fixtureBase 'ac1-case/roots'
        $upper = Join-Path $base 'Origin'
        $first = New-Publish $fx 'r1' -Origin $upper
        $second = New-Publish $fx 'r2' 'spring-units' -Units -Origin (Join-Path $base 'origin')
        # 大小文字を区別する file system では、2 件目の入口の file だけが 1 件目の root にも在る状態になる。区別しない所では同じ file。
        $copy = Join-Path $upper 'r2/revision.json'
        if (-not [IO.File]::Exists($copy)) { Write-Text $copy ([IO.File]::ReadAllText($second.Entry)) }
        $record = Join-Path $upper ".git-commits/$($fx.First).json"
        Write-Text $record 'previous bytes'
        $result = Invoke-Script $recordScript @{ CheckoutRoot=$fx.Repo } @($first.Result, $second.Result)
        Assert ($result.ExitCode -ne 0 -and $result.Output -match 'root が違います') "exit $($result.ExitCode): $($result.Output)"
        Assert ([IO.File]::ReadAllText($record) -ceq 'previous bytes') 'the previous record changed'
    }

    Test-Case 'AC1 a relative CheckoutRoot follows Set-Location' {
        $fx = New-Fixture 'ac1-relative'
        $one = New-Publish $fx 'r1'
        Push-Location -LiteralPath (Split-Path -Parent $fx.Repo)
        try { $result = Invoke-Script $recordScript @{ CheckoutRoot='repo' } @($one.Result) } finally { Pop-Location }
        Assert ($result.ExitCode -eq 0 -and (Test-Path -LiteralPath (Get-RecordPath $fx $fx.First))) "exit $($result.ExitCode): $($result.Output)"
    }

    # --- AC2: 選ぶ commit ---
    Test-Case 'AC2 uses the record of HEAD' {
        $fx = New-Fixture 'ac2-head'
        Add-Record $fx $fx.First 'r1'
        $second = Add-Commit $fx.Repo 'second'
        Add-Record $fx $second 'r2'
        Set-OldPin $fx
        Assert-Pinned $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $second 'r2' 1
    }

    Test-Case 'AC2 uses the first recorded commit in date order, with the count, across a merge' {
        # root から A と B。B の子 C に A を merge した M。順は M, C, B, A, root。
        $fx = New-Fixture 'ac2-merge'
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', '-c', 'side'))
        $a = Add-Commit $fx.Repo 'A'
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', '-c', 'other', $fx.First))
        $b = Add-Commit $fx.Repo 'B'
        $c = Add-Commit $fx.Repo 'C'
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', 'side'))
        $m = Merge-Commit $fx.Repo 'other'
        $order = (Invoke-TestGit $fx.Repo @('rev-list', '--date-order', 'HEAD')).Text -split "`n"
        Assert (($order -join ',') -ceq (@($m, $c, $b, $a, $fx.First) -join ',')) 'the fixture graph has another order'
        Assert ((Invoke-TestGit $fx.Repo @('rev-parse', 'HEAD^1')).Text -ceq $a) 'A is not a parent of M'
        Add-Record $fx $a 'ra'
        Add-Record $fx $b 'rb'
        Assert-Pinned $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $b 'rb' 3
    }

    Test-Case 'AC2 does not use an ancestor of another recorded ancestor' {
        $fx = New-Fixture 'ac2-ancestor'
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', '-c', 'topic'))
        [void](Add-Commit $fx.Repo 'topic work')
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', 'main'))
        [void](Add-Commit $fx.Repo 'D4')
        $d5 = Add-Commit $fx.Repo 'D5'
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', 'topic'))
        [void](Merge-Commit $fx.Repo 'main')
        Add-Record $fx $fx.First 'r-d1'
        Add-Record $fx $d5 'r-d5'
        Assert-Pinned $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $d5 'r-d5' 2
    }

    Test-Case 'AC2 looks at both origins for one commit before the next ancestor' {
        $server = [OsmContentPinTestServer]::new()
        try {
            $fx = New-Fixture 'ac2-origins' $server.Url
            $second = Add-Commit $fx.Repo 'second'
            Add-Record $fx $fx.First 'r-old-local'
            $server.Set("$second.json", 200, (New-RecordText $second 'r-lan'), '')
            Assert-Pinned $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $second 'r-lan' 1
        }
        finally { $server.Dispose() }
    }

    Test-Case 'AC2 uses the local record of HEAD without asking a dead LAN origin' {
        $fx = New-Fixture 'ac2-local' 'http://127.0.0.1:1/'
        Add-Record $fx $fx.First 'r1'
        Assert-Pinned $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $fx.First 'r1' 1
    }

    Test-Case 'AC2 uses the LAN record of HEAD when the settings have only lanBaseUrl' {
        $server = [OsmContentPinTestServer]::new()
        try {
            $fx = New-Fixture 'ac2-lan-only'
            $server.Set("$($fx.First).json", 200, (New-RecordText $fx.First 'r-lan'), '')
            foreach ($settings in "{`"lanBaseUrl`":`"$($server.Url)`"}", "{`"originRoot`":`"`",`"lanBaseUrl`":`"$($server.Url)`"}") {
                Write-Text $fx.Settings $settings
                Set-OldPin $fx
                Assert-Pinned $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $fx.First 'r-lan' 1
            }
        }
        finally { $server.Dispose() }
    }

    Test-Case 'AC2 names the content sets that the record no longer has' {
        $fx = New-Fixture 'ac2-dropped'
        Add-Record $fx $fx.First 'r1' @('spring-full', 'spring-units')
        [void](Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo })
        $second = Add-Commit $fx.Repo 'second'
        Add-Record $fx $second 'r2'
        $result = Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }
        Assert-Pinned $fx $result $second 'r2' 1
        Assert ($result.Output.Contains("pin が無くなりました: spring-units $target") -and -not $result.Output.Contains('pin が無くなりました: spring-full')) $result.Output
    }

    Test-Case 'AC2 syncs a checkout whose path has Japanese, on a console with code page 932' {
        $fx = New-Fixture 'ac2-作業 表'
        Add-Record $fx $fx.First 'r1'
        Set-OldPin $fx
        Invoke-WithCodePage932 { Assert-Pinned $fx (Complete-Script (Start-Script $syncScript @('-CheckoutRoot', $fx.Repo))) $fx.First 'r1' 1 }
    }

    Test-Case 'AC2 relative CheckoutRoot and ProjectPath follow Set-Location' {
        $fx = New-Fixture 'ac2-relative'
        Add-Record $fx $fx.First 'r1'
        Push-Location -LiteralPath (Split-Path -Parent $fx.Repo)
        try { $result = Invoke-Script $syncScript @{ CheckoutRoot='repo'; ProjectPath='repo/unity' } } finally { Pop-Location }
        Assert-Pinned $fx $result $fx.First 'r1' 1
    }

    # --- AC3: 決められない時 ---
    Test-Case 'AC3 no record in the searched commits' {
        $fx = New-Fixture 'ac3-none'
        Add-Record $fx $fx.First 'r-too-old'
        1..2 | ForEach-Object { [void](Add-Commit $fx.Repo "later $_") }
        Set-OldPin $fx
        Assert-Unresolved $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo; MaxCommits=2 }) 'no content is recorded .*2 commits searched'
    }

    Test-Case 'AC3 the default limit is 200 commits including HEAD' {
        $fx = New-Fixture 'ac3-limit'
        $stream = [Text.StringBuilder]::new()
        for ($i = 1; $i -le 200; $i++) {
            [void]$stream.Append("commit refs/heads/long`ncommitter t <t@example.invalid> $(1800000000 + $i) +0000`ndata 1`nx`n")
            if ($i -eq 1) { [void]$stream.Append("from $($fx.First)`n") }
            [void]$stream.Append("`n")
        }
        $file = Join-Path $fixtureBase 'ac3-limit/import'
        Write-Text $file $stream.ToString()
        $start = [Diagnostics.ProcessStartInfo]::new('git')
        $start.UseShellExecute = $false
        $start.RedirectStandardInput = $true
        foreach ($argument in '-C', $fx.Repo, 'fast-import', '--quiet') { $start.ArgumentList.Add($argument) }
        $process = [Diagnostics.Process]::Start($start)
        $bytes = [IO.File]::ReadAllBytes($file)
        $process.StandardInput.BaseStream.Write($bytes, 0, $bytes.Length)
        $process.StandardInput.Close()
        $process.WaitForExit()
        Assert ($process.ExitCode -eq 0) 'fast-import failed'
        Add-Record $fx $fx.First 'r-first'
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', '--detach', 'long'))
        Assert-Unresolved $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) '200 commits searched'
        [IO.File]::Delete($fx.Request)
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', '--detach', 'long~1'))
        Assert-Pinned $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $fx.First 'r-first' 200
    }

    Test-Case 'AC3 origin settings that are missing, unreadable, empty or invalid' {
        $fx = New-Fixture 'ac3-settings' -NoSettings
        Add-Record $fx $fx.First 'r1'
        Set-OldPin $fx
        Assert-Unresolved $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) 'settings do not exist.*originRoot'
        foreach ($bad in @(@('{', 'settings cannot be read'), @('{"originRoot":1}', 'settings cannot be read'), @('{}', 'neither originRoot nor lanBaseUrl'),
                @('{"originRoot":"relative/path"}', 'not an absolute path'), @('{"lanBaseUrl":"ftp://host/"}', 'not an absolute http'))) {
            Write-Text $fx.Settings $bad[0]
            [IO.File]::Delete($fx.Request)
            Set-OldPin $fx
            Assert-Unresolved $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $bad[1]
        }
    }

    Test-Case 'AC3 an HTTP status other than 200 and 404 stops the search' {
        $server = [OsmContentPinTestServer]::new()
        try {
            $fx = New-Fixture 'ac3-status' $server.Url
            $second = Add-Commit $fx.Repo 'second'
            Add-Record $fx $fx.First 'r-ancestor'
            foreach ($status in 500, 302, 206) {
                Set-OldPin $fx
                $server.Set("$second.json", $status, '', $(if ($status -eq 302) { "Location: /base/.git-commits/$($fx.First).json`r`n" } else { '' }))
                Assert-Unresolved $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) "HTTP $status"
            }
            Assert (@($server.Requests | Where-Object { $_.Contains($fx.First) }).Count -eq 0) 'the search went on to the ancestor'
        }
        finally { $server.Dispose() }
    }

    Test-Case 'AC3 a refused connection stops the search' {
        $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
        $listener.Start()
        $port = $listener.LocalEndpoint.Port
        $listener.Stop()
        $fx = New-Fixture 'ac3-refused' "http://127.0.0.1:$port/"
        [void](Add-Commit $fx.Repo 'second')
        Add-Record $fx $fx.First 'r-ancestor'
        Set-OldPin $fx
        Assert-Unresolved $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) 'cannot be reached'
    }

    Test-Case 'AC3 a request over its limit stops the search' {
        $server = [OsmContentPinTestServer]::new()
        try {
            $fx = New-Fixture 'ac3-timeout' $server.Url
            $second = Add-Commit $fx.Repo 'second'
            Add-Record $fx $fx.First 'r-ancestor'
            $server.Hold("$second.json")
            foreach ($limits in @{ RequestTimeoutSeconds=1 }, @{ RequestTimeoutSeconds=60; TotalTimeoutSeconds=1 }) {
                Set-OldPin $fx
                Assert-Unresolved $fx (Invoke-Script $syncScript (@{ CheckoutRoot=$fx.Repo } + $limits)) 'did not answer in time'
            }
        }
        finally { $server.Dispose() }
    }

    Test-Case 'AC3 a local record that exists but cannot be read stops the search' {
        $fx = New-Fixture 'ac3-locked'
        $second = Add-Commit $fx.Repo 'second'
        Add-Record $fx $fx.First 'r-ancestor'
        Add-Record $fx $second 'r2'
        Set-OldPin $fx
        $held = [IO.FileStream]::new((Get-RecordPath $fx $second), [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
        try { Assert-Unresolved $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) 'content record of commit .* cannot be read' }
        finally { $held.Dispose() }
    }

    Test-Case 'AC3 a broken record or a record of another commit stops the search' {
        $fx = New-Fixture 'ac3-broken'
        $second = Add-Commit $fx.Repo 'second'
        Add-Record $fx $fx.First 'r-ancestor'
        $good = New-RecordText $second 'r2'
        foreach ($bad in @(@('{', 'not usable'), @((New-RecordText $fx.First 'r2'), 'it is for commit'), @($good.Replace('"version": 1', '"version": 2'), 'version is not 1'),
                @($good.Replace((Get-Digest 'r2'), 'abc'), '64 lowercase hex'), @("{`"version`":1,`"commit`":`"$second`",`"contents`":[]}", 'is empty'),
                @((New-RecordText $second 'r2' @('same', 'same')), 'more than one entry'), @($good.Replace('"r2"', '"../r2"'), 'not a valid name'))) {
            Write-Text (Get-RecordPath $fx $second) $bad[0]
            Set-OldPin $fx
            Assert-Unresolved $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $bad[1]
        }
    }

    # --- AC4: 書き手の規則 ---
    $sampleContents = ConvertTo-Json -Compress -InputObject @([ordered]@{ contentSet='spring-full'; target=$target; revision='20260101T000000Z-sample'; manifestSha256=('0123456789abcdef' * 4) })

    Test-Case 'AC4 handwritten entries and unknown keys survive version 1 to 2 to 1' {
        $project = New-Project (Join-Path $fixtureBase 'ac4-keep')
        $pin = Join-Path $project 'UserSettings/OSMContentPin.json'
        $hand = "{`"contentSet`":`"hand-made`",`"target`":`"$target`",`"revision`":`"hand-1`",`"manifestSha256`":`"NOT-A-DIGEST`",`"note`":`"手で書いた`",`"big`":1.50}"
        $owned = "{`"contentSet`":`"gone`",`"target`":`"$target`",`"revision`":`"g`",`"manifestSha256`":`"$(Get-Digest 'g')`",`"source`":`"git:x`"}"
        Write-Text $pin "{`"team`":{`"a`":[1,2.0]},`"version`":1,`"pins`":[$owned,$hand]}"
        $canonical = { param($element) [Text.RegularExpressions.Regex]::Replace($element.GetRawText(), '\s', '') }
        foreach ($step in @{ Unresolved='why' }, @{ Contents=$sampleContents }, @{ Unresolved='again' }, @{ Contents=$sampleContents }) {
            $result = Invoke-Script $setScript (@{ ProjectPath=$project; Source='git:y'; NoRequest=$true } + $step)
            Assert ($result.ExitCode -eq 0) $result.Output
            $document = [Text.Json.JsonDocument]::Parse([IO.File]::ReadAllText($pin))
            $root = $document.RootElement
            $entries = @($root.GetProperty('pins').EnumerateArray())
            Assert ((& $canonical $root.GetProperty('team')) -ceq '{"a":[1,2.0]}') 'the unknown top-level key changed'
            Assert ((& $canonical $entries[0]) -ceq ($hand -replace '\s', '')) "the handwritten entry changed: $(& $canonical $entries[0])"
            $isUnresolved = $step.ContainsKey('Unresolved')
            Assert ($root.GetProperty('version').GetInt32() -eq $(if ($isUnresolved) { 2 } else { 1 })) 'version'
            Assert ($entries.Count -eq $(if ($isUnresolved) { 1 } else { 2 })) "entries $($entries.Count)"
            $keys = @($root.EnumerateObject() | ForEach-Object Name)
            Assert (($keys -ccontains 'unresolved') -eq $isUnresolved) "keys $($keys -join ',')"
        }
    }

    Test-Case 'AC4 a handwritten entry for the same content set and target wins, and each write says so' {
        $project = New-Project (Join-Path $fixtureBase 'ac4-conflict')
        $pin = Join-Path $project 'UserSettings/OSMContentPin.json'
        Write-Text $pin "{`"version`":1,`"pins`":[{`"contentSet`":`"spring-full`",`"target`":`"$target`",`"revision`":`"mine`",`"manifestSha256`":`"$(Get-Digest 'mine')`"}]}"
        foreach ($i in 1, 2) {
            $result = Invoke-Script $setScript @{ ProjectPath=$project; Source="git:$i"; Contents=$sampleContents; NoRequest=$true }
            Assert ($result.ExitCode -eq 0 -and $result.Output.Contains("手書きの pin を残しました: spring-full $target")) $result.Output
            $pins = @((Get-Content -Raw -LiteralPath $pin | ConvertFrom-Json).pins)
            Assert ($pins.Count -eq 1 -and $pins[0].revision -ceq 'mine') (ConvertTo-Json $pins -Compress)
        }
    }

    Test-Case 'AC4 names that differ only in an invisible character are different names' {
        $project = New-Project (Join-Path $fixtureBase 'ac4-ordinal')
        $pin = Join-Path $project 'UserSettings/OSMContentPin.json'
        $mark = [string][char]0x200d
        $digest = 'a' * 64
        # 1 件目は手書き（key は source ではない）。2 件目の宣言は、道具が書く spring-full とは別の名前。
        Write-Text $pin ('{"version":1,"pins' + $mark + '":"kept","version' + $mark + '":"kept","pins":[' +
            '{"contentSet":"hand","target":"' + $target + '","revision":"h1","manifestSha256":"' + $digest + '","source' + $mark + '":"kept"},' +
            '{"contentSet":"spring-full' + $mark + '","target":"' + $target + '","revision":"h2","manifestSha256":"' + $digest + '"}]}')
        $contents = '[{"contentSet":"spring-full","target":"' + $target + '","revision":"r1","manifestSha256":"' + $digest + '"}]'
        $result = Invoke-Script $setScript @{ ProjectPath=$project; Source='git:y'; Contents=$contents }
        Assert ($result.ExitCode -eq 0) "exit $($result.ExitCode): $($result.Output)"
        $document = [Text.Json.JsonDocument]::Parse([IO.File]::ReadAllText($pin))
        try {
            $revisions = @($document.RootElement.GetProperty('pins').EnumerateArray() | ForEach-Object { $_.GetProperty('revision').GetString() })
            Assert (($revisions -join ',') -ceq 'h1,h2,r1') "revisions $($revisions -join ',')"
            foreach ($name in 'pins', 'version') { Assert ($document.RootElement.GetProperty("$name$mark").GetString() -ceq 'kept') "$name with the mark was lost" }
        }
        finally { $document.Dispose() }
    }

    Test-Case 'AC4 a broken pin file keeps its bytes' {
        $project = New-Project (Join-Path $fixtureBase 'ac4-broken')
        $pin = Join-Path $project 'UserSettings/OSMContentPin.json'
        # Editor の test（ContentPinFileTests）が、同じ一覧の全部を読めない pin にする事を確かめる。書き手だけが拒むと、残した旧い pin で Play に入る。
        $texts = @(Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'broken-pins.json') | ConvertFrom-Json)
        Assert ($texts.Count -ge 20) "only $($texts.Count) texts"
        foreach ($text in $texts) {
            Write-Text $pin $text
            foreach ($step in @{ Unresolved='why' }, @{ Contents=$sampleContents }) {
                $result = Invoke-Script $setScript (@{ ProjectPath=$project; Source='git:y' } + $step)
                Assert ($result.ExitCode -ne 0 -and $result.Output.Contains('the pin file cannot be read')) "$text : exit $($result.ExitCode) $($result.Output)"
                Assert ([IO.File]::ReadAllText($pin) -ceq $text) "$text changed"
            }
        }
        Assert (@(Get-ChildItem -LiteralPath (Split-Path -Parent $pin)).Count -eq 1) 'a request or a temporary file was written'
    }

    Test-Case 'AC4 a pin file whose bytes are not text keeps its bytes' {
        # これも、Editor の test が同じ一覧を読めない pin にする事を確かめる。
        $project = New-Project (Join-Path $fixtureBase 'ac4-bytes')
        $pin = Join-Path $project 'UserSettings/OSMContentPin.json'
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $pin))
        $cases = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'broken-pin-bytes.json') | ConvertFrom-Json -AsHashtable
        Assert ($cases.Count -ge 8) "only $($cases.Count) cases"
        foreach ($name in $cases.Keys) {
            [IO.File]::WriteAllBytes($pin, [Convert]::FromBase64String($cases[$name]))
            $result = Invoke-Script $setScript @{ ProjectPath=$project; Source='git:y'; Unresolved='why' }
            Assert ($result.ExitCode -ne 0 -and $result.Output.Contains('the pin file cannot be read')) "$name : exit $($result.ExitCode) $($result.Output)"
            Assert ([Convert]::ToBase64String([IO.File]::ReadAllBytes($pin)) -ceq $cases[$name]) "$name changed"
        }
    }

    Test-Case 'AC4 a pin file with any BOM that the Editor reads is replaced' {
        $project = New-Project (Join-Path $fixtureBase 'ac4-bom')
        $pin = Join-Path $project 'UserSettings/OSMContentPin.json'
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $pin))
        foreach ($encoding in [Text.UTF8Encoding]::new($true), [Text.UnicodeEncoding]::new($false, $true), [Text.UnicodeEncoding]::new($true, $true), [Text.UTF32Encoding]::new($false, $true)) {
            [IO.File]::WriteAllText($pin, '{"version":1,"note":"残す","pins":[{"contentSet":"a","target":"t","revision":"old","manifestSha256":"' + ('a' * 64) + '","source":"git:old"}]}', $encoding)
            $result = Invoke-Script $setScript @{ ProjectPath=$project; Source='git:y'; Unresolved='why' }
            $now = Get-Content -Raw -LiteralPath $pin | ConvertFrom-Json
            Assert ($result.ExitCode -eq 0 -and $now.version -eq 2 -and @($now.pins).Count -eq 0 -and $now.note -ceq '残す') "$($encoding.WebName): exit $($result.ExitCode) $($result.Output)"
        }
    }

    Test-Case 'AC4 a failed replacement leaves the whole previous file' {
        $project = New-Project (Join-Path $fixtureBase 'ac4-replace')
        $pin = Join-Path $project 'UserSettings/OSMContentPin.json'
        $text = '{"version":1,"pins":[]}'
        Write-Text $pin $text
        # 消す共有を許さない読み手がいる間は、上書きの rename が通らない。
        $held = [IO.FileStream]::new($pin, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read)
        try { $result = Invoke-Script $setScript @{ ProjectPath=$project; Source='git:y'; Contents=$sampleContents } }
        finally { $held.Dispose() }
        Assert ($result.ExitCode -ne 0) 'exit 0'
        Assert ([IO.File]::ReadAllText($pin) -ceq $text) 'the previous file changed'
        Assert (@(Get-ChildItem -LiteralPath (Split-Path -Parent $pin)).Count -eq 1) 'a request or a temporary file remains'
    }

    Test-Case 'AC4 refuses contents that the Editor could not read' {
        $project = New-Project (Join-Path $fixtureBase 'ac4-contents')
        foreach ($bad in '{}', '[1]', '[{"contentSet":"a"}]', $sampleContents.Replace('0123', '012X')) {
            $result = Invoke-Script $setScript @{ ProjectPath=$project; Source='svn:1'; Contents=$bad }
            Assert ($result.ExitCode -ne 0) "$bad was accepted"
        }
        Assert (-not (Test-Path -LiteralPath (Join-Path $project 'UserSettings'))) 'a file was written'
    }

    Test-Case 'AC4 a relative ProjectPath follows Set-Location' {
        $root = Join-Path $fixtureBase 'ac4-relative'
        $project = New-Project (Join-Path $root 'repo/unity')
        Push-Location -LiteralPath $root
        try { $result = Invoke-Script $setScript @{ ProjectPath='repo/unity'; Source='svn:1'; Contents=$sampleContents } } finally { Pop-Location }
        Assert ($result.ExitCode -eq 0) "exit $($result.ExitCode): $($result.Output)"
        foreach ($file in 'OSMContentPin.json', 'OSMContentAcquireRequest.json') { Assert (Test-Path -LiteralPath (Join-Path $project "UserSettings/$file")) "$file was not written" }
    }

    # --- AC5: 途中の状態 ---
    Test-Case 'AC5 while the origin is being asked, the pin file is unresolved and no request exists, also after a kill' {
        $server = [OsmContentPinTestServer]::new()
        try {
            $fx = New-Fixture 'ac5-kill' $server.Url
            Set-OldPin $fx
            $server.Hold("$($fx.First).json")
            $run = Start-Script $syncScript @('-CheckoutRoot', $fx.Repo, '-RequestTimeoutSeconds', '60', '-TotalTimeoutSeconds', '60')
            Assert ($server.Arrived.Wait($waitMilliseconds)) 'the request did not arrive'
            foreach ($killed in $false, $true) {
                if ($killed) { $run.Process.Kill($true); $run.Process.WaitForExit() }
                $pin = Read-Pin $fx
                Assert ($pin.version -eq 2 -and @($pin.pins).Count -eq 0 -and $pin.unresolved -match 'has started and not finished') "killed=$killed $(ConvertTo-Json $pin -Compress)"
                Assert (-not (Test-Path -LiteralPath $fx.Request)) "killed=$killed a request exists"
            }
        }
        finally { $server.Dispose() }
    }

    Test-Case 'AC5 when the last write fails, the pin of the previous version does not remain' {
        $server = [OsmContentPinTestServer]::new()
        try {
            $fx = New-Fixture 'ac5-write' $server.Url
            Set-OldPin $fx
            $server.Set("$($fx.First).json", 200, (New-RecordText $fx.First 'r1'), '')
            $server.Hold("$($fx.First).json")
            $run = Start-Script $syncScript @('-CheckoutRoot', $fx.Repo, '-RequestTimeoutSeconds', '60', '-TotalTimeoutSeconds', '60')
            Assert ($server.Arrived.Wait($waitMilliseconds)) 'the request did not arrive'
            $held = [IO.FileStream]::new($fx.Pin, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read)
            try { $server.Release.Set(); $result = Complete-Script $run } finally { $held.Dispose() }
            Assert-Unresolved $fx $result 'has started and not finished' -NoRequest
        }
        finally { $server.Dispose() }
    }

    Test-Case 'AC5 a successful sync writes the request after the pin' {
        $fx = New-Fixture 'ac5-order'
        Add-Record $fx $fx.First 'r1'
        $result = Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }
        Assert-Pinned $fx $result $fx.First 'r1' 1
        $pinAt = $result.Output.IndexOf("spring-full $target -> r1")
        $requestAt = $result.Output.IndexOf('[content-acquire-request]')
        Assert ($pinAt -ge 0 -and $requestAt -gt $pinAt -and $result.Output.IndexOf('[content-acquire-request]', $requestAt + 1) -lt 0) $result.Output
    }

    # --- AC6: 重なる同期 ---
    Test-Case 'AC6 a sync whose HEAD changed during the lookup writes neither its pin nor a request' {
        $server = [OsmContentPinTestServer]::new()
        try {
            $fx = New-Fixture 'ac6-switch' $server.Url
            $second = Add-Commit $fx.Repo 'second'
            $server.Set("$($fx.First).json", 200, (New-RecordText $fx.First 'r-a'), '')
            $server.Set("$second.json", 200, (New-RecordText $second 'r-b'), '')
            [void](Invoke-TestGit $fx.Repo @('switch', '-q', '--detach', $fx.First))
            $server.Hold("$($fx.First).json")
            $run = Start-Script $syncScript @('-CheckoutRoot', $fx.Repo, '-RequestTimeoutSeconds', '60', '-TotalTimeoutSeconds', '60')
            Assert ($server.Arrived.Wait($waitMilliseconds)) 'the request did not arrive'
            [void](Invoke-TestGit $fx.Repo @('switch', '-q', '--detach', $second))
            $server.Release.Set()
            $result = Complete-Script $run
            Assert-Unresolved $fx $result 'HEAD changed while' -NoRequest
            # 途中でも版 1 を書いていない（書き手は、書いた pin ごとに 1 行出す）。
            Assert (-not $result.Output.Contains('r-a')) "A wrote its pin: $($result.Output)"
            Assert-Pinned $fx (Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo }) $second 'r-b' 1
        }
        finally { $server.Dispose() }
    }

    Test-Case 'AC6 a waiting sync reads HEAD after it has the lock' {
        $fx = New-Fixture 'ac6-wait'
        $second = Add-Commit $fx.Repo 'second'
        Add-Record $fx $fx.First 'r-a'
        Add-Record $fx $second 'r-b'
        [void](Invoke-TestGit $fx.Repo @('switch', '-q', '--detach', $fx.First))
        $held = [IO.FileStream]::new((Join-Path $fx.Repo '.git/osm-content-pin.lock'), [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        try {
            $run = Start-Script $syncScript @('-CheckoutRoot', $fx.Repo, '-LockTimeoutSeconds', '60')
            Wait-ScriptLine $run '[content-pin] lock:'
            Assert (-not (Test-Path -LiteralPath $fx.Pin)) 'a pin was written without the lock'
            [void](Invoke-TestGit $fx.Repo @('switch', '-q', '--detach', $second))
        }
        finally { $held.Dispose() }
        $result = Complete-Script $run
        Assert-Pinned $fx $result $second 'r-b' 1
        Assert (-not $result.Output.Contains('r-a')) $result.Output
    }

    Test-Case 'AC6 a sync that cannot get the lock changes nothing and says why' {
        $fx = New-Fixture 'ac6-timeout'
        Add-Record $fx $fx.First 'r1'
        Set-OldPin $fx
        $before = [IO.File]::ReadAllText($fx.Pin)
        $held = [IO.FileStream]::new((Join-Path $fx.Repo '.git/osm-content-pin.lock'), [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        try { $result = Invoke-Script $syncScript @{ CheckoutRoot=$fx.Repo; LockTimeoutSeconds=0 } } finally { $held.Dispose() }
        Assert ($result.ExitCode -ne 0 -and $result.Output.Contains('another sync did not finish')) "exit $($result.ExitCode): $($result.Output)"
        Assert ([IO.File]::ReadAllText($fx.Pin) -ceq $before -and -not (Test-Path -LiteralPath $fx.Request)) 'something was written'
    }

    Test-Case 'AC6 worktrees of one repository do not wait for each other' {
        $fx = New-Fixture 'ac6-worktree'
        Add-Record $fx $fx.First 'r1'
        $other = Join-Path $fixtureBase 'ac6-worktree/other'
        [void](Invoke-TestGit $fx.Repo @('worktree', 'add', '-q', '--detach', $other))
        $fx2 = $fx.PSObject.Copy()
        $fx2.Pin = Join-Path $other 'unity/UserSettings/OSMContentPin.json'
        $fx2.Request = Join-Path $other 'unity/UserSettings/OSMContentAcquireRequest.json'
        $fx2.Settings = Join-Path $other 'unity/UserSettings/OSMContentOrigin.json'
        Set-Origin $fx2 $fx.Origin ''
        $held = [IO.FileStream]::new((Join-Path $fx.Repo '.git/osm-content-pin.lock'), [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        try { Assert-Pinned $fx2 (Invoke-Script $syncScript @{ CheckoutRoot=$other; LockTimeoutSeconds=0 }) $fx.First 'r1' 1 } finally { $held.Dispose() }
        Assert (-not (Test-Path -LiteralPath $fx.Pin)) 'the sync wrote into the other checkout'
    }

    # --- AC7・AC8: Editor の test と同じ見本 ---
    Test-Case 'AC7 the unresolved sample is what the writer writes, and its version is not 1' {
        $project = New-Project (Join-Path $fixtureBase 'ac7-sample')
        $result = Invoke-Script $setScript @{ ProjectPath=$project; Source='git:sample'; NoRequest=$true; Unresolved='no content is recorded for this commit. Check CI, then sync again.' }
        Assert ($result.ExitCode -eq 0) $result.Output
        $sample = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'writer-sample-unresolved.json')).Replace("`r`n", "`n")
        Assert ([IO.File]::ReadAllText((Join-Path $project 'UserSettings/OSMContentPin.json')) -ceq $sample) 'the writer output differs from the sample'
        Assert (($sample | ConvertFrom-Json).version -ne 1) 'an old reader would accept the sample'
    }

    Test-Case 'AC8 the pinned sample is what the writer writes' {
        $project = New-Project (Join-Path $fixtureBase 'ac8-sample')
        $result = Invoke-Script $setScript @{ ProjectPath=$project; Source='git:sample'; NoRequest=$true; Contents=$sampleContents }
        Assert ($result.ExitCode -eq 0) $result.Output
        $sample = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'writer-sample.json')).Replace("`r`n", "`n")
        Assert ([IO.File]::ReadAllText((Join-Path $project 'UserSettings/OSMContentPin.json')) -ceq $sample) 'the writer output differs from the sample'
    }

    # --- AC9: hook ---
    function Install-Hook([psobject]$Fx) {
        # README の手順と同じ配置。既にある hook の中身と並べる。
        $common = Join-Path $Fx.Repo '.git/osm/tools'
        [void][IO.Directory]::CreateDirectory((Join-Path $common 'ContentPin'))
        foreach ($file in 'ContentPin.psm1', 'set-content-pins.ps1', 'sync-git-content-pins.ps1', 'git-hook.sh') { [IO.File]::Copy((Join-Path $toolRoot $file), (Join-Path $common "ContentPin/$file")) }
        [IO.File]::Copy((Join-Path $toolsRoot 'content-acquire-request.ps1'), (Join-Path $common 'content-acquire-request.ps1'))
        Assert (-not [IO.File]::ReadAllText((Join-Path $common 'ContentPin/git-hook.sh')).Contains("`r")) 'git-hook.sh has CRLF'
        $line = 'sh "$(git rev-parse --git-common-dir)/osm/tools/ContentPin/git-hook.sh" "$@"'
        foreach ($hook in 'post-checkout', 'post-merge') {
            Write-Text (Join-Path $Fx.Repo ".git/hooks/$hook") "#!/bin/sh`necho before-$hook >> `"`$(git rev-parse --git-common-dir)/marks`"`n$line`necho after-$hook >> `"`$(git rev-parse --git-common-dir)/marks`"`n"
            if (-not $IsWindows) { & chmod +x (Join-Path $Fx.Repo ".git/hooks/$hook") }
        }
    }

    Test-Case 'AC9 git switch and merge sync beside an existing hook, in a version without the tools' {
        $fx = New-Fixture 'ac9-switch'
        $second = Add-Commit $fx.Repo 'second'
        Add-Record $fx $fx.First 'r-a'
        Add-Record $fx $second 'r-b'
        Install-Hook $fx
        Assert (-not (Test-Path -LiteralPath (Join-Path $fx.Repo 'tools'))) 'the checkout has the tools'
        $switch = Invoke-TestGit $fx.Repo @('switch', '-q', '-c', 'old', $fx.First)
        Assert-Pinned $fx ([pscustomobject]@{ ExitCode=$switch.ExitCode; Output=$switch.Text }) $fx.First 'r-a' 1
        $merge = Invoke-TestGit $fx.Repo @('merge', '-q', '--ff-only', 'main')
        Assert-Pinned $fx ([pscustomobject]@{ ExitCode=$merge.ExitCode; Output=$merge.Text }) $second 'r-b' 1
        $marks = [IO.File]::ReadAllLines((Join-Path $fx.Repo '.git/marks')) -join ','
        Assert ($marks -ceq 'before-post-checkout,after-post-checkout,before-post-merge,after-post-merge') "marks $marks"
    }

    Test-Case 'AC9 git switch syncs a checkout whose path has Japanese, on a console with code page 932' {
        $fx = New-Fixture 'ac9-作業 表'
        [void](Add-Commit $fx.Repo 'second')
        Add-Record $fx $fx.First 'r1'
        Install-Hook $fx
        Set-OldPin $fx
        Invoke-WithCodePage932 {
            $switch = Invoke-TestGit $fx.Repo @('switch', '-q', '--detach', $fx.First)
            Assert-Pinned $fx ([pscustomobject]@{ ExitCode=$switch.ExitCode; Output=$switch.Text }) $fx.First 'r1' 1
        }
    }

    Test-Case 'AC9 a checkout of a file does nothing' {
        $fx = New-Fixture 'ac9-file'
        Install-Hook $fx
        Write-Text (Join-Path $fx.Repo 'file.txt') "2`n"
        [void](Invoke-TestGit $fx.Repo @('checkout', '--', 'file.txt'))
        Assert ([IO.File]::ReadAllText((Join-Path $fx.Repo '.git/marks')).Contains('after-post-checkout')) 'the hook did not run'
        Assert (-not (Test-Path -LiteralPath $fx.Pin) -and -not (Test-Path -LiteralPath $fx.Request)) 'the hook synced'
    }

    Test-Case 'AC9 a failed sync does not fail git switch, and the reason is on standard error' {
        $fx = New-Fixture 'ac9-failed'
        [void](Add-Commit $fx.Repo 'second')
        Install-Hook $fx
        $switch = Invoke-TestGit $fx.Repo @('switch', '-q', '--detach', $fx.First)
        Assert-Unresolved $fx ([pscustomobject]@{ ExitCode=1; Output=$switch.Text }) 'no content is recorded'
        Assert ($switch.ExitCode -eq 0 -and $switch.Text.Contains('no content is recorded') -and $switch.Text.Contains('The sync failed')) "exit $($switch.ExitCode): $($switch.Text)"
    }

    Test-Case 'AC9 a linked worktree syncs its own project' {
        $fx = New-Fixture 'ac9-worktree'
        Add-Record $fx $fx.First 'r1'
        Install-Hook $fx
        $other = Join-Path $fixtureBase 'ac9-worktree/other'
        $added = Invoke-TestGit $fx.Repo @('worktree', 'add', '-q', '--detach', $other)
        Assert ($added.ExitCode -eq 0) $added.Text
        $pin = Get-Content -Raw -LiteralPath (Join-Path $other 'unity/UserSettings/OSMContentPin.json') | ConvertFrom-Json
        # 新しい worktree には取得元の設定が無い。
        Assert ($pin.version -eq 2 -and $pin.unresolved -match 'settings do not exist') (ConvertTo-Json $pin -Compress)
        Assert (-not (Test-Path -LiteralPath $fx.Pin)) 'the main checkout was written'
    }
}
finally {
    foreach ($name in $savedEnvironment.Keys) { [Environment]::SetEnvironmentVariable($name, $savedEnvironment[$name]) }
    if ([IO.Directory]::Exists($fixtureBase)) {
        # git の object は読み取り専用。
        foreach ($file in [IO.Directory]::EnumerateFiles($fixtureBase, '*', [IO.SearchOption]::AllDirectories)) { [IO.File]::SetAttributes($file, [IO.FileAttributes]::Normal) }
        [IO.Directory]::Delete($fixtureBase, $true)
    }
}

Write-Host "CONTENT_PIN_TESTS total=$($names.Count) passed=$($names.Count - $failures.Count) failed=$($failures.Count)"
if ($failures.Count -ne 0 -or $names.Count -eq 0) { exit 1 }
exit 0

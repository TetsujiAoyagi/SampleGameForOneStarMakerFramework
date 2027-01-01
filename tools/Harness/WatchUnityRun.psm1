Set-StrictMode -Version Latest
# watch-unity-run.ps1 の、引数の受け渡しと「自分の run の Unity だけを止める」手順。
# process の読み取りと Terminate は呼び手が渡す（offline の test が差し替える口）。

if (-not ('OsmWatch.NativeArgv' -as [type])) {
    Add-Type -Namespace OsmWatch -Name NativeArgv -MemberDefinition @'
[DllImport("shell32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
public static extern IntPtr CommandLineToArgvW(string lpCmdLine, out int pNumArgs);
[DllImport("kernel32.dll")]
public static extern IntPtr LocalFree(IntPtr hMem);
public static string[] Split(string commandLine) {
    int count;
    IntPtr argv = CommandLineToArgvW(commandLine, out count);
    if (argv == IntPtr.Zero) { throw new System.ComponentModel.Win32Exception(); }
    try {
        var result = new string[count];
        for (int i = 0; i < count; i++) { result[i] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv, i * IntPtr.Size)); }
        return result;
    } finally { LocalFree(argv); }
}
'@
}

function ConvertTo-WindowsArgument {
    # 1 つの引数を、CommandLineToArgvW（.NET と pwsh の argv の分け方）で同じ 1 つに戻る形に quote する。
    param([AllowEmptyString()] [string]$Value)
    if ($Value.Length -gt 0 -and $Value.IndexOfAny([char[]]" `t`n`v`"") -lt 0) { return $Value }
    $sb = [Text.StringBuilder]::new('"')
    $slashes = 0
    foreach ($c in $Value.ToCharArray()) {
        if ($c -eq '\') { $slashes++; continue }
        if ($c -eq '"') { [void]$sb.Append([char]'\', 2 * $slashes + 1); [void]$sb.Append('"') }
        else { if ($slashes -gt 0) { [void]$sb.Append([char]'\', $slashes) }; [void]$sb.Append($c) }
        $slashes = 0
    }
    if ($slashes -gt 0) { [void]$sb.Append([char]'\', 2 * $slashes) }
    [void]$sb.Append('"')
    return $sb.ToString()
}

function Join-WindowsArguments {
    param([AllowEmptyCollection()] [string[]]$Arguments)
    return (@($Arguments | ForEach-Object { ConvertTo-WindowsArgument $_ }) -join ' ')
}

function Split-WindowsCommandLine {
    param([string]$CommandLine)
    if (-not $CommandLine) { return @() }
    return [OsmWatch.NativeArgv]::Split($CommandLine)
}

function Get-ArgumentValue([string[]]$Argv, [string]$Name) {
    # 名前つきの引数の値。無いか 2 回以上あれば $null（どちらの値か決められない）。
    $values = @(for ($i = 1; $i -lt $Argv.Count - 1; $i++) { if ([string]::Equals($Argv[$i], $Name, [StringComparison]::OrdinalIgnoreCase)) { $Argv[$i + 1] } })
    if ($values.Count -ne 1) { return $null }
    return $values[0]
}

function Test-SamePath([string]$Left, [string]$Right) {
    if (-not $Left -or -not $Right) { return $false }
    try { return [string]::Equals([IO.Path]::GetFullPath($Left).TrimEnd('\'), [IO.Path]::GetFullPath($Right).TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase) }
    catch { return $false }
}

function Get-OwnedUnityIdentity {
    # CIM の Win32_Process が、この run の Unity かを確かめる。確かめられれば identity、だめなら理由を返す。
    # 名前・親（runner の pwsh）・-projectPath と -testResults の完全一致・作成時刻（run の開始と runner の作成より後）。
    param(
        [Parameter(Mandatory)] $Process,
        [Parameter(Mandatory)] [string]$ProcessName,
        [Parameter(Mandatory)] [int]$RunnerPid,
        [Parameter(Mandatory)] [DateTime]$RunnerCreatedUtc,
        [Parameter(Mandatory)] [string]$ProjectPath,
        [Parameter(Mandatory)] [string]$XmlPath,
        [Parameter(Mandatory)] [DateTime]$RunStartedUtc
    )
    $reasons = [Collections.Generic.List[string]]::new()
    if (-not [string]::Equals([string]$Process.Name, $ProcessName, [StringComparison]::OrdinalIgnoreCase)) { $reasons.Add("name $($Process.Name)") }
    if ([int]$Process.ParentProcessId -ne $RunnerPid) { $reasons.Add("parent $($Process.ParentProcessId)") }
    $argv = @()
    try { $argv = @(Split-WindowsCommandLine ([string]$Process.CommandLine)) } catch { $reasons.Add('command line unreadable') }
    if (-not (Test-SamePath (Get-ArgumentValue $argv '-projectPath') $ProjectPath)) { $reasons.Add('-projectPath does not match') }
    if (-not (Test-SamePath (Get-ArgumentValue $argv '-testResults') $XmlPath)) { $reasons.Add('-testResults does not match') }
    $created = $null
    if ($null -eq $Process.CreationDate) { $reasons.Add('no creation date') }
    else {
        $created = ([DateTime]$Process.CreationDate).ToUniversalTime()
        if ($created -lt $RunStartedUtc.AddSeconds(-1) -or $created -lt $RunnerCreatedUtc) { $reasons.Add("created $($created.ToString('o'))") }
    }
    if ($reasons.Count -gt 0) { return [pscustomobject]@{ Verified = $false; Reasons = @($reasons); Identity = $null } }
    return [pscustomobject]@{ Verified = $true; Reasons = @(); Identity = [pscustomobject]@{
        Pid = [int]$Process.ProcessId; Name = [string]$Process.Name; ParentPid = [int]$Process.ParentProcessId
        Created = $created; CommandLine = [string]$Process.CommandLine } }
}

function Test-SameIdentity($Identity, $Process) {
    if ($null -eq $Process -or $null -eq $Process.CreationDate) { return $false }
    return [int]$Process.ProcessId -eq $Identity.Pid -and
        [string]::Equals([string]$Process.Name, $Identity.Name, [StringComparison]::OrdinalIgnoreCase) -and
        [int]$Process.ParentProcessId -eq $Identity.ParentPid -and
        ([DateTime]$Process.CreationDate).ToUniversalTime() -eq $Identity.Created -and
        [string]::Equals([string]$Process.CommandLine, $Identity.CommandLine, [StringComparison]::Ordinal)
}

function Write-StallNote([string]$Path, $Note) {
    [IO.File]::WriteAllText($Path, ($Note | ConvertTo-Json -Depth 8), [Text.UTF8Encoding]::new($false))
}

function Invoke-OwnedUnityStop {
    # README の停止規則の手順。確かめた Unity の CPU 時間を SampleSeconds あけて 2 回読み、2 回目の前に
    # identity を読み直して同じ時だけ Terminate する。止める要求は Terminate の前に note に残し、結果を同じ note に書き足す。
    # 戻り値の Outcome: natural-exit（sample の間に自然に終わった）・identity-changed・terminate-failed・
    # stop-not-confirmed（Terminate の後も生きている）・stopped。stopped 以外では追加で何も止めない。
    param(
        [Parameter(Mandatory)] $First,
        [Parameter(Mandatory)] $Identity,
        [Parameter(Mandatory)] [scriptblock]$GetProcess,
        [Parameter(Mandatory)] [scriptblock]$Terminate,
        [Parameter(Mandatory)] [string]$NotePath,
        [Parameter(Mandatory)] [System.Collections.IDictionary]$NoteBase,
        [int]$SampleSeconds = 30,
        [int]$ConfirmSeconds = 60
    )
    $cpu1 = [long]$First.KernelModeTime + [long]$First.UserModeTime
    $threads1 = $First.ThreadCount
    if ($SampleSeconds -gt 0) { Start-Sleep -Seconds $SampleSeconds }
    $second = & $GetProcess $Identity.Pid
    if ($null -eq $second) { return [pscustomobject]@{ Outcome = 'natural-exit'; Note = $null } }
    $note = [ordered]@{}
    foreach ($k in $NoteBase.Keys) { $note[$k] = $NoteBase[$k] }
    $note.pid = $Identity.Pid; $note.parentRunnerPid = $Identity.ParentPid; $note.commandLine = $Identity.CommandLine
    $note.created = $Identity.Created.ToString('o')
    if (-not (Test-SameIdentity $Identity $second)) {
        $note.kind = 'stall-not-stopped'; $note.reason = 'sample の間に identity が変わった（PID の再利用の恐れ）'
        $note.secondSample = [ordered]@{ pid = $second.ProcessId; name = $second.Name; parent = $second.ParentProcessId; commandLine = $second.CommandLine
            created = $(if ($null -ne $second.CreationDate) { ([DateTime]$second.CreationDate).ToUniversalTime().ToString('o') } else { $null }) }
        Write-StallNote $NotePath $note
        return [pscustomobject]@{ Outcome = 'identity-changed'; Note = $note }
    }
    $cpu2 = [long]$second.KernelModeTime + [long]$second.UserModeTime
    $note.kind = 'forced-stop-after-xml-complete'
    $note.state = 'terminate-requested'
    $note.requestedAt = [DateTimeOffset]::UtcNow.ToString('o')
    $note.threadCount = [ordered]@{ first = $threads1; second = $second.ThreadCount }
    $note.cpuTime100ns = [ordered]@{ first = $cpu1; second = $cpu2; delta = ($cpu2 - $cpu1); sampleSeconds = $SampleSeconds }
    $note.stepNote = 'Terminate で止めた process は exit 0 になり step が status=passed になりうる。自然終了の証明ではない。証拠に使えるかは、tools/Harness/README.md の「止めた run を証拠に使う条件」で決める。'
    Write-StallNote $NotePath $note
    $returnValue = $null
    try { $returnValue = (& $Terminate $second).ReturnValue }
    catch { $note.terminateError = $_.Exception.Message }
    $note.terminateReturn = $returnValue
    if ($null -eq $returnValue -or [int]$returnValue -ne 0) {
        $note.state = 'terminate-failed'
        Write-StallNote $NotePath $note
        return [pscustomobject]@{ Outcome = 'terminate-failed'; Note = $note }
    }
    # 止まった事は CIM で確かめる（同じ identity の process が居なくなる）。
    $deadline = [DateTime]::UtcNow.AddSeconds($ConfirmSeconds)
    $gone = $false
    while ($true) {
        $after = & $GetProcess $Identity.Pid
        if ($null -eq $after -or -not (Test-SameIdentity $Identity $after)) { $gone = $true; break }
        if ([DateTime]::UtcNow -ge $deadline) { break }
        Start-Sleep -Milliseconds 500
    }
    $note.state = $(if ($gone) { 'stopped' } else { 'stop-not-confirmed' })
    $note.confirmedAt = [DateTimeOffset]::UtcNow.ToString('o')
    Write-StallNote $NotePath $note
    return [pscustomobject]@{ Outcome = $note.state; Note = $note }
}

Export-ModuleMember -Function ConvertTo-WindowsArgument, Join-WindowsArguments, Split-WindowsCommandLine, Get-OwnedUnityIdentity,
    Test-SameIdentity, Write-StallNote, Invoke-OwnedUnityStop

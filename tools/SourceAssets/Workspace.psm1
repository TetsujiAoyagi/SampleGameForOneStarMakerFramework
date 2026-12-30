#requires -Version 7.4
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'GitCheckout.psm1')
Import-Module (Join-Path $PSScriptRoot 'SvnCheckout.psm1')

# ディスクに在る名前の綴りへ揃える。Git の探索の上限は文字列で比べられるので、
# 大小文字や短い名前（8.3 形式）の違いが残ると、上限が効かずに外側を見つける。
function Get-ActualPath {
    param([string]$Path)
    $actual = [IO.Path]::GetPathRoot($Path).ToUpperInvariant()
    foreach ($element in $Path.Substring($actual.Length).Split('\', [StringSplitOptions]::RemoveEmptyEntries)) {
        $actual = @([IO.DirectoryInfo]::new($actual).GetFileSystemInfos($element))[0].FullName
    }
    $actual
}

# 保存先を検査し、親と名前を返す。ここまでは何も書かない。
function Resolve-NewDestination {
    param([Parameter(Mandatory)][string]$Destination)
    $full = [IO.Path]::GetFullPath($Destination, (Get-Location -PSProvider FileSystem).ProviderPath).TrimEnd('\')
    if ($full -notmatch '^[A-Za-z]:\\.' -or [IO.DriveInfo]::new($full.Substring(0, 1)).DriveType -eq [IO.DriveType]::Network) {
        throw "保存先は、このPCのローカルディスクの新しいフォルダにしてください: $full"
    }
    $parent = [IO.Path]::GetDirectoryName($full)
    $name = [IO.Path]::GetFileName($full)
    if ($name.IndexOfAny([IO.Path]::GetInvalidFileNameChars()) -ge 0) { throw "保存先の名前を使えません: $name" }
    if (@($full.Split('\') | Where-Object { $_ -in '.git', '.svn' }).Count) { throw "VCS の管理領域の中には保存できません: $full" }
    if ([IO.Path]::Exists($full)) { throw "保存先が既に在ります。変更していません。新しい名前を指定してください: $full" }
    if (-not [IO.Directory]::Exists($parent)) { throw "保存先の親フォルダが在りません: $parent" }
    $parent = Get-ActualPath $parent
    Assert-NotManagedOutside $parent $name
    [pscustomobject]@{ Parent = $parent; Name = $name; FullName = [IO.Path]::Combine($parent, $name) }
}

# 保存先が、外側の作業コピーの管理している名前でない事を確かめる。ディスクに無い名前へ公開しても、
# 外側が管理していれば、公開した内容は外側の追跡ファイルの変更に見える。
function Assert-NotManagedOutside {
    param([string]$Parent, [string]$Name)
    $outers = [Collections.Generic.List[object]]::new()
    for ($folder = $Parent; $folder; $folder = [IO.Path]::GetDirectoryName($folder)) {
        # 入れ子の Git は、それぞれが自分の index で同じ場所を管理し得るので、全部を調べる。
        if ([IO.Path]::Exists([IO.Path]::Combine($folder, '.git'))) { $outers.Add(@('git', $folder)) }
        # SVN は、入れ子の内側の作業コピーが配下を受け持ち、外側の status もそれに従う。最寄りだけでよい。
        if ([IO.Path]::Exists([IO.Path]::Combine($folder, '.svn')) -and 'svn' -notin @($outers | ForEach-Object { $_[0] })) { $outers.Add(@('svn', $folder)) }
    }
    foreach ($outer in $outers) {
        $vcs, $folder = $outer
        try { $managed = $vcs -eq 'git' ? (Find-GitManagedPath $folder ([IO.Path]::Combine($Parent, $Name))) : (Find-SvnManagedPath $Parent $Name) }
        catch {
            throw "保存先の外側の作業コピー（$folder）を調べられないので、取得の前に止めました。$vcs のクライアントを導入するか、作業コピーの外の保存先を指定してください。原因: $($_.Exception.Message)"
        }
        if ($managed) { throw "保存先と同じ名前を、外側の作業コピー（$folder）が管理しています: $managed。別の保存先を指定してください。" }
    }
}

# 定義のファイルから親をたどり、最寄りの作業コピーと、その管理領域を返す。
# Git の管理領域は Git に聞く。git worktree で作った作業コピーでは、.git はフォルダでなくファイルである。
function Find-Workspace {
    param([Parameter(Mandatory)][string]$ConfigPath, [Parameter(Mandatory)][string]$Vcs)
    for ($folder = [IO.Path]::GetDirectoryName($ConfigPath); $folder; $folder = [IO.Path]::GetDirectoryName($folder)) {
        $kinds = @('git', 'svn' | Where-Object { [IO.Path]::Exists([IO.Path]::Combine($folder, ".$_")) })
        if (-not $kinds.Count) { continue }
        if ($Vcs -cnotin $kinds) { throw "定義の source.vcs は $Vcs ですが、定義が入っている作業コピーは $($kinds -join '、') です: $folder" }
        $root = Get-ActualPath $folder
        return [pscustomobject]@{ Root = $root; Admin = $Vcs -ceq 'git' ? (Get-GitAdminFolder $root) : [IO.Path]::Combine($root, '.svn') }
    }
    throw "定義が、作業コピーの中に在りません。取得した作業コピーに入っている定義を -Config に渡してください: $ConfigPath"
}

# 取得した時の職種と場所。管理領域に置くので、status に出ず、commit もされない。
# 範囲は書かない。範囲の正本は、Git では sparse-checkout の規則、SVN では各フォルダの深さで、写すとずれる。
function Write-WorkspaceRecord {
    param([Parameter(Mandatory)][string]$Admin, [Parameter(Mandatory)][string]$Role, [Parameter(Mandatory)][string]$ProfileName)
    [IO.File]::WriteAllText([IO.Path]::Combine($Admin, 'source-assets.json'), (ConvertTo-Json ([ordered]@{ version = 1; role = $Role; profile = $ProfileName })) + "`n")
}

# 無い時と、壊れている時は、何も返さない。どちらも、職種と場所をもう一度渡してもらえば済む。
function Read-WorkspaceRecord {
    param([Parameter(Mandatory)][string]$Admin)
    try { $record = ConvertFrom-Json ([IO.File]::ReadAllText([IO.Path]::Combine($Admin, 'source-assets.json'))) -AsHashtable } catch { return }
    if ($record -is [Collections.IDictionary] -and $record['version'] -eq 1 -and $record['role'] -is [string] -and $record['role'] -and $record['profile'] -is [string] -and $record['profile']) {
        [pscustomobject]@{ Role = $record['role']; ProfileName = $record['profile'] }
    }
}

# 渡したパスと、その親の位置に今在る物を返す。普通に辿れる親のフォルダ（名前の綴りも同じ物）は返さない。
# Path は物が在る位置、Target は渡したパス、Kind は File・Folder・Link。Link（junction など）の先は辿らない。
# 在ってよい物かどうかは、VCS で違うので、ここでは決めない。
function Get-PathEntry {
    param([Parameter(Mandatory)][string]$Root, [Parameter(Mandatory)][AllowEmptyCollection()][string[]]$Paths)
    $listed = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($target in $Paths) {
        $elements = $target.Split('/'); $parent = ''
        for ($i = 0; $i -lt $elements.Count; $i++) {
            $names = $null
            if (-not $listed.TryGetValue($parent, [ref]$names)) {
                $names = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::OrdinalIgnoreCase)
                foreach ($entry in [IO.DirectoryInfo]::new([IO.Path]::Combine($Root, $parent)).EnumerateFileSystemInfos()) { $names[$entry.Name] = $entry }
                $listed.Add($parent, $names)
            }
            $found = $null
            if (-not $names.TryGetValue($elements[$i], [ref]$found)) { break }
            $kind = $found.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint) ? 'Link' : ($found -is [IO.DirectoryInfo] ? 'Folder' : 'File')
            $path = $parent ? "$parent/$($elements[$i])" : $elements[$i]
            $isTarget = $i -eq $elements.Count - 1
            $sameName = $found.Name -ceq $elements[$i]
            if ($isTarget -or $kind -cne 'Folder' -or -not $sameName) {
                [pscustomobject]@{ Target = $target; Path = $path; Kind = $kind; IsTarget = $isTarget; SameName = $sameName }
            }
            if ($kind -cne 'Folder') { break }
            $parent = $path
        }
    }
}

# 保存先と同じ親に作る。同じボリュームなら、公開は 1 回の移動で済む。
# 名前を . で始めるのは、途中の内容を Editor に import させないためである（例: Unity）。
function New-WorkArea {
    param([Parameter(Mandatory)]$Destination)
    $area = [IO.Path]::Combine($Destination.Parent, '.sa-' + [Guid]::NewGuid().ToString('N').Substring(0, 12))
    if ([IO.Path]::Exists($area)) { throw "一時領域の名前が重なりました: $area" }
    [IO.Directory]::CreateDirectory($area).FullName
}

# 配下のファイルを、隠しファイルも含めて列挙する。リンクは辿らず、それ自身を 1 個のファイルと数える。
function Get-LocalFile {
    param([string]$Root, [string]$Exclude = '')
    $pending = [Collections.Generic.Stack[IO.DirectoryInfo]]::new()
    $pending.Push([IO.DirectoryInfo]::new($Root))
    while ($pending.Count) {
        $folder = $pending.Pop()
        foreach ($entry in $folder.EnumerateFileSystemInfos()) {
            if ($Exclude -and $folder.FullName -eq $Root -and $entry.Name -eq $Exclude) { continue }
            if ($entry -is [IO.DirectoryInfo] -and -not $entry.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) { $pending.Push($entry) }
            else { $entry }
        }
    }
}

function Assert-ExpectedFile {
    param([Parameter(Mandatory)][string]$Area, [Parameter(Mandatory)][string[]]$Expected, [Parameter(Mandatory)][string]$AdminFolder)
    $actual = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($file in Get-LocalFile $Area $AdminFolder) { [void]$actual.Add([IO.Path]::GetRelativePath($Area, $file.FullName).Replace('\', '/')) }
    $missing = @($Expected | Where-Object { -not $actual.Contains($_) })
    $actual.ExceptWith($Expected)
    $problems = @()
    if ($missing.Count) { $problems += "不足 $($missing.Count) 件: $(@($missing | Select-Object -First 10) -join '、')" }
    if ($actual.Count) { $problems += "余分 $($actual.Count) 件: $(@($actual | Select-Object -First 10) -join '、')" }
    if ($problems) { throw "取得したファイルが選択と一致しません。$($problems -join '。')" }
}

# 直前まで動いていたクライアントや、フォルダを見張る常駐 process が handle を離すまで、短く待つ。
function Invoke-WithRetry {
    param([scriptblock]$Action)
    for ($attempt = 1; ; $attempt++) {
        try { & $Action; return }
        catch {
            $cause = $_.Exception.GetBaseException()
            if ($attempt -ge 10 -or -not ($cause -is [IO.IOException] -or $cause -is [UnauthorizedAccessException])) { throw }
            Start-Sleep -Milliseconds 200
        }
    }
}

# この移動の成功が、取得の確定点である。後に失敗し得る処理を置かない。
function Publish-WorkArea {
    param([Parameter(Mandatory)][string]$Area, [Parameter(Mandatory)]$Destination)
    $target = $Destination.FullName
    Invoke-WithRetry {
        if ([IO.Path]::Exists($target)) { throw [InvalidOperationException]::new("取得の間に保存先が作られました。変更していません: $target") }
        [IO.Directory]::Move($Area, $target)
    }
}

# 自分が作った一時領域だけを消す。消せなければ、その場所を返す。
function Remove-WorkArea {
    param([Parameter(Mandatory)][string]$Area)
    if (-not [IO.Directory]::Exists($Area)) { return }
    try {
        Invoke-WithRetry {
            # Git と SVN は管理ファイルを読み取り専用で置き、そのままでは消せない。
            foreach ($file in Get-LocalFile $Area) {
                if ($file.Attributes.HasFlag([IO.FileAttributes]::ReadOnly)) { $file.Attributes = $file.Attributes -band -bnot [IO.FileAttributes]::ReadOnly }
            }
            [IO.Directory]::Delete($Area, $true)
        }
    }
    catch { $Area }
}

Export-ModuleMember -Function Resolve-NewDestination, New-WorkArea, Assert-ExpectedFile, Publish-WorkArea, Remove-WorkArea,
    Find-Workspace, Write-WorkspaceRecord, Read-WorkspaceRecord, Get-PathEntry

#requires -Version 7.4
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# 設定から「何を取るか」を決める。VCS もディスク上の素材も見ない。
# 名前とパスは大文字小文字を区別するので、PowerShell の既定の比較（区別しない）を使わない。

function Get-JsonMember {
    param([Text.Json.JsonElement]$Element, [string]$Where, [string[]]$Required, [string[]]$Optional = @())
    if ($Element.ValueKind -ne [Text.Json.JsonValueKind]::Object) { throw "$Where はオブジェクトで書いてください。" }
    $members = [Collections.Generic.SortedDictionary[string, Text.Json.JsonElement]]::new([StringComparer]::Ordinal)
    foreach ($property in $Element.EnumerateObject()) {
        if (-not $property.Name.Trim()) { throw "$Where に空の名前が在ります。" }
        if ($members.ContainsKey($property.Name)) { throw "$Where に同じキー '$($property.Name)' が 2 つ在ります。" }
        $members.Add($property.Name, $property.Value)
    }
    if ($Required) {
        foreach ($name in $members.Keys) {
            if ($name -cnotin $Required -and $name -cnotin $Optional) { throw "$Where に未知の項目 '$name' が在ります。" }
        }
        foreach ($name in $Required) { if (-not $members.ContainsKey($name)) { throw "$Where に '$name' が在りません。" } }
    }
    elseif ($members.Count -eq 0) { throw "$Where が空です。" }
    , $members
}

function Get-JsonString {
    param([Text.Json.JsonElement]$Element, [string]$Where)
    if ($Element.ValueKind -ne [Text.Json.JsonValueKind]::String) { throw "$Where は文字列で書いてください。" }
    $value = $Element.GetString()
    if (-not $value.Trim()) { throw "$Where が空です。" }
    $value
}

function Get-JsonStringList {
    param([Text.Json.JsonElement]$Element, [string]$Where, [switch]$AllowEmpty)
    if ($Element.ValueKind -ne [Text.Json.JsonValueKind]::Array) { throw "$Where は文字列の配列で書いてください。" }
    $values = [Collections.Generic.List[string]]::new()
    foreach ($item in $Element.EnumerateArray()) { $values.Add((Get-JsonString $item $Where)) }
    if (-not $AllowEmpty -and $values.Count -eq 0) { throw "$Where が空です。" }
    , $values.ToArray()
}

function Assert-SourcePath {
    param([string]$Path, [string]$Where)
    $reason = $null
    if ($Path -match '[\x00-\x1f\\:]' -or $Path.StartsWith('/')) { $reason = '取得元の中の相対パスを / 区切りで書いてください' }
    else {
        $body = $Path.EndsWith('/') ? $Path.Substring(0, $Path.Length - 1) : $Path
        foreach ($element in $body.Split('/')) {
            if ($element -ceq '' -or $element -ceq '.' -or $element -ceq '..') { $reason = '空の要素、. と .. は使えません' }
            # Windows は末尾の点と空白を落とすので、'.git.' も管理領域を指す。
            elseif ($element.TrimEnd('.', ' ') -in '.git', '.svn') { $reason = '管理領域は選べません' }
        }
    }
    if ($reason) { throw "$Where のパス '$Path' を使えません（$reason）。" }
}

function Get-SourceDefinition {
    param([Text.Json.JsonElement]$Element)
    $members = Get-JsonMember $Element 'source' @('vcs', 'url') @('branch')
    $vcs = Get-JsonString $members['vcs'] 'source.vcs'
    if ($vcs -cnotin 'git', 'svn') { throw "source.vcs は git か svn です: '$vcs'" }

    $url = Get-JsonString $members['url'] 'source.url'
    $uri = $null
    if ($url -cnotmatch '^(file:///|https://)' -or -not [Uri]::TryCreate($url, [UriKind]::Absolute, [ref]$uri)) {
        throw 'source.url は file:/// か https:// の URL です。'
    }
    # URL は結果に表示する。資格情報を持ち得る部分を受け付けない。
    if ($uri.UserInfo -or $url -match '[?#\x00-\x20]') { throw 'source.url に資格情報、?、#、空白を含めないでください。' }

    $branch = $null
    if ($vcs -ceq 'git') {
        if (-not $members.ContainsKey('branch')) { throw 'Git の source には branch が要ります。' }
        $branch = Get-JsonString $members['branch'] 'source.branch'
        # git check-ref-format の規則。VCS を呼ぶ前に、引数や glob として読まれる名前も含めて拒む。
        if ($branch -cmatch '[\x00-\x20\x7f~^:?*\[\\]|\.\.|@\{|//|^[-/]|[/.]$|(^|/)\.|\.lock(/|$)|^@$|^HEAD$') {
            throw "source.branch の名前を使えません: '$branch'"
        }
    }
    elseif ($members.ContainsKey('branch')) { throw 'SVN の source に branch は使いません。url でフォルダを指してください。' }
    [pscustomobject]@{ Vcs = $vcs; Url = $url.TrimEnd('/'); Branch = $branch }
}

function Assert-NoGroupCycle {
    param($Groups)
    $done = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    function Visit([string]$Name, [string[]]$Trail) {
        if ($Name -cin $Trail) { throw "groups の requires が循環しています: $(($Trail + $Name) -join ' > ')" }
        if ($done.Contains($Name)) { return }
        foreach ($next in $Groups[$Name].Requires) { Visit $next ($Trail + $Name) }
        [void]$done.Add($Name)
    }
    foreach ($name in $Groups.Keys) { Visit $name @() }
}

function Read-SourceAssetConfig {
    param([Parameter(Mandatory)][string]$Path)
    $text = [IO.File]::ReadAllText($Path, [Text.UTF8Encoding]::new($false, $true))
    try { $document = [Text.Json.JsonDocument]::Parse($text) }
    catch { throw "設定を JSON として読めません: $($_.Exception.InnerException ? $_.Exception.InnerException.Message : $_.Exception.Message)" }
    try {
        $root = Get-JsonMember $document.RootElement '設定' @('version', 'source', 'roles', 'groups')
        if ($root['version'].GetRawText() -cne '1') { throw '設定の version は 1 だけに対応しています。' }
        $source = Get-SourceDefinition $root['source']

        $groups = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
        $groupElements = Get-JsonMember $root['groups'] 'groups'
        foreach ($name in $groupElements.Keys) {
            $members = Get-JsonMember $groupElements[$name] "groups.$name" @('paths') @('requires')
            $paths = Get-JsonStringList $members['paths'] "groups.$name.paths"
            foreach ($item in $paths) { Assert-SourcePath $item "groups.$name" }
            $requires = [string[]]@()
            if ($members.ContainsKey('requires')) { $requires = Get-JsonStringList $members['requires'] "groups.$name.requires" -AllowEmpty }
            $groups.Add($name, [pscustomobject]@{ Paths = $paths; Requires = $requires })
        }
        foreach ($name in $groups.Keys) {
            foreach ($next in $groups[$name].Requires) {
                if (-not $groups.ContainsKey($next)) { throw "groups.$name の requires が、未定義のグループ '$next' を指しています。" }
            }
        }
        Assert-NoGroupCycle $groups

        $roles = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
        $roleElements = Get-JsonMember $root['roles'] 'roles'
        foreach ($role in $roleElements.Keys) {
            $profiles = [Collections.Generic.SortedDictionary[string, string[]]]::new([StringComparer]::Ordinal)
            $profileElements = Get-JsonMember $roleElements[$role] "roles.$role"
            foreach ($name in $profileElements.Keys) {
                $list = Get-JsonStringList $profileElements[$name] "roles.$role.$name"
                foreach ($group in $list) {
                    if (-not $groups.ContainsKey($group)) { throw "roles.$role.$name が、未定義のグループ '$group' を指しています。" }
                }
                $profiles.Add($name, $list)
            }
            $roles.Add($role, $profiles)
        }
        [pscustomobject]@{ Source = $source; Roles = $roles; Groups = $groups }
    }
    finally { $document.Dispose() }
}

# plan と checkout が共に使う唯一の選択。パスごとに、どのグループを経て選ばれたかを残す。
function Resolve-SourceSelection {
    param([Parameter(Mandatory)]$Config, [Parameter(Mandatory)][string]$Role, [Parameter(Mandatory)][string]$ProfileName)
    if (-not $Config.Roles.ContainsKey($Role)) { throw "職種 '$Role' は設定に在りません。在るのは: $($Config.Roles.Keys -join ', ')" }
    $profiles = $Config.Roles[$Role]
    if (-not $profiles.ContainsKey($ProfileName)) { throw "職種 '$Role' に設定 '$ProfileName' は在りません。在るのは: $($profiles.Keys -join ', ')" }

    $selected = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
    $visited = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $queue = [Collections.Generic.Queue[object]]::new()
    foreach ($group in $profiles[$ProfileName]) { $queue.Enqueue(@($group, "$Role/$ProfileName > $group")) }
    while ($queue.Count) {
        $group, $reason = $queue.Dequeue()
        # 複数の経路で届くグループは、最初に届いた経路だけを理由に残す。
        if (-not $visited.Add($group)) { continue }
        foreach ($path in $Config.Groups[$group].Paths) {
            if (-not $selected.ContainsKey($path)) { $selected.Add($path, [Collections.Generic.List[string]]::new()) }
            if (-not $selected[$path].Contains($reason)) { $selected[$path].Add($reason) }
        }
        foreach ($next in $Config.Groups[$group].Requires) { $queue.Enqueue(@($next, "$reason > $next")) }
    }
    foreach ($path in $selected.Keys) {
        [pscustomobject]@{ Path = $path; IsFolder = $path.EndsWith('/'); Reasons = $selected[$path].ToArray() }
    }
}

# 選択フォルダの下に在る選択は、フォルダ側の 1 回の取得に含める。
function Get-MinimalSelection {
    param([Parameter(Mandatory)][object[]]$Selection)
    $folders = @($Selection | Where-Object IsFolder)
    foreach ($item in $Selection) {
        $covered = $false
        foreach ($folder in $folders) {
            if ($item.Path -cne $folder.Path -and $item.Path.StartsWith($folder.Path, [StringComparison]::Ordinal)) { $covered = $true; break }
        }
        if (-not $covered) { $item }
    }
}

# 固定した版の一覧から、展開されるはずのファイルを導く。取得後の実ファイルとの照合の基準になる。
# Folders は末尾の / を付けない名前。
function Get-ExpectedFile {
    param(
        [Parameter(Mandatory)][object[]]$Selection,
        [Parameter(Mandatory)][AllowEmptyCollection()][Collections.Generic.HashSet[string]]$Files,
        [Parameter(Mandatory)][AllowEmptyCollection()][Collections.Generic.HashSet[string]]$Folders
    )
    $problems = [Collections.Generic.List[string]]::new()
    $expected = [Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
    foreach ($item in $Selection) {
        $name = $item.Path.TrimEnd('/')
        if ($item.IsFolder) {
            if ($Files.Contains($name)) { $problems.Add("$($item.Path)（フォルダの指定だが、取得元ではファイル）"); continue }
            if (-not $Folders.Contains($name)) { $problems.Add("$($item.Path)（取得元に無い）"); continue }
            $count = 0
            foreach ($file in $Files) {
                if ($file.StartsWith($item.Path, [StringComparison]::Ordinal)) { [void]$expected.Add($file); $count++ }
            }
            if ($count -eq 0) { $problems.Add("$($item.Path)（ファイルが 1 件も無い）") }
        }
        elseif ($Files.Contains($name)) { [void]$expected.Add($name) }
        elseif ($Folders.Contains($name)) { $problems.Add("$name（ファイルの指定だが、取得元ではフォルダ。フォルダは末尾に / を付ける）") }
        else { $problems.Add("$name（取得元に無い）") }
    }
    if ($problems.Count) { throw "選択したパスを取得できません: $($problems -join '、')" }
    , [string[]]$expected
}

Export-ModuleMember -Function Read-SourceAssetConfig, Resolve-SourceSelection, Get-MinimalSelection, Get-ExpectedFile

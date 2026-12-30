#requires -Version 7.4
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# 設定の JSON を読み、名前・パス・場所の雛形・組を確かめる。VCS もディスク上の素材も見ない。
# パスの書式（末尾の / と /*、{変数}）を解釈するのはここだけで、外へは種類と名前に分けた値を渡す。
# 名前とパスは大文字小文字を区別するので、PowerShell の既定の比較（区別しない）を使わない。
# 名前やパスをキーにした辞書は、.Keys・.Values・.Count でなく get_Keys()・get_Values()・get_Count() で読む。PowerShell は、
# 同じ名前のキー（職種 'Keys'、取得元の根のファイル 'Values' など）が在ると、一覧ではなくそのキーの値を返す。ほかの module も同じ。

function Get-JsonMember {
    param([Text.Json.JsonElement]$Element, [string]$Where, [string[]]$Required = @(), [string[]]$Optional = @())
    if ($Element.ValueKind -ne [Text.Json.JsonValueKind]::Object) { throw "$Where はオブジェクトで書いてください。" }
    $members = [Collections.Generic.SortedDictionary[string, Text.Json.JsonElement]]::new([StringComparer]::Ordinal)
    foreach ($property in $Element.EnumerateObject()) {
        if (-not $property.Name.Trim()) { throw "$Where に空の名前が在ります。" }
        if ($members.ContainsKey($property.Name)) { throw "$Where に同じキー '$($property.Name)' が 2 つ在ります。" }
        $members.Add($property.Name, $property.Value)
    }
    if ($Required.Count -or $Optional.Count) {
        foreach ($name in $members.get_Keys()) {
            if ($name -cnotin $Required -and $name -cnotin $Optional) { throw "$Where に未知の項目 '$name' が在ります。" }
        }
        foreach ($name in $Required) { if (-not $members.ContainsKey($name)) { throw "$Where に '$name' が在りません。" } }
    }
    elseif ($members.get_Count() -eq 0) { throw "$Where が空です。" }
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

# Name は、種類を示す末尾（/ と /*）を除いた名前。
function Assert-SourcePath {
    param([string]$Text, [string]$Name, [string]$Where)
    $reason = $null
    if ($Text -match '[\x00-\x1f\\:]' -or $Text.StartsWith('/')) { $reason = '取得元の中の相対パスを / 区切りで書いてください' }
    else {
        foreach ($element in $Name.Split('/')) {
            if ($element -ceq '' -or $element -ceq '.' -or $element -ceq '..') { $reason = '空の要素、. と .. は使えません' }
            # Windows は末尾の点と空白を落とすので、'.git.' も管理領域を指す。
            elseif ($element.TrimEnd('.', ' ') -in '.git', '.svn') { $reason = '管理領域は選べません' }
        }
    }
    if ($reason) { throw "$Where のパス '$Text' を使えません（$reason）。" }
}

function Get-VariableName {
    param([string]$Text)
    [regex]::Matches($Text, '\{([A-Za-z0-9_]+)\}') | ForEach-Object { $_.Groups[1].Value }
}

# 種類は File（ファイル 1 個）、Folder（配下の全部）、Direct（直下のファイルだけ）。
# version 1 では * { } は名前の文字なので、Direct も変数も無い。
function ConvertTo-SourcePath {
    param([string]$Text, [string]$Where, [bool]$Optional, [bool]$HasPattern)
    $kind = 'File'; $name = $Text; $variables = [string[]]@()
    if ($HasPattern -and $Text.EndsWith('/*')) { $kind = 'Direct'; $name = $Text.Substring(0, $Text.Length - 2) }
    elseif ($Text.EndsWith('/')) { $kind = 'Folder'; $name = $Text.Substring(0, $Text.Length - 1) }
    Assert-SourcePath $Text $name $Where
    if ($HasPattern) {
        if ($name.Contains('*')) { throw "$Where のパス '$Text' を使えません（* は、末尾の /* にだけ使えます）。" }
        if (($name -creplace '\{[A-Za-z0-9_]+\}', '') -match '[{}]') { throw "$Where のパス '$Text' を使えません（変数は {名前} の形で、名前は英数字と _ です）。" }
        $variables = [string[]]@(Get-VariableName $name | Sort-Object -Unique -CaseSensitive)
    }
    [pscustomobject]@{ Text = $Text; Kind = $kind; Name = $name; Variables = $variables; Optional = $Optional }
}

# 変数へ場所の値を入れる。値が入った後の文字列にも、設定に書いたパスと同じ検査を通す。
function Expand-SourcePath {
    param([Parameter(Mandatory)]$Path, [Parameter(Mandatory)][AllowEmptyCollection()][Collections.IDictionary]$Values, [string]$Where = '選択')
    if (-not $Path.Variables.Count) { return $Path }
    $text = $Path.Text; $name = $Path.Name
    foreach ($variable in $Path.Variables) { $text = $text.Replace("{$variable}", $Values[$variable]); $name = $name.Replace("{$variable}", $Values[$variable]) }
    Assert-SourcePath $text $name $Where
    [pscustomobject]@{ Text = $text; Kind = $Path.Kind; Name = $name; Variables = [string[]]@(); Optional = $Path.Optional }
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
    foreach ($name in $Groups.get_Keys()) { Visit $name @() }
}

# requires を辿り、届くグループと、そこまでの経路を返す。複数の経路で届くグループは、最初に届いた経路だけを残す。
function Get-GroupTrail {
    param([Parameter(Mandatory)]$Groups, [Parameter(Mandatory)][string[]]$Names)
    $visited = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $queue = [Collections.Generic.Queue[object]]::new()
    foreach ($name in $Names) { $queue.Enqueue(@($name, $name)) }
    while ($queue.Count) {
        $name, $trail = $queue.Dequeue()
        if (-not $visited.Add($name)) { continue }
        [pscustomobject]@{ Group = $Groups[$name]; Name = $name; Trail = $trail }
        foreach ($next in $Groups[$name].Requires) { $queue.Enqueue(@($next, "$trail > $next")) }
    }
}

# 設定名を要素に分ける。変数を持たない名前は雛形ではないので、$null を返す。
function Get-TemplateElement {
    param([string]$Name, [string]$Where)
    if ($Name -notmatch '[{}]') { return }
    $elements = $Name.Split('/')
    foreach ($element in $elements) {
        if ($element -cnotmatch '^(\{[A-Za-z0-9_]+\}|[^{}]+)\z') { throw "$Where の設定名 '$Name' を使えません（/ で区切った要素は、文字どおりの名前か {変数} 1 個です。変数の名前は英数字と _ です）。" }
    }
    $variables = @(Get-VariableName $Name)
    if (@($variables | Sort-Object -Unique -CaseSensitive).Count -ne $variables.Count) { throw "$Where の設定名 '$Name' に、同じ変数が 2 回在ります。" }
    , $elements
}

# 違う場所なら必ず違うパスになるか。まだ決まっていない変数が 1 種類だけの要素は、その値を一意に決める。
# 2 種類が残る要素（{a}{b} や {a}_{b}）は、値の切れ目が分からないので決められない。
function Test-IdentifyingPath {
    param($Path, [string[]]$Variables)
    $open = [Collections.Generic.HashSet[string]]::new($Variables, [StringComparer]::Ordinal)
    do {
        $before = $open.Count
        foreach ($element in $Path.Name.Split('/')) {
            $left = @(Get-VariableName $element | Where-Object { $open.Contains($_) } | Sort-Object -Unique -CaseSensitive)
            if ($left.Count -eq 1) { [void]$open.Remove($left[0]) }
        }
    } while ($open.Count -and $open.Count -lt $before)
    $open.Count -eq 0
}

# 場所の綴りを誤った時に、共通の物だけを取って成功しない事を、設定の形で保証する。
function Assert-ProfileVariable {
    param([string]$Name, $Definition, $Groups, [string]$Where)
    $variables = [string[]]@(Get-VariableName ($Definition.Elements -join '/'))
    $identified = $variables.Count -eq 0
    foreach ($step in Get-GroupTrail $Groups $Definition.Groups) {
        foreach ($path in $step.Group.Paths) {
            foreach ($variable in $path.Variables) {
                if ($variable -cnotin $variables) { throw "$Where の設定名 '$Name' では、groups.$($step.Name) のパス '$($path.Text)' の変数 {$variable} が決まりません。" }
            }
            if (-not $identified -and -not $path.Optional) { $identified = Test-IdentifyingPath $path $variables }
        }
    }
    if (-not $identified) {
        throw "$Where の設定名 '$Name' には、場所を見分ける必須のパスが要ります。変数の全部（$(@($variables | ForEach-Object { "{$_}" }) -join '、')）を含み、違う場所なら違うパスになる 1 つのパスを paths に書いてください。"
    }
}

# 設定の名前（場所）に合う定義と、変数の値を返す。固定の名前が雛形より優先する。
function Find-SourceProfile {
    param([Parameter(Mandatory)]$Profiles, [Parameter(Mandatory)][string]$Name, [Parameter(Mandatory)][string]$Where)
    if ($Profiles.ContainsKey($Name) -and $null -eq $Profiles[$Name].Elements) {
        return [pscustomobject]@{ Key = $Name; Groups = $Profiles[$Name].Groups; Values = @{} }
    }
    $parts = $Name.Split('/')
    $found = @(foreach ($key in $Profiles.get_Keys()) {
            $elements = $Profiles[$key].Elements
            if ($null -eq $elements -or $elements.Count -ne $parts.Count) { continue }
            $values = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal); $matched = $true
            for ($i = 0; $i -lt $parts.Count; $i++) {
                if ($elements[$i].StartsWith('{')) { $values.Add($elements[$i].Trim('{', '}'), $parts[$i]) }
                elseif ($elements[$i] -cne $parts[$i]) { $matched = $false }
            }
            if ($matched) { [pscustomobject]@{ Key = $key; Groups = $Profiles[$key].Groups; Values = $values } }
        })
    if (-not $found.Count) { throw "$Where に設定 '$Name' は在りません。在るのは: $($Profiles.get_Keys() -join ', ')" }
    if ($found.Count -gt 1) { throw "$Where の設定 '$Name' は、2 つ以上の雛形に合います: $($found.Key -join ', ')" }
    foreach ($value in $found[0].Values.get_Values()) {
        if (-not $value -or $value -match '[*{}]') { throw "$Where の設定 '$Name' を使えません（雛形 '$($found[0].Key)' の変数の値は、空にできず、* { } を含められません）。" }
    }
    $found[0]
}

function Get-GroupDefinition {
    param([Text.Json.JsonElement]$Element, [bool]$HasPattern)
    $groups = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
    $elements = Get-JsonMember $Element 'groups'
    foreach ($name in $elements.get_Keys()) {
        $where = "groups.$name"
        $members = $HasPattern ? (Get-JsonMember $elements[$name] $where @() @('paths', 'optional', 'requires')) : (Get-JsonMember $elements[$name] $where @('paths') @('requires'))
        $paths = @(foreach ($key in 'paths', 'optional') {
                if (-not $members.ContainsKey($key)) { continue }
                $list = Get-JsonStringList $members[$key] "$where.$key"
                foreach ($item in $list) { ConvertTo-SourcePath $item $where ($key -ceq 'optional') $HasPattern }
            })
        if (-not $paths.Count) { throw "$where には paths か optional が要ります。" }
        $requires = [string[]]@()
        if ($members.ContainsKey('requires')) { $requires = Get-JsonStringList $members['requires'] "$where.requires" -AllowEmpty }
        $groups.Add($name, [pscustomobject]@{ Paths = $paths; Requires = $requires })
    }
    foreach ($name in $groups.get_Keys()) {
        foreach ($next in $groups[$name].Requires) {
            if (-not $groups.ContainsKey($next)) { throw "groups.$name の requires が、未定義のグループ '$next' を指しています。" }
        }
    }
    Assert-NoGroupCycle $groups
    , $groups
}

function Get-RoleDefinition {
    param([Text.Json.JsonElement]$Element, $Groups, [bool]$HasPattern)
    $roles = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
    $elements = Get-JsonMember $Element 'roles'
    foreach ($role in $elements.get_Keys()) {
        $profiles = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
        $profileElements = Get-JsonMember $elements[$role] "roles.$role"
        foreach ($name in $profileElements.get_Keys()) {
            $list = Get-JsonStringList $profileElements[$name] "roles.$role.$name"
            foreach ($group in $list) {
                if (-not $Groups.ContainsKey($group)) { throw "roles.$role.$name が、未定義のグループ '$group' を指しています。" }
            }
            $definition = [pscustomobject]@{ Groups = $list; Elements = $(if ($HasPattern) { Get-TemplateElement $name "roles.$role" }) }
            if ($HasPattern) { Assert-ProfileVariable $name $definition $Groups "roles.$role" }
            $profiles.Add($name, $definition)
        }
        $roles.Add($role, $profiles)
    }
    , $roles
}

# 一緒に取る場所の組。職種 → 組の一覧で、組は場所の名前の配列。
function Get-TogetherDefinition {
    param([Text.Json.JsonElement]$Element, $Roles)
    $together = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
    $elements = Get-JsonMember $Element 'together'
    foreach ($role in $elements.get_Keys()) {
        $where = "together.$role"
        if (-not $Roles.ContainsKey($role)) { throw "$where の職種 '$role' は roles に在りません。" }
        if ($elements[$role].ValueKind -ne [Text.Json.JsonValueKind]::Array) { throw "$where は、場所の組の配列で書いてください。" }
        $sets = [Collections.Generic.List[string[]]]::new()
        $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($item in $elements[$role].EnumerateArray()) {
            $places = Get-JsonStringList $item $where
            if ($places.Count -lt 2) { throw "$where の組には、場所が 2 か所以上要ります: $($places -join ', ')" }
            foreach ($place in $places) {
                if (-not $seen.Add($place)) { throw "$where に、同じ場所 '$place' が 2 回在ります。" }
                $null = Find-SourceProfile $Roles[$role] $place $where
            }
            $sets.Add($places)
        }
        if (-not $sets.Count) { throw "$where が空です。" }
        $together.Add($role, $sets)
    }
    , $together
}

function Read-SourceAssetConfig {
    param([Parameter(Mandatory)][string]$Path)
    $text = [IO.File]::ReadAllText($Path, [Text.UTF8Encoding]::new($false, $true))
    try { $document = [Text.Json.JsonDocument]::Parse($text) }
    catch { throw "設定を JSON として読めません: $($_.Exception.InnerException ? $_.Exception.InnerException.Message : $_.Exception.Message)" }
    try {
        # 使える項目は版で決まるので、版を先に読む。
        $element = $document.RootElement
        $version = [Text.Json.JsonElement]::new()
        $known = $element.ValueKind -eq [Text.Json.JsonValueKind]::Object -and $element.TryGetProperty('version', [ref]$version)
        if ($known -and $version.GetRawText() -cnotin '1', '2') { throw '設定の version は 1 と 2 だけに対応しています。' }
        $hasPattern = $known -and $version.GetRawText() -ceq '2'
        $root = Get-JsonMember $element '設定' @('version', 'source', 'roles', 'groups') $(if ($hasPattern) { 'together' } else { @() })

        $source = Get-SourceDefinition $root['source']
        $groups = Get-GroupDefinition $root['groups'] $hasPattern
        $roles = Get-RoleDefinition $root['roles'] $groups $hasPattern
        $together = $null
        if ($root.ContainsKey('together')) { $together = Get-TogetherDefinition $root['together'] $roles }
        [pscustomobject]@{ Source = $source; Roles = $roles; Groups = $groups; Together = $together }
    }
    finally { $document.Dispose() }
}

Export-ModuleMember -Function Read-SourceAssetConfig, Find-SourceProfile, Get-GroupTrail, Expand-SourcePath

#requires -Version 7.4
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'ClientProcess.psm1')
Import-Module (Join-Path $PSScriptRoot 'Selection.psm1')

# repository の場所を指す環境変数。hook の中などから呼ばれた時に、別の repository を操作しないために外す。
$script:RepositoryVariables = @(
    'GIT_DIR', 'GIT_WORK_TREE', 'GIT_INDEX_FILE', 'GIT_COMMON_DIR', 'GIT_OBJECT_DIRECTORY',
    'GIT_ALTERNATE_OBJECT_DIRECTORIES', 'GIT_IMPLICIT_WORK_TREE', 'GIT_PREFIX', 'GIT_SHALLOW_FILE',
    'GIT_GRAFT_FILE', 'GIT_CONFIG'
)

# このツールの Git の起動は、全部ここを通す。
# 一時領域が repository になる前の Git は、親をたどって外側の作業コピーを見つけ、その追跡ファイルを
# 変えうる（sparse-checkout set で実測）。だから探索の上限を必ず渡す。外側を読む時だけ -ReadOuter を使う。
function Invoke-Git {
    param(
        [Parameter(Mandatory, Position = 0)][string]$WorkingDirectory,
        [Parameter(Mandatory, Position = 1)][string[]]$Arguments,
        [Parameter(Mandatory, ParameterSetName = 'Bounded')][string]$SearchLimit,
        [Parameter(Mandatory, ParameterSetName = 'Outer')][switch]$ReadOuter,
        [Collections.IDictionary]$Environment = @{},
        [AllowEmptyCollection()][byte[]]$InputBytes = @(),
        [int[]]$AllowedExitCodes = @(0)
    )
    $variables = @{
        GIT_CEILING_DIRECTORIES = $(if ($ReadOuter) { $null } else { $SearchLimit })
        GIT_TERMINAL_PROMPT     = '0'
        GCM_INTERACTIVE         = 'never'
    }
    foreach ($name in $script:RepositoryVariables) { $variables[$name] = $null }
    foreach ($name in $Environment.Keys) { $variables[$name] = $Environment[$name] }
    # 常駐する fsmonitor と切り離された保守は、一時領域を開いたまま残り、公開の移動を妨げる。
    $options = '-c', 'core.fsmonitor=false', '-c', 'maintenance.auto=false', '-c', 'gc.auto=0'
    $result = Invoke-ClientProcess git ($options + $Arguments) $WorkingDirectory $variables $InputBytes
    if ($result.ExitCode -notin $AllowedExitCodes) {
        $verb = @($Arguments | Where-Object { $_ -cmatch '^[a-z][a-z-]+$' })[0]
        throw "git $verb が失敗しました（$(Get-ClientErrorSummary $result)）。"
    }
    $result
}

function ConvertTo-NulInput {
    param([AllowEmptyCollection()][string[]]$Values)
    , [Text.Encoding]::UTF8.GetBytes((-join ($Values | ForEach-Object { "$_`0" })))
}

# 外側の作業コピーの index が、保存先と同じ名前か、その配下を管理していれば、そのパスを返す。
# ディスクに無くても（sparse、削除の作業中）index には在る。pathspec の icase は ASCII しか
# 畳まないので使わず、全パスを Windows のファイルシステムと同じく大小文字を区別せずに比べる。
# submodule の中は、親の index では submodule の 1 項目しか無い。中に未追跡のファイルが増えると、親の status で
# その 1 項目が変更に見えるので、管理している場所として返す。無視されていれば、親の status は変わらない。
# Folder は .git が在るフォルダ。保存先の親から探させると、入れ子の時に最寄りの 1 つしか見つからない。
function Find-GitManagedPath {
    param([Parameter(Mandatory)][string]$Folder, [Parameter(Mandatory)][string]$Destination)
    $location = (Invoke-Git $Folder @('rev-parse', '--show-toplevel', '--show-prefix') -ReadOuter).Text -split "`n"
    $target = $location[1] + [IO.Path]::GetRelativePath($Folder, $Destination).Replace('\', '/')
    $index = (Invoke-Git $location[0] @('ls-files', '-s', '-z') -ReadOuter).Text
    foreach ($entry in $index.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)) {
        $header, $path = $entry.Split("`t", 2)
        if ($path.Equals($target, [StringComparison]::OrdinalIgnoreCase) -or
            $path.StartsWith("$target/", [StringComparison]::OrdinalIgnoreCase)) { return $path }
        if ($header.StartsWith('160000 ', [StringComparison]::Ordinal) -and $target.StartsWith("$path/", [StringComparison]::OrdinalIgnoreCase)) {
            $parent = [IO.Path]::GetDirectoryName($Destination); $name = [IO.Path]::GetFileName($Destination)
            if ((Invoke-Git $parent @('check-ignore', '-q', '--', "$name/") -ReadOuter -AllowedExitCodes 0, 1).ExitCode) { return "$path（submodule。中に未追跡のファイルが増えると、外側では変更に見えます）" }
        }
    }
}

# 取得元が部分取得に応じると広告しているかを、clone の前に確かめる。
# 非対応の取得元への clone は、警告だけで全件を転送して成功する。
function Assert-FilterSupport {
    param($Source, [string]$Area, [string]$SearchLimit)
    $reference = "refs/heads/$($Source.Branch)"
    $result = Invoke-Git $Area @('-c', 'protocol.version=2', 'ls-remote', '--exit-code', '--', $Source.Url, $reference) `
        -SearchLimit $SearchLimit -Environment @{ GIT_TRACE_PACKET = '1' } -AllowedExitCodes 0, 2
    # ls-remote の指定は末尾の一致なので、名前の全体を確かめる。
    if (@($result.Text -split "`n" | Where-Object { $_.EndsWith("`t$reference", [StringComparison]::Ordinal) }).Count -ne 1) {
        throw "取得元にブランチ '$($Source.Branch)' が在りません。"
    }
    $supported = $false
    foreach ($line in $result.Error -split "`r?`n") {
        if ($line -cmatch 'packet:\s+\S+<\s+fetch=(.*)$' -and 'filter' -cin ($Matches[1].Trim() -split '\s+')) { $supported = $true }
    }
    if (-not $supported) {
        throw '取得元が部分取得（filter）に対応していると確認できません。全件の転送を避けるため、clone せずに止めました。取得元の uploadpack.allowFilter を確認してください。'
    }
}

function ConvertTo-SparseRule {
    param([Parameter(Mandatory)][object[]]$Selection)
    $escape = { param($Name) '/' + ($Name -creplace '([\\*?\[])', '\$1') }
    # 後の規則が勝つ。直下だけの指定は下のフォルダを外すので、浅い順に、ほかの選択より先に書く。
    # 逆にすると、下のフォルダの選択が消える。
    foreach ($item in $Selection | Where-Object Kind -CEQ 'Direct' | Sort-Object { $_.Name.Split('/').Count } -Stable) {
        $rule = & $escape $item.Name
        "$rule/*"; "!$rule/*/"
    }
    foreach ($item in $Selection | Where-Object Kind -CNE 'Direct') {
        $rule = & $escape $item.Name
        if ($item.Kind -ceq 'Folder') { "$rule/"; continue }
        $rule
        # 取得の後に、取得元でこのファイルが同名のフォルダに変わっても、配下を展開させない。
        "!$rule/"
    }
}

# 一時領域へ取得し、固定した版と、展開されるはずのファイルを返す。
function Invoke-GitCheckout {
    param([Parameter(Mandatory)]$Source, [Parameter(Mandatory)][object[]]$Selection, [Parameter(Mandatory)][string]$Area, [Parameter(Mandatory)][string]$SearchLimit)
    Assert-FilterSupport $Source $Area $SearchLimit
    $null = Invoke-Git $Area @('clone', '--no-local', '--no-checkout', '--single-branch', '--branch', $Source.Branch,
        '--depth=1', '--no-tags', '--filter=blob:none', '--', $Source.Url, '.') -SearchLimit $SearchLimit

    # 広告しても守らない取得元を、展開の前に見つける。
    $types = (Invoke-Git $Area @('--no-lazy-fetch', 'cat-file', '--batch-all-objects', '--batch-check=%(objecttype)') -SearchLimit $SearchLimit).Text
    if ('blob' -cin ($types -split "`n")) { throw '取得元が部分取得の指定を守らず、ファイル本体を送ってきました。展開せずに止めました。' }

    # 以後は、この clone が取った commit だけから導く。取得元が進んでも混ざらない。
    $commit = (Invoke-Git $Area @('rev-parse', '--verify', "refs/heads/$($Source.Branch)^{commit}") -SearchLimit $SearchLimit).Text.Trim()
    $blobs = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    $folders = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($entry in (Invoke-Git $Area @('ls-tree', '-rz', '-t', $commit) -SearchLimit $SearchLimit).Text.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)) {
        $header, $path = $entry.Split("`t", 2)
        $null, $type, $object = $header.Split(' ')
        if ($type -ceq 'blob') { $blobs.Add($path, $object) }
        elseif ($type -ceq 'tree') { [void]$folders.Add($path) }
    }
    $files = [Collections.Generic.HashSet[string]]::new($blobs.Keys, [StringComparer]::Ordinal)
    $absent = [Collections.Generic.List[string]]::new()
    $expected = Get-ExpectedFile $Selection $files $folders $absent

    # 取得元に無い任意のパスの規則も書く。後から取得元に足された時に、通常の更新で入る。
    $rules = (@(ConvertTo-SparseRule @(Get-MinimalSelection $Selection)) -join "`n") + "`n"
    $null = Invoke-Git $Area @('sparse-checkout', 'set', '--no-cone', '--stdin') -SearchLimit $SearchLimit -InputBytes ([Text.Encoding]::UTF8.GetBytes($rules))
    $matched = (Invoke-Git $Area @('sparse-checkout', 'check-rules', '-z') -SearchLimit $SearchLimit -InputBytes (ConvertTo-NulInput @($files))).Text
    $unexpected = [Collections.Generic.HashSet[string]]::new($matched.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries), [StringComparer]::Ordinal)
    $unexpected.SymmetricExceptWith($expected)
    if ($unexpected.Count) {
        throw "Git の選択の規則が、選んだパスと一致しません（大小文字だけが違うパスが取得元に在る時など）: $(@($unexpected | Select-Object -First 10) -join '、')"
    }

    $null = Invoke-Git $Area @('checkout', '--no-recurse-submodules', $Source.Branch, '--') -SearchLimit $SearchLimit
    Set-QuietUpdate $Source.Branch $Area $SearchLimit

    $expectedBlobs = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    foreach ($path in $expected) { $expectedBlobs.Add($path, $blobs[$path]) }
    [pscustomobject]@{ Version = $commit; Files = $expected; Blobs = $expectedBlobs; Absent = $absent; Notices = @() }
}

# 更新の後の差分の表示は、変わった全ファイルの新旧の本体を読み、選択外まで取り寄せる。
# 有効にする設定は 3 つで、今効いているかに関わらず local へ書く。公開先でだけ効く includeIf と、
# 取得の後に足される設定は、ここでは見えないためである。
function Set-QuietUpdate {
    param([string]$Branch, [string]$Area, [string]$SearchLimit)
    $key = "branch.$Branch.mergeOptions"
    $current = (Invoke-Git $Area @('config', '--get', $key) -SearchLimit $SearchLimit -AllowedExitCodes 0, 1).Text.Trim()
    $values = [ordered]@{ 'merge.stat' = 'false'; 'rebase.stat' = 'false'; $key = "$current --no-stat".Trim() }
    foreach ($name in $values.Keys) {
        $null = Invoke-Git $Area @('config', '--local', '--replace-all', $name, $values[$name]) -SearchLimit $SearchLimit
    }
}

# LFS の pointer を持つファイルについて、実体が入っている事を確かめる。
# 実体の無い pointer のままでも git status は clean なので、status とは別に要る。
function Assert-LfsContent {
    param($Checkout, [string]$Area, [string]$SearchLimit)
    $objects = [string[]]@($Checkout.Blobs.Values | Sort-Object -Unique)
    $request = { param($Items) , [Text.Encoding]::ASCII.GetBytes((-join ($Items | ForEach-Object { "$_`n" }))) }
    $sizes = (Invoke-Git $Area @('--no-lazy-fetch', 'cat-file', '--batch-check=%(objectname) %(objectsize)') -SearchLimit $SearchLimit -InputBytes (& $request $objects)).Text
    # pointer は 1024 byte 未満と LFS の仕様が定める。大きい本体は読まない。
    $small = [string[]]@($sizes -split "`n" | Where-Object { $_ -cmatch '^[0-9a-f]+ (\d+)$' -and [long]$Matches[1] -lt 1024 } | ForEach-Object { $_.Split(' ')[0] })
    if (-not $small.Count) { return }

    $bytes = (Invoke-Git $Area @('--no-lazy-fetch', 'cat-file', '--batch') -SearchLimit $SearchLimit -InputBytes (& $request $small)).Bytes
    $pointers = @{}
    $offset = 0
    while ($offset -lt $bytes.Length) {
        $lineEnd = [Array]::IndexOf($bytes, [byte]10, $offset)
        $object, $null, $length = [Text.Encoding]::ASCII.GetString($bytes, $offset, $lineEnd - $offset).Split(' ')
        $body = [Text.Encoding]::UTF8.GetString($bytes, $lineEnd + 1, [int]$length)
        $offset = $lineEnd + 1 + [int]$length + 1
        if ($body -cmatch '^version https://(git-lfs\.github\.com|hawser\.github\.com)/spec/' -and
            $body -cmatch '(?m)^oid sha256:([0-9a-f]{64})\r?$') {
            $oid = $Matches[1]
            if ($body -cmatch '(?m)^size (\d+)\r?$') { $pointers[$object] = @{ Oid = $oid; Size = [long]$Matches[1] } }
        }
    }
    $broken = foreach ($path in $Checkout.Files) {
        $pointer = $pointers[$Checkout.Blobs[$path]]
        if (-not $pointer) { continue }
        $file = [IO.FileInfo]::new([IO.Path]::Combine($Area, $path))
        if ($file.Length -ne $pointer.Size -or (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne $pointer.Oid) { $path }
    }
    if ($broken) {
        throw "Git LFS の実体が入っていません: $(@($broken | Select-Object -First 10) -join '、')。git lfs install を済ませ、GIT_LFS_SKIP_SMUDGE を外し、取得元に実体が在るかを確認してください。"
    }
}

function Assert-GitCheckout {
    param([Parameter(Mandatory)]$Checkout, [Parameter(Mandatory)][string]$Area, [Parameter(Mandatory)][string]$SearchLimit)
    Assert-LfsContent $Checkout $Area $SearchLimit
    $status = (Invoke-Git $Area @('status', '--porcelain', '-z', '--untracked-files=all') -SearchLimit $SearchLimit).Text
    if ($status) { throw "取得の直後の作業コピーに変更が在ります: $(@($status.Split([char]0) | Select-Object -First 10) -join '、')" }
}

Export-ModuleMember -Function Invoke-Git, Find-GitManagedPath, Invoke-GitCheckout, Assert-GitCheckout

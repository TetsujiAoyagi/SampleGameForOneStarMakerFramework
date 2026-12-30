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

# 今在る作業コピーを読む。--no-optional-locks が無いと、読むだけの status も index を書く。始めずに止まった回が
# 「何も変えない」を破り、手元の物と重なるパスの skip-worktree の印が外れて、物をどけた後も入らなくなる。
function Read-Git {
    param(
        [Parameter(Mandatory, Position = 0)][string]$Root,
        [Parameter(Mandatory, Position = 1)][string[]]$Arguments,
        [AllowEmptyCollection()][byte[]]$InputBytes = @(),
        [int[]]$AllowedExitCodes = @(0)
    )
    Invoke-Git $Root (@('--no-optional-locks') + $Arguments) -SearchLimit (Get-SearchLimit $Root) -InputBytes $InputBytes -AllowedExitCodes $AllowedExitCodes
}

# 作業コピーの親。ドライブの直下には親が無いので、それ自身を返す。
function Get-SearchLimit { param([string]$Root) [IO.Path]::GetDirectoryName($Root) ?? $Root }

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

function Get-RuleText { param([Parameter(Mandatory)][object[]]$Selection) (@(ConvertTo-SparseRule @(Get-MinimalSelection $Selection)) -join "`n") + "`n" }

# 規則の文を、選択へ読み戻す。書き直しても同じ文にならない規則は、このツールが書いた形でないので失敗にする。
# 意味を取り違えたまま書き直すと、手元のファイルがディスクから消えるためである。
function ConvertFrom-SparseRule {
    param([Parameter(Mandatory)][AllowEmptyString()][string]$Text)
    $lines = $Text.Split("`n")
    $selection = @(for ($i = 0; $i -lt $lines.Count - 1; $i++) {
            $rule = $lines[$i]; $kind = 'File'
            if ($rule.EndsWith('/')) { $kind = 'Folder'; $rule = $rule.Substring(0, $rule.Length - 1) }
            else {
                # 名前の中の * は \* と書くので、/* で終わるのは直下の指定だけである。次の行は、対になる除外の行。
                if ($rule.EndsWith('/*')) { $kind = 'Direct'; $rule = $rule.Substring(0, $rule.Length - 2) }
                $i++
            }
            if ($rule.Length -gt 1) { [pscustomobject]@{ Kind = $kind; Name = $rule.Substring(1) -creplace '\\(.)', '$1' } }
        })
    if (-not $selection.Count -or ((@(ConvertTo-SparseRule $selection) -join "`n") + "`n") -cne $Text) {
        throw '取得する範囲（sparse-checkout の規則）が、このツールの書いた形ではありません。手で変えた範囲は広げられません。変えた規則を元に戻すか、手元の編集を commit して取り直してください。'
    }
    $selection
}

# git ls-tree -rz -t の出力を、本体の OID の表と、ファイル・フォルダ・submodule の名前の集合にする。
function ConvertFrom-TreeList {
    param([AllowEmptyString()][string]$Text)
    $blobs = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    $folders = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $submodules = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($entry in $Text.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)) {
        $header, $path = $entry.Split("`t", 2)
        $null, $type, $object = $header.Split(' ')
        if ($type -ceq 'blob') { $blobs.Add($path, $object) }
        elseif ($type -ceq 'tree') { [void]$folders.Add($path) }
        elseif ($type -ceq 'commit') { [void]$submodules.Add($path) }
    }
    [pscustomobject]@{ Blobs = $blobs; Files = [Collections.Generic.HashSet[string]]::new($blobs.get_Keys(), [StringComparer]::Ordinal); Folders = $folders; Submodules = $submodules }
}

# 任意のパスが submodule を指す時の表示。無い物と同じ見出しに出すと、綴りの誤りか、まだ無い物に見える。
function Get-SubmoduleNotice {
    param([AllowEmptyCollection()][string[]]$Paths)
    if ($Paths.Count) { '取得元に在るが、submodule なので取得しない（任意）:'; $Paths | ForEach-Object { "  $_" } }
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
    $tree = ConvertFrom-TreeList (Invoke-Git $Area @('ls-tree', '-rz', '-t', $commit) -SearchLimit $SearchLimit).Text
    $blobs = $tree.Blobs; $files = $tree.Files
    $absent = [Collections.Generic.List[string]]::new(); $skipped = [Collections.Generic.List[string]]::new()
    $expected = Get-ExpectedFile $Selection $files $tree.Folders $absent $tree.Submodules $skipped

    # 取得元に無い任意のパスの規則も書く。後から取得元に足された時に、通常の更新で入る。
    $rules = Get-RuleText $Selection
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
    [pscustomobject]@{ Version = $commit; Files = $expected; Blobs = $expectedBlobs; Absent = $absent; Notices = @(Get-SubmoduleNotice $skipped) }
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

# LFS の変換を切る設定。LFS の対象なのに実体のまま commit された物は、比べる時に git-lfs が pointer へ直すので、
# 中身が同じでも status が変更と出す。時刻だけで同じと決まる時は出ないので、答えが揺れる。切れば、置いた中身と
# commit された中身を、改行の変換も含めて Git が比べる。
$script:WithoutLfs = '-c', 'filter.lfs.process=', '-c', 'filter.lfs.clean=', '-c', 'filter.lfs.smudge=', '-c', 'filter.lfs.required=false'

# LFS の pointer の文を持つ object。object → Oid、Size、Text。Form は、pointer と読む文の形。
function Get-LfsPointer {
    param([string[]]$Objects, [string]$Root, [string]$Form)
    $pointers = @{}
    $request = { param($Items) , [Text.Encoding]::ASCII.GetBytes((-join ($Items | ForEach-Object { "$_`n" }))) }
    $sizes = (Read-Git $Root @('--no-lazy-fetch', 'cat-file', '--batch-check=%(objectname) %(objectsize)') -InputBytes (& $request @($Objects | Sort-Object -Unique))).Text
    # pointer は 1024 byte 未満と LFS の仕様が定める。大きい本体は読まない。
    $small = [string[]]@($sizes -split "`n" | Where-Object { $_ -cmatch '^[0-9a-f]+ (\d+)$' -and [long]$Matches[1] -lt 1024 } | ForEach-Object { $_.Split(' ')[0] })
    if (-not $small.Count) { return $pointers }

    $bytes = (Read-Git $Root @('--no-lazy-fetch', 'cat-file', '--batch') -InputBytes (& $request $small)).Bytes
    $offset = 0
    while ($offset -lt $bytes.Length) {
        $lineEnd = [Array]::IndexOf($bytes, [byte]10, $offset)
        $object, $null, $length = [Text.Encoding]::ASCII.GetString($bytes, $offset, $lineEnd - $offset).Split(' ')
        $body = [Text.Encoding]::UTF8.GetString($bytes, $lineEnd + 1, [int]$length)
        $offset = $lineEnd + 1 + [int]$length + 1
        if ($body -cmatch $Form) { $pointers[$object] = [pscustomobject]@{ Oid = $Matches.oid; Size = [long]$Matches.size; Text = $body.Replace("`r`n", "`n") } }
    }
    $pointers
}

# ほかの道具が書き込みで開いているファイルも読む。排他で開いている物は読めない。
function Open-SharedFile {
    param([string]$Path)
    try { [IO.File]::Open($Path, 'Open', 'Read', 'ReadWrite, Delete') }
    catch [IO.IOException] { throw "ほかの道具が開いているので、中身を確かめられません: $Path。閉じてから、同じコマンドをもう一度実行してください。" }
}

function Test-LfsBody {
    param([string]$Path, $Pointer)
    if ([IO.FileInfo]::new($Path).Length -ne $Pointer.Size) { return $false }
    $stream = Open-SharedFile $Path
    try { [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) -eq $Pointer.Oid } finally { $stream.Dispose() }
}

# 中身が、実体の代わりに置かれる文と全部同じか。git-lfs は標準の形に直して置き、LFS を入れていない Git は元の文を置く。
# 改行の変換だけは許す。一部だけを比べると、手元で文を編集した物まで当たる。長さの合わない物は、開かずに違うと決める。
function Test-LfsPointer {
    param([string]$Path, $Pointer)
    $lines = @($Pointer.Text.Trim() -split '\n' | Where-Object { $_ -clike 'ext-*' }) + "oid sha256:$($Pointer.Oid)" + "size $($Pointer.Size)"
    $forms = $Pointer.Text, "version https://git-lfs.github.com/spec/v1`n$($lines -join "`n")`n"
    $length = [IO.FileInfo]::new($Path).Length
    if (-not @($forms | Where-Object { $length -ge $_.Length -and $length -le $_.Length + $_.Split("`n").Count }).Count) { return $false }
    $reader = [IO.StreamReader]::new((Open-SharedFile $Path), [Text.UTF8Encoding]::new($false), $false)
    try { $text = $reader.ReadToEnd().Replace("`r`n", "`n") } finally { $reader.Dispose() }
    # -ceq は、先頭の BOM などの見えない文字を無視する。
    @($forms | Where-Object { [string]::Equals($text, $_, [StringComparison]::Ordinal) }).Count -gt 0
}

function Get-LfsGapText {
    param([string[]]$Paths)
    "Git LFS の実体が入っていません: $(@($Paths | Select-Object -First 10) -join '、')。git lfs install を済ませ、GIT_LFS_SKIP_SMUDGE を外し、取得元に実体が在るかを確認してください。"
}

function Assert-GitCheckout {
    param([Parameter(Mandatory)]$Checkout, [Parameter(Mandatory)][string]$Area, [Parameter(Mandatory)][string]$SearchLimit)
    $form = '(?m)\Aversion https://(?:git-lfs\.github\.com|hawser\.github\.com)/spec/(?=[\s\S]*?^oid sha256:(?<oid>[0-9a-f]{64})\r?$)(?=[\s\S]*?^size (?<size>\d+)\r?$)'
    $pointers = Get-LfsPointer $Checkout.Blobs.get_Values() $Area $form
    $broken = @($Checkout.Blobs.get_Keys() | Where-Object { $pointer = $pointers[$Checkout.Blobs[$_]]; $pointer -and -not (Test-LfsBody ([IO.Path]::Combine($Area, $_)) $pointer) })
    if ($broken.Count) { throw (Get-LfsGapText $broken) }
    $read = { param([string[]]$Options) (Invoke-Git $Area ($Options + @('status', '--porcelain', '-z', '--untracked-files=all')) -SearchLimit $SearchLimit).Text.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries) }
    $changes = @(& $read @())
    if ($changes.Count) {
        # pointer の物は、変換を切ると必ず違って見えるので、元の答えのままにする。
        $plain = [Collections.Generic.HashSet[string]]::new([string[]]@(& $read $script:WithoutLfs), [StringComparer]::Ordinal)
        $changes = @($changes | Where-Object { $path = $_.Substring(3); $plain.Contains($_) -or ($Checkout.Blobs.ContainsKey($path) -and $pointers[$Checkout.Blobs[$path]]) })
    }
    if ($changes.Count) { throw "取得の直後の作業コピーに変更が在ります: $(@($changes | Select-Object -First 10) -join '、')" }
}

# 作業コピーの管理領域。git worktree で作った物では、.git のファイルが指す先になる。
function Get-GitAdminFolder {
    param([Parameter(Mandatory)][string]$Root)
    $admin, $prefix, $null = (Read-Git $Root @('rev-parse', '--absolute-git-dir', '--show-prefix')).Text.Split("`n")
    if ($prefix) { throw "Git の作業コピーの根を決められません: $Root" }
    [IO.Path]::GetFullPath($admin)
}

# 案内に出すコマンド。中身を消すか戻す物は、消えてよいと分かっている物にだけ出すか、何が消えるかを添えて出す。
# どこで打っても、その 1 個だけに効く形にする。Git の pathspec と PowerShell の -Path は
# [ ] を展開し、名前の似た別のファイルの編集まで消すので、どちらもリテラルで渡す。
function Get-PathCommand {
    param([Parameter(Mandatory)][ValidateSet('Restore', 'Fill', 'Remove', 'Delete')][string]$Action, [Parameter(Mandatory)][string]$Root, [Parameter(Mandatory)][string]$Path)
    $quote = { param($Text) "'" + [Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent($Text) + "'" }
    $file = & $quote ([IO.Path]::GetFullPath($Path, $Root))
    if ($Action -ceq 'Delete') { return "Remove-Item -LiteralPath $file" }
    $command = "git -C $(& $quote $Root) --literal-pathspecs $($Action -ceq 'Remove' ? 'rm --sparse' : 'checkout') -- $(& $quote $Path)"
    if ($Action -cne 'Fill') { return $command }
    # LFS の実体の代わりの文を、実体に替える。checkout は、書く前に今のファイルを消すので、先に実体を手元の cache へ
    # 取り寄せ、届かなければそこで止める。時刻を変えるのは、代わりの文が登録した物と同じに見えて、checkout が何もしない
    # からである。固定の時刻だと、失敗の後に git status が index へ写し、次から効かない。ファイルが無くても先へ進む。
    "Set-ItemProperty -LiteralPath $file -Name LastWriteTime -Value (Get-Date).AddDays(-1) -ErrorAction Ignore; git -C $(& $quote $Root) cat-file --filters $(& $quote ":0:$Path") > `$null && $command"
}

# 渡した規則に当たるパス。何も書き換えずに、Git 自身の判定で求める。規則の file は、管理領域に置いてすぐ消す。
function Get-RuleMatch {
    param([string]$Root, [string]$Admin, [string]$Rules, [string[]]$Paths)
    $file = [IO.Path]::Combine($Admin, 'source-assets.rules')
    try {
        [IO.File]::WriteAllText($file, $Rules)
        $text = (Read-Git $Root @('sparse-checkout', 'check-rules', '--no-cone', '-z', '--rules-file', $file) -InputBytes (ConvertTo-NulInput $Paths)).Text
    }
    finally { [IO.File]::Delete($file) }
    , [Collections.Generic.HashSet[string]]::new($text.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries), [StringComparer]::Ordinal)
}

# 手元の変更。パス → status の 2 文字。未管理の物は含めない。
function Get-GitChange {
    param([string]$Root, [string[]]$Options = @())
    $changes = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    foreach ($entry in (Read-Git $Root ($Options + @('status', '--porcelain=v1', '-z', '--untracked-files=no', '--no-renames', '--ignore-submodules=all'))).Text.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)) {
        $changes[$entry.Substring(3)] = $entry.Substring(0, 2)
    }
    , $changes
}

# 渡したパスのうち、ディスクの中身が登録した物と本当に違う物。pointer の物は渡さない（変換を切ると必ず違って見える）。
function Select-GitDifference {
    param([string]$Root, $Changes, [AllowEmptyCollection()][string[]]$Paths)
    $differs = { param($Map, $Path) $Map.ContainsKey($Path) -and $Map[$Path][1] -cne ' ' }
    $candidates = @($Paths | Where-Object { & $differs $Changes $_ })
    if (-not $candidates.Count) { return }
    $plain = Get-GitChange $Root $script:WithoutLfs
    $candidates | Where-Object { & $differs $plain $_ }
}

# 途中の版は、作業者が受け取り終えた版ではないので止める。手元の編集が在る事は止める理由にしない。
function Assert-GitReady {
    param([string]$Root, [string]$Admin)
    $locks = @('index.lock', 'info/sparse-checkout.lock', 'config.worktree.lock' | Where-Object { [IO.File]::Exists([IO.Path]::Combine($Admin, $_)) })
    if ($locks.Count) {
        throw (@('Git の lock が残っています。Git を使う道具がほかに動いていない事を確かめてから、次で外し、もう一度 update を実行してください。') +
            @($locks | ForEach-Object { "  $(Get-PathCommand Delete $Admin $_)" }) -join "`n")
    }
    $busy = @('MERGE_HEAD', 'CHERRY_PICK_HEAD', 'REVERT_HEAD', 'rebase-merge', 'rebase-apply' | Where-Object { [IO.Path]::Exists([IO.Path]::Combine($Admin, $_)) })
    if ($busy.Count) { throw "merge・rebase などの途中です（$($busy -join '、')）。終えるか取り消してから、もう一度実行してください。" }
    $setting = { param($Name) (Read-Git $Root @('config', '--type=bool', '--get', $Name) -AllowedExitCodes 0, 1).Text.Trim() }
    if ((& $setting 'core.sparseCheckout') -cne 'true' -or (& $setting 'core.sparseCheckoutCone') -cne 'false') {
        throw 'この作業コピーは、取得する範囲を絞っていません（sparse-checkout が、このツールの設定と違います）。規則を書くと手元のファイルが消えるので、広げられません。このツールの checkout で取り直してください。'
    }
}

# 広げる前の状態を読み、足す物と、書く規則を決める。何も書かない。
# 規則は 2 回に分けて書く。Git は、足すファイルを 1 個でも書けないと前の規則を当て直し、その規則に合わない
# 手元のファイルをディスクから消す。だから先に、今ディスクに在る物を全部含む規則（First）を書いておく。
function Get-GitUpdate {
    param([Parameter(Mandatory)][string]$Root, [Parameter(Mandatory)][string]$Admin, [Parameter(Mandatory)][object[]]$Selection)
    Assert-GitReady $Root $Admin
    $ruleFile = [IO.Path]::Combine($Admin, 'info/sparse-checkout')
    $current = [IO.File]::Exists($ruleFile) ? [IO.File]::ReadAllText($ruleFile) : ''
    $range = @(ConvertFrom-SparseRule $current)

    # Hidden は skip-worktree。Git は、印が在ってもディスクに物が在れば、印を外して見せる。
    $index = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    foreach ($entry in (Read-Git $Root @('ls-files', '-s', '-t', '-z')).Text.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)) {
        $header, $path = $entry.Split("`t", 2)
        $tag, $mode, $object, $stage = $header.Split(' ')
        if ($stage -cne '0') { throw "競合が残っています: $path。解決してから、もう一度実行してください。" }
        $index.Add($path, [pscustomobject]@{ Hidden = $tag -ceq 'S'; Object = $object; Submodule = $mode -ceq '160000' })
    }
    $commit = (Read-Git $Root @('rev-parse', '--verify', 'HEAD^{commit}')).Text.Trim()
    $tree = ConvertFrom-TreeList (Read-Git $Root @('ls-tree', '-rz', '-t', $commit)).Text
    $absent = [Collections.Generic.List[string]]::new(); $skipped = [Collections.Generic.List[string]]::new()
    $expected = [Collections.Generic.HashSet[string]]::new((Get-ExpectedFile $Selection $tree.Files $tree.Folders $absent $tree.Submodules $skipped), [StringComparer]::Ordinal)

    $paths = [string[]]$index.get_Keys()
    $shown = @($paths | Where-Object { -not $index[$_].Hidden })
    $hidden = @($paths | Where-Object { $index[$_].Hidden })
    $before = Get-RuleMatch $Root $Admin $current $paths
    $widerText = Get-RuleText @(Join-Selection $range $Selection)
    $wider = $widerText -ceq $current ? $before : (Get-RuleMatch $Root $Admin $widerText $paths)
    $first = $current; $next = $widerText; $add = @($hidden | Where-Object { $wider.Contains($_) -and -not $index[$_].Submodule })
    $needed = $widerText -cne $current -or $add.Count -gt 0
    if ($needed) {
        # 残す物: ディスクに在って、今の規則に合わない物。手元で足した物と、足す位置に在って中身が同じ物が当たる。
        $keep = @($shown | Where-Object { -not $before.Contains($_) })
        $afterFirst = $before; $afterNext = $wider
        if ($keep.Count) {
            $kept = @(Join-Selection $range @($keep | ForEach-Object { [pscustomobject]@{ Kind = 'File'; Name = $_ } }))
            $first = Get-RuleText $kept; $afterFirst = Get-RuleMatch $Root $Admin $first $paths
            $next = Get-RuleText @(Join-Selection $kept $Selection); $afterNext = Get-RuleMatch $Root $Admin $next $paths
            $add = @($hidden | Where-Object { $afterNext.Contains($_) -and -not $index[$_].Submodule })
            # 1 回目でファイルが動くと、その失敗の時に、残す物がまだ守られていない。
            $moved = @($hidden | Where-Object { $afterFirst.Contains($_) })
            if ($moved.Count) { throw "手元で足した物を残す規則を、安全に書けません。範囲の中に、展開されていないファイルが在ります: $(@($moved | Select-Object -First 10) -join '、')。手元で足した物を commit して、取り直してください。" }
        }
        $lost = @($shown | Where-Object { -not $afterFirst.Contains($_) -or -not $afterNext.Contains($_) })
        if ($lost.Count) { throw "範囲を広げると、手元のファイルが範囲から外れます: $(@($lost | Select-Object -First 10) -join '、')。変更していません。手元の編集を commit して、取り直してください。" }
        $unexpected = @($add | Where-Object { $tree.Files.Contains($_) -and -not $expected.Contains($_) -and -not $before.Contains($_) }) +
            @($expected | Where-Object { $index.ContainsKey($_) -and -not $afterNext.Contains($_) })
        if ($unexpected.Count) {
            throw "Git の選択の規則が、選んだパスと一致しません（大小文字だけが違うパスが取得元に在る時など）: $(@($unexpected | Select-Object -First 10) -join '、')"
        }
    }
    [pscustomobject]@{
        Root = $Root; Admin = $Admin; Version = $commit; Needed = $needed; Current = $current; First = $first; Next = $next
        Added = [string[]]$add; Absent = $absent; Skipped = $skipped; Index = $index; Covered = $wider
        # 足す範囲に在って、commit 済みなのに skip-worktree が無い物。手で置いた物か、手元で消した物である。
        Placed = [string[]]@($shown | Where-Object { $wider.Contains($_) -and -not $before.Contains($_) -and $tree.Files.Contains($_) })
        Changes = Get-GitChange $Root
        # 登録しただけの手元の追加（commit に無い物）は、範囲が残した物ではない。
        Leftover = [string[]]@($shown | Where-Object { $tree.Files.Contains($_) -and -not $expected.Contains($_) })
    }
}

# 渡したパスのうち、LFS の実体がディスクに在るはずの物。パス → State。Body は実体、Pointer は実体の代わりの文、Other はそのほか。
# Certain に無いパスは、Pointer の時だけ返す。そのほかは、属性を調べるまでもなく手元の物である。属性の file の本体は、
# 手元に無くて取り寄せる事が在り、要らない時に調べると、取得元に届かないだけで失敗する。
# 決めるのは、Git が checkout の時に見る物と同じ 2 つ。index の属性が LFS の対象とする事と、index の中身を git-lfs が
# pointer と読む事である。commit の側は見ない（手元で git add した物は、そちらが置かれる）。status も見ない
# （標準の形の pointer なら実体が無くても clean で、標準の形でなければ実体が在っても変更に見える）。
function Get-LfsTarget {
    param([Parameter(Mandatory)]$Update, [Parameter(Mandatory)][AllowEmptyCollection()][string[]]$Paths, [Parameter(Mandatory)][AllowEmptyCollection()][Collections.Generic.HashSet[string]]$Certain)
    $targets = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    $present = @($Paths | Where-Object { -not $Update.Index[$_].Submodule -and [IO.File]::Exists([IO.Path]::Combine($Update.Root, $_)) })
    if (-not $present.Count) { return , $targets }
    $form = '\A\s*version (?:https://git-lfs\.github\.com/spec/v1|https://hawser\.github\.com/spec/v1|http://git-media\.io/v/2)\r?\n\s*(?:ext-\d-\S+ sha256:[0-9a-f]{64}\r?\n\s*)*oid sha256:(?<oid>[0-9a-f]{64})\r?\n\s*size \+?(?<size>\d+)\s*\z'
    $pointers = Get-LfsPointer @($present | ForEach-Object { $Update.Index[$_].Object }) $Update.Root $form
    $states = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    foreach ($path in $present) {
        $pointer = $pointers[$Update.Index[$path].Object]
        if (-not $pointer) { continue }
        $file = [IO.Path]::Combine($Update.Root, $path)
        if (Test-LfsPointer $file $pointer) { $states[$path] = 'Pointer' }
        elseif ($Certain.Contains($path)) { $states[$path] = (Test-LfsBody $file $pointer) ? 'Body' : 'Other' }
    }
    if (-not $states.get_Count()) { return , $targets }
    $fields = (Read-Git $Update.Root @('check-attr', '-z', '--stdin', '--cached', 'filter') -InputBytes (ConvertTo-NulInput $states.get_Keys())).Text.Split([char]0)
    for ($i = 0; $i + 2 -lt $fields.Count; $i += 3) { if ($fields[$i + 2] -ceq 'lfs') { $targets[$fields[$i]] = $states[$fields[$i]] } }
    , $targets
}

# 足す位置に、失うか、入ったと見誤る物が無い事を確かめる。Entries は、Added と Placed の位置に今在る物。
function Assert-GitUpdate {
    param([Parameter(Mandatory)]$Update, [Parameter(Mandatory)][AllowEmptyCollection()][object[]]$Entries)
    if (-not $Update.Needed) { return }
    $root = $Update.Root
    $placed = [Collections.Generic.HashSet[string]]::new([string[]]$Update.Placed, [StringComparer]::Ordinal)
    $found = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $blocked = [Collections.Generic.SortedDictionary[string, string]]::new([StringComparer]::Ordinal)
    $changed = { param($Path) $Update.Changes.ContainsKey($Path) -and $Update.Changes[$Path][1] -cne ' ' }
    $odd = [Collections.Generic.HashSet[string]]::new([string[]]@($Update.Placed | Where-Object { & $changed $_ }), [StringComparer]::Ordinal)
    $lfs = Get-LfsTarget $Update @($odd) $odd
    $different = [Collections.Generic.HashSet[string]]::new([string[]]@(Select-GitDifference $root $Update.Changes @($odd | Where-Object { -not $lfs.ContainsKey($_) })), [StringComparer]::Ordinal)
    $moveAway = '別の場所へ移すか消してから、もう一度 update を実行してください。'
    foreach ($entry in $Entries) {
        [void]$found.Add($entry.Target)
        if (-not $entry.IsTarget) {
            # 綴りの大小文字だけが違う親は、Git が同じフォルダとして使うので、妨げにならない。
            if ($entry.Kind -ceq 'Folder') { [void]$found.Remove($entry.Target); continue }
            $blocked[$entry.Path] = "$($entry.Kind -ceq 'Link' ? 'リンク' : '手元のファイル')が、足すフォルダの位置に在る。$moveAway"
        }
        elseif ($entry.Kind -ceq 'File' -and $placed.Contains($entry.Target)) {
            if ($lfs.ContainsKey($entry.Target) ? $lfs[$entry.Target] -ceq 'Body' : -not $different.Contains($entry.Target)) { continue }
            $blocked[$entry.Path] = "中身の違う手元のファイルが在る。要る物なら、先に別の場所へ移してから、もう一度 update を実行してください。要らない物か壊れた物なら、次で取得元の中身に戻してから実行してください。今の中身は消えます。`n    $(Get-PathCommand Restore $root $entry.Target)"
        }
        else { $blocked[$entry.Path] = "$($entry.Kind -ceq 'Link' ? 'リンク' : ($entry.Kind -ceq 'Folder' ? 'フォルダ' : '手元のファイル'))が、足すファイルの位置に在る。$moveAway" }
    }
    foreach ($path in $Update.Placed) {
        if ($found.Contains($path)) { continue }
        $staged = $Update.Changes.ContainsKey($path) -and $Update.Changes[$path][0] -cne ' '
        $blocked[$path] = "手元で消した事になっている。受け取るなら 1 つ目を、消すなら 2 つ目を実行してから、もう一度 update を実行してください。$($staged ? 'git add した中身が残っています。2 つ目は、それも消します。' : '')`n    $(Get-PathCommand Restore $root $path)`n    $(Get-PathCommand Remove $root $path)"
    }
    if ($blocked.get_Count()) {
        # 戻すコマンドは、本体をまだ持っていないと、取り寄せた直後に読めずに失敗し、ファイルだけを消す（Git 2.56.1）。
        # 案内する物の本体を先に取り寄せておく。届かない時も、止まる理由は変わらない。
        $objects = -join @($blocked.get_Keys() | Select-Object -First 10 | Where-Object { $Update.Index.ContainsKey($_) } | ForEach-Object { "$($Update.Index[$_].Object)`n" })
        if ($objects) { try { $null = Read-Git $root @('cat-file', '--batch-check') -InputBytes ([Text.Encoding]::ASCII.GetBytes($objects)) } catch { Write-Verbose $_.Exception.Message } }
        throw (@("足す位置に、手元の物が在ります（$($blocked.get_Count()) か所）。") + @($blocked.get_Keys() | Select-Object -First 10 | ForEach-Object { "  $_ : $($blocked[$_])" }) +
            @(if ($blocked.get_Count() -gt 10) { "  ほか $($blocked.get_Count() - 10) か所" }) -join "`n")
    }
    # 長いパスは、失敗した後に設定を直しても入らないので、書く前に止める。Windows の上限は、ファイル 259 文字、フォルダ 247 文字。
    # Git は global の false を local の true より優先し、git config --get の答えと食い違うので、値を全部見る。
    $values = (Read-Git $root @('config', '--type=bool', '--get-all', 'core.longpaths') -AllowedExitCodes 0, 1).Text
    if ($values -cnotmatch 'true' -or $values -cmatch 'false') {
        $long = @($Update.Added | Where-Object { $full = [IO.Path]::Combine($root, $_); $full.Length -gt 259 -or [IO.Path]::GetDirectoryName($full).Length -gt 247 })
        if ($long.Count) { throw "足すパスが長過ぎて、今の設定では置けません: $(@($long | Select-Object -First 10) -join '、')。git config core.longpaths true を実行してから、もう一度実行してください。それでも止まる時は、git config --show-origin --get-all core.longpaths に出る false を、全部 true に直してください。" }
    }
}

# 規則を書き、読み直して確かめる。足すファイルが 0 件の時は、ファイルを見ても、書けなかった事に気付けない。
function Set-SparseRule {
    param([string]$Root, [string]$Admin, [string]$Rules)
    $null = Invoke-Git $Root @('sparse-checkout', 'set', '--no-cone', '--stdin') -SearchLimit (Get-SearchLimit $Root) -InputBytes ([Text.Encoding]::UTF8.GetBytes($Rules))
    $actual = [IO.File]::ReadAllText([IO.Path]::Combine($Admin, 'info/sparse-checkout'))
    if ($actual -ceq $Rules) { return }
    $written = [Collections.Generic.HashSet[string]]::new($actual.Split("`n"), [StringComparer]::Ordinal)
    $short = @(ConvertFrom-SparseRule $Rules | Where-Object { -not $written.Contains(@(ConvertTo-SparseRule @($_))[0]) } | ForEach-Object { $_.Name + @{ File = ''; Folder = '/'; Direct = '/*' }[$_.Kind] })
    throw "範囲を広げる書き込みが効いていません。足りない範囲: $(@($short | Select-Object -First 10) -join '、')"
}

function Invoke-GitUpdate {
    param([Parameter(Mandatory)]$Update)
    $root = $Update.Root; $changes = $Update.Changes
    if ($Update.Needed) {
        if ($Update.First -cne $Update.Current) { Set-SparseRule $root $Update.Admin $Update.First }
        Set-SparseRule $root $Update.Admin $Update.Next
        $changes = Get-GitChange $root
    }
    # 実体が在るはずの所に、実体の代わりの文が在れば、実体の欠けである。それ以外の中身は、手元の編集として残す。
    # 足した分だけでなく、範囲の中の全部を毎回見る。足した分だけだと、実体の無いまま終わった次の回に、
    # 足す物が無くなって成功に見える。
    $added = [Collections.Generic.HashSet[string]]::new([string[]]$Update.Added, [StringComparer]::Ordinal)
    $lfs = Get-LfsTarget $Update @($Update.Covered | Where-Object { -not $Update.Index[$_].Hidden -or $added.Contains($_) }) $added
    $broken = @($lfs.get_Keys() | Where-Object { $lfs[$_] -ceq 'Pointer' })
    # 今回足した物は、まだ編集されていない。LFS の pointer なら実体と同じ事、ほかは登録した中身と同じ事を確かめる。
    $different = [Collections.Generic.HashSet[string]]::new([string[]]@(Select-GitDifference $root $changes @($Update.Added | Where-Object { -not $lfs.ContainsKey($_) })), [StringComparer]::Ordinal)
    $wrong = @($Update.Added | Where-Object {
            if (-not [IO.File]::Exists([IO.Path]::Combine($root, $_))) { $true }
            elseif ($lfs.ContainsKey($_)) { $lfs[$_] -ceq 'Other' }
            else { $different.Contains($_) }
        })
    if ($wrong.Count) { throw "足したファイルが、取得元の中身で入っていません: $(@($wrong | Select-Object -First 10) -join '、')" }
    if ($broken.Count) {
        throw (@((Get-LfsGapText $broken) + '直した後、ファイルごとに次の 1 行を pwsh で実行し、もう一度 update を実行してください。失敗したら、原因を直して、同じ行をもう一度実行してください。その位置に自分のファイルを置いた後は、上書きするので実行しないでください。') +
            @($broken | Select-Object -First 10 | ForEach-Object { "    $(Get-PathCommand Fill $root $_)" }) -join "`n")
    }
    [pscustomobject]@{
        Version = $Update.Version; Widened = $Update.Needed; Added = $Update.Added; Absent = $Update.Absent; Notices = @(Get-SubmoduleNotice $Update.Skipped)
        Leftover = @($Update.Leftover | Where-Object { [IO.File]::Exists([IO.Path]::Combine($root, $_)) })
    }
}

Export-ModuleMember -Function Invoke-Git, Find-GitManagedPath, Invoke-GitCheckout, Assert-GitCheckout, ConvertFrom-SparseRule,
    Get-GitAdminFolder, Get-GitUpdate, Assert-GitUpdate, Invoke-GitUpdate

#requires -Version 7.4
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'ClientProcess.psm1')
Import-Module (Join-Path $PSScriptRoot 'Selection.psm1')

function Invoke-Svn {
    param([Parameter(Mandatory)][string]$WorkingDirectory, [Parameter(Mandatory)][string[]]$Arguments, [string]$AllowedError = '')
    $result = Invoke-ClientProcess svn (@($Arguments[0], '--non-interactive') + @($Arguments | Select-Object -Skip 1)) $WorkingDirectory
    if ($result.ExitCode -ne 0 -and -not ($AllowedError -and $result.Error.Contains($AllowedError))) {
        throw "svn $($Arguments[0]) が失敗しました（$(Get-ClientErrorSummary $result)）。"
    }
    $result
}

function Get-XmlNode {
    param([string]$Text, [string]$XPath)
    $document = [Xml.XmlDocument]::new()
    $document.XmlResolver = $null
    $document.LoadXml($Text)
    $document.SelectNodes($XPath)
}

function Get-NodeText {
    param([Xml.XmlNode]$Node, [string]$XPath)
    $found = $Node.SelectSingleNode($XPath)
    if ($found) { $found.InnerText } else { '' }
}

# 外側の SVN が、保存先の親の直下で同じ名前を管理していれば、その名前を返す。
# 欠けているフォルダと削除の予約中の名前は、ディスクに無くてもここに出る。深さで除外した名前だけは通す。
# 引数の文字化けを避けるため、親は名前でなく作業ディレクトリとして渡す。
function Find-SvnManagedPath {
    param([Parameter(Mandatory)][string]$Parent, [Parameter(Mandatory)][string]$Name)
    # W155010: 親そのものが管理下に無い。直下の名前も管理されていない。
    $result = Invoke-Svn $Parent @('info', '--xml', '--depth', 'immediates', '.') -AllowedError 'W155010'
    if ($result.ExitCode -ne 0) { return }
    foreach ($entry in Get-XmlNode $result.Text '/info/entry') {
        $path = $entry.GetAttribute('path')
        if ($path.Equals($Name, [StringComparison]::OrdinalIgnoreCase) -and (Get-NodeText $entry 'wc-info/depth') -cne 'exclude') { return $path }
    }
}

function Join-SvnUrl {
    param([string]$Root, [string]$Path)
    if (-not $Path) { return $Root }
    $Root + '/' + (($Path.TrimEnd('/').Split('/') | ForEach-Object { [Uri]::EscapeDataString($_) }) -join '/')
}

# 起動の引数を、1 回の合計が Limit 文字以下になるように分ける。Windows の上限は、実行ファイルのパスと
# 引用符も含めて 32,766 文字で、件数の上限は無い。Fixed は、実行ファイルのパスと、毎回付ける引数。
function Split-Argument {
    param([Parameter(Mandatory)][string[]]$Fixed, [Parameter(Mandatory)][AllowEmptyCollection()][string[]]$Items, [int]$Limit = 30000)
    # 引用符 2 つと区切りの空白。中の " は、起動の時に \ が付く。
    $measure = { param([string]$Value) $Value.Length + 3 + $Value.Split('"').Count - 1 }
    $base = 0
    foreach ($value in $Fixed) { $base += & $measure $value }
    $chunk = [Collections.Generic.List[string]]::new(); $length = $base
    foreach ($item in $Items) {
        $size = & $measure $item
        if ($chunk.Count -and $length + $size -gt $Limit) { , $chunk.ToArray(); $chunk.Clear(); $length = $base }
        $chunk.Add($item); $length += $size
    }
    if ($chunk.Count) { , $chunk.ToArray() }
}

function Get-SvnProgram { (Get-Command 'svn.exe' -CommandType Application -TotalCount 1).Source }

# 固定した版で、選択した各パスの種類と、フォルダの配下のファイルを読む。取得元の全体は列挙しない。
function Get-SvnListing {
    param([string]$Root, [string]$Revision, [object[]]$Selection, [string]$Area)
    $files = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $folders = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $add = { param($Entry, $Name) [void]$(if ($Entry.GetAttribute('kind') -ceq 'dir') { $folders.Add($Name) } else { $files.Add($Name) }) }
    $names = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    foreach ($item in $Selection) { $names[[Uri]::UnescapeDataString((Join-SvnUrl $Root $item.Name))] = $item.Name }
    $options = 'info', '--non-interactive', '--xml', '-r', $Revision
    foreach ($targets in Split-Argument (@(Get-SvnProgram) + $options) @($Selection | ForEach-Object { "$(Join-SvnUrl $Root $_.Name)@$Revision" })) {
        # 存在しないパスは W170000 か W160013。残りの答えは返るので、無い物は一覧の不足として後で名指しする。
        # ほかの失敗では、svn はそこで止まり、XML が閉じない。無いパスが先に在ると両方の番号が出るので、番号だけでは決めない。
        $result = Invoke-ClientProcess svn ($options + $targets) $Area
        if ($result.ExitCode -ne 0 -and ($result.Error -notmatch 'W170000|W160013' -or -not $result.Text.TrimEnd().EndsWith('</info>'))) {
            # svn は、どのパスかを言わないか、最初の 1 つしか言わないので、1 つずつ聞き直す。
            $answers = @(if ($result.Error -match 'E175013|E170001|E215004') { foreach ($item in $Selection) { [pscustomobject]@{ Path = $item.Path; Error = (Invoke-ClientProcess svn ($options + "$(Join-SvnUrl $Root $item.Name)@$Revision") $Area).Error } } })
            $list = { param($Head, $Code) $paths = @($answers | Where-Object Error -Match $Code | ForEach-Object Path); if ($paths.Count) { "${Head}: $(@($paths | Select-Object -First 10) -join '、')" } }
            # E215004 は https:// の 401。資格情報が無いか合わない時にも出て、読めるパスまで失敗するので、権限が無いとは言わない。
            # 権限が無い時の番号は、https:// の 403 が E175013、svn:// が E170001。
            $told = @(& $list '先に認証を確かめてください。認証に失敗したパス' 'E215004') + @(& $list '読む権限の無いパス' 'E175013|E170001')
            throw "svn info が失敗しました（$(Get-ClientErrorSummary $result)）。$($told -join '。')"
        }
        foreach ($entry in Get-XmlNode $result.Text '/info/entry') {
            $name = ''
            if (-not $names.TryGetValue([Uri]::UnescapeDataString((Get-NodeText $entry 'url')), [ref]$name)) { throw "svn info が、指定していない場所を返しました: $(Get-NodeText $entry 'url')" }
            & $add $entry $name
        }
    }
    foreach ($item in Get-MinimalSelection $Selection) {
        $name = $item.Name
        if ($item.Kind -ceq 'File' -or -not $folders.Contains($name)) { continue }
        $depth = $item.Kind -ceq 'Folder' ? 'infinity' : 'files'
        $result = Invoke-Svn $Area @('list', '--xml', '--depth', $depth, '-r', $Revision, "$(Join-SvnUrl $Root $name)@$Revision")
        foreach ($entry in Get-XmlNode $result.Text '/lists/list/entry') { & $add $entry "$name/$(Get-NodeText $entry 'name')" }
    }
    [pscustomobject]@{ Files = $files; Folders = $folders }
}

# 渡したパスのうち、今の版より後に、取得元で消えたか、置き換わったか、変わった物を返す。
# 最新の一覧と比べるのでなく、履歴を読む。コピーか改名で置かれたフォルダの中は、最後に変わった版が古いままなので、
# 一覧では、別の中身に差し替わっていても、変わっていない物と見分けられない。
function Get-SvnStalePath {
    param([string]$Root, [string]$Url, [string]$Revision, [AllowEmptyCollection()][string[]]$Files, [AllowEmptyCollection()][string[]]$Folders)
    $entry = @(Get-XmlNode (Invoke-Svn $Root @('info', '--xml', '-r', 'HEAD', "$Url@HEAD")).Text '/info/entry')[0]
    $head = [long]$entry.GetAttribute('revision')
    if ($head -le [long]$Revision) { return }
    $isFile = [Collections.Generic.HashSet[string]]::new($Files, [StringComparer]::Ordinal)
    $edited = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $replaced = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($path in Get-XmlNode (Invoke-Svn $Root @('log', '-q', '-v', '--xml', '-r', "$([long]$Revision + 1):$head", "$Url@$head")).Text '/log/logentry/paths/path') {
        [void]($path.GetAttribute('action') -ceq 'M' ? $edited : $replaced).Add($path.InnerText)
    }
    # 履歴のパスは repository の根から書かれ、エスケープされていない。
    $base = [Uri]::UnescapeDataString((Get-NodeText $entry 'url')).Substring([Uri]::UnescapeDataString((Get-NodeText $entry 'repository/root')).Length)
    foreach ($path in $Files + $Folders) {
        # 親は、作業コピーの根より上も見る。親の M は property の変更なので、中の物は変わらない。
        $stale = $isFile.Contains($path) -and $edited.Contains("$base/$path")
        for ($name = "$base/$path"; $name -and -not $stale; $name = Get-ParentName $name) { $stale = $replaced.Contains($name) }
        if ($stale) { $path }
    }
}

# 範囲を書く。Depth は、渡した全部のパスの深さになる。
function Set-SvnDepth {
    param([string]$Root, [string]$Revision, [string]$Depth, [AllowEmptyCollection()][string[]]$Paths, [string[]]$Options = @())
    $arguments = @('update', '--parents', '--set-depth', $Depth, '--ignore-externals') + $Options + @('-r', $Revision, '--')
    foreach ($chunk in Split-Argument (@((Get-SvnProgram), '--non-interactive') + $arguments) @($Paths | ForEach-Object { ConvertTo-SvnTarget $_ })) {
        # 存在しないパスも化けた引数も終了 0 で返る。成否は、後の照合が決める。
        $null = Invoke-Svn $Root ($arguments + $chunk)
    }
}

# 末尾の @ は、名前の中の @ を版の指定と読ませないための物。
function ConvertTo-SvnTarget { param([string]$Path) $Path.Contains('@') ? "$Path@" : $Path }

# 一時領域へ取得し、固定した版と、展開されるはずのファイルを返す。
function Invoke-SvnCheckout {
    param([Parameter(Mandatory)]$Source, [Parameter(Mandatory)][object[]]$Selection, [Parameter(Mandatory)][string]$Area)
    # 日本語を含む URL も、引数では ASCII だけになる形で渡す。
    $url = [Uri]::new($Source.Url).AbsoluteUri.TrimEnd('/')
    $entry = @(Get-XmlNode (Invoke-Svn $Area @('info', '--xml', '-r', 'HEAD', "$url@HEAD")).Text '/info/entry')[0]
    if ($entry.GetAttribute('kind') -cne 'dir') { throw 'source.url はフォルダを指してください。' }
    $revision = $entry.GetAttribute('revision')
    $root = Get-NodeText $entry 'url'

    $listing = Get-SvnListing $root $revision $Selection $Area
    $absent = [Collections.Generic.List[string]]::new()
    $expected = Get-ExpectedFile $Selection $listing.Files $listing.Folders $absent

    $null = Invoke-Svn $Area @('checkout', '--depth', 'empty', '--ignore-externals', '-r', $revision, "$root@$revision", '.')
    $minimal = @(Get-MinimalSelection @($Selection | Where-Object { -not $absent.Contains($_.Path) }))
    # 直下だけの指定は、浅い順に、ほかの選択より先に打つ。後から打つと、下のフォルダの選択を作業コピーから外す。
    $direct = @($minimal | Where-Object Kind -CEQ 'Direct' | Sort-Object { $_.Name.Split('/').Count } -Stable)
    Set-SvnDepth $Area $revision 'files' @($direct | ForEach-Object Name)
    Set-SvnDepth $Area $revision 'infinity' @($minimal | Where-Object Kind -CNE 'Direct' | ForEach-Object Name)

    $definitions = foreach ($target in Get-XmlNode (Invoke-Svn $Area @('propget', 'svn:externals', '-R', '--xml', '.')).Text '/properties/target') {
        # svn は一時領域の絶対パスを返す。公開の後には無い場所なので、根からの相対パスにする。
        $where = [IO.Path]::GetRelativePath($Area, [IO.Path]::GetFullPath($target.GetAttribute('path'), $Area)).Replace('\', '/')
        # 空の行と、# で始まる注釈の行は、定義ではない。svn も、行の前の空白を除いてから見る。
        foreach ($line in (Get-NodeText $target 'property') -split "`r?`n") { if ($line.Trim() -match '^[^#]') { "$where : $($line.Trim())" } }
    }
    $notices = @()
    if ($definitions) {
        $notices = @('外部参照（svn:externals）の定義が在ります。取得はしていません。更新には svn update --ignore-externals を使ってください:') + @($definitions | ForEach-Object { "  $_" })
    }
    [pscustomobject]@{ Version = $revision; Files = $expected; Root = $root; Absent = $absent; Notices = $notices }
}

function Assert-SvnCheckout {
    param([Parameter(Mandatory)]$Checkout, [Parameter(Mandatory)][object[]]$Selection, [Parameter(Mandatory)][string]$Area)
    $minimal = @(Get-MinimalSelection @($Selection | Where-Object { -not $Checkout.Absent.Contains($_.Path) }))
    $folders = @($minimal | Where-Object Kind -CEQ 'Folder' | ForEach-Object { "$($_.Name)/" })
    $directs = @($minimal | Where-Object Kind -CEQ 'Direct' | ForEach-Object Name)
    $rootText = [Uri]::UnescapeDataString($Checkout.Root)
    $problems = [Collections.Generic.List[string]]::new()
    $files = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($entry in Get-XmlNode (Invoke-Svn $Area @('info', '--xml', '-R', '.')).Text '/info/entry') {
        $path = $entry.GetAttribute('path').Replace('\', '/')
        $relative = $path -ceq '.' ? '' : $path
        # commit.revision は最後に変わった版で、取得した版ではない。
        if ($entry.GetAttribute('revision') -cne $Checkout.Version) { $problems.Add("$path の版が $($entry.GetAttribute('revision'))") }
        if ([Uri]::UnescapeDataString((Get-NodeText $entry 'url')) -cne ($relative ? "$rootText/$relative" : $rootText)) { $problems.Add("$path の URL が違う") }
        if ($entry.GetAttribute('kind') -cne 'dir') { [void]$files.Add($relative); continue }
        # 選択へ至るだけの親は empty、直下だけの指定は files。広いと、次の更新で選択の外が入る。
        $inside = @($folders | Where-Object { "$relative/".StartsWith($_, [StringComparison]::Ordinal) }).Count -gt 0
        $wanted = $inside ? 'infinity' : ($relative -cin $directs ? 'files' : 'empty')
        $depth = Get-NodeText $entry 'wc-info/depth'
        if ($depth -cne $wanted) { $problems.Add("$path の深さが $depth（予定は $wanted）") }
    }
    if (-not $files.SetEquals([string[]]$Checkout.Files)) { $problems.Add('SVN が管理するファイルが、選択と一致しない') }
    if ($problems.Count) { throw "取得した SVN の作業コピーが予定と違います: $(@($problems | Select-Object -First 10) -join '、')" }

    $status = (Invoke-Svn $Area @('status', '--ignore-externals')).Text.Trim()
    if ($status) { throw "取得の直後の作業コピーに変更が在ります: $(@($status -split "`r?`n" | Select-Object -First 10) -join '、')" }
}

# 案内に出すコマンド。どこで打っても、その 1 個だけに効く形にする。Verb が無い時は、ファイルを消すコマンド。
# 中身を消すか戻すコマンドは、その位置に手元の物が無い時だけ出すか、何が消えるかを添えて出す。
# cleanup は、強制終了の後に手元で編集したファイルを変えなかったので、そのまま出す。
function Get-SvnCommand {
    param([string]$Verb, [string]$Root, [string]$Path = '')
    $full = [IO.Path]::GetFullPath($Path ? $Path : '.', $Root).TrimEnd('\')
    $head = $Verb ? "svn $Verb" : 'Remove-Item -LiteralPath'
    "$head '$([Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent(($Verb ? (ConvertTo-SvnTarget $full) : $full)))'"
}

# 管理下の全 node。Path は / 区切りで、根は空の文字。深さと予約は info に、欠けと競合とコピーは status にだけ出る。
# Based は、取得元から取った物が在る事。手元で足した物・コピーした物とその配下、深さで除外した物、file external は当たらない。
function Get-SvnNode {
    param([string]$Root)
    $name = { param($Entry) $path = $Entry.GetAttribute('path').Replace('\', '/'); $path -ceq '.' ? '' : $path }
    $states = [Collections.Generic.Dictionary[string, Xml.XmlElement]]::new([StringComparer]::Ordinal)
    # changelist に入れた物は、target でなく changelist の下に出る。
    foreach ($entry in Get-XmlNode (Invoke-Svn $Root @('status', '--xml', '-v', '--ignore-externals', '.')).Text '/status/target/entry | /status/changelist/entry') { $states[(& $name $entry)] = $entry.SelectSingleNode('wc-status') }
    $nodes = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
    foreach ($entry in Get-XmlNode (Invoke-Svn $Root @('info', '--xml', '-R', '.')).Text '/info/entry') {
        $path = & $name $entry; $depth = Get-NodeText $entry 'wc-info/depth'; $state = $null
        [void]$states.TryGetValue($path, [ref]$state)
        $item = $state ? $state.GetAttribute('item') : ''
        $local = -not $state -or $state.GetAttribute('file-external') -ceq 'true' -or ($item -cne 'replaced' -and ($item -ceq 'added' -or $state.GetAttribute('copied') -ceq 'true'))
        $nodes[$path] = [pscustomobject]@{
            Path = $path; IsFolder = $entry.GetAttribute('kind') -ceq 'dir'; Revision = $entry.GetAttribute('revision'); Url = Get-NodeText $entry 'url'
            Depth = $depth; Schedule = Get-NodeText $entry 'wc-info/schedule'; Item = $item
            PropsEdited = $state -and $state.GetAttribute('props') -ceq 'modified'; Based = $depth -cne 'exclude' -and -not $local
            Ordinary = $depth -ceq 'exclude' -or ((Get-NodeText $entry 'wc-info/schedule') -ceq 'normal' -and -not $local)
        }
    }
    $conflicts = @($states.GetEnumerator() | Where-Object { $_.Value.GetAttribute('item') -ceq 'conflicted' -or $_.Value.GetAttribute('props') -ceq 'conflicted' -or $_.Value.GetAttribute('tree-conflicted') -ceq 'true' } | ForEach-Object Key)
    [pscustomobject]@{ Nodes = $nodes; Conflicts = $conflicts; Locked = @($states.get_Values() | Where-Object { $_.GetAttribute('wc-locked') -ceq 'true' }).Count -gt 0 }
}

# 選択の範囲に、深さが足りないフォルダ。始める前と書いた後の両方で、同じ見方をする。
# Children は、/* のフォルダが既に持つ、管理下の子フォルダ（削除の予定も含む）。1 つでも在る時に --set-depth files を
# 打つと、その子が作業コピーから外れ、手元の削除と改名の予定が消える。だから、その親の深さは変えない。
# 手元で削除の予定に在るフォルダは広げない。Deleted を付けると、そのために広げられない物だけを返す。
function Get-SvnRangeGap {
    param([object[]]$Selection, $Nodes, [switch]$Deleted)
    $folders = [Collections.Generic.HashSet[string]]::new([string[]]@($Selection | Where-Object Kind -CEQ 'Folder' | ForEach-Object Name), [StringComparer]::Ordinal)
    $based = @($Nodes.get_Values() | Where-Object { $_.IsFolder -and $_.Based })
    if (-not $Deleted) { foreach ($name in $folders) { if (-not $Nodes.ContainsKey($name) -or -not $Nodes[$name].Based) { [pscustomobject]@{ Path = $name; Want = 'infinity'; Children = @() } } } }
    foreach ($node in $based) {
        if (($node.Schedule -ceq 'delete') -ne $Deleted -or ($node.Depth -ceq 'infinity' -and $node.Item -cne 'incomplete')) { continue }
        for ($name = $node.Path; $name -and -not $folders.Contains($name); $name = Get-ParentName $name) { }
        if ($name) { [pscustomobject]@{ Path = $node.Path; Want = 'infinity'; Children = @() } }
    }
    foreach ($item in $Selection | Where-Object Kind -CEQ 'Direct') {
        $node = $Nodes.ContainsKey($item.Name) -and $Nodes[$item.Name].Based ? $Nodes[$item.Name] : $null
        $children = @(if ($node) { $based | Where-Object { $_.Path -and (Get-ParentName $_.Path) -ceq $item.Name } | ForEach-Object Path })
        # 途中で止められたフォルダは、深さが files でも印（incomplete）が残り、続きが入っていない事が在る。
        if ([bool]($node -and $node.Schedule -ceq 'delete') -ne $Deleted -or ($node -and $node.Depth -cne 'empty' -and ($children.Count -or $node.Item -cne 'incomplete'))) { continue }
        [pscustomobject]@{ Path = $item.Name; Want = 'files'; Children = $children }
    }
}

# 広げる前の状態を読み、足す物と、広げるフォルダを決める。何も書かない。版は、今の版のまま変えない。
function Get-SvnUpdate {
    param([Parameter(Mandatory)][string]$Root, [Parameter(Mandatory)][object[]]$Selection)
    $work = Get-SvnNode $Root; $nodes = $work.Nodes
    if ($work.Locked) { throw "SVN の作業コピーに、前の実行の lock が残っています。SVN を使う道具がほかに動いていない事を確かめてから、次で外し、もう一度 update を実行してください。`n    $(Get-SvnCommand cleanup $Root)" }
    if ($work.Conflicts.Count) { throw "競合が残っています: $(@($work.Conflicts | Select-Object -First 10) -join '、')。解決してから、もう一度実行してください。" }
    $missing = @($nodes.get_Values() | Where-Object { $_.Item -cin 'missing', 'obstructed' } | ForEach-Object Path)
    $missing = @($missing | Where-Object { (Get-ParentName $_) -cnotin $missing })
    if ($missing.Count) {
        # その位置に物が在る時に revert を打つと、置いた物が、中の未管理のファイルごと消える。移すまで、コマンドは示さない。
        # 名前の大小文字だけを変えた物も、SVN は「無い」と答えるが、同じ位置に在る。
        # 何も無い時も、revert は、そこに登録した予定と property の変更を取り消すので、在れば名指しする。
        throw (@('SVN に登録せずに消したか、別の種類の物に置き換えたパスが在ります。範囲を広げると戻ってしまうので、始めずに止めました。コマンドの在る物は、戻すなら 1 つ目を、消すなら 2 つ目を実行してから、もう一度 update を実行してください。') +
            @($missing | Select-Object -First 10 | ForEach-Object {
                    $path = $_
                    if ($nodes[$path].Item -ceq 'obstructed') { "  $path : 別の種類の物が置かれている。置いた物を別の場所へ移してから、もう一度 update を実行してください。戻すか消すかは、その時に選べます。"; return }
                    if ([IO.Path]::Exists([IO.Path]::Combine($Root, $path))) { "  $path : 名前の大小文字だけが違う物が在る。元の名前に戻すか、別の場所へ移してから、もう一度 update を実行してください。名前を変える時は、元の名前に戻した後で、svn mv を使ってください。"; return }
                    $planned = @($nodes.get_Values() | Where-Object { ($_.Path -ceq $path -or $_.Path.StartsWith("$path/", [StringComparison]::Ordinal)) -and ($_.Schedule -cne 'normal' -or $_.PropsEdited) } | ForEach-Object Path)
                    "  $path$(if ($planned.Count) { " : 1 つ目は、登録した予定と property の変更も取り消します: $(@($planned | Select-Object -First 10) -join '、')$(if ($planned.Count -gt 10) { " ほか $($planned.Count - 10) 件" })。" })"
                    "    $(Get-SvnCommand ($nodes[$_].IsFolder ? 'revert -R' : 'revert') $Root $path)"; "    $(Get-SvnCommand 'rm' $Root $path)"
                }) -join "`n")
    }
    # 古い版で広げると、commit した中身がその版へ戻る。置き換えの予定の物は、置き換えた物の版を答えるので見ない。
    $revisions = @($nodes.get_Values() | Where-Object { $_.Based -and $_.Item -cne 'replaced' } | ForEach-Object Revision | Sort-Object -Unique)
    if ($revisions.Count -ne 1) { throw "作業コピーに、違う版の物が混ざっています（$(@($revisions | Select-Object -First 5) -join '、')）。commit の直後などに起きます。svn update --ignore-externals を実行してから、もう一度実行してください。" }
    $revision = $revisions[0]; $url = $nodes[''].Url

    $listing = Get-SvnListing $url $revision $Selection $Root
    $absent = [Collections.Generic.List[string]]::new()
    $expected = [Collections.Generic.HashSet[string]]::new((Get-ExpectedFile $Selection $listing.Files $listing.Folders $absent), [StringComparer]::Ordinal)
    $lacks = { param($Path) -not $nodes.ContainsKey($Path) -or -not $nodes[$Path].Based }
    $added = [string[]]@($expected | Where-Object { & $lacks $_ }); $folders = [string[]]@($listing.Folders | Where-Object { & $lacks $_ })
    if ($added.Count -or $folders.Count) {
        # 削除だけを commit した直後は、全 node が古い版のままで、混在には見えない。取得元の最新と比べないと、消した物が戻る。
        $stale = @(Get-SvnStalePath $Root $url $revision $added $folders)
        if ($stale.Count) { throw "足すパスが、今の版（$revision）より後に、取得元で消えたか変わっています: $(@($stale | Select-Object -First 10) -join '、')。svn update --ignore-externals を実行してから、もう一度実行してください。" }
    }
    $minimal = @(Get-MinimalSelection @($Selection | Where-Object { -not $absent.Contains($_.Path) }))
    $gaps = @(Get-SvnRangeGap $minimal $nodes)
    $exceptions = @($gaps | Where-Object { $_.Children.Count }); $gaps = @($gaps | Where-Object { -not $_.Children.Count })
    # 広げるはずなのに、削除の予定に在って広げられないフォルダ。黙って飛ばすと、狭いまま「足す物は無い」と言う。
    $deleted = [string[]]@(Get-SvnRangeGap $minimal $nodes -Deleted | Where-Object { -not $_.Children.Count } | ForEach-Object Path)
    [pscustomobject]@{
        Root = $Root; Version = $revision; Needed = $gaps.Count -gt 0 -or $deleted.Count -gt 0 -or $added.Count -gt 0 -or $folders.Count -gt 0
        Added = $added; Folders = $folders; Absent = $absent; Minimal = $minimal; Gaps = $gaps; Deleted = $deleted; Exceptions = $exceptions; Nodes = $nodes
        Leftover = [string[]]@($nodes.get_Values() | Where-Object { -not $_.IsFolder -and $_.Based -and $_.Schedule -cne 'delete' -and -not $expected.Contains($_.Path) } | ForEach-Object Path)
    }
}

# 足す位置と広げるフォルダと、その親に、手元の物と手元の予定が無い事を確かめる。Entries は、Added と Folders の位置に今在る物。
function Assert-SvnUpdate {
    param([Parameter(Mandatory)]$Update, [Parameter(Mandatory)][AllowEmptyCollection()][object[]]$Entries)
    if (-not $Update.Needed) { return }
    $folders = [Collections.Generic.HashSet[string]]::new([string[]]$Update.Folders, [StringComparer]::Ordinal)
    $blocked = [Collections.Generic.SortedDictionary[string, string]]::new([StringComparer]::Ordinal)
    $moveAway = '別の場所へ移すか消してから、もう一度 update を実行してください。'
    foreach ($entry in $Entries) {
        # 未管理のフォルダは引き継ぐ。ただし、大小文字だけが違う名前は、SVN が黙って飛ばす。
        if ($entry.Kind -ceq 'Folder' -and $entry.SameName -and $folders.Contains($entry.Target)) { continue }
        $blocked[$entry.Path] = "$(if ($entry.Kind -ceq 'Link') { 'リンク' } elseif ($entry.Kind -ceq 'File') { '手元のファイル' } elseif ($entry.SameName) { 'フォルダ' } else { '名前の大小文字だけが違うフォルダ' })が在る。$moveAway"
        # 途中で止められると、置いた後で登録の前のファイルが残る。手で消すと、[ ] を含む名前で別のファイルを消し得る。
        if ($entry.Kind -ceq 'File' -and $entry.IsTarget) { $blocked[$entry.Path] = "手元のファイルが在る。要る物なら、先に別の場所へ移してから、もう一度 update を実行してください。要らない物か、途中で止まった update の書きかけなら、次で消せます。今の中身は消えます。`n    $(Get-SvnCommand '' $Update.Root $entry.Path)" }
    }
    # 予定の在る物の上や下へ足すと、置き換えの予定に変わり、commit で取得元の中身が消える。
    # 足す物が無くても、広げるフォルダ自身とその親は見る。削除の予定に在ると、広げられないか、競合になる。
    foreach ($target in $Update.Added + $Update.Folders + $Update.Deleted + @($Update.Gaps | ForEach-Object Path)) {
        for ($path = $target; ; $path = Get-ParentName $path) {
            if ($Update.Nodes.ContainsKey($path) -and -not $Update.Nodes[$path].Ordinary) { $blocked[$path] = '手元で追加・削除・改名の予定に在る。commit するか、予定を取り消すか、別の名前にしてから、もう一度 update を実行してください。取り消すと、その位置に在る手元の物が元の中身で上書きされる事が在るので、先に別の場所へ移してください。' }
            if (-not $path) { break }
        }
    }
    if ($blocked.get_Count()) {
        throw (@("足す位置に、手元の物が在ります（$($blocked.get_Count()) か所）。") + @($blocked.get_Keys() | Select-Object -First 10 | ForEach-Object { "  $_ : $($blocked[$_])" }) +
            @(if ($blocked.get_Count() -gt 10) { "  ほか $($blocked.get_Count() - 10) か所" }) -join "`n")
    }
}

function Invoke-SvnUpdate {
    param([Parameter(Mandatory)]$Update)
    $root = $Update.Root; $revision = $Update.Version
    if ($Update.Needed) {
        $order = { $_.Split('/').Count }
        # --force は、空のフォルダを引き継ぎ、確認の後に増えた手元の物を上書きしないための物。
        Set-SvnDepth $root $revision 'files' @($Update.Gaps | Where-Object Want -CEQ 'files' | ForEach-Object Path | Sort-Object $order -Stable) '--force'
        Set-SvnDepth $root $revision 'infinity' @($Update.Gaps | Where-Object Want -CEQ 'infinity' | ForEach-Object Path | Sort-Object $order -Stable) '--force'
        # 取得元で作り替えられたフォルダは、深さが infinity でも中が欠け、フォルダへの指定では埋まらない。
        # フォルダを先に取る。ファイルから取ると、途中のフォルダが empty で作られ、以後の追加が入らない。
        $nodes = (Get-SvnNode $root).Nodes
        $lacking = @($Update.Folders | Where-Object { -not $nodes.ContainsKey($_) -or -not $nodes[$_].Based })
        Set-SvnDepth $root $revision 'infinity' @($lacking | Where-Object { (Get-ParentName $_) -cnotin $lacking }) '--force'
        if ($lacking.Count) { $nodes = (Get-SvnNode $root).Nodes }
        Set-SvnDepth $root $revision 'infinity' @($Update.Added | Where-Object { -not $nodes.ContainsKey($_) -or -not $nodes[$_].Based }) '--force'
        Assert-SvnWidened $Update
    }
    $notices = @(if ($Update.Exceptions.Count) {
            '[注意] 次のフォルダの直下に後から足されたファイルは、svn update では入りません。'
            '       svn update の後に、もう一度この update を実行してください。'
            foreach ($item in $Update.Exceptions) { "  $($item.Path)/   （下のフォルダ $(@($item.Children | ForEach-Object { "$_/" }) -join '、') の取得を保つため、$($item.Path)/ の範囲は広げていません）" }
        })
    [pscustomobject]@{ Version = $revision; Widened = $Update.Needed; Added = $Update.Added; Absent = $Update.Absent; Leftover = $Update.Leftover; Notices = $notices }
}

# svn は、飛ばした時も競合の時も終了 0 で返る。終了コードでなく、書いた後の node で決める。
# 範囲も読み直す。足すファイルが 0 件の時は、ファイルを見ても、書けなかった事に気付けない。
function Assert-SvnWidened {
    param($Update)
    $work = Get-SvnNode $Update.Root; $nodes = $work.Nodes
    if ($work.Conflicts.Count) { throw "範囲を広げた後に、競合が在ります: $(@($work.Conflicts | Select-Object -First 10) -join '、')" }
    $wrong = @($Update.Added + $Update.Folders | Where-Object {
            -not $nodes.ContainsKey($_) -or -not $nodes[$_].Based -or $nodes[$_].Schedule -cne 'normal' -or $nodes[$_].Item -cne 'normal' -or -not [IO.Path]::Exists([IO.Path]::Combine($Update.Root, $_)) })
    if ($wrong.Count) { throw "足したパスが、取得元の中身で入っていません: $(@($wrong | Select-Object -First 10) -join '、')" }
    # 例外は、書く前に決めた物だけを除く。書いた後の深さから求めると、書き込みの失敗と見分けられない。
    $kept = @($Update.Exceptions | ForEach-Object Path)
    $short = @(Get-SvnRangeGap $Update.Minimal $nodes | Where-Object { -not ($_.Want -ceq 'files' -and $_.Path -cin $kept) } | ForEach-Object { $_.Path + ($_.Want -ceq 'files' ? '/*' : '/') })
    if ($short.Count) { throw "範囲を広げる書き込みが効いていません。足りない範囲: $(@($short | Select-Object -First 10) -join '、')" }
}

Export-ModuleMember -Function Find-SvnManagedPath, Invoke-SvnCheckout, Assert-SvnCheckout, Split-Argument,
    Get-SvnUpdate, Assert-SvnUpdate, Invoke-SvnUpdate

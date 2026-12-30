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
    $names = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    foreach ($item in $Selection) { $names[[Uri]::UnescapeDataString((Join-SvnUrl $Root $item.Name))] = $item.Name }
    $options = 'info', '--non-interactive', '--xml', '-r', $Revision
    foreach ($targets in Split-Argument (@(Get-SvnProgram) + $options) @($Selection | ForEach-Object { "$(Join-SvnUrl $Root $_.Name)@$Revision" })) {
        # 存在しないパスは W170000 か W160013。残りの答えは返るので、無い物は一覧の不足として後で名指しする。
        $result = Invoke-ClientProcess svn ($options + $targets) $Area
        if ($result.ExitCode -ne 0 -and $result.Error -notmatch 'W170000|W160013') { throw "svn info が失敗しました（$(Get-ClientErrorSummary $result)）。" }
        foreach ($entry in Get-XmlNode $result.Text '/info/entry') {
            $name = ''
            if (-not $names.TryGetValue([Uri]::UnescapeDataString((Get-NodeText $entry 'url')), [ref]$name)) { throw "svn info が、指定していない場所を返しました: $(Get-NodeText $entry 'url')" }
            [void]$(if ($entry.GetAttribute('kind') -ceq 'dir') { $folders.Add($name) } else { $files.Add($name) })
        }
    }
    foreach ($item in Get-MinimalSelection $Selection) {
        $name = $item.Name
        if ($item.Kind -ceq 'File' -or -not $folders.Contains($name)) { continue }
        $depth = $item.Kind -ceq 'Folder' ? 'infinity' : 'files'
        $result = Invoke-Svn $Area @('list', '--xml', '--depth', $depth, '-r', $Revision, "$(Join-SvnUrl $Root $name)@$Revision")
        foreach ($entry in Get-XmlNode $result.Text '/lists/list/entry') {
            $child = "$name/$(Get-NodeText $entry 'name')"
            [void]$(if ($entry.GetAttribute('kind') -ceq 'dir') { $folders.Add($child) } else { $files.Add($child) })
        }
    }
    [pscustomobject]@{ Files = $files; Folders = $folders }
}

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
    foreach ($step in @('files', $direct), @('infinity', @($minimal | Where-Object Kind -CNE 'Direct'))) {
        $options = 'update', '--parents', '--set-depth', $step[0], '--ignore-externals', '-r', $revision, '--'
        # 末尾の @ は、名前の中の @ を版の指定と読ませないための物。
        $paths = @($step[1] | ForEach-Object { $_.Name.Contains('@') ? "$($_.Name)@" : $_.Name })
        foreach ($chunk in Split-Argument (@((Get-SvnProgram), '--non-interactive') + $options) $paths) {
            # 存在しないパスも化けた引数も終了 0 で返る。成否は、後のファイル集合の照合が決める。
            $null = Invoke-Svn $Area ($options + $chunk)
        }
    }

    $definitions = foreach ($target in Get-XmlNode (Invoke-Svn $Area @('propget', 'svn:externals', '-R', '--xml', '.')).Text '/properties/target') {
        # svn は一時領域の絶対パスを返す。公開の後には無い場所なので、根からの相対パスにする。
        $where = [IO.Path]::GetRelativePath($Area, [IO.Path]::GetFullPath($target.GetAttribute('path'), $Area)).Replace('\', '/')
        foreach ($line in (Get-NodeText $target 'property') -split "`r?`n") { if ($line.Trim()) { "$where : $($line.Trim())" } }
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

Export-ModuleMember -Function Find-SvnManagedPath, Invoke-SvnCheckout, Assert-SvnCheckout, Split-Argument

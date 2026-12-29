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

function Split-Chunk {
    param([object[]]$Items, [int]$Size = 100)
    for ($i = 0; $i -lt $Items.Count; $i += $Size) { , @($Items[$i..([Math]::Min($i + $Size, $Items.Count) - 1)]) }
}

# 固定した版で、選択した各パスの種類と、フォルダの配下のファイルを読む。取得元の全体は列挙しない。
function Get-SvnListing {
    param([string]$Root, [string]$Revision, [object[]]$Selection, [string]$Area)
    $files = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $folders = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $names = @{}
    foreach ($item in $Selection) { $names[[Uri]::UnescapeDataString((Join-SvnUrl $Root $item.Path))] = $item.Path.TrimEnd('/') }
    foreach ($chunk in Split-Chunk $Selection) {
        $targets = @($chunk | ForEach-Object { "$(Join-SvnUrl $Root $_.Path)@$Revision" })
        # 存在しないパスは W170000 か W160013。残りの答えは返るので、無い物は一覧の不足として後で名指しする。
        $result = Invoke-ClientProcess svn (@('info', '--non-interactive', '--xml', '-r', $Revision) + $targets) $Area
        if ($result.ExitCode -ne 0 -and $result.Error -notmatch 'W170000|W160013') { throw "svn info が失敗しました（$(Get-ClientErrorSummary $result)）。" }
        foreach ($entry in Get-XmlNode $result.Text '/info/entry') {
            $name = $names[[Uri]::UnescapeDataString((Get-NodeText $entry 'url'))]
            if (-not $name) { throw "svn info が、指定していない場所を返しました: $(Get-NodeText $entry 'url')" }
            [void]$(if ($entry.GetAttribute('kind') -ceq 'dir') { $folders.Add($name) } else { $files.Add($name) })
        }
    }
    foreach ($item in Get-MinimalSelection $Selection) {
        $name = $item.Path.TrimEnd('/')
        if (-not $item.IsFolder -or -not $folders.Contains($name)) { continue }
        $result = Invoke-Svn $Area @('list', '--xml', '-R', '-r', $Revision, "$(Join-SvnUrl $Root $item.Path)@$Revision")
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
    $expected = Get-ExpectedFile $Selection $listing.Files $listing.Folders

    $null = Invoke-Svn $Area @('checkout', '--depth', 'empty', '--ignore-externals', '-r', $revision, "$root@$revision", '.')
    # 末尾の @ は、名前の中の @ を版の指定と読ませないための物。
    $paths = @(Get-MinimalSelection $Selection | ForEach-Object { $name = $_.Path.TrimEnd('/'); $name.Contains('@') ? "$name@" : $name })
    foreach ($chunk in Split-Chunk $paths) {
        # 存在しないパスも化けた引数も終了 0 で返る。成否は、後のファイル集合の照合が決める。
        $null = Invoke-Svn $Area (@('update', '--parents', '--set-depth', 'infinity', '--ignore-externals', '-r', $revision, '--') + $chunk)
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
    [pscustomobject]@{ Version = $revision; Files = $expected; Root = $root; Notices = $notices }
}

function Assert-SvnCheckout {
    param([Parameter(Mandatory)]$Checkout, [Parameter(Mandatory)][object[]]$Selection, [Parameter(Mandatory)][string]$Area)
    $folders = @(Get-MinimalSelection $Selection | Where-Object IsFolder | ForEach-Object Path)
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
        # 選択の外のフォルダは、選択へ至る親だけで、深さは empty。広いと、次の更新で兄弟が入る。
        $inside = @($folders | Where-Object { "$relative/".StartsWith($_, [StringComparison]::Ordinal) }).Count -gt 0
        $depth = Get-NodeText $entry 'wc-info/depth'
        if ($depth -cne ($inside ? 'infinity' : 'empty')) { $problems.Add("$path の深さが $depth") }
    }
    if (-not $files.SetEquals([string[]]$Checkout.Files)) { $problems.Add('SVN が管理するファイルが、選択と一致しない') }
    if ($problems.Count) { throw "取得した SVN の作業コピーが予定と違います: $(@($problems | Select-Object -First 10) -join '、')" }

    $status = (Invoke-Svn $Area @('status', '--ignore-externals')).Text.Trim()
    if ($status) { throw "取得の直後の作業コピーに変更が在ります: $(@($status -split "`r?`n" | Select-Object -First 10) -join '、')" }
}

Export-ModuleMember -Function Find-SvnManagedPath, Invoke-SvnCheckout, Assert-SvnCheckout

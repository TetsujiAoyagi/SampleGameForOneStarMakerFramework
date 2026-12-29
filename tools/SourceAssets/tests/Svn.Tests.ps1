#requires -Version 7.4
param([string]$Case = '*', [string]$Record)
$script:CaseFilter = $Case
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
Start-Record $Record 'Svn'

function Svn { param([string]$Folder, [string[]]$Arguments) (Invoke-Process 'svn' (@($Arguments[0], '--non-interactive') + @($Arguments | Select-Object -Skip 1)) $Folder).Out }
function Get-StatusLine { param([string]$Folder, [string[]]$Options = @()) @((Svn $Folder (@('status') + $Options)) -split "`r?`n" | Where-Object { $_.Trim() } | ForEach-Object { $_ -replace '\s+', ' ' }) }

# trunk に素材、vendor に外部参照の先を置く。最後の版は素材に触れず、HEAD と最終変更版を分ける。
$material = Get-Material
$baseRepository = Join-Path $TestRoot 'base.svn'
$null = Invoke-Process 'svnadmin' @('create', $baseRepository)
$import = Join-Path $TestRoot 'import'
foreach ($path in $material.Keys) { Write-Content (Join-Path $import 'trunk') $path $material[$path] }
Write-Content $import 'vendor/kit/ext.bin' (New-Content 'external')
$null = Svn $TestRoot @('import', '-q', '-m', 'one', $import, (Get-FileUrl $baseRepository))
$baseWork = Join-Path $TestRoot 'base-work'
$null = Svn $TestRoot @('checkout', '-q', (Get-FileUrl $baseRepository), $baseWork)
$null = Svn $baseWork @('propset', 'svn:externals', '^/vendor/kit kit', 'trunk/town/models')
$null = Svn $baseWork @('commit', '-q', '-m', 'externals')
Write-Content $baseWork 'vendor/kit/ext.bin' (New-Content 'external 2')
$null = Svn $baseWork @('commit', '-q', '-m', 'unrelated')

function New-SvnCase {
    param([scriptblock]$Prepare)
    $folder = Join-Path $TestRoot ('c' + [Guid]::NewGuid().ToString('N').Substring(0, 6))
    [void][IO.Directory]::CreateDirectory($folder)
    $repository = Join-Path $folder 'repo'
    Copy-Item -LiteralPath $baseRepository -Destination $repository -Recurse
    $case = [pscustomobject]@{ Folder = $folder; Url = (Get-FileUrl $repository) + '/trunk'; Out = Join-Path $folder 'out'; Seed = Join-Path $folder 'seed'; Material = [ordered]@{} }
    foreach ($path in $material.Keys) { $case.Material[$path] = $material[$path] }
    if ($Prepare) { Push-Change $case $Prepare }
    $case
}
function Get-SvnSource { param($Case) @{ vcs = 'svn'; url = $Case.Url } }
function Push-Change {
    param($Case, [scriptblock]$Change)
    if (-not [IO.Directory]::Exists($Case.Seed)) { $null = Svn $Case.Folder @('checkout', '-q', '--ignore-externals', $Case.Url, $Case.Seed) }
    & $Change $Case.Seed
    $null = Svn $Case.Seed @('add', '-q', '--force', '.')
    $null = Svn $Case.Seed @('commit', '-q', '-m', 'change')
}
function Set-Material { param($Case, [string]$Folder, [string]$Path, [string]$Seed) $Case.Material[$Path] = New-Content $Seed 700; Write-Content $Folder $Path $Case.Material[$Path] }

function Get-Example {
    param($Case, [string]$Pair, [string]$Destination = $Case.Out)
    $role, $name = $Pair.Split('/')
    $result = Invoke-Checkout (Save-Config $Case.Folder (Get-ExampleConfig (Get-SvnSource $Case))) $role $name $Destination
    Assert-Success $result
    $result
}

# 更新の後も、全 node が取得元の HEAD に在る事を確かめる。URL と深さは記録に残る。
function Assert-Updated { param($Case, [string]$Root) $nodes = ([xml](Svn $Root @('info', '--xml', '-R', '.'))).info.entry; Assert-Set @((Svn $Case.Folder @('info', '--show-item', 'revision', $Case.Url)).Trim()) @($nodes.revision | Sort-Object -Unique) '更新後の版' }

# 外部参照の定義の行を、字下げも含めて比べる。場所は、公開の後にも在る、作業コピーの根からの相対パスである。
function Assert-ExternalNotice {
    param($Result, [string[]]$Folders, [string]$Message)
    Assert-Set @($Folders | ForEach-Object { "  $_ : ^/vendor/kit kit" }) @($Result.Out -split "`r?`n" | Where-Object { $_.Contains('^/vendor/kit') }) $Message
    Assert (-not $Result.Out.Contains('.sa-')) "結果に一時領域が出た: $($Result.Out)"
}

Invoke-Case '例の 3 組' {
    $case = New-SvnCase
    $head = (Svn $case.Folder @('info', '--show-item', 'revision', $case.Url)).Trim()
    foreach ($pair in $ExpectedSelection.Keys) {
        $out = Join-Path $case.Folder $pair.Replace('/', '-'); $files = $ExpectedSelection[$pair]
        $result = Get-Example $case $pair $out
        Assert ($result.Out -match "版: $head\r?\n" -and $result.Out.Contains($out) -and $result.Out -match "ファイル: $($files.Count) 件") "結果の表示: $($result.Out)"
        Assert-WorkingFile $out $case.Material $files
        $nodes = ([xml](Svn $out @('info', '--xml', '-R', '.'))).info.entry
        Assert-Set @($head) @($nodes.revision | Sort-Object -Unique) "$pair の版"
        foreach ($node in $nodes) {
            $path = $node.path.Replace('\', '/')
            Assert ($node.url -ceq ($path -eq '.' ? $case.Url : "$($case.Url)/$path")) "URL: $($node.url)"
            if ($node.kind -eq 'dir') { Assert ($node.'wc-info'.depth -ceq ($path -in '.', 'town', 'forest', 'shared' ? 'empty' : 'infinity')) "$path の深さ: $($node.'wc-info'.depth)" }
        }
        Assert-Set @() (Get-StatusLine $out @('--ignore-externals')) "$pair が clean でない"
        # 外部参照の定義は、選択の中に在る時だけ知らせる。
        Assert-ExternalNotice $result @(if ($pair -eq 'background/town') { 'town/models' }) "$pair の外部参照の表示"
        [IO.File]::AppendAllText((Join-Path $out $files[0]), 'x')
        Assert-Set @("M $($files[0].Replace('/', '\'))") (Get-StatusLine $out @('--ignore-externals')) "$pair の編集を検出しない"
    }
    Assert-NoWorkArea $case.Folder
}

Invoke-Case '存在しないパスと種類の違い' {
    $case = New-SvnCase
    foreach ($bad in @('town/none/', '取得元に無い'), @('none.bin', '取得元に無い'), @('town/models', 'フォルダ'), @('shared/colors.ase/', 'ファイル')) {
        $config = Save-Config $case.Folder (Get-PathConfig (Get-SvnSource $case) @('town/audio/', $bad[0]))
        Assert-Failure (Invoke-Checkout $config r p $case.Out) $bad[1] $case.Out
    }
}

Invoke-Case '空白・日本語・@ を含む名前' {
    $names = 'odd 1/素材 甲.bin', 'odd 1/深い 所/a@2.bin', 'at@x/b.bin', 'solo@1.bin'
    $case = New-SvnCase {
        param($wc)
        foreach ($path in $names + 'at/x.bin' + '素材/c.bin') { Write-Content $wc $path (New-Content $path) }
        $null = Svn $wc @('add', '-q', '--force', '.')
        foreach ($folder in '.', 'odd 1/深い 所') { $null = Svn (Join-Path $wc $folder) @('propset', 'svn:externals', '^/vendor/kit kit', '.') }
    }
    foreach ($path in $names + '素材/c.bin') { $case.Material[$path] = New-Content $path }
    $result = Invoke-Checkout (Save-Config $case.Folder (Get-PathConfig (Get-SvnSource $case) @('odd 1/', 'at@x/', 'solo@1.bin'))) r p $case.Out
    Assert-Success $result
    Assert-ExternalNotice $result @('.', 'odd 1/深い 所') '根と、空白・日本語を含むフォルダの外部参照の表示'
    Assert-WorkingFile $case.Out $case.Material $names
    # 引数の文字は、実行環境の code page によって化ける。どの環境でも、正しく取るか失敗するかのどちらかである。
    $other = Join-Path $case.Folder 'other'
    $result = Invoke-Checkout (Save-Config $case.Folder (Get-PathConfig (Get-SvnSource $case) @('素材/'))) r p $other
    if ($result.ExitCode -eq 0) { Assert-WorkingFile $other $case.Material @('素材/c.bin') } else { Assert-Failure $result '不足|svn' $other }
}

Invoke-Case '編集を commit できる' {
    $case = New-SvnCase; $null = Get-Example $case 'background/town'
    Set-Material $case $case.Out 'town/models/house.fbx' 'edited'
    $null = Svn $case.Out @('commit', '-q', '-m', 'edit')
    $check = Join-Path $case.Folder 'check'; $null = Svn $case.Folder @('checkout', '-q', '--ignore-externals', $case.Url, $check)
    Assert-WorkingFile $check $case.Material @($material.Keys)
}

Invoke-Case '取得元が進んだ後の svn update' {
    $case = New-SvnCase
    $town = Join-Path $case.Folder 'town'; $sound = Join-Path $case.Folder 'sound'
    $null = Get-Example $case 'background/town' $town; $null = Get-Example $case 'sound/town' $sound
    Push-Change $case {
        param($wc)
        foreach ($path in 'town/models/house.fbx', 'town/models/added/a.bin', 'town/audio/bell.wav', 'town/audio/added.wav', 'root.bin', 'town/readme.bin', 'town/new.bin', 'town/sibling/s.bin', 'forest/models/tree.fbx') { Set-Material $case $wc $path "$path v2" }
    }
    $null = Svn $sound @('update'); Assert-Updated $case $sound
    Assert-WorkingFile $sound $case.Material @('town/audio/bell.wav', 'town/audio/added.wav')
    $null = Svn $town @('update', '--ignore-externals'); Assert-Updated $case $town
    Assert-WorkingFile $town $case.Material ($ExpectedSelection['background/town'] + 'town/models/added/a.bin')
}

Invoke-Case '外側の Git 作業コピーの中へ置く' {
    $case = New-SvnCase; $outer = Join-Path $case.Folder 'outer'
    $null = Invoke-Process 'git' @('init', '-q', $outer)
    Write-Content $outer 'Assets/keep.bin' (New-Content 'keep')
    $null = Invoke-Process 'git' @('add', '-A') $outer
    $before = (Invoke-Process 'git' @('status', '--porcelain') $outer).Out; $content = Get-OuterGitContent $outer
    $null = Get-Example $case 'background/town' (Join-Path $outer 'Assets/new')
    Assert ((Invoke-Process 'git' @('status', '--porcelain') $outer).Out -ceq "${before}?? Assets/new/`n") '外側の status'
    Assert-Set $content (Get-OuterGitContent $outer) '外側の設定と追跡ファイル'
}

function New-OuterSvn {
    param($Case)
    $repository = Join-Path $Case.Folder 'outer-repo'; $outer = Join-Path $Case.Folder 'outer'
    $null = Invoke-Process 'svnadmin' @('create', $repository)
    $null = Svn $Case.Folder @('checkout', '-q', (Get-FileUrl $repository), $outer)
    foreach ($path in 'Assets/keep.bin', 'Assets/Art/a.bin', 'Assets/Del/b.bin', 'Assets/Far/c.bin') { Write-Content $outer $path (New-Content $path) }
    $null = Svn $outer @('add', '-q', '--force', '.'); $null = Svn $outer @('commit', '-q', '-m', 'outer'); $null = Svn $outer @('update', '-q')
    $outer
}

# 外側の SVN の、全 node の URL・版・深さ・予約と、追跡ファイル。公開に成功しても変わらない物だけである。
# 除外した名前は比べない。そこへ公開すると、svn info は外側の登録の代わりに、公開した作業コピーを答える。
function Get-OuterSvnContent {
    param([string]$Outer)
    $nodes = @(([xml](Svn $Outer @('info', '--xml', '-R', '.'))).info.entry)
    $nodes = @($nodes | Where-Object { $_.'wc-info'.'wcroot-abspath' -ceq $nodes[0].'wc-info'.'wcroot-abspath' -and $_.'wc-info'.depth -cne 'exclude' })
    foreach ($node in $nodes) { "$($node.path): $($node.url) 版 $($node.revision) 深さ $($node.'wc-info'.depth) 予約 $($node.'wc-info'.schedule)" }
    Get-TrackedFile $Outer @($nodes | Where-Object kind -eq 'file' | ForEach-Object path)
}

Invoke-Case '外側の SVN 作業コピーの中へ置く' {
    $case = New-SvnCase; $outer = New-OuterSvn $case; $before = Get-OuterSvnContent $outer
    $null = Get-Example $case 'background/town' (Join-Path $outer 'Assets/new')
    Assert-Set @('? Assets\new') (Get-StatusLine $outer) '外側の status'
    Assert-Set $before (Get-OuterSvnContent $outer) '外側の node と追跡ファイル'
    # 深さで除外した名前は、外側が管理していない物として通す。
    $null = Svn $outer @('update', '-q', '--set-depth', 'exclude', 'Assets/Far'); $before = Get-OuterSvnContent $outer
    $null = Get-Example $case 'sound/town' (Join-Path $outer 'Assets/Far')
    Assert-Set @('? Assets\new', '? Assets\Far') (Get-StatusLine $outer) '除外した場所へ置いた後の外側の status'
    Assert-Set $before (Get-OuterSvnContent $outer) '除外した場所へ置いた後の、外側の node と追跡ファイル'
    # 外側が管理していないフォルダの下も通す。
    [void][IO.Directory]::CreateDirectory((Join-Path $outer 'Assets/loose'))
    $null = Get-Example $case 'sound/town' (Join-Path $outer 'Assets/loose/in')
    Assert-Set @('? Assets\new', '? Assets\Far', '? Assets\loose') (Get-StatusLine $outer) '管理外のフォルダの下'
    Assert-Set $before (Get-OuterSvnContent $outer) '管理外のフォルダの下へ置いた後の、外側の node と追跡ファイル'
}

Invoke-Case '入れ子の SVN では、内側の作業コピーが管理を受け持つ' {
    $case = New-SvnCase; $outer = New-OuterSvn $case; $inner = Join-Path $outer 'Assets'
    # 外側が管理する Assets を、別の作業コピーに置き換える。外側は Assets/Art を管理したままである。
    [IO.Directory]::Move($inner, (Join-Path $case.Folder 'moved-assets'))
    $repository = Join-Path $case.Folder 'inner-repo'; $null = Invoke-Process 'svnadmin' @('create', $repository)
    $made = Join-Path $case.Folder 'inner-work'; $null = Svn $case.Folder @('checkout', '-q', (Get-FileUrl $repository), $made)
    [IO.Directory]::Move($made, $inner)
    $before = Get-StatusLine $outer
    $null = Get-Example $case 'sound/town' (Join-Path $inner 'Art')
    Assert-Set (@($before) + '? Assets\Art') (Get-StatusLine $outer) '外側の status'
    Assert-Set @('? Art') (Get-StatusLine $inner) '内側の status'
}

Invoke-Case '外側の SVN が管理している名前を拒む' {
    $case = New-SvnCase; $outer = New-OuterSvn $case
    [IO.Directory]::Move((Join-Path $outer 'Assets/Art'), (Join-Path $case.Folder 'moved-art'))
    $null = Svn $outer @('rm', '-q', 'Assets/Del')
    $before = Get-StatusLine $outer
    Assert-Set @('! Assets\Art', '! Assets\Art\a.bin', 'D Assets\Del') $before '準備した外側の status'
    $config = Save-Config $case.Folder (Get-ExampleConfig (Get-SvnSource $case))
    foreach ($name in 'Art', 'art', 'Del') {
        $destination = Join-Path $outer "Assets/$name"
        Assert-Failure (Invoke-Checkout $config background town $destination) '管理しています' $destination
        Assert-Set $before (Get-StatusLine $outer) "$name で外側が変わった"
    }
}

Complete-Test

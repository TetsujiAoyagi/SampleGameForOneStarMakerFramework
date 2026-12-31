#requires -Version 7.4
param([string]$Case = '*', [string]$Record)
$script:CaseFilter = $Case
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
Start-Record $Record 'Svn'
Import-Module (Join-Path $ToolRoot 'SvnCheckout.psm1') -Force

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

Invoke-Case '外部参照の注釈の行は、定義として表示しない' {
    $case = New-SvnCase; $file = Join-Path $case.Folder 'externals'
    $write = { param($Folder, $Text) [IO.File]::WriteAllText($file, $Text); $null = Svn (Join-Path $case.Seed $Folder) @('propset', 'svn:externals', '--encoding', 'UTF-8', '-F', $file, '.') }
    Push-Change $case { & $write 'town/audio' "# 注釈 ^/vendor/kit old`n^/vendor/kit kit`n  # ^/vendor/kit indented`n`n"; & $write 'shared' "# ^/vendor/kit only`n" }
    # 対照: SVN 自身も、字下げした物を含めて注釈と読み、kit だけを取る。
    $plain = Join-Path $case.Folder 'plain'; $null = Svn $case.Folder @('checkout', '-q', "$($case.Url)/town/audio", $plain)
    Assert-Set @('kit') @([IO.Directory]::GetDirectories($plain) | ForEach-Object { [IO.Path]::GetFileName($_) } | Where-Object { $_ -cne '.svn' }) '準備: SVN が取る外部参照'
    $result = Invoke-Checkout (Save-Config $case.Folder (Get-PathConfig (Get-SvnSource $case) @('town/audio/', 'shared/'))) r p $case.Out; Assert-Success $result
    Assert-ExternalNotice $result @('town/audio') '注釈を除いた外部参照の表示'
    # 注釈だけなら、定義が在るとは言わない。
    $other = Join-Path $case.Folder 'other'; $result = Invoke-Checkout (Save-Config $case.Folder (Get-PathConfig (Get-SvnSource $case) @('shared/'))) r p $other; Assert-Success $result
    Assert (-not $result.Out.Contains('svn:externals')) "注釈だけなのに、定義が在ると表示した: $($result.Out)"
}

Invoke-Case 'Windows が返すエラー文を、文字化けさせずに示す' {
    # 取得元のファイルを排他で開き、Windows の文を含む失敗を作る。文が英語の Windows では、直す前の code でも通る。
    $case = New-SvnCase; $reason = [ComponentModel.Win32Exception]::new(32).Message; Write-Record 'reason' ([ordered]@{ text = $reason })
    $held = [IO.File]::Open((Join-Path $case.Folder 'repo/db/current'), 'Open', 'Read', 'None')
    try { $result = Invoke-Checkout (Save-Config $case.Folder (Get-PathConfig (Get-SvnSource $case) @('town/audio/'))) r p $case.Out } finally { $held.Dispose() }
    Assert-Failure $result 'E720032' $case.Out
    Assert ($result.Err.Contains($reason.Trim())) "Windows の文が読めない: $($result.Err)"
    # Git は UTF-8 で書く。SVN に合わせて、こちらを化けさせない。
    $text = & (Get-Module SvnCheckout) { (Invoke-ClientProcess git @('-C', '無い 素材', 'status') $args[0]).Error } $case.Folder
    Assert ($text.Contains("'無い 素材'")) "Git の文が読めない: $text"
}

# この PC の中だけで動く svnserve。読む権限は file:/// では効かないので、authz を効かせる時に使う。
function Invoke-WithServer {
    param([string]$Folder, [scriptblock]$Body)
    for ($try = 1; ; $try++) {
        $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0); $listener.Start(); $port = $listener.LocalEndpoint.Port; $listener.Stop()
        $start = [Diagnostics.ProcessStartInfo]::new('svnserve'); $start.UseShellExecute = $false; $start.CreateNoWindow = $true
        foreach ($argument in '-d', '--foreground', '--listen-host', '127.0.0.1', '--listen-port', "$port", '-r', $Folder) { $start.ArgumentList.Add($argument) }
        $server = [Diagnostics.Process]::Start($start)
        try {
            # つながるまで試す。ほかの process にポートを取られた svnserve は終わるので、別のポートでやり直す。
            $ready = $false
            while (-not $ready -and -not $server.HasExited) { try { [Net.Sockets.TcpClient]::new('127.0.0.1', $port).Dispose(); $ready = $true } catch [Net.Sockets.SocketException] { Write-Verbose $_.Exception.Message } }
            if ($ready -and -not $server.HasExited) { return & $Body "svn://127.0.0.1:$port" }
            if ($try -ge 5) { throw 'svnserve を起動できません。' }
        }
        finally { if (-not $server.HasExited) { $server.Kill(); $server.WaitForExit() }; $server.Dispose() }
    }
}

Invoke-Case '読む権限の無いパスを名指しする' {
    $case = New-SvnCase; $conf = Join-Path $case.Folder 'repo/conf'
    [IO.File]::WriteAllText((Join-Path $conf 'svnserve.conf'), "[general]`nanon-access = read`nauthz-db = authz`n")
    [IO.File]::WriteAllText((Join-Path $conf 'authz'), "[/]`n* = r`n[/trunk/forest]`n* =`n[/trunk/shared/other.ase]`n* =`n")
    # ツールの設定は svn:// を受け付けないので、取得の関数を直に呼ぶ。
    $item = { param($Path, $Optional) [pscustomobject]@{ Path = $Path; Kind = $Path.EndsWith('/') ? 'Folder' : 'File'; Name = $Path.TrimEnd('/'); Optional = $Optional } }
    Invoke-WithServer $case.Folder {
        param($Server)
        $take = { param($Items) $area = [IO.Directory]::CreateDirectory((Join-Path $case.Folder ('a' + [Guid]::NewGuid().ToString('N').Substring(0, 6)))).FullName; Invoke-SvnCheckout ([pscustomobject]@{ Url = "$Server/repo/trunk" }) $Items $area }
        $open = & $item 'town/audio/' $false; $none = & $item 'none/' $true
        # 対照: 権限の無いパスを選ばなければ、同じ取得元から取れる。
        $checkout = & $take @($none, $open); Assert-Set @('town/audio/bell.wav') $checkout.Files '読めるパスだけの取得'; Assert-Set @('none/') $checkout.Absent '無い任意'
        # 無いパスが先に在ると、svn は「無い」と「権限が無い」の両方を書いて、XML の途中で止まる。
        foreach ($items in @($none, $open, (& $item 'forest/' $false), (& $item 'shared/other.ase' $true)), @($open, (& $item 'shared/other.ase' $true), (& $item 'forest/' $false))) {
            $message = Get-Message { & $take $items }
            Assert ($message -match 'E170001' -and $message -match '読む権限の無いパス: ' -and $message.Contains('forest/') -and $message.Contains('shared/other.ase') -and -not $message.Contains('none/') -and -not $message.Contains('town/audio/')) "権限の無いパスだけを名指ししない: $message"
        }
    }
    # https:// では番号が違う。HTTP の 403 と 401 に svn 1.15.0 が返した文を、クライアントの代わりに返して確かめる。
    # 401 は、資格情報が無いか合わない時にも出る。読めるパスまで全部失敗し得るので、権限が無いとは言わない。
    $forbidden = "svn: E175013: Access to '/repo/!svn/rvr/5/trunk/x' forbidden"
    $login = "svn: E215004: Authentication failed and interactive prompting is disabled; see the --force-interactive option`nsvn: E215004: No more credentials or we tried too many times.`nAuthentication failed"
    $answer = {
        param($Items, $Reasons, $Area)
        function Invoke-ClientProcess {
            param($Name, $Arguments)
            # 実物と同じに、失敗した最初のパスで止まる。
            $reason = foreach ($argument in $Arguments) { if ($argument -match '/trunk/(.+)@5$' -and $Reasons[$Matches[1]]) { $Reasons[$Matches[1]]; break } }
            [pscustomobject]@{ ExitCode = [int][bool]$reason; Text = $reason ? '<?xml version="1.0"?><info>' : '<?xml version="1.0"?><info></info>'; Error = "$reason" }
        }
        Get-SvnListing 'https://example.invalid/repo/trunk' 5 $Items $Area
    }
    $items = (& $item 'town/audio/' $false), (& $item 'forest/' $false), (& $item 'shared/other.ase' $true); $denied = '読む権限の無いパス: '; $failed = '認証に失敗したパス: '
    foreach ($shape in @{ Reasons = @{ forest = $forbidden; 'shared/other.ase' = $forbidden }; Has = "$($denied)forest/、shared/other.ase"; Not = $failed },
        @{ Reasons = @{ 'town/audio' = $login; forest = $login; 'shared/other.ase' = $login }; Has = "$($failed)town/audio/、forest/、shared/other.ase"; Not = $denied },
        @{ Reasons = @{ forest = $login; 'shared/other.ase' = $forbidden }; Has = "$($failed)forest/。$($denied)shared/other.ase"; Not = 'town/audio/' }) {
        $message = Get-Message { & (Get-Module SvnCheckout) $answer $items $shape.Reasons $case.Folder }
        Assert ($message.EndsWith($shape.Has) -and -not $message.Contains($shape.Not)) "https の答えの読み分け: $message"
        Assert ($message.Contains('先に認証を確かめてください') -eq $shape.Has.Contains($failed)) "認証の案内: $message"
    }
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

function New-PlaceCase { New-SvnCase { param($wc) $place = Get-PlaceMaterial; foreach ($path in $place.Keys) { $case.Material[$path] = $place[$path]; Write-Content $wc $path $place[$path] } } }
function Assert-Depth {
    param([string]$Root, [string[]]$Expected)
    $nodes = @(([xml](Svn $Root @('info', '--xml', '-R', '.'))).info.entry | Where-Object kind -eq 'dir')
    Assert-Set $Expected @($nodes | ForEach-Object { "$($_.path.Replace('\', '/')) $($_.'wc-info'.depth)" }) 'フォルダの深さ'
}

Invoke-Case '場所の雛形で取得し、更新で直下だけが入る' {
    $case = New-PlaceCase; $config = Save-Config $case.Folder (Get-PlaceConfig (Get-SvnSource $case))
    foreach ($run in @('lamp', ($PlaceShared + $PlaceCell['1_2'] + $PlaceLight)), @('builder', ($PlaceShared + $PlaceCell['1_2']))) {
        $out = Join-Path $case.Folder $run[0]; $result = Invoke-Checkout $config $run[0] 'north/1_2' $out; Assert-Success $result
        Assert-WorkingFile $out $case.Material $run[1]; Assert-AbsentNotice $result @()
    }
    $cell = 'areas/north/cells/north_1_3'
    $result = Invoke-Checkout $config lamp 'north/1_3' $case.Out; Assert-Success $result
    Assert-AbsentNotice $result @("$cell/north_light_1_3/")
    Assert-WorkingFile $case.Out $case.Material ($PlaceShared + $PlaceCell['1_3'])
    $depths = '. empty', 'areas files', 'areas/kit infinity', 'areas/kit/deep infinity', 'areas/north files', 'areas/north/cells empty', "$cell files", "$cell/north_base_1_3 infinity", "$cell/north_base_1_3/deep infinity"
    Assert-Depth $case.Out $depths

    $inside = 'areas/new.bin', 'areas/north/new.bin', "$cell/new.bin", "$cell/north_base_1_3/new/n.bin"
    Push-Change $case {
        param($wc)
        foreach ($path in $inside + 'areas/kit/a.bin' + 'areas/extra/e.bin' + 'areas/north/extra/e.bin' + "$cell/north_light_1_3/l.psd" + 'areas/north/cells/new.bin' + 'areas/spare/s.bin') { Set-Material $case $wc $path "$path v2" }
    }
    $null = Svn $case.Out @('update', '--ignore-externals'); Assert-Updated $case $case.Out
    # 後から出来た任意のフォルダは、SVN の更新では入らない（README に書いた差）。
    Assert-WorkingFile $case.Out $case.Material ($PlaceShared + $PlaceCell['1_3'] + $inside)
    Assert-Depth $case.Out ($depths + "$cell/north_base_1_3/new infinity")
}

Invoke-Case '一緒に取る場所は、どちらを選んでも同じ集合になる' {
    $case = New-PlaceCase; $config = Save-Config $case.Folder (Get-PlaceConfig (Get-SvnSource $case))
    foreach ($place in 'north/1_2', 'north/1_3') {
        $out = Join-Path $case.Folder $place.Replace('/', '-'); $result = Invoke-Checkout $config painter $place $out; Assert-Success $result
        Assert-WorkingFile $out $case.Material ($PlaceShared + $PlaceCell['1_2'] + $PlaceCell['1_3'] + $PlaceLight)
        Assert-AbsentNotice $result @('areas/north/cells/north_1_3/north_light_1_3/')
    }
}

Invoke-Case '無い必須・綴りの誤り・種類の違う任意を名指しする' {
    $case = New-PlaceCase
    Assert-PlaceFailure (Get-SvnSource $case) $case.Folder $case.Out
}

Invoke-Case '引数の合計が起動の上限を超える選択' {
    # URL では # が 3 文字になる。ローカルのパスは短いまま、100 個以内で上限を超えさせる。
    $folder = 'n' + '#' * 110; $names = @(1..95 | ForEach-Object { '{0}/{1:d2}.bin' -f $folder, $_ })
    $case = New-SvnCase { param($wc) foreach ($path in $names + "$folder/other.bin") { Set-Material $case $wc $path $path } }
    $length = 0; foreach ($path in $names) { $length += "$($case.Url)/$($path.Replace('#', '%23'))".Length + 1 }
    Write-Record 'length' ([ordered]@{ paths = $names.Count; characters = $length })
    Assert ($names.Count -le 100 -and $length -gt 32767) "上限を超えず、対照にならない: $length"
    Assert-Success (Invoke-Checkout (Save-Config $case.Folder (Get-PathConfig (Get-SvnSource $case) $names)) r p $case.Out)
    Assert-WorkingFile $case.Out $case.Material $names
}

Invoke-Case '引数は文字数だけで分ける' {
    $fixed = 'C:\Program Files\svn.exe', 'update', '--'; $overhead = 0; foreach ($value in $fixed) { $overhead += $value.Length + 3 }
    foreach ($shape in @(300, 400), @(3000, 5), @(20, 29000)) {
        $items = @(1..$shape[0] | ForEach-Object { ('n' * $shape[1]) + $_ })
        $chunks = @(Split-Argument $fixed $items)
        Assert (($chunks | ForEach-Object { $_ }) -join '|' -ceq ($items -join '|')) '順序か中身が変わった'
        $sizes = @($chunks | ForEach-Object { $sum = $overhead; foreach ($item in $_) { $sum += $item.Length + 3 }; $sum })
        Write-Record 'chunks' ([ordered]@{ items = $items.Count; sizes = $sizes })
        Assert (-not @($sizes | Where-Object { $_ -gt 30000 }).Count) "上限を超えた: $($sizes -join ', ')"
        # 件数では分けない。最後の 1 つを除き、次の 1 個が入らない所まで詰まる。
        Assert (-not @($sizes | Select-Object -SkipLast 1 | Where-Object { $_ + $shape[1] + 7 -le 30000 }).Count) "余りを残して分けた: $($sizes -join ', ')"
    }
}

Invoke-Case '範囲の不足の見方' {
    $gap = { param($Wanted, $Rows)
        $nodes = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
        foreach ($row in $Rows) { $nodes[$row[0]] = [pscustomobject]@{ Path = $row[0]; IsFolder = $true; Based = $true; Depth = $row[1]; Schedule = $row.Count -gt 2 ? $row[2] : 'normal'; Item = $row.Count -gt 3 ? $row[3] : 'normal' } }
        & (Get-Module SvnCheckout) { Get-SvnRangeGap $args[0] $args[1] } @($Wanted | ForEach-Object { [pscustomobject]@{ Kind = $_.EndsWith('/*') ? 'Direct' : 'Folder'; Name = $_ -creplace '/\*?$' } }) $nodes | ForEach-Object { "$($_.Path) $($_.Want) [$($_.Children -join ',')]" } }
    $top = , @('', 'empty')
    Assert-Set @('a infinity []', 'b files []') (& $gap @('a/', 'b/*') $top) '無いフォルダ'
    Assert-Set @() (& $gap @('a/', 'b/*') ($top + @(, @('a', 'infinity')) + @(, @('b', 'files')))) '足りている'
    Assert-Set @('a/in infinity []') (& $gap @('a/') ($top + @(, @('a', 'infinity')) + @(, @('a/in', 'files')))) '深い所だけが浅い'
    Assert-Set @('b files [b/in]') (& $gap @('b/*') ($top + @(, @('b', 'empty')) + @(, @('b/in', 'infinity')))) '子を持つ直下の指定'
    Assert-Set @('b files [b/in]') (& $gap @('b/*') ($top + @(, @('b', 'empty')) + @(, @('b/in', 'infinity', 'delete')))) '削除の予定の子も数える'
    Assert-Set @() (& $gap @('a/', 'b/*') ($top + @(, @('a', 'files', 'delete')) + @(, @('b', 'empty', 'delete')))) '手元で消したフォルダは広げない'
    Assert-Set @('a infinity []', 'b files []') (& $gap @('a/', 'b/*') ($top + @(, @('a', 'infinity', 'normal', 'incomplete')) + @(, @('b', 'files', 'normal', 'incomplete')))) '途中で止められたフォルダ'
}

Complete-Test

#requires -Version 7.4
param([string]$Case = '*', [string]$Record, [int]$Shard = -1)
# 件数が多いので、独立した process に分けて流す。取得元も一時領域も process ごとに作る。
$shards = 10
if ($Shard -lt 0) {
    $path = $PSCommandPath
    $options = @('-Case', $Case) + $(if ($Record) { '-Record', $Record } else { @() })
    $runs = @(0..($shards - 1) | ForEach-Object -ThrottleLimit $shards -Parallel {
            $lines = @(& ([Environment]::ProcessPath) -NoProfile -File $using:path @using:options -Shard $_ 2>&1 | ForEach-Object { "$_" })
            [pscustomobject]@{ ExitCode = $LASTEXITCODE; Lines = $lines }
        })
    $runs.Lines | Where-Object { $_ -notmatch '^実行 \d+ 件' }
    $counts = @($runs.Lines | Where-Object { $_ -match '^実行 (\d+) 件、失敗 (\d+) 件$' } | ForEach-Object { , @([int]$Matches[1], [int]$Matches[2]) })
    $total = 0; $failed = 0
    foreach ($count in $counts) { $total += $count[0]; $failed += $count[1] }
    "実行 $total 件、失敗 $failed 件（UNKNOWN $(@($runs.Lines -cmatch '^UNKNOWN ').Count) 件を含む）"
    # 分け方を誤ると、同じケースを繰り返して残りを流さないまま緑になる。
    $names = @($runs.Lines | Where-Object { $_ -match '^(PASS|FAIL|UNKNOWN) (.+) \(' } | ForEach-Object { $Matches[2] })
    if (@($names | Sort-Object -Unique).Count -ne $total) { '同じケースを 2 回以上流しました。'; $failed++ }
    # 途中で落ちた process は件数の行を出さない。
    exit $(if ($total -and -not $failed -and $counts.Count -eq $shards -and -not @($runs | Where-Object ExitCode).Count) { 0 } else { 1 })
}
$script:CaseFilter = $Case
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$script:ShardCount = $shards; $script:ShardIndex = $Shard
Start-Record $Record "Update-$Shard"
foreach ($module in 'Config', 'Selection', 'GitCheckout', 'SvnCheckout') { Import-Module (Join-Path $ToolRoot "$module.psm1") -Force }

$env:GIT_CONFIG_GLOBAL = Join-Path $TestRoot 'global.gitconfig'
foreach ($name in 'GIT_DIR', 'GIT_WORK_TREE', 'GIT_INDEX_FILE', 'GIT_LFS_SKIP_SMUDGE', 'GIT_TRACE2_EVENT') { Remove-Item -LiteralPath "Env:$name" -ErrorAction Ignore }
[IO.File]::WriteAllText($env:GIT_CONFIG_GLOBAL, "[user]`n`tname = tester`n`temail = tester@example.invalid`n[core]`n`tautocrlf = false`n")
$null = Invoke-Process 'git' @('lfs', 'install', '--skip-repo')

function Git { param([string]$Folder, [string[]]$Arguments) (Invoke-Process 'git' $Arguments $Folder).Out }
function Svn { param([string]$Folder, [string[]]$Arguments) (Invoke-Process 'svn' (@($Arguments[0], '--non-interactive') + @($Arguments | Select-Object -Skip 1)) $Folder).Out }

# ---- 両 VCS に共通の操作。どちらでも同じ素材と同じ編集を置き、同じ期待で比べる。 ----

# Files は最初の版のパス、Old は最初の定義の paths。Out は、それで取得した作業コピー。
function New-UpdateCase {
    param([string]$Vcs, [string[]]$Files, [string[]]$Old, [switch]$NoCheckout)
    $folder = Join-Path $TestRoot ('c' + [Guid]::NewGuid().ToString('N').Substring(0, 6)); [void][IO.Directory]::CreateDirectory($folder)
    $case = [pscustomobject]@{ Vcs = $Vcs; Folder = $folder; Origin = Join-Path $folder 'origin'; Url = ''; Seed = Join-Path $folder 'seed'; Out = Join-Path $folder 'out'; Material = @{} }
    $case.Url = Get-FileUrl $case.Origin
    if ($Vcs -ceq 'git') {
        $null = Git $folder @('init', '-q', '--bare', '-b', 'main', $case.Origin); $null = Git $case.Origin @('config', 'uploadpack.allowFilter', 'true')
        $null = Git $folder @('init', '-q', '-b', 'main', $case.Seed); $null = Git $case.Seed @('remote', 'add', 'origin', $case.Url)
        [IO.File]::WriteAllText((Join-Path $case.Seed '.gitattributes'), "*.psd filter=lfs diff=lfs merge=lfs -text`n")
    }
    else { $null = Invoke-Process 'svnadmin' @('create', $case.Origin); $null = Svn $folder @('checkout', '-q', $case.Url, $case.Seed) }
    Publish-Origin $case { param($wc) foreach ($path in $Files) { Set-Origin $case $path $path } } $Old
    if (-not $NoCheckout) { Assert-Success (Invoke-Checkout (Join-Path $case.Seed 'def/art.json') r p $case.Out) }
    $case
}
function Set-Origin { param($Case, [string]$Path, [string]$Seed) $Case.Material[$Path] = New-Content $Seed 700; Write-Content $Case.Seed $Path $Case.Material[$Path] }
function Remove-Origin { param($Case, [string]$Path) if ($Case.Vcs -ceq 'git') { $null = Git $Case.Seed @('rm', '-rq', $Path) } else { $null = Svn $Case.Seed @('update', '-q'); $null = Svn $Case.Seed @('rm', '-q', $Path) } }
function Get-CaseSource { param($Case) $source = @{ vcs = $Case.Vcs; url = $Case.Url }; if ($Case.Vcs -ceq 'git') { $source.branch = 'main' }; $source }
function Write-Definition { param([string]$Root, $Config) Write-Content $Root 'def/art.json' ([Text.Encoding]::UTF8.GetBytes((ConvertTo-Json $Config -Depth 10))) }
# 取得元を 1 版進める。Paths を渡すと、定義も同じ版で変える。
function Publish-Origin {
    param($Case, [scriptblock]$Change, [string[]]$Paths = @(), [string[]]$Optional = @())
    if ($Change) { $null = & $Change $Case.Seed }
    if ($Paths) { Write-Definition $Case.Seed (Get-OptionalConfig (Get-CaseSource $Case) (@('def/') + $Paths) $Optional) }
    if ($Case.Vcs -ceq 'git') { $null = Git $Case.Seed @('add', '-A'); $null = Git $Case.Seed @('commit', '-q', '-m', 'change'); $null = Git $Case.Seed @('push', '-q', 'origin', 'main') }
    else { $null = Svn $Case.Seed @('add', '-q', '--force', '.'); $null = Svn $Case.Seed @('commit', '-q', '-m', 'change'); $null = Svn $Case.Seed @('update', '-q') }
}
function Sync-Work { param($Case, [string]$Root = $Case.Out) if ($Case.Vcs -ceq 'git') { $null = Git $Root @('pull', '-q', '--no-rebase') } else { $null = Svn $Root @('update', '-q', '--ignore-externals') } }
function Invoke-Update { param($Case, [string[]]$Options = @(), [string]$Root = $Case.Out, [hashtable]$Environment = @{}) Invoke-Tool (@('update', '-Config', (Join-Path $Root 'def/art.json')) + $Options) -Environment $Environment }
function Get-Hash { param($Case, [string[]]$Paths) $hashes = @{}; foreach ($path in $Paths) { $hashes[$path] = Get-Sha256 $Case.Material[$path] }; $hashes }

# 範囲の設定。拒否した回は、これも 1 つも変わらない。Git では index のバイト列も見る。
function Get-RangeState {
    param($Case, [string]$Root = $Case.Out)
    if ($Case.Vcs -ceq 'git') { foreach ($name in 'info/sparse-checkout', 'config.worktree', 'config', 'index') { "$name $(Get-Sha256 ([IO.File]::ReadAllBytes((Join-Path $Root ".git/$name"))))" } }
    else { ([xml](Svn $Root @('info', '--xml', '-R', '.'))).info.entry | ForEach-Object { "$($_.path) $($_.revision) $($_.'wc-info'.depth) $($_.'wc-info'.schedule)" } }
}
# 管理下のファイル。Git では、index に在って skip-worktree が無く、ディスクに在る物。
function Get-ManagedFile {
    param($Case, [string]$Root = $Case.Out)
    $paths = if ($Case.Vcs -ceq 'git') { (Git $Root @('--no-optional-locks', 'ls-files', '-t', '-z')).Split([char]0, [StringSplitOptions]::RemoveEmptyEntries) | Where-Object { $_.StartsWith('H ') } | ForEach-Object { $_.Substring(2) } }
    else { ([xml](Svn $Root @('info', '--xml', '-R', '.'))).info.entry | Where-Object kind -EQ 'file' | ForEach-Object { $_.path.Replace('\', '/') } }
    @($paths | Where-Object { [IO.File]::Exists([IO.Path]::Combine($Root, $_)) })
}
function Get-Tag { param([string]$Root, [string]$Path) (Git $Root @('--no-optional-locks', '--literal-pathspecs', 'ls-files', '-t', '--', $Path)).Split(' ')[0] }

function Assert-Updated {
    param($Case, $Before, [string[]]$Added, [string[]]$Options = @(), [string]$Root = $Case.Out)
    $result = Invoke-Update $Case $Options $Root
    Assert-Success $result
    Assert-WorkState $Before (Get-WorkState $Root $Case.Vcs) (Get-Hash $Case $Added)
    Assert-Set $Added (Get-Section $result '足したファイル: \d+ 件') '足したファイルの表示'
    $result
}
function Get-Section { param($Result, [string]$Head) $on = $false; foreach ($line in $Result.Out -split "`r?`n") { if ($on -and $line.StartsWith('  ')) { $line.Trim() } else { $on = $line -cmatch "^$Head" } } }
# 事前の拒否。意図した理由で止まり、ファイルも範囲も変わらない。
function Assert-Refused {
    param($Case, [string]$Reason, [string[]]$Options = @(), [string]$Root = $Case.Out, [string]$Config)
    $before = Get-WorkState $Root $Case.Vcs; $range = @(Get-RangeState $Case $Root)
    Enter-Check $Reason
    $result = if ($Config) { Invoke-Tool (@('update', '-Config', $Config) + $Options) } else { Invoke-Update $Case $Options $Root }
    Assert ($result.ExitCode -ne 0 -and $result.Err -match $Reason) "理由が '$Reason' でない（終了 $($result.ExitCode)）: $($result.Err)"
    Assert-Set $range @(Get-RangeState $Case $Root) '範囲の設定'
    Assert-WorkState $before (Get-WorkState $Root $Case.Vcs) @{} "拒否（$Reason）"
    $result
}
# 案内に出たコマンドを、表示された文字列のまま、別のフォルダの PowerShell で実行する。
function Get-ShownCommand { param($Result, [string]$Like = '*') @($Result.Err -split "`r?`n" | ForEach-Object Trim | Where-Object { $_ -cmatch '^(git -C|Remove-Item|svn) ' -and $_ -like $Like }) }
function Invoke-Shown { param([string]$Command) $result = Invoke-Process ([Environment]::ProcessPath) @('-NoProfile', '-Command', "$Command; exit `$LASTEXITCODE") -AllowFailure; Assert ($result.ExitCode -eq 0) "案内のコマンドが失敗した: $Command $($result.Err)" }

$basic = 'root.bin', 'town/readme.bin', 'town/extra.bin', 'town/models/house.fbx', 'town/models/house.psd', 'town/models/deep/roof.bin', 'town/models/gone.bin', 'town/models/old.bin', 'town/audio/bell.wav',
    'forest/readme.bin', 'forest/models/tree.fbx', 'forest/models/tree.psd', 'forest/models/sub/leaf.bin', 'shared/colors.ase', 'shared/other.ase', 'far/away.bin'
$old = 'town/models/', 'shared/colors.ase'
$oldFiles = 'def/art.json', 'town/models/house.fbx', 'town/models/house.psd', 'town/models/deep/roof.bin', 'town/models/gone.bin', 'town/models/old.bin', 'shared/colors.ase'
$new = $old + 'forest/models/' + 'town/*'
$newFiles = 'forest/models/tree.fbx', 'forest/models/tree.psd', 'forest/models/sub/leaf.bin', 'town/readme.bin', 'town/extra.bin'

foreach ($vcs in 'git', 'svn') {
    Invoke-Case "AC1 $vcs 足された範囲だけが入る" -Judged {
        $places = 'cells/list.bin', 'cells/c1/a.bin', 'cells/c1/notes/n.bin', 'cells/c2/a.bin', 'cells/c2/notes/n.bin', 'cells/c3/a.bin', 'opt/o.bin', 'plain/p.bin', 'plain/sub/s.bin', 'plain/sub/deep/d.bin', 'plain/other/x.bin'
        $case = New-UpdateCase $vcs ($basic + $places) $old -NoCheckout
        # 場所の組（together）を含むので、この 1 件だけは雛形の定義を使う。
        $source = Get-CaseSource $case
        $define = { param($Together, $Base, $Optional)
            $config = [ordered]@{ version = 2; source = $source; roles = @{ art = @{ '{cell}' = @('base', 'cell') } }; groups = @{ base = @{ paths = @('def/', 'town/models/') + $Base; optional = @('late/') + $Optional }; cell = @{ paths = @('cells/{cell}/*') } } }
            if ($Together) { $config.together = @{ art = @(, @('c1', 'c2')) } }
            Write-Definition $case.Seed $config
        }
        Publish-Origin $case { & $define $false @('shared/colors.ase') @() }
        Assert-Success (Invoke-Checkout (Join-Path $case.Seed 'def/art.json') art c1 $case.Out)
        Publish-Origin $case { & $define $true @('shared/', 'forest/models/', 'town/*', 'plain/*', 'plain/sub/*') @('opt/') }
        Sync-Work $case
        $second = Join-Path $case.Folder 'second'; Copy-Item -LiteralPath $case.Out -Destination $second -Recurse -Force
        [IO.File]::Delete((Join-Path $second ".$vcs/source-assets.json"))
        $added = $newFiles + 'shared/other.ase' + 'plain/p.bin' + 'plain/sub/s.bin' + 'cells/c2/a.bin' + 'opt/o.bin'
        # 期待のもう 1 つの出所。新しい定義で、同じ版を新しく取得した集合。
        $fresh = Join-Path $case.Folder 'fresh'; Assert-Success (Invoke-Checkout (Join-Path $case.Seed 'def/art.json') art c1 $fresh)
        $before = Get-WorkState $case.Out $vcs; $managed = Get-ManagedFile $case
        Assert-Set ($oldFiles + 'cells/c1/a.bin') $managed '準備: 広げる前の集合'
        Enter-Check '広げる'
        $result = Assert-Updated $case $before $added
        Assert-Set @($managed + (Get-ManagedFile $case $fresh) | Sort-Object -Unique) (Get-ManagedFile $case) '前の範囲と、新しく取得した集合との和'
        Assert-AbsentNotice $result @('late/')
        if ($vcs -ceq 'git') {
            $local = @((Git $case.Out @('--no-lazy-fetch', 'cat-file', '--batch-all-objects', '--batch-check')) -split "`n" | Where-Object { $_ -match ' blob ' } | ForEach-Object { $_.Split(' ')[0] })
            $outside = @((Git $case.Origin @('ls-tree', '-rz', 'main')).Split([char]0, [StringSplitOptions]::RemoveEmptyEntries) | Where-Object { $_.Split("`t")[1] -cin 'root.bin', 'town/audio/bell.wav', 'forest/readme.bin', 'far/away.bin', 'cells/list.bin', 'cells/c1/notes/n.bin', 'cells/c3/a.bin', 'plain/other/x.bin', 'plain/sub/deep/d.bin' } | ForEach-Object { $_.Split("`t")[0].Split(' ')[2] })
            Assert ($outside.Count -eq 9) '選択の外の対照が足りない'; Assert-Set @() @($local | Where-Object { $_ -cin $outside }) '選択の外のファイル本体が入った'
        }
        # 記録を消した作業コピーに、取得した時の職種と場所を渡す。次からは指定なしで動く。
        Enter-Setup '記録の無い作業コピー'; $before = Get-WorkState $second $vcs
        $null = Assert-Refused $case '記録が在りません' @() $second
        $null = Assert-Updated $case $before $added @('-Role', 'art', '-Profile', 'c1') $second
        $null = Assert-Updated $case (Get-WorkState $second $vcs) @() @() $second
        $null = Assert-Updated $case (Get-WorkState $second $vcs) @() @('-Role', 'art', '-Profile', 'c1') $second
    }

    Invoke-Case "AC2 $vcs 手元の編集が 1 つも変わらない" -Judged {
        $case = New-UpdateCase $vcs $basic $old; $out = $case.Out; $isGit = $vcs -ceq 'git'
        Publish-Origin $case $null $new; Sync-Work $case
        $put = { param($Path) Write-Content $out $Path (New-Content "mine $Path") }
        $add = { param($Path) & $put $Path; if ($isGit) { $null = Git $out @('add', '--sparse', $Path) } else { $null = Svn $out @('add', '-q', '--parents', $Path) } }
        if ($isGit) { [IO.File]::AppendAllText((Join-Path $out '.git/info/exclude'), "*.o`n") }
        if ($isGit) {
            # commit は、ほかの編集より先に済ませる。範囲の外の、commit 済みの物・その後に消した物。
            foreach ($path in 'mine/committed.bin', 'mine/committed-gone.bin', 'town/committed.bin') { & $add $path }
            $null = Git $out @('commit', '-q', '-m', 'mine'); [IO.File]::Delete((Join-Path $out 'mine/committed-gone.bin'))
        }
        # 前の範囲。
        & $put 'town/models/house.fbx'; & $put 'shared/colors.ase'; & $add 'town/models/added.bin'; & $put 'town/models/loose.bin'; & $put 'town/models/cache.o'
        if ($isGit) {
            $null = Git $out @('add', 'town/models/house.fbx'); & $put 'town/models/house.fbx.tmp'; [IO.File]::Move((Join-Path $out 'town/models/house.fbx.tmp'), (Join-Path $out 'town/models/house.fbx'), $true)
            $null = Git $out @('rm', '-q', 'town/models/gone.bin'); $null = Git $out @('mv', 'town/models/old.bin', 'town/models/renamed.bin')
            [IO.File]::Copy((Join-Path $out 'town/models/deep/roof.bin'), (Join-Path $out 'town/models/copy.bin')); $null = Git $out @('add', 'town/models/copy.bin')
        }
        else {
            $null = Svn $out @('rm', '-q', 'town/models/gone.bin'); $null = Svn $out @('mv', '-q', 'town/models/old.bin', 'town/models/renamed.bin')
            $null = Svn $out @('cp', '-q', 'town/models/deep', 'town/models/copied'); $null = Svn $out @('cp', '-q', 'town/models/deep/roof.bin', 'town/copy.bin')
        }
        # 足す範囲（足すパスとは重ならない所）と、どちらの範囲でもない所。
        & $add 'town/added.bin'; & $put 'town/loose.bin'; & $put 'town/cache.o'; & $put 'forest/models/loose.bin'
        & $add 'mine/staged.bin'; & $add 'mine/edited.bin'; Write-Content $out 'mine/edited.bin' (New-Content 'edited'); & $put 'mine/loose.bin'; & $put 'mine/cache.o'
        $before = Get-WorkState $out $vcs
        $wanted = $isGit ? @('MM town/models/house.fbx', 'D  town/models/gone.bin', 'D  town/models/old.bin', 'A  town/models/renamed.bin', 'AM mine/edited.bin', ' D mine/committed-gone.bin', '!! mine/cache.o') :
            @('M       town/models/house.fbx', 'D       town/models/gone.bin', 'D       town/models/old.bin', 'A  +    town/models/renamed.bin', 'A  +    town/copy.bin', 'A       mine/staged.bin', 'I       mine/cache.o')
        Assert-Set $wanted @($before.Status | Where-Object { $_ -cin $wanted }) '準備: 編集の種類が揃っている'
        if ($isGit) {
            # 規則の 1 回目の書き込みだけを写しに行う。ここでファイルが動くと、2 回目の失敗の時に守る物がもう無い。
            $copy = Join-Path $case.Folder 'first'; Copy-Item -LiteralPath $out -Destination $copy -Recurse -Force; $start = Get-WorkState $copy git; $tags = Git $copy @('--no-optional-locks', 'ls-files', '-t')
            $first = & (Get-Module GitCheckout) { $update = Get-GitUpdate $args[0] $args[1] $args[2]; if ($update.First -cne $update.Current) { Set-SparseRule $args[0] $args[1] $update.First; $update.First } } $copy (Join-Path $copy '.git') @(Resolve-SourceSelection (Read-SourceAssetConfig (Join-Path $copy 'def/art.json')) r p)
            Assert ($first -and [IO.File]::ReadAllText((Join-Path $copy '.git/info/sparse-checkout')) -ceq $first) '準備: 1 回目の書き込みが無い'
            Enter-Check '1 回目の書き込み'; Assert-WorkState $start (Get-WorkState $copy git) @{} '1 回目の書き込みの後'; Assert ((Git $copy @('--no-optional-locks', 'ls-files', '-t')) -ceq $tags) '1 回目の書き込みで skip-worktree の印が変わった'
        }
        # 期待は、元の状態と、取得元に在って手元に無い物から作る。新しく取得した集合は使わない。
        Enter-Check '編集を残したまま広げる'
        $null = Assert-Updated $case $before $newFiles
        $null = Assert-Updated $case (Get-WorkState $out $vcs) @()
    }

    Invoke-Case "AC3 $vcs 足す位置の手元の物で止まる" -Judged {
        $case = New-UpdateCase $vcs ($basic + 'art/box/b.bin' + 'art/box/deep/c.bin') $old; $out = $case.Out
        if ($vcs -ceq 'svn') { Publish-Origin $case { param($wc) [void][IO.Directory]::CreateDirectory((Join-Path $wc 'forest/models/empty')) } }
        Publish-Origin $case $null ($new + 'art/'); Sync-Work $case
        $outside = [IO.Directory]::CreateDirectory((Join-Path $case.Folder 'outside')).FullName; Write-Content $outside 'keep.bin' (New-Content 'keep')
        $drop = { param($Path) $full = Join-Path $out $Path; if ([IO.Directory]::Exists($full)) { [IO.Directory]::Delete($full, -not [IO.DirectoryInfo]::new($full).LinkTarget) } else { [IO.File]::Delete($full) } }
        $refuse = { param($Path, $Reason, $Clean) Assert-Refused $case "$([regex]::Escape($Path)) : .*$Reason"; Enter-Setup '次の物を置く'; foreach ($item in $Clean) { & $drop $item } }
        Write-Content $out 'town/readme.bin' (New-Content 'mine'); & $refuse 'town/readme.bin' '手元のファイル' 'town/readme.bin'
        [void][IO.Directory]::CreateDirectory((Join-Path $out 'town/extra.bin')); & $refuse 'town/extra.bin' 'フォルダ' 'town/extra.bin'
        Write-Content $out 'art/box' (New-Content 'mine'); & $refuse 'art/box' '手元のファイル' 'art'
        Write-Content $out 'forest' (New-Content 'mine'); & $refuse 'forest' '手元のファイル' 'forest'
        $null = New-Item -ItemType Junction -Path (Join-Path $out 'art') -Target $outside; & $refuse 'art' 'リンク' 'art'
        if ($vcs -ceq 'svn') {
            [void][IO.Directory]::CreateDirectory((Join-Path $out 'Forest')); & $refuse 'forest' '大小文字だけ' 'Forest'
            foreach ($folder in @('art', @('art')), @('forest', @('forest', 'forest/models', 'forest/models/empty'))) {
                $null = Svn $out (@('mkdir', '-q') + $folder[1]); $null = Assert-Refused $case "$($folder[0]) : 手元で追加・削除・改名の予定"
                Enter-Setup '予定を戻す'; $null = Svn $out @('revert', '-q', '-R', $folder[0]); if ([IO.Directory]::Exists((Join-Path $out $folder[0]))) { & $drop $folder[0] }
            }
            [void][IO.Directory]::CreateDirectory((Join-Path $out 'forest/models')); Write-Content $out 'forest/models/empty' (New-Content 'mine'); & $refuse 'forest/models/empty' '手元のファイル' 'forest'
            $null = Svn $out @('cp', '-q', 'town/models/house.fbx', 'town/readme.bin'); $null = Assert-Refused $case 'town/readme.bin : 手元で追加'
            Enter-Setup '次の予定'; $null = Svn $out @('revert', '-q', 'town/readme.bin'); if ([IO.File]::Exists((Join-Path $out 'town/readme.bin'))) { & $drop 'town/readme.bin' }
            $null = Svn $out @('mv', '-q', 'town', 'city'); $null = Assert-Refused $case 'town : 手元で追加・削除・改名の予定'
            Enter-Setup '予定を戻す'; $null = Svn $out @('revert', '-q', '-R', 'town', 'city'); if ([IO.Directory]::Exists((Join-Path $out 'city'))) { & $drop 'city' }
            $null = Svn $out @('rm', '-q', 'town'); $null = Assert-Refused $case 'town : 手元で追加・削除・改名の予定'
            Enter-Setup '予定を戻す'; $null = Svn $out @('revert', '-q', '-R', 'town')
        }
        # 空のフォルダと、足すフォルダの中の無関係なファイルは妨げない。Git では、中身が同じファイルも通す。
        [void][IO.Directory]::CreateDirectory((Join-Path $out 'art/box/deep')); Write-Content $out 'forest/models/sub/mine.bin' (New-Content 'mine')
        $added = $newFiles + 'art/box/b.bin' + 'art/box/deep/c.bin'; $same = @()
        $before = Get-WorkState $out $vcs; $hash = Get-Hash $case $added
        if ($vcs -ceq 'svn') { $hash['forest/models/empty/'] = 'フォルダ' }
        else {
            $same = @('forest/models/tree.fbx'); Write-Content $out $same[0] $case.Material[$same[0]]
            Assert-Set @() @((Get-WorkState $out $vcs).Status | Where-Object { $_.Contains($same[0]) }) '準備: 同じ中身は差分に出ない'; $hash.Remove($same[0]); $before = Get-WorkState $out $vcs
        }
        Enter-Check '妨げない物だけが在る'
        $result = Invoke-Update $case; Assert-Success $result
        Assert-WorkState $before (Get-WorkState $out $vcs) $hash
        Assert-Set @($added | Where-Object { $_ -cnotin $same }) (Get-Section $result '足したファイル: \d+ 件') '足したファイルの表示'
        Assert-Set @('keep.bin') (Get-WorkingFile $outside).Keys 'リンクの先に書いた'
    }

    Invoke-Case "AC4 $vcs 始めてよくない状態で止まる（共通）" -Judged {
        $case = New-UpdateCase $vcs $basic $old; $out = $case.Out; $admin = Join-Path $out ".$vcs/source-assets.json"; $record = [IO.File]::ReadAllText($admin)
        Publish-Origin $case $null $new; Sync-Work $case
        $null = Assert-Refused $case '作業コピーの中に在りません' -Config (Save-Config $case.Folder (Get-OptionalConfig @{ vcs = 'svn'; url = $case.Url } $new))
        $edit = { param($Config) Write-Definition $out $Config }; $all = @('def/') + $new
        $source = Get-CaseSource $case; $other = $vcs -ceq 'git' ? @{ vcs = 'svn'; url = $case.Url } : @{ vcs = 'git'; url = $case.Url; branch = 'main' }
        Enter-Setup '違う VCS の定義'; & $edit (Get-OptionalConfig $other $all); $null = Assert-Refused $case 'source.vcs は'
        Enter-Setup '必須の欠け'; & $edit (Get-OptionalConfig $source ($all + 'none/')); $null = Assert-Refused $case 'none/（取得元に無い）'
        Enter-Setup '定義に無い職種'; $config = Get-OptionalConfig $source $all; $config.roles = @{ other = @{ p = @('g') } }; & $edit $config; $null = Assert-Refused $case "職種 'r' は設定に在りません"
        Enter-Setup '定義に無い場所'; $config.roles = @{ r = @{ q = @('g') } }; & $edit $config; $null = Assert-Refused $case "設定 'p' は在りません"
        Enter-Setup '記録と違う指定'; $config.roles = @{ r = @{ p = @('g'); q = @('small') } }; $config.groups.small = @{ paths = @('def/', 'shared/colors.ase') }; & $edit $config
        $null = Assert-Refused $case '記録（r / p）と違います' @('-Role', 'r', '-Profile', 'q')
        $null = Assert-Refused $case '両方を渡すか、両方を省いて' @('-Role', 'r')
        foreach ($broken in '{', '{"version":1,"role":"r"}', '{"version":9,"role":"r","profile":"p"}') { Enter-Setup '壊れた記録'; [IO.File]::WriteAllText($admin, $broken); $null = Assert-Refused $case '記録が在りません' }
        Enter-Setup '記録が無く、範囲が収まらない'; [IO.File]::Delete($admin); $null = Assert-Refused $case '選ばれない物が在ります.*town/models/' @('-Role', 'r', '-Profile', 'q')
        Assert (-not [IO.File]::Exists($admin)) '止まったのに記録を書いた'
        # 登録しただけの手元の追加は、収まらない物に数えない。
        Enter-Setup '手元の追加'; Write-Content $out 'mine.bin' (New-Content 'mine'); if ($vcs -ceq 'git') { $null = Git $out @('add', '--sparse', 'mine.bin') } else { $null = Svn $out @('add', '-q', 'mine.bin') }
        $before = Get-WorkState $out $vcs; Enter-Check '正しい指定'
        $null = Assert-Updated $case $before $newFiles @('-Role', 'r', '-Profile', 'p')
        Assert ([IO.File]::ReadAllText($admin) -ceq $record) '記録が、取得の時と違う'
    }

    Invoke-Case "AC6 $vcs もう一度の実行と、定義から減った物" -Judged {
        $case = New-UpdateCase $vcs $basic ($old + 'forest/'); $out = $case.Out
        Publish-Origin $case $null @('town/models/', 'forest/*', 'shared/other.ase'); Sync-Work $case; $before = Get-WorkState $out $vcs
        Enter-Check '定義から減る'
        $result = Assert-Updated $case $before @('shared/other.ase')
        $left = 'forest/models/tree.fbx', 'forest/models/tree.psd', 'forest/models/sub/leaf.bin', 'shared/colors.ase'
        Assert-Set $left (Get-Section $result '今の定義では選ばれないが') '残した物の表示'
        $before = Get-WorkState $out $vcs; $range = @(Get-RangeState $case)
        $result = Assert-Updated $case $before @(); Assert ($result.Out.Contains('今の版の定義では、足す物は無い。更新がまだなら先に更新する')) "表示: $($result.Out)"
        Assert-Set $range @(Get-RangeState $case) 'もう一度の実行で範囲が変わった'
        # 範囲が狭まっていなければ、後から足された子フォルダも通常の更新で入る。
        Enter-Setup '取得元が進む'; Publish-Origin $case { Set-Origin $case 'forest/late/l.bin' 'late' }; Sync-Work $case
        Enter-Check '範囲が狭まっていない'; Assert ([IO.File]::Exists((Join-Path $out 'forest/late/l.bin'))) 'forest/ の範囲が狭まった'
    }

    Invoke-Case "AC7 $vcs 足した範囲に、通常の更新が効く" -Judged {
        $case = New-UpdateCase $vcs ($basic + 'a/b/x.bin' + 'c/f.txt' + 'c2/sub/y.bin' + 'c2/f.txt') ($old + 'a/b/' + 'c/f.txt' + 'c2/sub/'); $out = $case.Out
        # 中身が 1 件も増えない拡大（a/b/ から a/、c/f.txt から c/*）だけを、先に行う。
        Publish-Origin $case $null ($old + 'a/' + 'c/*' + 'c2/sub/'); Sync-Work $case; $before = Get-WorkState $out $vcs; Enter-Check '0 件の拡大'
        $result = Assert-Updated $case $before @()
        Assert (-not $result.Out.Contains('[注意]') -and $result.Out.Contains('範囲を、今の作業コピーへ入れました')) "0 件の拡大の表示: $($result.Out)"
        Enter-Setup 'さらに足す'; Publish-Origin $case $null ($old + 'a/' + 'c/*' + 'c2/sub/' + 'forest/models/' + 'c2/*') @('late/'); Sync-Work $case; $before = Get-WorkState $out $vcs
        Enter-Check '足す'; $result = Assert-Updated $case $before @('forest/models/tree.fbx', 'forest/models/tree.psd', 'forest/models/sub/leaf.bin', 'c2/f.txt')
        Assert-AbsentNotice $result @('late/')
        $notice = "  c2/   （下のフォルダ c2/sub/ の取得を保つため、c2/ の範囲は広げていません）"
        $check = { param($Result) Assert ($Result.Out.Contains($notice) -eq ($vcs -ceq 'svn') -and $Result.Out.Contains('svn update の後に、もう一度この update を実行してください。') -eq ($vcs -ceq 'svn')) "例外の表示: $($Result.Out)" }
        & $check $result; & $check (Assert-Updated $case (Get-WorkState $out $vcs) @())
        Enter-Setup '取得元が進む'; $before = Get-WorkState $out $vcs
        $inside = 'a/n.bin', 'a/new/n.bin', 'c/n.bin', 'forest/models/n.bin', 'forest/models/new/n.bin'; $later = 'c2/n.bin', 'late/l.bin'
        Publish-Origin $case { foreach ($path in $inside + $later + 'c/new/n.bin' + 'c2/new/n.bin' + 'forest/n.bin' + 'town/n.bin') { Set-Origin $case $path "$path v2" } }
        Sync-Work $case; Enter-Check '通常の更新'
        Assert-WorkState $before (Get-WorkState $out $vcs) (Get-Hash $case ($inside + $(if ($vcs -ceq 'git') { $later } else { @() }))) '通常の更新の後'
        $result = Assert-Updated $case (Get-WorkState $out $vcs) $(if ($vcs -ceq 'svn') { $later } else { @() }); & $check $result
    }

    foreach ($shape in @('a/b/', 'a/', 'a/b/x.bin'), @('a/f.txt', 'a/*', 'a/f.txt')) {
        Invoke-Case "AC7 $vcs 範囲の書き込みが効かない時は失敗する（$($shape[0]) から $($shape[1])）" -Judged {
            $case = New-UpdateCase $vcs ($basic + $shape[2]) ($old + $shape[0]); Publish-Origin $case $null ($old + $shape[1]); Sync-Work $case
            $selection = @(Resolve-SourceSelection (Read-SourceAssetConfig (Join-Path $case.Out 'def/art.json')) r p)
            # 範囲を書く呼び出しだけを飛ばして、成功を返す。ほかは本物へ渡す。製品の code に、このための口は無い。
            $module = Get-Module ($vcs -ceq 'git' ? 'GitCheckout' : 'SvnCheckout')
            & $module {
                $script:Skipped = 0; $script:RealGit = ${function:Invoke-Git}; $script:RealSvn = ${function:Invoke-Svn}
                function script:Invoke-Git { if (($args[1] -join ' ').StartsWith('sparse-checkout set')) { $script:Skipped++; return }; & $script:RealGit @args }
                function script:Invoke-Svn { if ($args[1] -ccontains '--set-depth') { $script:Skipped++; return }; & $script:RealSvn @args }
            }
            try {
                $update = $vcs -ceq 'git' ? (& $module { Get-GitUpdate $args[0] $args[1] $args[2] } $case.Out (Join-Path $case.Out '.git') $selection) : (& $module { Get-SvnUpdate $args[0] $args[1] } $case.Out $selection)
                Assert ($update.Needed -and -not $update.Added.Count) '準備: 足すファイルが 0 件の拡大になっていない'
                $range = @(Get-RangeState $case); $failure = $null; $output = $null
                try { $output = $vcs -ceq 'git' ? (& $module { Invoke-GitUpdate $args[0] } $update) : (& $module { Invoke-SvnUpdate $args[0] } $update) } catch { $failure = $_.Exception.Message }
                $skipped = & $module { $script:Skipped }; Write-Record 'fault' ([ordered]@{ skipped = $skipped; before = $range; after = @(Get-RangeState $case); failure = $failure })
                Assert ($skipped -ge 1) '準備: 書き込みを飛ばせていない'; Assert-Set $range @(Get-RangeState $case) '準備: 範囲が変わっていない'
                Enter-Check '範囲の不足を名指しする'
                Assert ($null -ne $failure -and $failure -match "足りない範囲: $([regex]::Escape($shape[1]))") "範囲が足りないのに、名指しして失敗しない: $failure / $(ConvertTo-Json $output -Compress)"
            }
            finally { & $module { Set-Item function:script:Invoke-Git $script:RealGit; if ($script:RealSvn) { Set-Item function:script:Invoke-Svn $script:RealSvn } } }
        }
    }
}

Invoke-Case 'AC1 svn 作り替えられた親の下の欠けが埋まる' -Judged {
    $fresh = 'town/readme.bin', 'town/models/house.fbx', 'town/models/deep/roof.bin', 'town/models/fresh/f.bin'
    # 消えた版と作り直した版を別々に受け取ると、親ごと来ない。まとめて受け取ると、親は infinity に見えるのに直下が欠ける。
    foreach ($shape in @{ Twice = $true; Paths = @(); Lack = $fresh[1..3] }, @{ Twice = $false; Paths = @('town/'); Lack = $fresh[0..0] }) {
        Enter-Setup "2 回に分けた更新: $($shape.Twice)"; $case = New-UpdateCase svn $basic $old; $out = $case.Out
        Publish-Origin $case { Remove-Origin $case 'town' }; if ($shape.Twice) { Sync-Work $case }
        Publish-Origin $case { foreach ($path in $fresh) { Set-Origin $case $path "$path v2" } } ($old + 'forest/models/' + $shape.Paths)
        Sync-Work $case; $before = Get-WorkState $out svn; $depth = @(Get-RangeState $case | Where-Object { $_.StartsWith('town ') })
        Assert-Set $shape.Lack @($fresh | Where-Object { -not $before.Paths.ContainsKey($_) -and ($shape.Paths -or $_ -cne 'town/readme.bin') }) '準備: 選択の中の欠け'
        Assert ([bool]($shape.Twice ? -not $depth : $depth -match ' infinity ')) "準備: 親の深さ $depth"
        Enter-Check '欠けを埋める'
        $null = Assert-Updated $case $before ($shape.Lack + 'forest/models/tree.fbx' + 'forest/models/tree.psd' + 'forest/models/sub/leaf.bin')
        $null = Assert-Updated $case (Get-WorkState $out svn) @()
    }
}

Invoke-Case 'AC3 git どけた後の再実行' -Judged {
    $case = New-UpdateCase git $basic $old; Publish-Origin $case $null $new; Sync-Work $case
    foreach ($way in 'a', 'b') {
        Enter-Setup "経路 $way"; $root = Join-Path $case.Folder "way-$way"; Copy-Item -LiteralPath $case.Out -Destination $root -Recurse -Force; $clean = Get-WorkState $root git
        Write-Content $root 'town/readme.bin' (New-Content 'mine'); $null = Assert-Refused $case 'town/readme.bin : 中身の違う' @() $root
        Enter-Setup 'どける'; if ($way -ceq 'b') { $null = Git $root @('status') }
        [IO.File]::Delete((Join-Path $root 'town/readme.bin')); $tag = Get-Tag $root 'town/readme.bin'; Write-Record 'tag' ([ordered]@{ way = $way; tag = $tag })
        Assert ($tag -ceq @{ a = 'S'; b = 'H' }[$way]) "準備: 印が $tag"
        if ($way -ceq 'b') {
            $result = Assert-Refused $case 'town/readme.bin : 手元で消した事になっている' @() $root
            Assert-Set @('checkout', 'rm') @(Get-ShownCommand $result | ForEach-Object { [regex]::Match($_, '(?<=--literal-pathspecs )\w+').Value }) '案内のコマンドの種類'
            Invoke-Shown @(Get-ShownCommand $result '*checkout*')[0]; $clean = Get-WorkState $root git
        }
        Enter-Check "経路 $way の再実行"
        $null = Assert-Updated $case $clean @($newFiles | Where-Object { $way -ceq 'a' -or $_ -cne 'town/readme.bin' }) @() $root
    }
    # 自分で足して commit した後に、登録せずに編集した物と消した物。手で置いた物と見分けられないので止まる。
    Enter-Setup '自分で足した物'; $root = $case.Out
    foreach ($path in 'town/own.bin', 'town/own-gone.bin') { Write-Content $root $path (New-Content $path); $null = Git $root @('add', '--sparse', $path) }
    $null = Git $root @('commit', '-q', '-m', 'mine'); Write-Content $root 'town/own.bin' (New-Content 'edited'); [IO.File]::Delete((Join-Path $root 'town/own-gone.bin'))
    $result = Assert-Refused $case '(?s)town/own-gone.bin : 手元で消した.*town/own.bin : 中身の違う'
    Invoke-Shown @(Get-ShownCommand $result '*rm --sparse*')[0]; Enter-Setup '編集を commit する'; $null = Git $root @('add', '--sparse', 'town/own.bin'); $null = Git $root @('commit', '-q', '-m', 'edited')
    $before = Get-WorkState $root git; Enter-Check '消す方を選んだ後'; $null = Assert-Updated $case $before $newFiles
}

Invoke-Case 'AC4 git 途中の状態・手で変えた規則・長いパス' -Judged {
    $long = 'deep/' + ('d' * 100) + '/' + ('e' * 100) + '/long.bin'
    Assert (-not (Invoke-Process 'git' @('config', '--get-all', 'core.longpaths') $TestRoot -AllowFailure).Out) '準備: この PC の設定に core.longpaths が在る'
    $case = New-UpdateCase git $basic $old; $out = $case.Out; $rules = Join-Path $out '.git/info/sparse-checkout'
    $null = Git $case.Seed @('config', 'core.longpaths', 'true'); Publish-Origin $case { Set-Origin $case $long 'long' } ($new + 'deep/'); Sync-Work $case
    $null = Assert-Refused $case "足すパスが長過ぎて.*long\.bin"
    Enter-Setup '長いパスを許す'; $null = Git $out @('config', 'core.longpaths', 'true')
    # global の false は、local の true より強い。Git の答えだけを見ると、書く段で落ちる。
    $global = Join-Path $case.Folder 'long.gitconfig'; [IO.File]::WriteAllText($global, "[core]`n`tlongpaths = false`n"); $before = Get-WorkState $out git
    $result = Invoke-Update $case -Environment @{ GIT_CONFIG_GLOBAL = $global }; Assert ($result.ExitCode -ne 0 -and $result.Err -match '足すパスが長過ぎて' -and $result.Err -match '範囲は変えていません') "global の false: $($result.Err)"; Assert-WorkState $before (Get-WorkState $out git) @{} 'global の false'
    foreach ($name in 'CHERRY_PICK_HEAD', 'REVERT_HEAD', 'rebase-merge', 'rebase-apply') { [IO.File]::WriteAllText((Join-Path $out ".git/$name"), "x`n"); $null = Assert-Refused $case "途中です（$name）"; Enter-Setup '次'; [IO.File]::Delete((Join-Path $out ".git/$name")) }
    $text = [IO.File]::ReadAllText($rules)
    foreach ($bad in ($text + "/hand/*`n"), ("/*`n" + $text), $text.Replace("`n", "`r`n"), '') { [IO.File]::WriteAllText($rules, $bad); $null = Assert-Refused $case 'このツールの書いた形ではありません'; Enter-Setup '規則を戻す' }
    [IO.File]::WriteAllText($rules, $text)
    # 全部を取った clone。規則を書くと、ほとんどのファイルが消える。
    $full = Join-Path $case.Folder 'full'; $null = Git $case.Folder @('clone', '-q', $case.Url, $full, '-c', 'core.longpaths=true')
    [IO.File]::WriteAllText((Join-Path $full '.git/info/sparse-checkout'), $text); $null = Git $full @('config', '--file', '.git/config.worktree', 'x.y', 'z')
    $null = Assert-Refused $case '範囲を絞っていません' @('-Role', 'r', '-Profile', 'p') $full
    Enter-Setup '本物の merge の競合'
    Write-Content $out 'town/models/house.fbx' (New-Content 'mine'); $null = Git $out @('commit', '-qam', 'mine')
    Publish-Origin $case { Set-Origin $case 'town/models/house.fbx' 'theirs' }
    $null = Invoke-Process 'git' @('pull', '-q', '--no-rebase') $out -AllowFailure; Assert ([IO.File]::Exists((Join-Path $out '.git/MERGE_HEAD'))) '準備: merge の途中になっていない'
    $null = Assert-Refused $case '途中です（MERGE_HEAD）'
    Enter-Setup '競合だけが残る'; [IO.File]::Delete((Join-Path $out '.git/MERGE_HEAD')); $null = Assert-Refused $case '競合が残っています: town/models/house\.fbx'
    Enter-Setup '解決する'; $null = Git $out @('checkout', '-q', '--ours', '--', 'town/models/house.fbx'); $null = Git $out @('add', 'town/models/house.fbx'); $before = Get-WorkState $out git
    Enter-Check '直した後'; $null = Assert-Updated $case $before ($newFiles + $long)
}

Invoke-Case 'AC4 svn 版の混在・消した物・競合' -Judged {
    $case = New-UpdateCase svn $basic $old; $out = $case.Out
    Publish-Origin $case $null $new; Sync-Work $case; $update = 'svn update --ignore-externals を実行'
    Enter-Setup '変更の commit の直後'; Write-Content $out 'town/models/house.fbx' (New-Content 'mine'); $null = Svn $out @('commit', '-q', '-m', 'mine')
    $null = Assert-Refused $case "違う版の物が混ざっています.*$update"
    # 定義に足された物を、広げる前に自分で消す。全 node が古い版のままで、混在には見えない。
    Enter-Setup '削除だけの commit の直後'; Sync-Work $case; $null = Svn $out @('rm', '-q', 'town/models/gone.bin'); $null = Svn $out @('commit', '-q', '-m', 'gone')
    Assert ((Svn $out @('info', '--xml', '-R', '.')) -and @(([xml](Svn $out @('info', '--xml', '-R', '.'))).info.entry.revision | Sort-Object -Unique).Count -eq 1) '準備: 版が混在に見える'
    $null = Assert-Refused $case "取得元で消えたか変わっています: town/models/gone\.bin.*$update"
    Enter-Setup '別の人が同じパスに作り直す'; $null = Svn $case.Seed @('update', '-q'); Publish-Origin $case { Set-Origin $case 'town/models/gone.bin' 'again' }
    $null = Assert-Refused $case "取得元で消えたか変わっています: town/models/gone\.bin.*$update"
    Enter-Setup '登録せずに消す'; Sync-Work $case; Assert ((Get-WorkState $out svn).Paths['town/models/gone.bin'] -ceq (Get-Sha256 $case.Material['town/models/gone.bin'])) '準備: 作り直した物が入っていない'
    [IO.File]::Delete((Join-Path $out 'town/models/old.bin')); [IO.Directory]::Delete((Join-Path $out 'town/models/deep'), $true)
    $result = Assert-Refused $case '(?s)登録せずに消した.*town/models/deep.*town/models/old\.bin'
    foreach ($command in Get-ShownCommand $result 'svn revert*') { Invoke-Shown $command }
    Enter-Setup '競合'; Write-Content $out 'town/models/old.bin' (New-Content 'mine'); Publish-Origin $case { Set-Origin $case 'town/models/old.bin' 'theirs' }; Sync-Work $case
    $null = Assert-Refused $case '競合が残っています: town/models/old\.bin'
    # コピーした物の配下と file external は、更新の後も版が違うままなので、混在と数えない。
    Enter-Setup 'コピーと file external'; $null = Svn $out @('resolve', '-q', '--accept', 'working', 'town/models/old.bin'); $null = Svn $out @('cp', '-q', 'town/models/deep', 'town/models/copied')
    Publish-Origin $case { $null = Svn $case.Seed @('propset', '-q', 'svn:externals', '^/shared/other.ase@2 linked.ase', 'town/models') }
    $null = Svn $out @('update', '-q'); $before = Get-WorkState $out svn
    Assert (@(([xml](Svn $out @('info', '--xml', '-R', '.'))).info.entry.revision | Sort-Object -Unique).Count -gt 1 -and $before.Paths.ContainsKey('town/models/linked.ase')) '準備: 版の違う物が無い'
    Enter-Check '混在と数えない'; $null = Assert-Updated $case $before $newFiles
}

# 直した後にもう一度実行すると、最後まで入る。増分は、追加予定の部分集合に収まる。
function Assert-Partial {
    param($Case, $Before, $After, [string[]]$Planned, [string[]]$Damaged = @())
    $marks = @($Damaged | ForEach-Object { " M $_" })
    # SVN は、置いた後で登録の前に止められると、足すファイルを未管理で残す。lock や incomplete と同じ、途中の印である。
    if ($Case.Vcs -ceq 'svn') { $marks += @($After.Status | Where-Object { $_.StartsWith('?       ') } | Where-Object { $path = $_.Substring(8); $path -cin $Planned -or @($Planned | Where-Object { $_.StartsWith("$path/", [StringComparison]::Ordinal) }).Count }) }
    $lines = @($After.Status | Where-Object { $_ -cnotin $marks -and $_ -cnotmatch '^(!  |..L)' })
    Assert-Set @($Before.Paths.Keys | ForEach-Object { "$_ $($Before.Paths[$_])" }) @($Before.Paths.Keys | ForEach-Object { "$_ $($After.Paths[$_] ?? '無し')" }) '途中の失敗: 元の状態のパスと SHA-256'
    Assert-Set $Before.Status $lines '途中の失敗: status と staged'
    $more = @($After.Paths.Keys | Where-Object { -not $Before.Paths.ContainsKey($_) -and -not $_.EndsWith('/') })
    Assert-Set @() @($more | Where-Object { $_ -cnotin $Planned }) '途中の失敗: 予定に無い増分'
    Assert-Set @() @($more | Where-Object { $_ -cnotin $Damaged -and $After.Paths[$_] -cne (Get-Sha256 $Case.Material[$_]) }) '途中の失敗: 破損と記録していない、中身の違う増分'
}

Invoke-Case 'AC5 git 取得元に届かない・LFS の実体が無い・1 個が書けない' -Judged {
    $case = New-UpdateCase git $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case
    # 範囲の外の、失敗の時に Git が消し得る物。commit 済み、staged だけ、改名の先、足す位置の同じ中身の物。
    foreach ($path in 'mine/committed.bin') { Write-Content $out $path (New-Content $path); $null = Git $out @('add', '--sparse', $path) }; $null = Git $out @('commit', '-q', '-m', 'mine')
    Write-Content $out 'mine/staged.bin' (New-Content 'staged'); $null = Git $out @('add', '--sparse', 'mine/staged.bin'); $null = Git $out @('mv', '--sparse', 'town/models/old.bin', 'mine/moved.bin')
    Write-Content $out 'town/extra.bin' $case.Material['town/extra.bin']; $planned = @($newFiles | Where-Object { $_ -cne 'town/extra.bin' })
    $locked = Join-Path $out 'forest/models'; Write-Content $out 'forest/models/loose.bin' (New-Content 'loose'); $before = Get-WorkState $out git
    $fail = { param($Reason, $Damaged) Enter-Check $Reason; $result = Invoke-Update $case; Assert ($result.ExitCode -ne 0 -and $result.Err -match $Reason -and $result.Err -match 'commit の前に、同じコマンドを') "失敗: $($result.ExitCode) $($result.Err)"; Assert-Partial $case $before (Get-WorkState $out git) $planned @($Damaged); $result }
    [IO.Directory]::Move($case.Origin, "$($case.Origin)-away"); $null = & $fail 'sparse-checkout が失敗しました'; Enter-Setup '届くようにする'; [IO.Directory]::Move("$($case.Origin)-away", $case.Origin)
    # ファイルを足す事だけを拒否したフォルダ。Git は、ファイルを書けない時だけ、前の規則を当て直して範囲の外の物を消す。
    # フォルダを作れない時、取得元に届かない時、LFS の実体が無い時は、その場で終わるので、この順序を確かめられない。
    $null = Invoke-Process 'icacls' @($locked, '/deny', "$([Security.Principal.WindowsIdentity]::GetCurrent().User.Value.Insert(0, '*')):(WD)")
    try { $null = & $fail 'unable to create file forest/models/tree\.fbx' } finally { $null = Invoke-Process 'icacls' @($locked, '/reset') }
    $oid = Get-Sha256 $case.Material['forest/models/tree.psd']; $body = Join-Path $case.Origin "lfs/objects/$($oid.Substring(0, 2))/$($oid.Substring(2, 2))/$oid"
    Assert ([IO.File]::Exists($body)) '準備: 取得元に LFS の実体が無い'; [IO.File]::Move($body, "$body.away")
    # 前の失敗の時に、手元の cache へ入っている事が在る。
    foreach ($file in [IO.Directory]::GetFiles((Join-Path $out '.git/lfs'), $oid, 'AllDirectories')) { [IO.File]::SetAttributes($file, 'Normal'); [IO.File]::Delete($file) }
    $null = & $fail 'sparse-checkout が失敗しました|LFS の実体が入っていません'; Enter-Setup '実体を戻す'; [IO.File]::Move("$body.away", $body)
    Enter-Setup '直した後'; $before = Get-WorkState $out git; $rest = @($planned | Where-Object { -not $before.Paths.ContainsKey($_) }); Enter-Check '直した後'
    $null = Assert-Updated $case $before $rest
}

Invoke-Case 'AC5 git 実体の無いまま置かれた LFS を、入ったと言わない' -Judged {
    $case = New-UpdateCase git ($basic + 'art/a1.psd' + 'art/a[1].psd') $old; $out = $case.Out; Publish-Origin $case $null ($old + 'art/'); Sync-Work $case; $before = Get-WorkState $out git
    Enter-Check '実体が無い'; $result = Invoke-Update $case -Environment @{ GIT_LFS_SKIP_SMUDGE = '1' }
    foreach ($try in 1, 2) { Assert ($result.ExitCode -ne 0 -and $result.Err -match 'LFS の実体が入っていません: .*art/a\[1\]\.psd') "$try 回目: $($result.ExitCode) $($result.Err)"; if ($try -eq 1) { $result = Invoke-Update $case } }
    # 片方だけを直し、隣の似た名前が動かない事も見る。
    $neighbor = Get-Sha256 ([IO.File]::ReadAllBytes((Join-Path $out 'art/a1.psd')))
    foreach ($command in Get-ShownCommand $result '*a`[1`]*') { Invoke-Shown $command }
    Assert ((Get-Sha256 ([IO.File]::ReadAllBytes((Join-Path $out 'art/a1.psd')))) -ceq $neighbor) '隣の a1.psd が変わった'
    foreach ($command in Get-ShownCommand $result '*a1.psd*') { Invoke-Shown $command }
    $result = Invoke-Update $case; Assert-Success $result; Assert-WorkState $before (Get-WorkState $out git) (Get-Hash $case @('art/a1.psd', 'art/a[1].psd'))
}

Invoke-Case 'AC5 git 壊れた置きかけのファイルと lock を、案内のとおりに直す' -Judged {
    # 編集中の a1.txt は前の範囲に、壊れた a[1].txt は足す範囲に在る。角括弧を展開するコマンドは、a1.txt の編集を消す。
    $case = New-UpdateCase git ($basic + 'art/a1.txt' + 'art/a[1].txt' + 'art/b.txt') ($old + 'art/a1.txt'); $out = $case.Out; Publish-Origin $case $null ($old + 'art/'); Sync-Work $case
    Write-Content $out 'art/a1.txt' (New-Content 'editing'); $before = Get-WorkState $out git
    Assert-Set @(' M art/a1.txt') @($before.Status | Where-Object { $_.Contains('art/') }) '準備: a1.txt だけが編集中'
    $half = $case.Material['art/a[1].txt'][0..299]; Write-Content $out 'art/a[1].txt' $half; $locks = '.git/index.lock', '.git/info/sparse-checkout.lock'; foreach ($lock in $locks) { [IO.File]::WriteAllText((Join-Path $out $lock), '') }
    Assert-Partial $case $before (Get-WorkState $out git) @('art/a[1].txt', 'art/b.txt') @('art/a[1].txt')
    $result = Assert-Refused $case 'Git の lock が残っています'
    $commands = @(Get-ShownCommand $result 'Remove-Item*'); Assert ($commands.Count -eq 2) "lock の案内: $commands"; foreach ($command in $commands) { Invoke-Shown $command }
    foreach ($lock in $locks) { Assert (-not [IO.File]::Exists((Join-Path $out $lock))) "$lock が残った" }
    $result = Assert-Refused $case ([regex]::Escape('art/a[1].txt : 中身の違う'))
    Enter-Setup '普通の git status を挟む'; $null = Git $out @('status'); $result = Assert-Refused $case ([regex]::Escape('art/a[1].txt : 中身の違う'))
    $commands = @(Get-ShownCommand $result); Assert ($commands.Count -eq 1) "戻す案内: $commands"; Invoke-Shown $commands[0]
    $after = Get-WorkState $out git; Assert-WorkState $before $after (Get-Hash $case @('art/a[1].txt')) '戻した後'
    Enter-Check '直した後の再実行'; $null = Assert-Updated $case $after @('art/b.txt'); Assert-WorkState $before (Get-WorkState $out git) (Get-Hash $case @('art/a[1].txt', 'art/b.txt')) '最初から見て'
}

foreach ($vcs in 'git', 'svn') {
    Invoke-Case "AC5 $vcs 書き込みの途中の強制終了" -Judged {
        $many = @(1..1500 | ForEach-Object { 'many/{0:d2}/many-{1:d4}.bin' -f ($_ % 20), $_ })
        $case = New-UpdateCase $vcs $basic $old; $out = $case.Out; $isGit = $vcs -ceq 'git'
        Publish-Origin $case { foreach ($path in $many) { $case.Material[$path] = New-Content $path 30000; Write-Content $case.Seed $path $case.Material[$path] } } ($old + 'many/'); Sync-Work $case
        Write-Content $out 'town/models/house.fbx' (New-Content 'mine'); Write-Content $out 'mine/loose.bin' (New-Content 'loose')
        if ($isGit) { $null = Git $out @('rm', '-q', 'town/models/gone.bin'); Write-Content $out 'mine/staged.bin' (New-Content 'staged'); $null = Git $out @('add', '--sparse', 'mine/staged.bin') }
        else { $null = Svn $out @('rm', '-q', 'town/models/gone.bin'); $null = Svn $out @('mv', '-q', 'town/models/old.bin', 'town/models/renamed.bin') }
        $before = Get-WorkState $out $vcs
        # 最初の足すファイルが現れた通知で止める。固定の時間は待たない。
        $watcher = [IO.FileSystemWatcher]::new($out, 'many-*.bin'); $watcher.IncludeSubdirectories = $true; $watcher.InternalBufferSize = 65536
        $start = [Diagnostics.ProcessStartInfo]::new([Environment]::ProcessPath); $start.UseShellExecute = $false; $start.CreateNoWindow = $true; $start.RedirectStandardError = $true; $start.RedirectStandardOutput = $true
        foreach ($argument in '-NoProfile', '-File', $ToolPath, 'update', '-Config', (Join-Path $out 'def/art.json')) { $start.ArgumentList.Add($argument) }
        $process = [Diagnostics.Process]::Start($start); $seen = $watcher.WaitForChanged([IO.WatcherChangeTypes]'Created, Renamed', 90000)
        # 子の process が handle を離すのを、終了で待つ。止めた後では、親子の関係を辿れない。
        $all = @(Get-CimInstance Win32_Process -Property ProcessId, ParentProcessId); $tree = [Collections.Generic.List[uint32]]::new(); $tree.Add($process.Id)
        for ($i = 0; $i -lt $tree.Count; $i++) { foreach ($item in $all) { if ($item.ParentProcessId -eq $tree[$i] -and -not $tree.Contains($item.ProcessId)) { $tree.Add($item.ProcessId) } } }
        $alive = @(foreach ($id in $tree) { try { [Diagnostics.Process]::GetProcessById($id) } catch { } }); $process.Kill($true); foreach ($item in $alive) { $item.WaitForExit() }; $watcher.Dispose()
        $after = Get-WorkState $out $vcs; $placed = @($many | Where-Object { $after.Paths.ContainsKey($_) }); $damaged = @($placed | Where-Object { $after.Paths[$_] -cne (Get-Sha256 $case.Material[$_]) })
        Write-Record 'kill' ([ordered]@{ notified = -not $seen.TimedOut; placed = $placed.Count; planned = $many.Count; stoppedMidway = $placed.Count -gt 0 -and $placed.Count -lt $many.Count; damaged = $damaged; damageOccurred = $damaged.Count -gt 0; marks = @($after.Status | Where-Object { $_ -cmatch '^(!  |..L)' -or $_ -clike '*many/*.bin' }) })
        Assert ($placed.Count -gt 0 -and $placed.Count -lt $many.Count) "準備: 途中で止まっていない（$($placed.Count) 件）"
        Enter-Check '止めた直後'; Assert-Partial $case $before $after $many $damaged
        $result = Invoke-Update $case; Assert ($result.ExitCode -ne 0 -and $result.Err -match 'lock が残って') "lock の案内: $($result.ExitCode) $($result.Err)"
        foreach ($command in Get-ShownCommand $result) { Invoke-Shown $command }
        $result = Invoke-Update $case
        if ($isGit -and $damaged.Count) {
            foreach ($path in $damaged) { Assert ($result.ExitCode -ne 0 -and $result.Err.Contains("$path : 中身の違う")) "壊れた $path を名指ししない: $($result.Err)" }
            $null = Git $out @('status'); $result = Invoke-Update $case; foreach ($command in Get-ShownCommand $result) { Invoke-Shown $command }; $result = Invoke-Update $case
        }
        # 未管理で残った物は、名指しで止まり、案内のとおりに消すと入る。
        if (-not $isGit -and $result.ExitCode) { $commands = @(Get-ShownCommand $result 'Remove-Item*'); Assert ($commands.Count -gt 0) "残った物の案内: $($result.Err)"; foreach ($command in $commands) { Invoke-Shown $command }; $result = Invoke-Update $case }
        Assert-Success $result; Assert-WorkState $before (Get-WorkState $out $vcs) (Get-Hash $case $many) '最後まで入った'
    }
}

Invoke-Case 'AC5 svn 登録の前に止まった書きかけのファイルを、案内のとおりに消す' -Judged {
    $case = New-UpdateCase svn ($basic + 'art/a1.txt' + 'art/a[1].txt' + 'art/b.txt') ($old + 'art/a1.txt'); $out = $case.Out; Publish-Origin $case $null ($old + 'art/'); Sync-Work $case
    Write-Content $out 'art/a1.txt' (New-Content 'editing'); $before = Get-WorkState $out svn
    foreach ($body in $case.Material['art/a[1].txt'][0..299], $case.Material['art/a[1].txt']) {
        Write-Content $out 'art/a[1].txt' $body; $result = Assert-Refused $case ([regex]::Escape('art/a[1].txt : 手元のファイル'))
        $commands = @(Get-ShownCommand $result); Assert ($commands.Count -eq 1) "消す案内: $commands"; Invoke-Shown $commands[0]
        Assert-WorkState $before (Get-WorkState $out svn) @{} '消した後'; Enter-Setup '次の中身'
    }
    Enter-Check '再実行'; $null = Assert-Updated $case $before @('art/a[1].txt', 'art/b.txt')
}

Invoke-Case 'AC5 svn 取得元に届かない' -Judged {
    $case = New-UpdateCase svn $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case; $before = Get-WorkState $out svn
    [IO.Directory]::Move($case.Origin, "$($case.Origin)-away"); $null = Assert-Refused $case 'svn info が失敗しました'
    [IO.Directory]::Move("$($case.Origin)-away", $case.Origin); $null = Assert-Updated $case $before $newFiles
}

Invoke-Case '案内のコマンドは、名前の似た別のファイルに触らない' -Judged {
    # 空白、日本語、角括弧、引用符（PowerShell は ’ も引用符と読む）。
    $odd = @("odd 1/素材 [ab].bin", "odd 1/it's.bin", "odd 1/it’s.bin", 'odd 1/@at@2.bin'); $near = 'odd 1/素材 a.bin', 'odd 1/素材 b.bin', 'odd 1/its.bin'
    $case = New-UpdateCase git ($basic + $odd + $near) ($old + $near); $out = $case.Out; Publish-Origin $case $null ($old + 'odd 1/'); Sync-Work $case
    foreach ($path in $near + $odd) { Write-Content $out $path (New-Content "mine $path") }
    $before = Get-WorkState $out git; $result = Assert-Refused $case '中身の違う'; $commands = @(Get-ShownCommand $result); Assert ($commands.Count -eq $odd.Count) "案内の数: $commands"
    foreach ($command in $commands) { Invoke-Shown $command }
    $after = Get-WorkState $out git
    Assert-Set @($near | ForEach-Object { "$_ $($before.Paths[$_])" }) @($near | ForEach-Object { "$_ $($after.Paths[$_])" }) '隣のファイルの編集'
    Assert-Set @($odd | ForEach-Object { "$_ $(Get-Sha256 $case.Material[$_])" }) @($odd | ForEach-Object { "$_ $($after.Paths[$_])" }) '戻したファイル'
    $null = Assert-Updated $case $after @()
    Enter-Setup 'SVN。@ を含む名前'; $gone = "odd 1/it's.bin", 'odd 1/a@2.bin', 'odd 1/@at'
    $case = New-UpdateCase svn ($basic + $gone + 'odd 1/a.bin') ($old + 'odd 1/'); $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case; $start = Get-WorkState $out svn
    Write-Content $out 'odd 1/a.bin' (New-Content 'mine'); foreach ($path in $gone) { [IO.File]::Delete((Join-Path $out $path)) }
    $result = Assert-Refused $case '登録せずに消した'; foreach ($command in Get-ShownCommand $result 'svn revert*') { Invoke-Shown $command }
    $after = Get-WorkState $out svn; Assert-Set @('M       odd 1/a.bin') $after.Status '戻した後の status'; foreach ($path in $gone) { Assert ($after.Paths[$path] -ceq $start.Paths[$path]) "$path が戻らない" }
    foreach ($path in $gone) { [IO.File]::Delete((Join-Path $out $path)) }
    $result = Invoke-Update $case; foreach ($command in Get-ShownCommand $result 'svn rm*') { Invoke-Shown $command }
    Assert-Set (@('M       odd 1/a.bin') + @($gone | ForEach-Object { "D       $_" })) (Get-WorkState $out svn).Status '消した後の status'
}

Invoke-Case 'git worktree で作った作業コピー' -Judged {
    $case = New-UpdateCase git $basic $old; $out = $case.Out; $second = Join-Path $case.Folder 'second'
    Publish-Origin $case $null $new; Sync-Work $case; $null = Git $out @('worktree', 'add', '-q', '-b', 'second', $second)
    Assert ([IO.File]::Exists((Join-Path $second '.git'))) '準備: .git がファイルでない'; $first = Get-WorkState $out git; $range = @(Get-RangeState $case); $before = Get-WorkState $second git
    Assert-Set $oldFiles (Get-WorkingFile $second).Keys '準備: 範囲が引き継がれている'
    Enter-Check '記録と規則の場所'; $result = Invoke-Update $case @() $second; Assert ($result.ExitCode -ne 0 -and $result.Err -match '記録が在りません') "終了 $($result.ExitCode): $($result.Err)"
    $null = Assert-Updated $case $before $newFiles @('-Role', 'r', '-Profile', 'p') $second; $null = Assert-Updated $case (Get-WorkState $second git) @() @() $second
    Assert-WorkState $first (Get-WorkState $out git) @{} '元の作業コピー'; Assert-Set $range @(Get-RangeState $case) '元の作業コピーの範囲'
    $null = Assert-Updated $case $first $newFiles
}

Invoke-Case 'AC8 取得の後に記録が在り、clean である' -Judged {
    foreach ($vcs in 'git', 'svn') {
        Enter-Setup $vcs; $case = New-UpdateCase $vcs $basic $old; Enter-Check '記録'
        $record = ConvertFrom-Json ([IO.File]::ReadAllText((Join-Path $case.Out ".$vcs/source-assets.json"))) -AsHashtable
        Assert-Set @('version=1', 'role=r', 'profile=p') @($record.Keys | ForEach-Object { "$_=$($record[$_])" }) '記録の中身'
        Assert-Set @() @((Get-WorkState $case.Out $vcs).Status | Where-Object { $_ -cne 'staged ' }) 'status'
        foreach ($command in 'plan', 'checkout') {
            foreach ($options in @(), @('-Role', 'r'), @('-Profile', 'p')) {
                $target = Join-Path $case.Folder 'none'; $result = Invoke-Tool (@($command, '-Config', (Join-Path $case.Seed 'def/art.json')) + $options + $(if ($command -eq 'checkout') { '-Destination', $target } else { @() }))
                Assert ($result.ExitCode -ne 0 -and $result.Err -match '-Role と -Profile' -and -not [IO.Path]::Exists($target)) "$command $options が通った: $($result.Err)"
            }
        }
    }
}

Complete-Test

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

# Files は最初の版のパス、Old は最初の定義の paths。Out は、それで取得した作業コピー。Base は、SVN で素材を置く、repository の中のフォルダ。
function New-UpdateCase {
    param([string]$Vcs, [string[]]$Files, [string[]]$Old, [switch]$NoCheckout, [string]$Base = '')
    $folder = Join-Path $TestRoot ('c' + [Guid]::NewGuid().ToString('N').Substring(0, 6)); [void][IO.Directory]::CreateDirectory($folder)
    $case = [pscustomobject]@{ Vcs = $Vcs; Folder = $folder; Origin = Join-Path $folder 'origin'; Url = ''; Seed = Join-Path $folder 'seed'; Out = Join-Path $folder 'out'; Material = @{} }
    $case.Url = Get-FileUrl $case.Origin
    if ($Vcs -ceq 'git') {
        $null = Git $folder @('init', '-q', '--bare', '-b', 'main', $case.Origin); $null = Git $case.Origin @('config', 'uploadpack.allowFilter', 'true')
        $null = Git $folder @('init', '-q', '-b', 'main', $case.Seed); $null = Git $case.Seed @('remote', 'add', 'origin', $case.Url)
        [IO.File]::WriteAllText((Join-Path $case.Seed '.gitattributes'), "*.psd filter=lfs diff=lfs merge=lfs -text`n")
    }
    else {
        $null = Invoke-Process 'svnadmin' @('create', $case.Origin)
        if ($Base) { $case.Url += '/' + (@($Base.Split('/') | ForEach-Object { [Uri]::EscapeDataString($_) }) -join '/'); $null = Svn $folder @('mkdir', '-q', '--parents', '-m', 'base', $case.Url) }
        $null = Svn $folder @('checkout', '-q', $case.Url, $case.Seed)
    }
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
# 渡したパスのうち、後から取得元に足された時に、通常の更新で入る物。Git は規則、SVN は最寄りの管理下のフォルダの深さで決まる。
function Get-CoveredPath {
    param($Case, [string[]]$Paths, [string]$Root = $Case.Out)
    if ($Case.Vcs -ceq 'git') {
        $rules = Join-Path $Case.Folder 'probe'; [IO.File]::WriteAllText($rules, (-join ($Paths | ForEach-Object { "$_`n" })))
        return (Invoke-Process 'cmd' @('/d', '/c', "git sparse-checkout check-rules < $rules") $Root).Out.Split("`n", [StringSplitOptions]'RemoveEmptyEntries, TrimEntries')
    }
    $depth = @{}; foreach ($entry in ([xml](Svn $Root @('info', '--xml', '-R', '.'))).info.entry | Where-Object kind -EQ 'dir') { $depth[$entry.path.Replace('\', '/')] = $entry.'wc-info'.depth }
    $parent = { param($Name) $Name.Contains('/') ? $Name.Substring(0, $Name.LastIndexOf('/')) : '.' }
    foreach ($path in $Paths) {
        $folder = & $parent $path; while (-not $depth.ContainsKey($folder)) { $folder = & $parent $folder }
        if ($depth[$folder] -ceq 'infinity' -or ($depth[$folder] -in 'files', 'immediates' -and $folder -ceq (& $parent $path))) { $path }
    }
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
function Get-ShownCommand { param($Result, [string]$Like = '*') @($Result.Err -split "`r?`n" | ForEach-Object Trim | Where-Object { $_ -cmatch '^(git -C|Remove-Item|Set-ItemProperty|svn) ' -and $_ -like $Like }) }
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
        # 次の拡大は a/ と c/* も書くので、ここで見ないと、0 件の時に範囲を書かない誤りが隠れる。
        Assert-Set @('a/n.bin', 'c/n.bin') @(Get-CoveredPath $case @('a/n.bin', 'c/n.bin', 'c/new/n.bin', 'c2/n.bin')) '0 件の拡大の後の範囲'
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

Invoke-Case 'AC4 svn 消した物の位置に、別の人がフォルダごと別の物を置いた' -Judged {
    # コピーか改名で置かれたフォルダの中は、最後に変わった版が古いままで、一覧の版だけでは気付けない。
    $odd = 'odd 1/素材 %41@2'; $spare = 'spare/deep/roof.bin', 'spare/gone.bin', 'spare/models/gone.bin', 'spare/models/house.fbx'
    foreach ($shape in @{ Gone = 'town/models/deep'; Put = 'town/models/deep'; From = 'spare/deep'; Lack = @('town/models/deep/roof.bin') }, @{ Gone = 'town/models/gone.bin'; Put = 'town/models'; From = 'spare/models'; Lack = @('town/models/gone.bin') },
        @{ Gone = 'town/models/gone.bin'; Put = 'town'; From = 'spare'; Lack = @('town/models/gone.bin') }, @{ Gone = "$odd/gone.bin"; Put = $odd; From = 'spare'; Lack = @("$odd/gone.bin") }) {
        Enter-Setup "$($shape.Gone) を消した後の $($shape.Put)"; $case = New-UpdateCase svn ($basic + $spare + "$odd/gone.bin" + "$odd/keep.bin") ($old + 'odd 1/') -Base '本線 %20/art'; $out = $case.Out
        $target = { param($Path) $Path.Contains('@') ? "$Path@" : $Path }
        $null = Svn $out @('rm', '-q', (& $target $shape.Gone)); $null = Svn $out @('commit', '-q', '-m', 'gone'); $null = Svn $case.Seed @('update', '-q')
        Publish-Origin $case { if ($shape.Put -cne $shape.Gone) { $null = Svn $case.Seed @('rm', '-q', (& $target $shape.Put)) }; $null = Svn $case.Seed @('mv', '-q', $shape.From, $shape.Put) }
        $put = Get-WorkState $case.Seed svn; Assert-Set @() @($shape.Lack | Where-Object { -not $put.Paths.ContainsKey($_) -or $put.Paths[$_] -ceq (Get-Sha256 $case.Material[$_]) }) '準備: 同じパスに、違う中身の物が在る'
        $null = Assert-Refused $case "取得元で消えたか変わっています: .*$([regex]::Escape($shape.Lack[0])).*svn update --ignore-externals を実行"
        Enter-Setup '更新する'; Sync-Work $case; $before = Get-WorkState $out svn; $lack = @($put.Paths.Keys | Where-Object { -not $_.EndsWith('/') -and $_ -cmatch '^(town/models|odd 1)/' -and -not $before.Paths.ContainsKey($_) })
        foreach ($path in $lack) { $case.Material[$path] = [IO.File]::ReadAllBytes((Join-Path $case.Seed $path)) }
        Enter-Check '更新した後'; $null = Assert-Updated $case $before $lack
        Assert-Set @($shape.Lack | ForEach-Object { "$_ $($put.Paths[$_])" }) @($shape.Lack | ForEach-Object { "$_ $((Get-WorkState $out svn).Paths[$_])" }) '今の取得元の中身'
    }
}

Invoke-Case 'AC4 svn 取得元が進んでいても、足すパスが変わっていなければ広がる' -Judged {
    $odd = 'odd 1/素材 %41@2'; $case = New-UpdateCase svn ($basic + 'forest/models-old/x.bin' + "$odd/a.bin" + "$odd/a.bin2" + 'odd 1/素材 A@2/a.bin') $old -Base '本線 %20/art'; $out = $case.Out
    Publish-Origin $case $null ($new + "$odd/a.bin"); Sync-Work $case; $before = Get-WorkState $out svn
    # 名前の似た隣、共通の親の property、手元に在る物の変更、選択の外の削除・改名。どれも、足すパスの中身を変えない。
    Publish-Origin $case {
        $null = Svn $case.Seed @('rm', '-q', 'forest/models-old', 'forest/readme.bin', "$odd/a.bin2@", 'odd 1/素材 A@2@'); $null = Svn $case.Seed @('mv', '-q', 'town/audio', 'town/models2')
        $null = Svn $case.Seed @('propset', '-q', 'note', 'x', 'town', 'forest', 'forest/models', 'odd 1'); Set-Origin $case 'town/models/house.fbx' 'theirs'; Set-Origin $case 'far/away.bin' 'theirs'
    }
    Assert-Set $before.Status (Get-WorkState $out svn).Status '準備: 作業コピーは進めていない'
    Enter-Check '広がる'; $null = Assert-Updated $case $before ($newFiles + "$odd/a.bin")
    Enter-Setup '更新する'; Sync-Work $case; Enter-Check '更新の後'; $null = Assert-Updated $case (Get-WorkState $out svn) @()
}

# changelist の名前 → ファイル。status の行の並びだけでは、どの changelist に在るかが分からない。
function Get-ChangeList { param([string]$Root) foreach ($list in ([xml](Svn $Root @('status', '--xml'))).SelectNodes('/status/changelist')) { foreach ($entry in $list.SelectNodes('entry')) { "$($list.GetAttribute('name')): $($entry.GetAttribute('path').Replace('\', '/'))" } } }

Invoke-Case 'AC2 svn changelist に入れた編集が変わらない' -Judged {
    $case = New-UpdateCase svn $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case
    Write-Content $out 'town/models/house.fbx' (New-Content 'mine'); foreach ($path in 'town/models/added.bin', 'town/added.bin') { Write-Content $out $path (New-Content $path); $null = Svn $out @('add', '-q', $path) }
    $null = Svn $out @('changelist', '-q', 'ignore-on-commit', 'town/models/house.fbx', 'town/models/added.bin', 'town/models/deep/roof.bin'); $null = Svn $out @('changelist', '-q', '後で', 'town/added.bin', 'town/models/gone.bin', 'town/models/old.bin')
    $null = Svn $out @('rm', '-q', '--keep-local', 'town/models/gone.bin'); [IO.File]::Delete((Join-Path $out 'town/models/gone.bin')); $null = Svn $out @('mv', '-q', 'town/models/old.bin', 'town/models/renamed.bin')
    $before = Get-WorkState $out svn; $lists = @(Get-ChangeList $out)
    Assert-Set @() @(@('ignore-on-commit: town/models/house.fbx', 'ignore-on-commit: town/models/added.bin', '後で: town/added.bin') | Where-Object { $_ -cnotin $lists }) '準備: 編集が changelist に在る'
    Enter-Check '広げる'; $null = Assert-Updated $case $before $newFiles; Assert-Set $lists @(Get-ChangeList $out) 'changelist の中身'
    $null = Assert-Updated $case (Get-WorkState $out svn) @(); Assert-Set $lists @(Get-ChangeList $out) '2 回目の後の changelist の中身'
}

Invoke-Case 'AC4 svn changelist の中の欠け・版の混在・競合・残した物を見落とさない' -Judged {
    $case = New-UpdateCase svn $basic $old; $out = $case.Out; Publish-Origin $case $null ('forest/models/', 'town/*', 'shared/colors.ase'); Sync-Work $case
    $null = Svn $out @('changelist', '-q', 'mine', 'town/models/old.bin', 'town/models/gone.bin'); [IO.File]::Delete((Join-Path $out 'town/models/old.bin'))
    $result = Assert-Refused $case '(?s)登録せずに消した.*town/models/old\.bin'; Invoke-Shown @(Get-ShownCommand $result 'svn revert*')[0]
    Enter-Setup '版の混在'; Write-Content $out 'town/models/old.bin' (New-Content 'mine'); $null = Svn $out @('commit', '-q', '-m', 'mine', '--keep-changelists', 'town/models/old.bin'); $null = Assert-Refused $case '違う版の物が混ざっています'
    Enter-Setup '競合'; Sync-Work $case; $null = Svn $case.Seed @('update', '-q'); Write-Content $out 'town/models/old.bin' (New-Content 'again'); Publish-Origin $case { Set-Origin $case 'town/models/old.bin' 'theirs' }; Sync-Work $case
    Assert-Set @('mine: town/models/gone.bin', 'mine: town/models/old.bin') @(Get-ChangeList $out | Where-Object { $_ -cmatch '(gone|old)\.bin$' }) '準備: changelist の中で競合している'
    $null = Assert-Refused $case '競合が残っています: town/models/old\.bin'
    Enter-Setup '解決する'; $null = Svn $out @('resolve', '-q', '--accept', 'working', 'town/models/old.bin'); $before = Get-WorkState $out svn
    Enter-Check '残した物'; $result = Assert-Updated $case $before $newFiles
    Assert-Set ($oldFiles | Where-Object { $_.StartsWith('town/') }) (Get-Section $result '今の定義では選ばれないが') '残した物の表示'
}

Invoke-Case 'AC4 svn 別の種類の物に置き換えた時の案内で、中の物が消えない' -Judged {
    $case = New-UpdateCase svn $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case; $clean = Get-WorkState $out svn
    # ファイルの位置にフォルダ、フォルダの位置にファイル。changelist に入れた物も同じ。
    $null = Svn $out @('changelist', '-q', 'mine', 'town/models/gone.bin'); foreach ($path in 'town/models/old.bin', 'town/models/gone.bin') { [IO.File]::Delete((Join-Path $out $path)); Write-Content $out "$path/work.bin" (New-Content "work $path") }
    [IO.Directory]::Delete((Join-Path $out 'town/models/deep'), $true); Write-Content $out 'town/models/deep' (New-Content 'work deep')
    $before = Get-WorkState $out svn; Assert-Set @('~       town/models/deep', '~       town/models/gone.bin', '~       town/models/old.bin') @($before.Status | Where-Object { $_[0] -ceq '~' }) '準備: 置き換わっている'
    $result = Assert-Refused $case '別の種類の物'
    foreach ($command in Get-ShownCommand $result) { $null = Invoke-Process ([Environment]::ProcessPath) @('-NoProfile', '-Command', $command) -AllowFailure }
    Assert-WorkState $before (Get-WorkState $out svn) @{} '案内に出たコマンドを順に実行した後'
    Assert-Set @('town/models/deep', 'town/models/gone.bin', 'town/models/old.bin') @([regex]::Matches($result.Err, '(?m)^  (\S+) : 別の種類の物が置かれている。.*別の場所へ移して') | ForEach-Object { $_.Groups[1].Value }) '名指しした物'
    Enter-Setup '案内のとおりに移す'; $away = [IO.Directory]::CreateDirectory((Join-Path $case.Folder 'away')).FullName
    foreach ($name in 'old.bin', 'gone.bin', 'deep') { [IO.Directory]::Move((Join-Path $out "town/models/$name"), (Join-Path $away $name)) }
    $result = Assert-Refused $case '登録せずに消した'; $commands = @(Get-ShownCommand $result 'svn revert*'); Assert ($commands.Count -eq 3) "戻す案内: $commands"; foreach ($command in $commands) { Invoke-Shown $command }
    Assert-Set @('deep', 'gone.bin/work.bin', 'old.bin/work.bin') (Get-WorkingFile $away).Keys '移した物が残っている'
    $after = Get-WorkState $out svn; Assert-Set @($clean.Paths.Keys | ForEach-Object { "$_ $($clean.Paths[$_])" }) @($after.Paths.Keys | ForEach-Object { "$_ $($after.Paths[$_])" }) '戻した後'
    $null = Assert-Updated $case $after $newFiles
}

# 案内に出たコマンドを、使えない物も含めて、出た順に全部打つ。手元の物が変わらない事を見るための物。
function Invoke-AllShown { param($Result) foreach ($command in Get-ShownCommand $Result) { $null = Invoke-Process ([Environment]::ProcessPath) @('-NoProfile', '-Command', $command) -AllowFailure } }

Invoke-Case 'AC4 svn 名前の大小文字だけを変えた物の編集が、案内で消えない' -Judged {
    $case = New-UpdateCase svn $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case; $models = Join-Path $out 'town/models'
    [IO.File]::Move("$models/old.bin", "$models/Old.bin"); [IO.Directory]::Move("$models/deep", "$models/Deep"); Write-Content $out 'town/models/Old.bin' (New-Content 'mine'); Write-Content $out 'town/models/Deep/roof.bin' (New-Content 'mine roof')
    $before = Get-WorkState $out svn; Assert-Set @('!       town/models/deep', '!       town/models/old.bin', 'M       town/models/deep/roof.bin', '?       town/models/Deep/roof.bin', '?       town/models/Old.bin') $before.Status '準備: 綴りだけが違う'
    $result = Assert-Refused $case '登録せずに消した'; Invoke-AllShown $result
    Assert-WorkState $before (Get-WorkState $out svn) @{} '案内に出たコマンドを順に実行した後'
    Assert-Set @('town/models/deep', 'town/models/old.bin') @([regex]::Matches($result.Err, '(?m)^  (\S+) : 名前の大小文字だけが違う物が在る。元の名前に戻すか、別の場所へ移して') | ForEach-Object { $_.Groups[1].Value }) '名指しした物'
    Enter-Setup '案内のとおりに、元の名前に戻す'; [IO.File]::Move("$models/Old.bin", "$models/old.bin"); [IO.Directory]::Move("$models/Deep", "$models/deep")
    $before = Get-WorkState $out svn; Assert-Set @('M       town/models/deep/roof.bin', 'M       town/models/old.bin') $before.Status '準備: 編集が残っている'
    Enter-Check '戻した後'; $null = Assert-Updated $case $before $newFiles
}

Invoke-Case 'AC4 svn 消した物を戻す案内が、一緒に取り消される予定を名指しする' -Judged {
    $deep = 'town/models/deep/a.bin', 'town/models/deep/b.bin', 'town/models/deep/c.bin'
    $case = New-UpdateCase svn ($basic + $deep + 'town/models/plain/p.bin') $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case
    $null = Svn $out @('rm', '-q', $deep[0]); $null = Svn $out @('mv', '-q', $deep[1], 'town/models/moved.bin'); $null = Svn $out @('propset', '-q', 'note', 'x', $deep[2]); $null = Svn $out @('propset', '-q', 'note', 'x', 'town/models/old.bin')
    foreach ($name in 'deep', 'plain') { [IO.Directory]::Delete((Join-Path $out "town/models/$name"), $true) }; foreach ($name in 'old.bin', 'gone.bin') { [IO.File]::Delete((Join-Path $out "town/models/$name")) }
    $result = Assert-Refused $case '登録せずに消した'
    $shown = @([regex]::Matches($result.Err, '(?m)^  (\S+)(?: : (.*))?\r?$') | ForEach-Object { "$($_.Groups[1].Value) = $([regex]::Match($_.Groups[2].Value, '(?<=取り消します: )[^。]*').Value)" })
    Assert-Set @("town/models/deep = $($deep -join '、')", 'town/models/gone.bin = ', 'town/models/old.bin = town/models/old.bin', 'town/models/plain = ') $shown '一緒に取り消される物'
    foreach ($command in Get-ShownCommand $result 'svn revert*') { Invoke-Shown $command }
    Assert-Set @('A  +    town/models/moved.bin') @((Get-WorkState $out svn).Status | Where-Object { -not $_.StartsWith('   ') }) '戻した後の予定'
}

Invoke-Case 'AC3 svn 手元の物を消す案内が、消える物を先に書く' -Judged {
    $case = New-UpdateCase svn $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case
    # 名前の大小文字だけが違っても、同じ位置の物である。
    foreach ($name in 'readme.bin', 'Readme.bin') { Write-Content $out "town/$name" (New-Content 'mine'); $null = Assert-Refused $case '(?m)^  town/readme\.bin : 手元のファイルが在る。要る物なら、先に別の場所へ移して.*今の中身は消えます。\r?$'; Enter-Setup '次'; [IO.File]::Delete((Join-Path $out "town/$name")) }
    # 削除の予定の位置に自分の物を置くと、status は D のままで、予定を取り消すと中身が消える。
    $null = Svn $out @('rm', '-q', 'town'); Write-Content $out 'town/models/house.fbx' (New-Content 'mine')
    $null = Assert-Refused $case '(?m)^  town : 手元で追加・削除・改名の予定に在る.*取り消すと、その位置に在る手元の物が元の中身で上書きされる事が在るので、先に別の場所へ移して'
}

Invoke-Case 'AC3 git 手元の物を消す案内が、消える物を先に書く' -Judged {
    $case = New-UpdateCase git $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case
    foreach ($name in 'own.bin', 'staged.bin') { Write-Content $out "town/$name" (New-Content $name); $null = Git $out @('add', '--sparse', "town/$name") }; $null = Git $out @('commit', '-q', '-m', 'mine')
    # 名前の大小文字だけを変えて編集した物は、消した物ではない。登録した編集の後にディスクから消した物は、登録した中身が残っている。
    [IO.File]::Move((Join-Path $out 'town/own.bin'), (Join-Path $out 'town/Own.bin')); Write-Content $out 'town/Own.bin' (New-Content 'edited')
    Write-Content $out 'town/staged.bin' (New-Content 'staged'); $null = Git $out @('add', '--sparse', 'town/staged.bin'); [IO.File]::Delete((Join-Path $out 'town/staged.bin'))
    $result = Assert-Refused $case '(?m)^  town/own\.bin : 中身の違う手元のファイルが在る。要る物なら、先に別の場所へ移して.*今の中身は消えます。\r?$'
    Assert ($result.Err -match '(?m)^  town/staged\.bin : 手元で消した事になっている。.*git add した中身が残っています。2 つ目は、それも消します。\r?$') "登録した中身の案内: $($result.Err)"
    Assert ($result.Err -notmatch 'own\.bin : 手元で消した') "改名を、消した物と読んだ: $($result.Err)"
    Invoke-Shown @(Get-ShownCommand $result '*checkout*staged.bin*')[0]; Assert ((Get-WorkState $out git).Paths['town/staged.bin'] -ceq (Get-Sha256 (New-Content 'staged'))) '登録した中身が戻らない'
}

Invoke-Case 'AC5 git pointer の文を編集した LFS のファイルを、実体が無いと言わない' -Judged {
    $case = New-UpdateCase git $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case; $path = 'town/models/house.psd'; $added = $newFiles
    $null = Git $out @('update-index', '--assume-unchanged', $path); $text = Git $out @('cat-file', 'blob', "HEAD:$path"); Assert ($text -cmatch '(?m)^size 700$') "準備: pointer の文 $text"
    foreach ($edit in $text.Replace('size 700', 'size 701'), "${text}note`n", $text.TrimEnd("`n"), "$([char]0xFEFF)$text") {
        Enter-Setup '文の編集'; Write-Content $out $path ([Text.Encoding]::UTF8.GetBytes($edit)); $before = Get-WorkState $out git
        Enter-Check '編集を実体の欠けと読まない'; $result = Invoke-Update $case; Invoke-AllShown $result
        Assert ((Get-WorkState $out git).Paths[$path] -ceq $before.Paths[$path]) "案内に出たコマンドを順に実行した後に、編集が消えた: $($result.Err)"
        Assert-Success $result; Assert-WorkState $before (Get-WorkState $out git) (Get-Hash $case $added); $added = @()
    }
    # 改行の変換だけの違いは、置かれた時に起き得るので、実体の欠けのまま。
    Enter-Setup '改行だけの違い'; Write-Content $out $path ([Text.Encoding]::UTF8.GetBytes($text.Replace("`n", "`r`n")))
    Enter-Check '実体の欠けを見つける'; $result = Invoke-Update $case; Assert ($result.ExitCode -ne 0 -and $result.Err -match "LFS の実体が入っていません: $path") "終了 $($result.ExitCode): $($result.Err)"
}

Invoke-Case 'AC3 svn 広げるフォルダ自身か親が、削除・改名の予定に在る時に止まる' -Judged {
    # どれも、足すファイルが 0 件の拡大。広げるフォルダより上の予定は止め、前の範囲の中だけの予定は止めない。
    foreach ($shape in @{ Old = 'a/b/'; New = 'a/'; Do = @('rm', '-q', 'a'); Name = 'a' }, @{ Old = 'a/b/'; New = 'a/'; Do = @('mv', '-q', 'a', 'z'); Name = 'a' }, @{ Old = 'a/b/c/'; New = 'a/b/'; Do = @('rm', '-q', 'a'); Name = 'a' },
        @{ Old = 'a/b/c/'; New = 'a/'; Do = @('rm', '-q', 'a/b'); Name = 'a/b' }, @{ Old = 'a/b/c/x.bin'; New = 'a/b/c/*'; Do = @('rm', '-q', 'a/b/c'); Name = 'a/b/c' },
        @{ Old = 'a/b/c/'; New = 'a/'; Do = @('rm', '-q', 'a/b/c'); Name = '' }, @{ Old = 'a/b/c/'; New = 'a/'; Do = @('mv', '-q', 'a/b/c', 'a/b/moved'); Name = '' }) {
        Enter-Setup "$($shape.Old) から $($shape.New)、$($shape.Do)"; $case = New-UpdateCase svn ($basic + 'a/b/c/x.bin') ($old + $shape.Old); $out = $case.Out; Publish-Origin $case $null ($old + $shape.New); Sync-Work $case
        $start = Get-WorkState $out svn; $null = Svn $out $shape.Do; $before = Get-WorkState $out svn
        if ($shape.Name) {
            $null = Assert-Refused $case "(?m)^  $($shape.Name) : 手元で追加・削除・改名の予定に在る"
            Enter-Setup '予定を戻す'; $null = Svn $out @('revert', '-q', '-R', '.'); if ([IO.Directory]::Exists((Join-Path $out 'z'))) { [IO.Directory]::Delete((Join-Path $out 'z'), $true) }
            $before = Get-WorkState $out svn; Assert-WorkState $start $before @{} '予定を戻した後'
        }
        Enter-Check '広がる'; $result = Assert-Updated $case $before @(); Assert ($result.Out.Contains('足された範囲を、今の作業コピーへ入れました')) "表示: $($result.Out)"
        Enter-Setup '取得元が進む'; $late = $shape.New.TrimEnd('*') + 'late.bin'; $before = Get-WorkState $out svn; Publish-Origin $case { Set-Origin $case $late 'late' }; Sync-Work $case
        Enter-Check '通常の更新が効く'; Assert-WorkState $before (Get-WorkState $out svn) (Get-Hash $case @($late)) '通常の更新の後'
    }
}

# 根に在る物の名前が、辞書のプロパティと同じ時。PowerShell は、その名前の物 1 個だけを、一覧の代わりに返し得る。
foreach ($vcs in 'git', 'svn') {
    foreach ($word in 'Keys', 'Values', 'Count') {
        Invoke-Case "AC3 $vcs 根に $word という名前のファイルが足される" -Judged {
            Enter-Setup '取得する'; $case = New-UpdateCase $vcs ($basic + $word) $old; $out = $case.Out; Publish-Origin $case $null ($old + $word + 'forest/models/'); Sync-Work $case
            $second = Join-Path $case.Folder 'second'; Copy-Item -LiteralPath $out -Destination $second -Recurse; [IO.File]::WriteAllText((Join-Path $second $word), 'mine')
            $null = Assert-Refused $case "(?m)^  $word : .*手元のファイルが在る" -Root $second
            Enter-Check '足す物が在る回と、無い回'; $before = Get-WorkState $out $vcs
            foreach ($added in @($word, 'forest/models/tree.fbx', 'forest/models/tree.psd', 'forest/models/sub/leaf.bin'), @()) { $null = Assert-Updated $case $before $added; $before = Get-WorkState $out $vcs }
        }
    }
}
foreach ($file in 'Values', 'Values/x.bin') {
    $root = $file.Split('/')[0] + ($file.Contains('/') ? '/' : '')
    Invoke-Case "AC2 svn 根に $root が在っても、手元の削除と改名の予定が残る" -Judged {
        Enter-Setup '取得する'; $case = New-UpdateCase svn ($basic + $file) ($old + $root); $out = $case.Out; Publish-Origin $case $null ($old + $root + 'town/*'); Sync-Work $case
        $null = Svn $out @('mv', '-q', 'town/models/old.bin', 'town/models/renamed.bin'); $null = Svn $out @('rm', '-q', 'town/models/gone.bin'); Write-Content $out 'town/models/house.fbx' ([byte[]](1, 2, 3)); $before = Get-WorkState $out svn
        # moved-to と moved-from は、削除と追加が 1 つの改名のままである印。
        $plan = { ([xml](Svn $out @('status', '--xml'))).SelectNodes('/status/target/entry') | ForEach-Object { $state = $_.SelectSingleNode('wc-status'); "$($_.path) $($state.GetAttribute('item')) $($state.GetAttribute('moved-to')) $($state.GetAttribute('moved-from'))" } }
        $planned = @(& $plan); Assert (@($planned -match ' deleted ').Count -eq 2 -and @($planned -match 'deleted \S+renamed\.bin').Count -eq 1) "準備: 予定が無い: $($planned -join ' / ')"
        Enter-Check '予定が残る'; $result = Assert-Updated $case $before @('town/readme.bin', 'town/extra.bin')
        Assert-Set $planned @(& $plan) '予定と改名の関係'; Assert ($result.Out.Contains('town/   （下のフォルダ town/models/ の取得を保つため')) "広げなかった事の表示: $($result.Out)"
    }
    Invoke-Case "AC4 svn 根に $root が在っても、登録せずに消した物と、版の混在を見落とさない" -Judged {
        Enter-Setup '取得する'; $case = New-UpdateCase svn ($basic + $file) ($old + $root); $out = $case.Out; Publish-Origin $case $null ($old + $root + 'forest/models/'); Sync-Work $case
        $gone = Join-Path $out 'town/models/gone.bin'; [IO.File]::Delete($gone); $null = Assert-Refused $case 'SVN に登録せずに消したか[\s\S]*  town/models/gone\.bin'
        Enter-Setup '戻して、1 個だけ古い版にする'; $null = Svn $out @('revert', '-q', $gone); $null = Svn $out @('update', '-q', '-r', '1', $gone)
        $null = Assert-Refused $case '違う版の物が混ざっています'
    }
}

# 直した後にもう一度実行すると、最後まで入る。増分は、追加予定の部分集合に収まる。
function Assert-Partial {
    param($Case, $Before, $After, [string[]]$Planned, [string[]]$Damaged = @())
    $isSvn = $Case.Vcs -ceq 'svn'; $marks = @($Damaged | ForEach-Object { $isSvn ? "M       $_" : " M $_" })
    # 足すパスへ至るフォルダ。途中で止められた時に、印が付き、新しく現れてよいのは、ここだけである。
    $toward = [Collections.Generic.HashSet[string]]::new([string[]]@('.'), [StringComparer]::Ordinal)
    foreach ($path in $Planned) { for ($i = $path.LastIndexOf('/', $path.Length - 2); $i -gt 0; $i = $path.LastIndexOf('/', $i - 1)) { [void]$toward.Add($path.Substring(0, $i)) } }
    $lines = @(foreach ($line in $After.Status) {
            if ($line -cin $marks) { continue }
            if ($isSvn -and $line.Length -gt 8) {
                $path = $line.Substring(8); $rest = $line
                # lock は、作業コピーの管理下の全フォルダに L で出る。ほかの列は、元の状態と比べる。
                if ($line[2] -ceq [char]'L') {
                    $rest = $line.Remove(2, 1).Insert(2, ' ')
                    if (-not $rest.Substring(0, 8).Trim()) { if ($toward.Contains($path) -or $Before.Paths.ContainsKey("$path/")) { continue }; $rest = $line }
                }
                # incomplete は、広げている最中のフォルダだけに出る。
                if ($rest.StartsWith('!       ') -and $toward.Contains($path)) { continue }
                # 置いた後で登録の前に止められた、取得元と同じ中身のファイル。未管理のフォルダは、写しの時に中のファイルへ開いてある。
                if ($rest.StartsWith('?       ') -and $path -cin $Planned -and -not $Before.Paths.ContainsKey($path) -and $After.Paths[$path] -ceq (Get-Sha256 $Case.Material[$path])) { continue }
                $line = $rest
            }
            $line
        })
    Assert-Set @($Before.Paths.Keys | ForEach-Object { "$_ $($Before.Paths[$_])" }) @($Before.Paths.Keys | ForEach-Object { "$_ $($After.Paths[$_] ?? '無し')" }) '途中の失敗: 元の状態のパスと SHA-256'
    Assert-Set $Before.Status $lines '途中の失敗: status と staged'
    $more = @($After.Paths.Keys | Where-Object { -not $Before.Paths.ContainsKey($_) })
    Assert-Set @() @($more | Where-Object { $_ -cnotin $Planned -and -not ($_.EndsWith('/') -and $toward.Contains($_.TrimEnd('/'))) }) '途中の失敗: 予定に無い増分'
    $more = @($more | Where-Object { -not $_.EndsWith('/') })
    Assert-Set @() @($more | Where-Object { $_ -cnotin $Damaged -and $After.Paths[$_] -cne (Get-Sha256 $Case.Material[$_]) }) '途中の失敗: 破損と記録していない、中身の違う増分'
}

Invoke-Case 'AC5 途中の状態の比較は、予定に無い物を途中の印と読まない' -Judged {
    # 比較そのものの検査。強制終了で実際に出た形を通し、それに 1 つ足した形を違反にする。
    $good = New-Content 'good'; $case = [pscustomobject]@{ Vcs = 'svn'; Material = @{ 'top/many/a.bin' = $good; 'top/many/in/b.bin' = $good } }; $planned = 'top/many/a.bin', 'top/many/in/b.bin'
    $state = { param($Paths, $Status) [pscustomobject]@{ Paths = $Paths; Status = @($Status) } }; $same = Get-Sha256 $good
    $old1 = @{ 'top/' = 'フォルダ'; 'top/keep/' = 'フォルダ'; 'top/keep/k.bin' = 'k' }; $before = & $state $old1 @('M       top/keep/k.bin', ' M      top/keep')
    $marks = '  L     .', '! L     top', ' ML     top/keep', '! L     top/many', 'M       top/keep/k.bin', '?       top/many/a.bin'; $grown = $old1 + @{ 'top/many/' = 'フォルダ'; 'top/many/a.bin' = $same }
    Enter-Check '実際に出る形'; Assert-Partial $case $before (& $state $grown $marks) $planned
    foreach ($bad in @{ Line = '!       top/keep' }, @{ Line = '!       top/keep/k.bin' }, @{ Line = '!       top/many/in/b.bin' }, @{ Line = '! L     else' }, @{ Line = '  L     else' }, @{ Line = '?       top/other.bin' }, @{ Line = 'D L     top/keep' },
        @{ Paths = @{ 'else/' = 'フォルダ' } }, @{ Paths = @{ 'top/many/empty/' = 'フォルダ' } }, @{ Line = '?       top/many/in/b.bin'; Paths = @{ 'top/many/in/' = 'フォルダ'; 'top/many/in/b.bin' = 'broken' }; Damaged = @('top/many/in/b.bin') }) {
        $paths = $grown + ($bad['Paths'] ?? @{}); $lines = $marks + @($bad['Line'] | Where-Object { $_ }); $message = Get-Message { Assert-Partial $case $before (& $state $paths $lines) $planned @($bad['Damaged'] | Where-Object { $_ }) }
        $name = $bad['Line'] ?? @($bad['Paths'].Keys)[0]; Assert ($message -and $message.StartsWith('途中の失敗: ')) "違反にしない: $name"
    }
    $script:AssertFailed = $false
}

Invoke-Case 'AC5 git 手元で編集した LFS のファイルを、実体が無いと言わない' -Judged {
    $case = New-UpdateCase git $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case; $path = 'town/models/house.psd'
    # assume-unchanged を付けると、編集していても status に出ない。
    $null = Git $out @('update-index', '--assume-unchanged', $path); Write-Content $out $path (New-Content 'mine' 900); $before = Get-WorkState $out git
    Assert-Set @() @($before.Status | Where-Object { $_.Contains($path) }) '準備: 編集が status に出ない'
    Enter-Check '編集を残したまま広げる'; $result = Invoke-Update $case; foreach ($command in Get-ShownCommand $result) { Invoke-Shown $command }
    Assert ((Get-WorkState $out git).Paths[$path] -ceq $before.Paths[$path]) "案内に出たコマンドを順に実行した後に、編集が消えた: $($result.Err)"
    Assert-Success $result; Assert-WorkState $before (Get-WorkState $out git) (Get-Hash $case $newFiles); $null = Assert-Updated $case (Get-WorkState $out git) @()
    # 中身が pointer の文なら、印が在っても実体の欠けである。
    Enter-Setup '実体の欠け'; Write-Content $out $path ([Text.Encoding]::UTF8.GetBytes((Git $out @('cat-file', 'blob', "HEAD:$path"))))
    Enter-Check '実体の欠けを見つける'; $result = Invoke-Update $case; Assert ($result.ExitCode -ne 0 -and $result.Err -match "LFS の実体が入っていません: $path") "終了 $($result.ExitCode): $($result.Err)"
    foreach ($command in Get-ShownCommand $result) { Invoke-Shown $command }; Assert ((Get-WorkState $out git).Paths[$path] -ceq (Get-Sha256 $case.Material[$path])) '実体が戻らない'
}

# 実体は取得元に在るのに、pointer の文が標準の形でない物。git-lfs は標準の形に直して置くので、実体が入っていても、いなくても、変更に見える。
$pointerForms = [ordered]@{ 'art/hawser.psd' = { param($Text) $Text.Replace('git-lfs.github.com', 'hawser.github.com') }; 'art/open.psd' = { param($Text) $Text.TrimEnd("`n") }; 'art/crlf.psd' = { param($Text) $Text.Replace("`n", "`r`n") }; 'art/media.psd' = { param($Text) $Text.Replace('https://git-lfs.github.com/spec/v1', 'http://git-media.io/v/2') } }
function New-PointerCase {
    $case = New-UpdateCase git ($basic + @($pointerForms.Keys) + 'art/std.psd') $old; Publish-Origin $case $null ($old + 'art/'); $file = Join-Path $case.Folder 'pointer'
    foreach ($path in $pointerForms.Keys) {
        [IO.File]::WriteAllText($file, (& $pointerForms[$path] (Git $case.Seed @('cat-file', 'blob', "HEAD:$path")))); $object = (Git $case.Seed @('hash-object', '-w', '--no-filters', $file)).Trim()
        $null = Git $case.Seed @('update-index', '--cacheinfo', "100644,$object,$path")
    }
    $null = Git $case.Seed @('commit', '-q', '-m', 'pointers'); $null = Git $case.Seed @('push', '-q', 'origin', 'main'); Sync-Work $case; $case
}
function Get-StandardPointer { param($Case, [string]$Path) "version https://git-lfs.github.com/spec/v1`noid sha256:$([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Case.Material[$Path])).ToLowerInvariant())`nsize 700`n" }
# 標準の形でない物の、変更に見える行だけを除いて比べる。
function Assert-PointerState { param($Before, [string[]]$Added, [string]$Message) $after = Get-WorkState $case.Out git; $after.Status = @($after.Status | Where-Object { $_ -cnotin @($pointerForms.Keys | ForEach-Object { " M $_" }) }); Assert-WorkState $Before $after (Get-Hash $case $Added) $Message }

Invoke-Case 'AC5 git 標準の形でない pointer でも、LFS の実体の欠けを毎回見つける' -Judged {
    $case = New-PointerCase; $out = $case.Out; $all = @($pointerForms.Keys) + 'art/std.psd'; $before = Get-WorkState $out git
    Enter-Check '実体が無い'; $result = Invoke-Update $case -Environment @{ GIT_LFS_SKIP_SMUDGE = '1' }
    foreach ($try in 1, 2, 3) {
        Assert ($result.ExitCode -ne 0 -and $result.Err -match 'LFS の実体が入っていません') "$try 回目: $($result.ExitCode) $($result.Err)"
        Assert-Set $all @([regex]::Match($result.Err, '(?<=LFS の実体が入っていません: )[^。]*').Value -split '、') "$try 回目に名指しした物"
        # 標準の形を登録しても、commit 済みの物と同じ実体の欠けである。
        if ($try -eq 2) { Enter-Setup '登録する'; $null = Git $out @('add', 'art/hawser.psd'); Assert ((Get-WorkState $out git).Status -ccontains 'M  art/hawser.psd') '準備: 登録されていない'; Enter-Check '登録した後' }
        if ($try -lt 3) { $result = Invoke-Update $case }
    }
    foreach ($command in Get-ShownCommand $result) { Invoke-Shown $command }; $null = Git $out @('reset', '-q')
    foreach ($try in 1, 2) { $result = Invoke-Update $case; Assert-Success $result; Assert-PointerState $before $all "直した後 $try" }
    # 目に見える編集は、文を変えただけでも、欠けと読まない。
    Enter-Setup '文の編集'; Write-Content $out 'art/open.psd' ([Text.Encoding]::UTF8.GetBytes((Get-StandardPointer $case 'art/open.psd').Replace('size 700', 'size 701'))); $edited = Get-WorkState $out git
    Enter-Check '編集を欠けと読まない'; Assert-Success (Invoke-Update $case); Assert-WorkState $edited (Get-WorkState $out git)
}

Invoke-Case 'AC1 git 標準の形でない pointer でも、LFS の実体が入れば成功する' -Judged {
    $case = New-PointerCase; $out = $case.Out; $all = @($pointerForms.Keys) + 'art/std.psd'; $before = Get-WorkState $out git
    $placed = Join-Path $case.Folder 'placed'; Copy-Item -LiteralPath $out -Destination $placed -Recurse -Force
    Enter-Check '足す'; $result = Invoke-Update $case; Assert-Success $result; Assert-Set $all (Get-Section $result '足したファイル: \d+ 件') '足したファイルの表示'; Assert-PointerState $before $all '足した後'
    $result = Invoke-Update $case; Assert-Success $result; Assert-PointerState $before $all '2 回目'
    # 途中で止まった回が置いた物。実体なら、中身が同じ物として通る。文のままなら、案内のとおりに戻すと通る。
    Enter-Setup '置きかけ'; Write-Content $placed 'art/hawser.psd' $case.Material['art/hawser.psd']; Write-Content $placed 'art/crlf.psd' ([Text.Encoding]::UTF8.GetBytes((Get-StandardPointer $case 'art/crlf.psd'))); foreach ($path in 'art/hawser.psd', 'art/crlf.psd') { $null = Git $placed @('cat-file', 'blob', "HEAD:$path") }; $null = Git $placed @('status')
    $result = Assert-Refused $case 'art/crlf\.psd : 中身の違う' @() $placed; $commands = @(Get-ShownCommand $result); Assert ($commands.Count -eq 1) "戻す案内: $($result.Err)"; Invoke-Shown $commands[0]
    $case.Out = $placed; $result = Invoke-Update $case; Assert-Success $result; Assert-PointerState $before $all '置きかけを直した後'
}

Invoke-Case 'AC1 git LFS の対象でないファイルに在る pointer の文を、実体の欠けと言わない' -Judged {
    $case = New-UpdateCase git $basic $old -NoCheckout; $oid = (Get-Sha256 $case.Material['town/models/house.psd']).ToLowerInvariant()
    $text = { param($Version) [Text.Encoding]::UTF8.GetBytes("version $Version`noid sha256:$oid`nsize 700`n") }
    # 対象を外した .psd も見る。属性の file は、範囲の外なのでディスクに無い。
    Publish-Origin $case { param($Seed) Write-Content $Seed 'town/models/media.txt' (& $text 'http://git-media.io/v/2'); Write-Content $Seed 'raw/.gitattributes' ([Text.Encoding]::UTF8.GetBytes("*.psd -filter`n")); Write-Content $Seed 'raw/a.psd' (& $text 'https://git-lfs.github.com/spec/v1'); Write-Content $Seed 'raw/b.txt' (& $text 'https://hawser.github.com/spec/v1') }
    Assert-Success (Invoke-Checkout (Join-Path $case.Seed 'def/art.json') r p $case.Out); $out = $case.Out; $before = Get-WorkState $out git; Assert ($before.Paths.ContainsKey('town/models/media.txt') -and -not @($before.Status -match 'media')) '準備: checkout が通していない'
    Enter-Check '足す物が無い回'; Assert-Success (Invoke-Update $case); Assert-WorkState $before (Get-WorkState $out git)
    Enter-Setup '範囲を足す'; Publish-Origin $case $null ($old + 'raw/a.psd' + 'raw/b.txt'); Sync-Work $case; $before = Get-WorkState $out git
    Enter-Check '足す回'; foreach ($path in 'raw/a.psd', 'raw/b.txt') { $case.Material[$path] = [IO.File]::ReadAllBytes((Join-Path $case.Seed $path)) }
    $null = Assert-Updated $case $before @('raw/a.psd', 'raw/b.txt'); Assert-Success (Invoke-Update $case)
}

Invoke-Case 'AC5 git 範囲の外で登録した LFS のファイルも、実体の欠けを毎回見つける' -Judged {
    $case = New-UpdateCase git $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case; $edited = 'forest/models/tree.psd'; $mine = 'forest/models/mine.psd'
    $material = @{ $edited = New-Content 'edited' 900; $mine = New-Content 'mine' 800 }
    foreach ($path in $edited, $mine) { Write-Content $out $path $material[$path]; $null = Git $out @('add', '--sparse', $path) }
    $null = Git $out @('sparse-checkout', 'reapply'); $before = Get-WorkState $out git
    foreach ($path in $edited, $mine) { Assert (-not $before.Paths.ContainsKey($path) -and (Get-Tag $out $path) -ceq 'S') "準備: Git が外していない $path" }
    Enter-Check '実体が無い'; $result = Invoke-Update $case -Environment @{ GIT_LFS_SKIP_SMUDGE = '1' }
    foreach ($try in 1, 2) {
        foreach ($path in $edited, $mine) { Assert ($result.ExitCode -ne 0 -and $result.Err -match "LFS の実体が入っていません: .*$path") "$try 回目 $path : $($result.ExitCode) $($result.Err)" }
        if ($try -eq 1) { $result = Invoke-Update $case }
    }
    foreach ($command in Get-ShownCommand $result) { Invoke-Shown $command }; $hashes = Get-Hash $case $newFiles; foreach ($path in $edited, $mine) { $hashes[$path] = Get-Sha256 $material[$path] }
    foreach ($try in 1, 2) { Assert-Success (Invoke-Update $case); Assert-WorkState $before (Get-WorkState $out git) $hashes "直した後 $try" }
}

Invoke-Case 'AC2 git 編集した LFS のファイルを、ほかの道具が排他で開いていても広がる' -Judged {
    $case = New-UpdateCase git $basic $old; $out = $case.Out; Publish-Origin $case $null $new; Sync-Work $case; $path = 'town/models/house.psd'
    Write-Content $out $path (New-Content 'mine' 700); $before = Get-WorkState $out git; Assert ($before.Status -ccontains " M $path") '準備: 変更に出ない'
    Enter-Check '開いたまま広げる'; $stream = [IO.File]::Open((Join-Path $out $path), 'Open', 'Read', 'None'); try { $result = Invoke-Update $case } finally { $stream.Dispose() }
    Assert-Success $result; Assert-WorkState $before (Get-WorkState $out git) (Get-Hash $case $newFiles)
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
    foreach ($try in 1, 2) {
        Assert ($result.ExitCode -ne 0 -and $result.Err -match 'LFS の実体が入っていません: .*art/a\[1\]\.psd') "$try 回目: $($result.ExitCode) $($result.Err)"
        # 1 回目は範囲を書いた後に止まる。2 回目は足す物が無く、何も書いていない。
        Assert ($result.Err.Contains('範囲を広げる途中で止まりました') -eq ($try -eq 1) -and $result.Err.Contains('作業コピーのファイルと範囲は変えていません') -eq ($try -eq 2)) "$try 回目の、止まった所の案内: $($result.Err)"
        if ($try -eq 1) { $stopped = Get-WorkState $out git; $range = @(Get-RangeState $case); $result = Invoke-Update $case }
    }
    Assert-WorkState $stopped (Get-WorkState $out git) @{} '足す物が無い回'; Assert-Set $range @(Get-RangeState $case) '足す物が無い回の範囲'
    # 片方だけを直し、隣の似た名前が動かない事も見る。
    $neighbor = Get-Sha256 ([IO.File]::ReadAllBytes((Join-Path $out 'art/a1.psd')))
    foreach ($command in Get-ShownCommand $result '*a`[1`]*') { Invoke-Shown $command }
    Assert ((Get-Sha256 ([IO.File]::ReadAllBytes((Join-Path $out 'art/a1.psd')))) -ceq $neighbor) '隣の a1.psd が変わった'
    foreach ($command in Get-ShownCommand $result '*a1.psd*') { Invoke-Shown $command }
    $result = Invoke-Update $case; Assert-Success $result; Assert-WorkState $before (Get-WorkState $out git) (Get-Hash $case @('art/a1.psd', 'art/a[1].psd'))
}

Invoke-Case 'AC1 git submodule を指す任意のパスを、無い物と分けて表示する' -Judged {
    $case = New-UpdateCase git $basic $old; $null = Git $case.Seed @('update-index', '--add', '--cacheinfo', "160000,$('1' * 40),ext/Lib"); $null = Git $case.Seed @('commit', '-q', '-m', 'link'); $null = Git $case.Seed @('push', '-q', 'origin', 'main')
    # 定義だけを足す。git add -A は、ディスクに無い submodule を index から外す。
    Write-Definition $case.Seed (Get-OptionalConfig (Get-CaseSource $case) (@('def/') + $old + 'shared/other.ase') @('ext/Lib/', 'ext/none/')); $null = Git $case.Seed @('commit', '-q', '-m', 'define', '--', 'def/art.json'); $null = Git $case.Seed @('push', '-q', 'origin', 'main'); Sync-Work $case
    Assert ((Git $case.Out @('ls-tree', 'HEAD', 'ext/Lib')).StartsWith('160000 commit ')) '準備: 受け取った版に submodule が無い'; $before = Get-WorkState $case.Out git
    Enter-Check '足す回と、足す物が無い回'
    foreach ($added in @('shared/other.ase'), @()) { $result = Assert-Updated $case $before $added; Assert-AbsentNotice $result @('ext/Lib/') $SubmoduleHead; Assert-AbsentNotice $result @('ext/none/'); $before = Get-WorkState $case.Out git }
}

# LFS を入れていない人の push。属性は LFS の対象なのに、実体のまま commit される。
# この後に Publish-Origin を使うと、add が pointer に直してしまう。
function Publish-RawLfs {
    param($Case, [string[]]$Paths)
    foreach ($path in $Paths) { Set-Origin $Case $path "$path raw" }
    $null = Git $Case.Seed (@('-c', 'filter.lfs.process=', '-c', 'filter.lfs.clean=', '-c', 'filter.lfs.required=false', 'add', '--') + $Paths)
    $null = Git $Case.Seed @('commit', '-q', '-m', 'raw'); $null = Git $Case.Seed @('push', '-q', 'origin', 'main')
    foreach ($path in $Paths) { Assert ((Git $Case.Seed @('cat-file', '-s', "HEAD:$path")).Trim() -ceq '700') "準備: $path が実体のまま commit されていない" }
}

Invoke-Case 'AC5 git LFS の対象なのに実体のまま commit された物が、1 回で入る' -Judged {
    $case = New-UpdateCase git $basic $old; $raw = @(1..5 | ForEach-Object { "art/raw$_.psd" })
    Publish-Origin $case $null ($old + 'art/'); Publish-RawLfs $case $raw; Sync-Work $case
    $roots = @{}; foreach ($name in 'plain', 'same', 'other', 'broken') { $roots[$name] = Join-Path $case.Folder $name; Copy-Item -LiteralPath $case.Out -Destination $roots[$name] -Recurse -Force }
    # git status は、この物を中身が同じでも変更と出す。いつ出るかは時刻で揺れるので、比べる前に外す。
    $state = { param($Root) $value = Get-WorkState $Root git; $value.Status = @($value.Status | Where-Object { $_ -notlike ' M art/*' }); $value }
    $check = { param($Root, $Before, $Added)
        $result = Invoke-Update $case @() $Root; Assert-Success $result
        Assert-WorkState $Before (& $state $Root) (Get-Hash $case $Added); Assert-Set $Added (Get-Section $result '足したファイル: \d+ 件') '足したファイルの表示'
    }
    Enter-Check '1 回で入る'; & $check $roots.plain (& $state $roots.plain) $raw
    Enter-Setup '同じ中身を先に置く'; Write-Content $roots.same $raw[0] $case.Material[$raw[0]]; $before = & $state $roots.same
    Assert ((Git $roots.same @('--no-optional-locks', 'status', '--porcelain')).Contains(" M $($raw[0])")) '準備: 同じ中身の物が、変更と出ない'
    Enter-Check '同じ中身の物で止まらない'; & $check $roots.same $before $raw[1..4]
    # 中身が本当に違う物は、これまでどおり見つける。
    Enter-Setup '違う中身を先に置く'; Write-Content $roots.other $raw[0] (New-Content 'mine' 700); $null = Assert-Refused $case "$($raw[0]) : 中身の違う" @() $roots.other
    # 置かれた直後に 1 個だけを、同じ長さの別の中身に替える。Git の時刻の比べ方は秒の単位なので、時刻もずらして必ず中身を読ませる。
    Enter-Setup '壊れて入る'; $module = Get-Module GitCheckout; $file = Join-Path $roots.broken $raw[2]
    $selection = @(Resolve-SourceSelection (Read-SourceAssetConfig (Join-Path $roots.broken 'def/art.json')) r p)
    $update = & $module { Get-GitUpdate $args[0] $args[1] $args[2] } $roots.broken (Join-Path $roots.broken '.git') $selection
    & $module {
        $script:Damage = $args[0]; $script:RealGit = ${function:Invoke-Git}
        function script:Invoke-Git { & $script:RealGit @args; if (($args[1] -join ' ').StartsWith('sparse-checkout set') -and [IO.File]::Exists($script:Damage[0])) { [IO.File]::WriteAllBytes($script:Damage[0], $script:Damage[1]); [IO.File]::SetLastWriteTimeUtc($script:Damage[0], [DateTime]::UtcNow.AddHours(-1)) } }
    } @($file, (New-Content 'broken' 700))
    try { $failure = Get-Message { & $module { Invoke-GitUpdate $args[0] } $update } } finally { & $module { Set-Item function:script:Invoke-Git $script:RealGit } }
    Assert ((Get-Sha256 ([IO.File]::ReadAllBytes($file))) -ceq (Get-Sha256 (New-Content 'broken' 700))) '準備: 中身を替えられていない'
    Enter-Check '壊れて入った物だけを名指しする'; Assert ($failure -match "取得元の中身で入っていません: $([regex]::Escape($raw[2]))$") "壊れた物を見つけない: $failure"
}

Invoke-Case 'AC5 git LFS の実体が取得元に無い間は、案内のとおりに打ってもファイルが残り、届いた後に入る' -Judged {
    $case = New-UpdateCase git ($basic + 'art/a1.psd' + 'art/a[1].psd' + 'art/edit.psd') $old; $out = $case.Out; Publish-Origin $case $null ($old + 'art/'); Sync-Work $case
    # edit.psd は登録した編集で、index の pointer が commit と違う。実体は、手元の cache にも取得元にも無くす。
    $edited = New-Content 'edited' 900; Write-Content $out 'art/edit.psd' $edited; $null = Git $out @('add', '--sparse', 'art/edit.psd'); $null = Git $out @('sparse-checkout', 'reapply'); $before = Get-WorkState $out git
    Assert (-not $before.Paths.ContainsKey('art/edit.psd') -and (Get-Tag $out 'art/edit.psd') -ceq 'S') '準備: Git が編集を外していない'
    $hashes = Get-Hash $case @('art/a1.psd', 'art/a[1].psd'); $hashes['art/edit.psd'] = Get-Sha256 $edited; $missing = 'art/a[1].psd', 'art/edit.psd'
    $body = { param($Path) $oid = $hashes[$Path]; "lfs/objects/$($oid.Substring(0, 2))/$($oid.Substring(2, 2))/$oid" }
    [IO.File]::Move((Join-Path $case.Origin (& $body 'art/a[1].psd')), (Join-Path $case.Folder 'body-a')); [IO.File]::Move((Join-Path $out ".git/$(& $body 'art/edit.psd')"), (Join-Path $case.Folder 'body-edit'))
    $result = Invoke-Update $case -Environment @{ GIT_LFS_SKIP_SMUDGE = '1' }; $held = Get-WorkState $out git
    foreach ($path in $hashes.Keys) { Assert ($held.Paths[$path] -and $held.Paths[$path] -cne $hashes[$path]) "準備: 実体の代わりの文が無い $path" }
    $commands = @{}; foreach ($path in $hashes.Keys) { $commands[$path] = @(Get-ShownCommand $result "*$([WildcardPattern]::Escape($path.Split('/')[1]))*") }
    $type = { param($Path) foreach ($command in $commands[$Path]) { $last = Invoke-Process ([Environment]::ProcessPath) @('-NoProfile', '-Command', "$command; exit `$LASTEXITCODE") -AllowFailure }; $last }

    Enter-Check '実体が無い'; Assert ($result.Err -match '自分のファイルを置いた後は、上書きするので実行しない') "上書きの注意が無い: $($result.Err)"
    foreach ($path in $hashes.Keys) { Assert ($commands[$path].Count -gt 0) "案内が無い $path : $($result.Err)" }
    foreach ($path in $missing) { $last = & $type $path; Assert ($last.ExitCode -ne 0) "実体が無いのに、案内のコマンドが成功した: $path" }
    Assert-WorkState $held (Get-WorkState $out git) @{} '実体が無いまま打った後'
    $again = Invoke-Update $case; foreach ($path in $missing) { Assert ($again.ExitCode -ne 0 -and $again.Err -match "LFS の実体が入っていません: .*$([regex]::Escape($path))") "次の update が欠けを見失った $path : $($again.ExitCode) $($again.Err)" }

    # 普通の git status は index の時刻を更新する。その後でも、同じ行が効く。
    Enter-Setup '実体を届ける'; $null = Git $out @('status')
    foreach ($path in $missing) { $file = Join-Path $case.Origin (& $body $path); [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file)); [IO.File]::Move((Join-Path $case.Folder ($path -ceq 'art/edit.psd' ? 'body-edit' : 'body-a')), $file) }
    $fill = { param($Path) $last = & $type $Path; Assert ($last.ExitCode -eq 0) "案内のコマンドが失敗した: $Path $($last.Err)"; Assert ((Get-WorkState $out git).Paths[$Path] -ceq $hashes[$Path]) "実体が入らない: $Path" }
    Enter-Check '届いた後'; & $fill 'art/a[1].psd'
    # 最後の書き込みだけが失敗すると、ファイルは消える。同じ行をもう一度打てば入る。
    Enter-Setup '書き込みの失敗'; $art = Join-Path $out 'art'; $null = Invoke-Process 'icacls' @($art, '/deny', "$([Security.Principal.WindowsIdentity]::GetCurrent().User.Value.Insert(0, '*')):(WD)")
    try { $last = & $type 'art/edit.psd' } finally { $null = Invoke-Process 'icacls' @($art, '/reset') }
    Assert ($last.ExitCode -ne 0 -and -not [IO.File]::Exists((Join-Path $art 'edit.psd'))) "準備: 書き込みが失敗していない: $($last.ExitCode) $($last.Err)"
    Enter-Check '書き込みの失敗の後'; & $fill 'art/edit.psd'
    Assert ((Get-WorkState $out git).Paths['art/a1.psd'] -ceq $held.Paths['art/a1.psd']) '隣の a1.psd が変わった'
    & $fill 'art/a1.psd'
    Assert-Success (Invoke-Update $case); Assert-WorkState $before (Get-WorkState $out git) $hashes '直した後'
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
        Write-Record 'kill' ([ordered]@{ notified = -not $seen.TimedOut; placed = $placed.Count; planned = $many.Count; stoppedMidway = $placed.Count -gt 0 -and $placed.Count -lt $many.Count; damaged = $damaged; damageOccurred = $damaged.Count -gt 0; marks = @($after.Status | Where-Object { $_ -cmatch '^(! [ L]|..L)' -or $_ -clike '*many/*.bin' }) })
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

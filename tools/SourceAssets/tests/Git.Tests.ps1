#requires -Version 7.4
param([string]$Case = '*', [string]$Record, [int]$Shard = -1)
# 件数が多いので、独立した 6 つの process に分けて流す。取得元も一時領域も process ごとに作る。
$shards = 6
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
    "実行 $total 件、失敗 $failed 件"
    # 分け方を誤ると、同じケースを繰り返して残りを流さないまま緑になる。
    $names = @($runs.Lines | Where-Object { $_ -match '^(PASS|FAIL) (.+) \(' } | ForEach-Object { $Matches[2] })
    if (@($names | Sort-Object -Unique).Count -ne $total) { '同じケースを 2 回以上流しました。'; $failed++ }
    # 途中で落ちた process は件数の行を出さない。
    exit $(if ($total -and -not $failed -and $counts.Count -eq $shards -and -not @($runs | Where-Object ExitCode).Count) { 0 } else { 1 })
}
$script:CaseFilter = $Case
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$script:ShardCount = $shards; $script:ShardIndex = $Shard
Start-Record $Record "Git-$Shard"
Import-Module (Join-Path $ToolRoot 'GitCheckout.psm1') -Force

# 利用者の設定を、このテスト用の file に差し替える。system の設定はこの PC の物のまま使う。
$env:GIT_CONFIG_GLOBAL = Join-Path $TestRoot 'global.gitconfig'
foreach ($name in 'GIT_DIR', 'GIT_WORK_TREE', 'GIT_INDEX_FILE', 'GIT_LFS_SKIP_SMUDGE', 'GIT_TRACE2_EVENT') { Remove-Item -LiteralPath "Env:$name" -ErrorAction Ignore }

function Git { param([string]$Folder, [string[]]$Arguments, [hashtable]$Environment = @{}) (Invoke-Process 'git' $Arguments $Folder $Environment).Out }
function Get-NulList { param([string]$Text) @($Text.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)) }

[IO.File]::WriteAllText($env:GIT_CONFIG_GLOBAL, "[user]`n`tname = tester`n`temail = tester@example.invalid`n")
$null = Git $TestRoot @('lfs', 'install', '--skip-repo')

$material = Get-Material
$baseOrigin = Join-Path $TestRoot 'base.git'
$null = Git $TestRoot @('init', '-q', '--bare', '-b', 'main', $baseOrigin)
$null = Git $baseOrigin @('config', 'uploadpack.allowFilter', 'true')
$seed = Join-Path $TestRoot 'base-seed'
$null = Git $TestRoot @('init', '-q', '-b', 'main', $seed)
foreach ($path in $material.Keys) { Write-Content $seed $path $material[$path] }
[IO.File]::WriteAllText((Join-Path $seed '.gitattributes'), "*.psd filter=lfs diff=lfs merge=lfs -text`n")
$null = Git $seed @('add', '-A'); $null = Git $seed @('commit', '-q', '-m', 'one')
$null = Git $seed @('push', '-q', (Get-FileUrl $baseOrigin), 'main')

# 取得元を書き換えるテスト同士が影響しないよう、1 件ごとに写す。
function New-GitCase {
    param([scriptblock]$Prepare)
    $folder = Join-Path $TestRoot ('c' + [Guid]::NewGuid().ToString('N').Substring(0, 6))
    $origin = Join-Path $folder 'origin.git'
    [void][IO.Directory]::CreateDirectory($folder)
    Copy-Item -LiteralPath $baseOrigin -Destination $origin -Recurse
    $case = [pscustomobject]@{ Folder = $folder; Origin = $origin; Url = Get-FileUrl $origin; Out = Join-Path $folder 'out'; Seed = Join-Path $folder 'seed'; Material = [ordered]@{} }
    foreach ($path in $material.Keys) { $case.Material[$path] = $material[$path] }
    if ($Prepare) { Push-Change $case $Prepare }
    $case
}

function Get-GitSource { param($Case) @{ vcs = 'git'; url = $Case.Url; branch = 'main' } }

function Push-Change {
    param($Case, [scriptblock]$Change)
    if (-not [IO.Directory]::Exists($Case.Seed)) { $null = Git $Case.Folder @('clone', '-q', $Case.Url, $Case.Seed) @{ GIT_LFS_SKIP_SMUDGE = '1' } }
    & $Change $Case.Seed
    $null = Git $Case.Seed @('commit', '-q', '-m', 'change')
    $null = Git $Case.Seed @('push', '-q', 'origin', 'main')
}

function Set-Material { param($Case, [string]$Folder, [string]$Path, [string]$Seed, [int]$Size = 700) $Case.Material[$Path] = New-Content $Seed $Size; Write-Content $Folder $Path $Case.Material[$Path] }

# 取得元の全部の版から、選択の外にだけ在る blob を求める。
function Get-OriginBlob {
    param($Case, [string[]]$Selected)
    $inside = [Collections.Generic.HashSet[string]]::new(); $outside = [Collections.Generic.HashSet[string]]::new()
    foreach ($commit in (Git $Case.Origin @('rev-list', '--all')).Trim() -split "`n") {
        foreach ($entry in Get-NulList (Git $Case.Origin @('ls-tree', '-rz', $commit))) {
            $header, $path = $entry.Split("`t", 2)
            $match = $path -cmatch '(^|/)\.(gitattributes|gitignore|gitmodules|lfsconfig)$' -or
                @($Selected | Where-Object { $path -ceq $_ -or ($_.EndsWith('/') -and $path.StartsWith($_, [StringComparison]::Ordinal)) -or
                    ($_.EndsWith('/*') -and $path.LastIndexOf('/') -eq $_.Length - 2 -and $path.StartsWith($_.TrimEnd('*'), [StringComparison]::Ordinal)) }).Count
            [void]$(if ($match) { $inside.Add($header.Split(' ')[2]) } else { $outside.Add($header.Split(' ')[2]) })
        }
    }
    $outside.ExceptWith($inside)
    [pscustomobject]@{ Inside = $inside; Outside = $outside }
}

function Get-LocalBlob {
    param([string]$Root)
    @((Git $Root @('--no-lazy-fetch', 'cat-file', '--batch-all-objects', '--batch-check')) -split "`n" | Where-Object { $_ -match ' blob ' } | ForEach-Object { $_.Split(' ')[0] })
}
function Get-LfsObject { param([string]$Root) $path = Join-Path $Root '.git/lfs/objects'; if ([IO.Directory]::Exists($path)) { [IO.Directory]::GetFiles($path, '*', 'AllDirectories') | ForEach-Object { [IO.Path]::GetFileName($_) } } }

function Assert-NoOutsideBody {
    param($Case, [string]$Root, [string[]]$Selected = @('town/models/', 'shared/colors.ase'))
    $origin = Get-OriginBlob $Case $Selected
    Assert ($origin.Outside.Count -gt 0) '選択の外の blob が取得元に無く、対照にならない'
    Assert-Set @() @(Get-LocalBlob $Root | Where-Object { $origin.Outside.Contains($_) }) '選択の外のファイル本体が入った'
    # 取得元を変えたテストでは、変える前の版の OID も探す。
    $outsideLfs = @(foreach ($path in $Case.Material.Keys -like 'forest*.psd') { Get-Sha256 $material[$path]; Get-Sha256 $Case.Material[$path] }) | Sort-Object -Unique
    $localLfs = @(Get-LfsObject $Root)
    Write-Record 'lfs' ([ordered]@{ outside = @($outsideLfs); local = $localLfs })
    Assert-Set @() @($localLfs | Where-Object { $_ -in $outsideLfs }) '選択の外の LFS 実体が入った'
}

$townFiles = $ExpectedSelection['background/town']

function Get-Town {
    param($Case, [string]$Destination = $Case.Out, [hashtable]$Environment = @{})
    $result = Invoke-Checkout (Save-Config $Case.Folder (Get-ExampleConfig (Get-GitSource $Case))) background town $Destination $Environment
    Assert-Success $result
    $result
}

# 選択の内と外の両方を、LFS とそうでないファイルの両方で変える。
function Step-Origin {
    param($Case)
    Push-Change $Case {
        param($wc)
        foreach ($path in 'town/models/house.fbx', 'town/models/house.psd', 'town/models/added.bin', 'root.bin', 'town/readme.bin', 'town/new.bin', 'forest/models/tree.fbx', 'forest/models/tree.psd') {
            Set-Material $Case $wc $path "$path v2" 90000
        }
        $null = Git $wc @('add', '-A')
    }
}

function Assert-Pulled {
    param($Case, [string]$Root)
    $null = Git $Root @('merge-base', '--is-ancestor', (Git $Case.Origin @('rev-parse', 'main')).Trim(), 'HEAD')
    Assert-WorkingFile $Root $Case.Material ($townFiles + 'town/models/added.bin')
    Assert-NoOutsideBody $Case $Root
}

function New-GlobalConfig {
    param($Case, [string]$Text)
    $path = Join-Path $Case.Folder 'user.gitconfig'
    [IO.File]::WriteAllText($path, [IO.File]::ReadAllText($env:GIT_CONFIG_GLOBAL) + $Text)
    @{ GIT_CONFIG_GLOBAL = $path }
}

function Edit-Local {
    param([string]$Root, $Case)
    Set-Material $Case $Root 'town/models/deep/roof.bin' 'local edit'
    $null = Git $Root @('commit', '-q', '-am', 'local')
}

# ツールが起動した Git の副コマンドを、trace から読む。
function Get-TraceName { param([string]$Path) $names = @([regex]::Matches([IO.File]::ReadAllText($Path), '"event":"cmd_name".*?"name":"([^"]+)"') | ForEach-Object { $_.Groups[1].Value }); Write-Record 'trace' ([ordered]@{ names = $names }); $names }

Invoke-Case 'filter 非対応なら clone に進まない' {
    $case = New-GitCase
    $null = Git $case.Origin @('config', 'uploadpack.allowFilter', 'false')
    $trace = Join-Path $case.Folder 'trace.json'
    $config = Save-Config $case.Folder (Get-ExampleConfig (Get-GitSource $case))
    Assert-Failure (Invoke-Checkout $config background town $case.Out @{ GIT_TRACE2_EVENT = $trace }) 'filter' $case.Out
    $names = Get-TraceName $trace
    Assert ('ls-remote' -in $names -and 'clone' -notin $names) 'clone を起動した'
    # 対応に変えれば、同じ記録に clone が残る。上の「無い」が、記録の失敗でない事の確認である。
    $null = Git $case.Origin @('config', 'uploadpack.allowFilter', 'true')
    Assert-Success (Invoke-Checkout $config background town $case.Out @{ GIT_TRACE2_EVENT = $trace })
    Assert ('clone' -in (Get-TraceName $trace)) '記録に clone が残らない'
}

Invoke-Case '例の 3 組' {
    $case = New-GitCase
    $config = Save-Config $case.Folder (Get-ExampleConfig (Get-GitSource $case))
    $head = (Git $case.Origin @('rev-parse', 'main')).Trim()
    foreach ($pair in $ExpectedSelection.Keys) {
        $role, $name = $pair.Split('/'); $out = Join-Path $case.Folder "$role-$name"; $files = $ExpectedSelection[$pair]
        $result = Invoke-Checkout $config $role $name $out
        Assert-Success $result
        Assert ($result.Out.Contains($head) -and $result.Out.Contains($out) -and $result.Out -match "ファイル: $($files.Count) 件") "結果の表示: $($result.Out)"
        Assert-WorkingFile $out $case.Material $files
        $inside = (Get-OriginBlob $case $files).Inside
        Assert-Set @() @(Get-LocalBlob $out | Where-Object { -not $inside.Contains($_) }) "$pair の手元の blob が範囲の外"
        Assert-Set @($files | Where-Object { $_ -like '*.psd' } | ForEach-Object { Get-Sha256 $case.Material[$_] }) (Get-LfsObject $out) "$pair の LFS 実体"
        Assert ((Git $out @('status', '--porcelain')) -ceq '') "$pair が clean でない"
        [IO.File]::AppendAllText((Join-Path $out $files[0]), 'x')
        Assert ((Git $out @('status', '--porcelain')).Trim() -ceq "M $($files[0])") "$pair の編集を検出しない"
    }
    Assert-NoWorkArea $case.Folder
}

Invoke-Case '空白・日本語・角括弧の名前' {
    $names = 'odd [1]/素材 甲/絵 1.bin', 'odd [1]/素材 甲/[x].bin', 'brackets/[x].bin'
    $case = New-GitCase { param($wc) foreach ($path in $names + 'brackets/x.bin' + 'odd 1/素材 甲/y.bin') { Set-Material $case $wc $path $path }; $null = Git $wc @('add', '-A') }
    $result = Invoke-Checkout (Save-Config $case.Folder (Get-PathConfig (Get-GitSource $case) @('odd [1]/素材 甲/', 'brackets/[x].bin'))) r p $case.Out
    Assert-Success $result
    Assert-WorkingFile $case.Out $case.Material $names
}

Invoke-Case '存在しないパスと種類の違い' {
    $case = New-GitCase
    foreach ($bad in @('town/none/', '取得元に無い'), @('town/models', 'フォルダ'), @('shared/colors.ase/', 'ファイル')) {
        $config = Save-Config $case.Folder (Get-PathConfig (Get-GitSource $case) @('town/audio/', $bad[0]))
        Assert-Failure (Invoke-Checkout $config r p $case.Out) $bad[1] $case.Out
    }
    $source = Get-GitSource $case; $source.branch = 'absent'
    Assert-Failure (Invoke-Checkout (Save-Config $case.Folder (Get-PathConfig $source @('town/audio/'))) r p $case.Out) "ブランチ 'absent'" $case.Out
}

Invoke-Case '大小文字だけが違うパスが在れば、展開の前に止まる' {
    $case = New-GitCase { param($wc) $blob = (Git $wc @('rev-parse', 'HEAD:root.bin')).Trim(); $null = Git $wc @('update-index', '--add', '--cacheinfo', "100644,$blob,town/Models/other.bin") }
    $trace = Join-Path $case.Folder 'trace.json'
    $config = Save-Config $case.Folder (Get-ExampleConfig (Get-GitSource $case))
    Assert-Failure (Invoke-Checkout $config background town $case.Out @{ GIT_TRACE2_EVENT = $trace }) 'town/Models/other\.bin' $case.Out
    $names = Get-TraceName $trace
    Assert ('sparse-checkout' -in $names -and 'checkout' -notin $names) "展開へ進んだ: $($names -join ',')"
}

Invoke-Case 'LFS の実体が無ければ失敗する' {
    $case = New-GitCase
    $config = Save-Config $case.Folder (Get-ExampleConfig (Get-GitSource $case))
    Assert-Failure (Invoke-Checkout $config background town $case.Out @{ GIT_LFS_SKIP_SMUDGE = '1' }) 'LFS の実体が入っていません: town/models/house\.psd' $case.Out
    foreach ($file in [IO.Directory]::GetFiles((Join-Path $case.Origin 'lfs/objects'), (Get-Sha256 $case.Material['town/models/house.psd']), 'AllDirectories')) { [IO.File]::SetAttributes($file, 'Normal'); [IO.File]::Delete($file) }
    Assert-Failure (Invoke-Checkout $config background town $case.Out) 'checkout|LFS' $case.Out
}

# 辞書のプロパティと同じ名前。PowerShell は、その名前の物 1 個だけを、一覧の代わりに返し得る。
foreach ($word in 'Keys', 'Values', 'Count') {
    Invoke-Case "根に $word という名前のファイルが在っても、正しく取得し、LFS の実体の欠けを見つける" {
        $case = New-GitCase { param($wc) Set-Material $case $wc $word $word; $null = Git $wc @('add', '-A') }
        foreach ($chosen in @($word, 'town/models/'), @('town/models/')) {
            $config = Save-Config $case.Folder (Get-PathConfig (Get-GitSource $case) $chosen)
            Assert-Failure (Invoke-Checkout $config r p $case.Out @{ GIT_LFS_SKIP_SMUDGE = '1' }) 'LFS の実体が入っていません: town/models/house\.psd' $case.Out
        }
        $config = Save-Config $case.Folder (Get-PathConfig (Get-GitSource $case) @($word, 'town/models/')); Assert-Success (Invoke-Checkout $config r p $case.Out)
        Assert-WorkingFile $case.Out $case.Material (@($word) + @($case.Material.get_Keys() | Where-Object { $_.StartsWith('town/models/') }))
    }
}

# LFS を入れていない人が push した物。中身が同じでも git status は変更と出し、いつ出るかは時刻で揺れるので、何個か置く。
Invoke-Case 'LFS の対象なのに実体のまま commit された物も取得でき、壊れて入れば失敗する' {
    $raw = @(1..5 | ForEach-Object { "town/models/raw$_.psd" }); $text = 'town/models/note.txt'
    $case = New-GitCase
    Push-Change $case {
        param($wc)
        foreach ($path in $raw) { Set-Material $case $wc $path $path }
        # 改行を変換して置く物。ディスクの中身は、commit された中身と違う。
        Write-Content $wc $text ([Text.Encoding]::ASCII.GetBytes("one`ntwo`n")); $case.Material[$text] = [Text.Encoding]::ASCII.GetBytes("one`r`ntwo`r`n")
        [IO.File]::AppendAllText((Join-Path $wc '.gitattributes'), "*.txt filter=lfs diff=lfs merge=lfs text eol=crlf`n")
        $null = Git $wc (@('-c', 'filter.lfs.process=', '-c', 'filter.lfs.clean=', '-c', 'filter.lfs.required=false', 'add', '--', '.gitattributes', $text) + $raw)
    }
    Assert ((Git $case.Seed @('cat-file', '-s', "HEAD:$($raw[0])")).Trim() -ceq '700' -and (Git $case.Seed @('cat-file', '-s', "HEAD:$text")).Trim() -ceq '8') '準備: 実体のまま commit されていない'
    $null = Get-Town $case
    Assert-WorkingFile $case.Out $case.Material (@($ExpectedSelection['background/town']) + $raw + $text)
    # 1 個だけを、同じ長さの別の中身に替える。Git の時刻の比べ方は秒の単位なので、時刻もずらして必ず中身を読ませる。
    $blobs = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    foreach ($path in $raw + $text) { $blobs.Add($path, (Git $case.Out @('rev-parse', "HEAD:$path")).Trim()) }
    $judge = { Get-Message { Assert-GitCheckout ([pscustomobject]@{ Blobs = $blobs }) $case.Out $case.Folder } }
    [IO.File]::Delete((Join-Path $case.Out '.git/source-assets.json'))
    foreach ($path in $raw + $text) { [IO.File]::SetLastWriteTimeUtc((Join-Path $case.Out $path), [DateTime]::UtcNow.AddHours(-1)) }
    $message = & $judge; Assert ($null -eq $message) "中身が同じなのに失敗した: $message"
    foreach ($path in $raw[2], $text) {
        $file = Join-Path $case.Out $path; $good = [IO.File]::ReadAllBytes($file)
        [IO.File]::WriteAllBytes($file, (New-Content 'broken' $good.Length)); [IO.File]::SetLastWriteTimeUtc($file, [DateTime]::UtcNow.AddHours(-2))
        $message = & $judge; Assert ($message -ceq "取得の直後の作業コピーに変更が在ります:  M $path") "壊れた物だけを名指ししない: $message"
        [IO.File]::WriteAllBytes($file, $good); [IO.File]::SetLastWriteTimeUtc($file, [DateTime]::UtcNow.AddHours(-1))
    }
}

Invoke-Case '編集を commit して push できる' {
    $case = New-GitCase; $null = Get-Town $case
    foreach ($path in 'town/models/house.fbx', 'town/models/house.psd') { Set-Material $case $case.Out $path "$path edited" }
    $null = Git $case.Out @('commit', '-q', '-am', 'edit'); $null = Git $case.Out @('push', '-q')
    Assert ((Git $case.Origin @('rev-parse', 'main')) -ceq (Git $case.Out @('rev-parse', 'HEAD'))) '取得元の版が進まない'
    $check = Join-Path $case.Folder 'check'; $null = Git $case.Folder @('clone', '-q', $case.Url, $check)
    [IO.File]::Delete((Join-Path $check '.gitattributes'))
    Assert-WorkingFile $check $case.Material @($material.Keys)
}

Invoke-Case '取得元が進んだ後の git pull（fast-forward）' {
    # README と同じ、素の git pull で確かめる。-q は差分の表示を止めるので、ツールの設定が無くても選択の外が入らない。
    $case = New-GitCase; $null = Get-Town $case; Step-Origin $case
    $null = Git $case.Out @('pull')
    Assert ((Git $case.Out @('rev-parse', 'HEAD')) -ceq (Git $case.Origin @('rev-parse', 'main'))) 'fast-forward になっていない'
    Assert-Pulled $case $case.Out
}

Invoke-Case '手元の commit の後の git pull --no-rebase' {
    $case = New-GitCase; $null = Get-Town $case; Step-Origin $case; Edit-Local $case.Out $case
    $null = Git $case.Out @('pull', '--no-rebase', '--no-edit')
    Assert ((Git $case.Out @('rev-list', '--merges', '--count', 'HEAD')).Trim() -ceq '1') 'merge になっていない'
    Assert-Pulled $case $case.Out
}

Invoke-Case '選択したファイルが同名のフォルダに変わっても配下が入らない' {
    $case = New-GitCase; $null = Get-Town $case
    Push-Change $case { param($wc) [IO.File]::Delete((Join-Path $wc 'shared/colors.ase')); foreach ($name in 'a', 'b') { Set-Material $case $wc "shared/colors.ase/$name.bin" "inner $name" }; $null = Git $wc @('add', '-A') }
    $null = Git $case.Out @('pull')
    Assert-WorkingFile $case.Out $case.Material @($townFiles | Where-Object { $_ -ne 'shared/colors.ase' })
    Assert-NoOutsideBody $case $case.Out
}

Invoke-Case '利用者の mergeOptions=--stat' {
    $case = New-GitCase; $user = New-GlobalConfig $case "[branch `"main`"]`n`tmergeOptions = --stat`n"
    $null = Get-Town $case $case.Out $user
    $control = Join-Path $case.Folder 'control'; $null = Get-Town $case $control $user
    Step-Origin $case
    $null = Git $case.Out @('pull') $user
    Assert-Pulled $case $case.Out
    # 対照: ツールが書いた設定を外すと、選択の外の本体が入る。この検査が違いを見分ける事の確認である。
    $null = Git $control @('config', '--local', '--unset', 'branch.main.mergeOptions') $user
    $null = Git $control @('pull') $user
    $outside = (Get-OriginBlob $case @('town/models/', 'shared/colors.ase')).Outside
    Assert (@(Get-LocalBlob $control | Where-Object { $outside.Contains($_) }).Count -gt 0) '対照で選択の外が入らない'
}

Invoke-Case '利用者の pull.rebase と rebase.stat' {
    $case = New-GitCase; $user = New-GlobalConfig $case "[pull]`n`trebase = true`n[rebase]`n`tstat = true`n"
    $null = Get-Town $case $case.Out $user; Step-Origin $case; Edit-Local $case.Out $case
    $null = Git $case.Out @('pull') $user
    Assert ((Git $case.Out @('rev-list', '--merges', '--count', 'HEAD')).Trim() -ceq '0') 'rebase になっていない'
    Assert-Pulled $case $case.Out
}

Invoke-Case '公開先でだけ効く設定と、取得の後に足した設定' {
    foreach ($kind in 'includeIf', 'later') {
        $case = New-GitCase
        $option = Join-Path $case.Folder 'option.gitconfig'
        [IO.File]::WriteAllText($option, "[branch `"main`"]`n`tmergeOptions = --no-ff --stat`n")
        $text = $kind -eq 'later' ? "[include]`n`tpath = $($option.Replace('\', '/'))`n" : "[includeIf `"gitdir/i:$($case.Out.Replace('\', '/'))/`"]`n`tpath = $($option.Replace('\', '/'))`n"
        $user = New-GlobalConfig $case $text
        $null = Get-Town $case $case.Out $(if ($kind -eq 'later') { @{} } else { $user })
        Assert ((Git $case.Out @('config', '--global', '--includes', '--get', 'branch.main.mergeOptions') $user).Trim() -ceq '--no-ff --stat') "$kind の設定が公開先で効いていない"
        Step-Origin $case
        $null = Git $case.Out @('pull', '--no-edit') $user
        Assert-Pulled $case $case.Out
    }
}

Invoke-Case '取得の時に効いていた --no-ff は残る' {
    $case = New-GitCase; $user = New-GlobalConfig $case "[branch `"main`"]`n`tmergeOptions = --no-ff`n"
    $null = Get-Town $case $case.Out $user; Step-Origin $case
    $null = Git $case.Out @('pull', '--no-edit') $user
    Assert ((Git $case.Out @('rev-list', '--merges', '--count', 'HEAD')).Trim() -ceq '1') '--no-ff が消えた'
    Assert-Pulled $case $case.Out
}

function New-OuterGit {
    param($Case)
    $outer = Join-Path $Case.Folder 'outer'
    $null = Git $Case.Folder @('init', '-q', '-b', 'main', $outer)
    foreach ($path in 'Assets/keep.bin', 'Assets/Art/models/a.bin', 'Assets/Ärt2/b.bin') { Write-Content $outer $path (New-Content $path) }
    [IO.File]::WriteAllText((Join-Path $outer '.gitignore'), "/Assets/ignored/`n")
    $null = Git $outer @('add', '-A'); $null = Git $outer @('commit', '-q', '-m', 'outer')
    $outer
}
function Get-OuterState {
    param([string]$Outer)
    Get-NulList (Git $Outer @('status', '--porcelain', '-z')) | ForEach-Object { "status: $_" }
    Get-OuterGitContent $Outer
    (Get-WorkingFile (Join-Path $Outer 'Assets')).GetEnumerator() | ForEach-Object { "実ファイル: Assets/$($_.Name) = $($_.Value)" }
}

Invoke-Case '外側の Git 作業コピーの中へ置く' {
    $case = New-GitCase; $outer = New-OuterGit $case; $before = Get-OuterGitContent $outer
    $null = Get-Town $case (Join-Path $outer 'Assets/new')
    Assert-Set @('?? Assets/new/') (Get-NulList (Git $outer @('status', '--porcelain', '-z'))) '外側の status'
    Assert-Set $before (Get-OuterGitContent $outer) '外側の設定と追跡ファイル'
    $null = Get-Town $case (Join-Path $outer 'Assets/ignored')
    Assert-Set @('?? Assets/new/') (Get-NulList (Git $outer @('status', '--porcelain', '-z'))) '外側が無視している保存先'
    Assert-Set $before (Get-OuterGitContent $outer) '無視している保存先へ置いた後の、外側の設定と追跡ファイル'
    Assert-WorkingFile (Join-Path $outer 'Assets/ignored') $case.Material $townFiles
}

Invoke-Case '外側の Git が管理している名前を拒む' {
    $case = New-GitCase; $config = Save-Config $case.Folder (Get-ExampleConfig (Get-GitSource $case))
    $outer = New-OuterGit $case
    # 削除して未 commit。
    [IO.Directory]::Delete((Join-Path $outer 'Assets/Art'), $true)
    $before = Get-OuterState $outer
    Assert-Failure (Invoke-Checkout $config background town (Join-Path $outer 'Assets/Art')) '管理しています' (Join-Path $outer 'Assets/Art')
    Assert-Set $before (Get-OuterState $outer) '削除の作業中の外側が変わった'
    # sparse でディスクに無い。
    $null = Git $outer @('checkout', '-q', '--', '.')
    $null = Git $outer @('sparse-checkout', 'set', '--no-cone', '/*', '!/Assets/Art/', '!/Assets/Ärt2/')
    $before = Get-OuterState $outer
    foreach ($name in 'Art', 'art', 'ärt2') {
        $destination = Join-Path $outer "Assets/$name"
        Assert (-not [IO.Path]::Exists($destination)) "$name がディスクに在り、対照にならない"
        Assert-Failure (Invoke-Checkout $config background town $destination) '管理しています' $destination
        Assert-Set $before (Get-OuterState $outer) "$name で外側が変わった"
    }
}

Invoke-Case '入れ子の Git の、外側だけが管理している名前を拒む' {
    $case = New-GitCase; $config = Save-Config $case.Folder (Get-ExampleConfig (Get-GitSource $case))
    $outer = New-OuterGit $case; $inner = Join-Path $outer 'Assets'
    # Assets も独立した作業コピーで、Art は追跡していない。外側では Art を削除して未 commit。
    $null = Git $case.Folder @('init', '-q', $inner)
    [IO.Directory]::Delete((Join-Path $inner 'Art'), $true)
    Assert ((Git $inner @('ls-files')) -ceq '') '内側が追跡していて、対照にならない'
    $before = Get-OuterState $outer; $trace = Join-Path $case.Folder 'trace.json'
    foreach ($name in 'Art', 'art') {
        Assert-Failure (Invoke-Checkout $config background town (Join-Path $inner $name) @{ GIT_TRACE2_EVENT = $trace }) '管理しています: Assets/Art/' (Join-Path $inner $name)
        Assert-Set $before (Get-OuterState $outer) "$name で外側が変わった"
    }
    $names = Get-TraceName $trace
    Assert ('ls-files' -in $names -and 'ls-remote' -notin $names) '取得元へ接続した'
    # どちらも管理していない名前は通す。
    $null = Get-Town $case (Join-Path $inner 'new')
    Assert-Set @(' D Assets/Art/models/a.bin', '?? Assets/new/') (Get-NulList (Git $outer @('status', '--porcelain', '-z'))) '外側の status'
}

Invoke-Case 'submodule の中は、無視されている名前だけを通す' {
    $case = New-GitCase; $config = Save-Config $case.Folder (Get-ExampleConfig (Get-GitSource $case))
    $library = New-OuterGit $case
    $super = Join-Path $case.Folder 'super'; $null = Git $case.Folder @('init', '-q', $super)
    $null = Git $super @('-c', 'protocol.file.allow=always', 'submodule', '--quiet', 'add', (Get-FileUrl $library), 'Lib'); $null = Git $super @('commit', '-q', '-m', 'super')
    $inner = Join-Path $super 'Lib/Assets'; $trace = Join-Path $case.Folder 'trace.json'
    $link = Git $super @('ls-files', '-s', 'Lib')
    Assert ($link.StartsWith('160000 ')) 'submodule になっていない'
    Assert-Failure (Invoke-Checkout $config background town (Join-Path $inner 'new') @{ GIT_TRACE2_EVENT = $trace }) '管理しています: Lib（submodule' (Join-Path $inner 'new')
    $names = Get-TraceName $trace
    Assert ('ls-files' -in $names -and 'ls-remote' -notin $names) '取得元へ接続した'
    Assert-Set @() (Get-NulList (Git $super @('status', '--porcelain', '-z'))) '拒んだ後の親の status'
    # submodule の .gitignore が無視している名前は通す。
    $null = Get-Town $case (Join-Path $inner 'ignored')
    Assert-Set @() (Get-NulList (Git $super @('status', '--porcelain', '-z'))) '無視された名前へ置いた後の親の status'
    Assert ((Git $super @('ls-files', '-s', 'Lib')) -ceq $link) 'gitlink が変わった'
    # 対照: 無視されていない名前に未追跡のファイルが増えると、親の status が変わる。拒む理由の確認である。
    Write-Content $inner 'new/a.bin' (New-Content 'a')
    Assert-Set @(' M Lib') (Get-NulList (Git $super @('status', '--porcelain', '-z'))) '対照の親の status'
}

Invoke-Case 'clone の後の失敗でも外側は変わらない' {
    $case = New-GitCase; $outer = New-OuterGit $case; $before = Get-OuterState $outer
    $config = Save-Config $case.Folder (Get-PathConfig (Get-GitSource $case) @('town/none/'))
    Assert-Failure (Invoke-Checkout $config r p (Join-Path $outer 'Assets/new')) '取得元に無い' (Join-Path $outer 'Assets/new')
    Assert-Set $before (Get-OuterState $outer) '外側が変わった'
}

Invoke-Case 'Git の起動関数は外側を見つけない' {
    $case = New-GitCase; $outer = New-OuterGit $case
    $plain = Join-Path $outer 'Assets/plain'; [void][IO.Directory]::CreateDirectory($plain)
    $before = Get-OuterState $outer
    $message = try { $null = Invoke-Git $plain @('sparse-checkout', 'set', '--no-cone', '--stdin') -SearchLimit (Split-Path $plain) -InputBytes ([Text.Encoding]::UTF8.GetBytes("/none/`n")); $null } catch { $_.Exception.Message }
    Assert ($message -match 'not a git repository') "外側を見つけた: $message"
    Assert-Set $before (Get-OuterState $outer) '外側が変わった'
    # 上限の無い読み取りは外側を見つける。上の失敗が、上限の効果である事の確認である。
    Assert ((Invoke-Git $plain @('rev-parse', '--show-prefix') -ReadOuter).Text.Trim() -ceq 'Assets/plain/') '対照で外側が見つからない'
}

function New-PlaceCase { New-GitCase { param($wc) $place = Get-PlaceMaterial; foreach ($path in $place.Keys) { $case.Material[$path] = $place[$path]; Write-Content $wc $path $place[$path] }; $null = Git $wc @('add', '-A') } }

Invoke-Case '場所の雛形で取得し、更新で直下と任意だけが入る' {
    $case = New-PlaceCase; $config = Save-Config $case.Folder (Get-PlaceConfig (Get-GitSource $case))
    # 任意が在る場所と、任意を選ばない職種。
    foreach ($run in @('lamp', ($PlaceShared + $PlaceCell['1_2'] + $PlaceLight)), @('builder', ($PlaceShared + $PlaceCell['1_2']))) {
        $out = Join-Path $case.Folder $run[0]; $result = Invoke-Checkout $config $run[0] 'north/1_2' $out; Assert-Success $result
        Assert-WorkingFile $out $case.Material $run[1]; Assert-NoOutsideBody $case $out $run[1]
        Assert-Set @($run[1] | Where-Object { $_ -like '*.psd' } | ForEach-Object { Get-Sha256 $case.Material[$_] }) (Get-LfsObject $out) "$($run[0]) の LFS 実体"
        Assert-AbsentNotice $result @()
    }
    # 任意が無い場所。
    $cell = 'areas/north/cells/north_1_3'
    $result = Invoke-Checkout $config lamp 'north/1_3' $case.Out; Assert-Success $result
    Assert-AbsentNotice $result @("$cell/north_light_1_3/")
    Assert-WorkingFile $case.Out $case.Material ($PlaceShared + $PlaceCell['1_3'])
    Assert ((Git $case.Out @('status', '--porcelain')) -ceq '') '取得の直後が clean でない'

    $inside = 'areas/new.bin', 'areas/north/new.bin', "$cell/new.bin", "$cell/north_base_1_3/new/n.bin", "$cell/north_light_1_3/l.psd"
    Push-Change $case {
        param($wc)
        foreach ($path in $inside + 'areas/kit/a.bin' + 'areas/extra/e.bin' + 'areas/north/extra/e.bin' + "$cell/extra/e.psd" + 'areas/north/cells/new.bin' + 'areas/spare/s.bin') { Set-Material $case $wc $path "$path v2" }
        $null = Git $wc @('add', '-A')
    }
    $null = Git $case.Out @('pull')
    Assert-WorkingFile $case.Out $case.Material ($PlaceShared + $PlaceCell['1_3'] + $inside)
    Assert-NoOutsideBody $case $case.Out @('areas/*', 'areas/kit/', 'areas/north/*', "$cell.bin", "$cell/*", "$cell/north_base_1_3/", "$cell/north_light_1_3/")
    Assert-Set @(Get-Sha256 $case.Material["$cell/north_light_1_3/l.psd"]) (Get-LfsObject $case.Out) '更新の後の LFS 実体'
}

Invoke-Case '一緒に取る場所は、どちらを選んでも同じ集合になる' {
    $case = New-PlaceCase; $config = Save-Config $case.Folder (Get-PlaceConfig (Get-GitSource $case))
    foreach ($place in 'north/1_2', 'north/1_3') {
        $out = Join-Path $case.Folder $place.Replace('/', '-'); $result = Invoke-Checkout $config painter $place $out; Assert-Success $result
        Assert-WorkingFile $out $case.Material ($PlaceShared + $PlaceCell['1_2'] + $PlaceCell['1_3'] + $PlaceLight)
        Assert-AbsentNotice $result @('areas/north/cells/north_1_3/north_light_1_3/')
    }
}

Invoke-Case '無い必須・綴りの誤り・種類の違う任意を名指しする' {
    $case = New-PlaceCase
    Assert-PlaceFailure (Get-GitSource $case) $case.Folder $case.Out
    # 任意のパスの大小文字の誤りは、「無い」と答えずに止まる。
    Assert-Failure (Invoke-Checkout (Save-Config $case.Folder (Get-OptionalConfig (Get-GitSource $case) @('areas/*') @('areas/Kit/'))) r p $case.Out) '選択の規則.*areas/kit/' $case.Out
}

Invoke-Case 'submodule を指すパスは、無い物と分けて表示する' {
    $case = New-GitCase { param($wc) $null = Git $wc @('update-index', '--add', '--cacheinfo', "160000,$('1' * 40),ext/Lib") }
    Assert ((Git $case.Origin @('ls-tree', 'main', 'ext/Lib')).StartsWith('160000 commit ')) '準備: 取得元に submodule が無い'
    $source = Get-GitSource $case; $named = 'ext/Lib', 'ext/Lib/', 'ext/Lib/*'
    $result = Invoke-Checkout (Save-Config $case.Folder (Get-OptionalConfig $source @('town/audio/') ($named + 'ext/none/' + 'ext/Lib2/'))) r p $case.Out; Assert-Success $result
    Assert-AbsentNotice $result $named $SubmoduleHead; Assert-AbsentNotice $result @('ext/none/', 'ext/Lib2/')
    Assert-WorkingFile $case.Out $case.Material @('town/audio/bell.wav')
    # 必須のパスと、取得できる物が 1 つも無い選択は、今までどおり失敗する。理由だけが分かれる。
    $other = Join-Path $case.Folder 'other'
    Assert-Failure (Invoke-Checkout (Save-Config $case.Folder (Get-OptionalConfig $source @('town/audio/', 'ext/Lib/'))) r p $other) 'ext/Lib/（取得元に在るが、submodule なので取得しない）' $other
    Assert-Failure (Invoke-Checkout (Save-Config $case.Folder (Get-OptionalConfig $source @() @('ext/Lib/', 'ext/none/'))) r p $other) '任意の物も含めて.*ext/none/、ext/Lib/（submodule なので取得しない）' $other
}

Invoke-Case '規則を選択へ読み戻す' {
    $module = Get-Module GitCheckout; $write = { param($Items) & $module { Get-RuleText $args[0] } $Items }
    $names = 'a', 'b c/素材', 'x[1]/y', 'q?/s*r', 'back\slash', '!not', '#hash', 'end ', 'a*/b'
    $items = @(foreach ($kind in 'Direct', 'File', 'Folder') { foreach ($name in $names) { [pscustomobject]@{ Kind = $kind; Name = "$kind/$name" } } })
    $text = & $write $items; $read = @(ConvertFrom-SparseRule $text)
    Assert-Set @($items | ForEach-Object { "$($_.Kind) $($_.Name)" }) @($read | ForEach-Object { "$($_.Kind) $($_.Name)" }) '読み戻した選択'
    Assert ((& $write $read) -ceq $text) '書き直した文が違う'
    foreach ($bad in '', "`n", "/a/`n/*`n", "/a`n", "/a`n!/b/`n", "a/`n", "/a/", "/a/`r`n", "/a/`n`n", "# note`n/a/`n", "/a/`n/b/*`n!/b/*/`n") { Assert ((Get-Message { ConvertFrom-SparseRule $bad }) -match 'このツールの書いた形ではありません') "通した: $(ConvertTo-Json $bad)" }
}

Complete-Test

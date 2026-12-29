#requires -Version 7.4
param([string]$Case = '*', [string]$Record)
$script:CaseFilter = $Case
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
Start-Record $Record 'Selection'
Import-Module (Join-Path $ToolRoot 'Selection.psm1') -Force

$source = @{ vcs = 'git'; url = 'https://example.org/art.git'; branch = 'main' }

function Select-Path {
    param($Config, [string]$Role, [string]$ProfileName)
    @(Resolve-SourceSelection (Read-SourceAssetConfig (Save-Config $TestRoot $Config)) $Role $ProfileName)
}

function Assert-Rejected {
    param($Config, [string]$Reason, [string]$Label)
    $path = if ($Config -is [string]) { $file = Join-Path $TestRoot 'raw.json'; [IO.File]::WriteAllText($file, $Config); $file } else { Save-Config $TestRoot $Config }
    $message = try { $null = Read-SourceAssetConfig $path; $null } catch { $_.Exception.Message }
    Assert ($null -ne $message) "拒否されない: $Label"
    Assert ($message -match $Reason) "$Label の理由が '$Reason' でない: $message"
}

function Assert-PathRejected { param([string]$Path, [string]$Reason) Assert-Rejected (Get-PathConfig $source @($Path)) $Reason "パス '$Path'" }

Invoke-Case '例の 3 組' {
    $expected = @{ 'background/town' = 'town/models/', 'shared/colors.ase'; 'background/forest' = 'forest/models/', 'shared/colors.ase'; 'sound/town' = , 'town/audio/' }
    foreach ($pair in $expected.Keys) {
        $role, $name = $pair.Split('/')
        Assert-Set $expected[$pair] (Select-Path (Get-ExampleConfig $source) $role $name).Path $pair
    }
}

Invoke-Case '在る名前だけを受け付ける' {
    $config = Read-SourceAssetConfig (Save-Config $TestRoot (Get-ExampleConfig $source))
    foreach ($pair in @('sound', 'forest'), @('nobody', 'town'), @('Background', 'town'), @('background', 'Town')) {
        $message = try { $null = Resolve-SourceSelection $config $pair[0] $pair[1]; $null } catch { $_.Exception.Message }
        Assert ($message -match '在りません') "代わりの組を選んだ: $($pair -join '/')"
    }
}

Invoke-Case '別名の職種と配置' {
    $config = [ordered]@{ version = 1; source = $source; roles = @{ '背景' = @{ '第 1 章' = @('絵') } }; groups = @{ '絵' = @{ paths = @('素材/一章/', '素材/一章.meta') } } }
    Assert-Set @('素材/一章/', '素材/一章.meta') (Select-Path $config '背景' '第 1 章').Path '名前を決め打ちしている'
}

Invoke-Case '多段とダイヤ形の依存、重複' {
    $config = Get-PathConfig $source @('a/')
    $config.roles = @{ r = @{ p = @('top', 'top', 'side') } }
    $config.groups = [ordered]@{
        top = @{ paths = @('t.bin'); requires = @('left', 'right') }; side = @{ paths = @('s.bin', 'base/x.bin') }
        left = @{ paths = @('l.bin'); requires = @('base') }; right = @{ paths = @('r.bin'); requires = @('base') }
        base = @{ paths = @('base/') }; unused = @{ paths = @('unused/') }
    }
    $selection = Select-Path $config 'r' 'p'
    Assert-Set @('t.bin', 's.bin', 'l.bin', 'r.bin', 'base/', 'base/x.bin') $selection.Path '推移的な和集合'
    Assert (@($selection | Where-Object Path -CEQ 'base/')[0].Reasons[0] -ceq 'r/p > top > left > base') '選択の理由が無い'
    Assert-Set @('t.bin', 's.bin', 'l.bin', 'r.bin', 'base/') @(Get-MinimalSelection $selection).Path '親フォルダに子が含まれない'
    # 宣言の順序を変えても、結果は同じ順で同じ集合になる。
    $config.roles = @{ r = @{ p = @('side', 'top') } }
    Assert ((@($selection.Path) -join '|') -ceq (@((Select-Path $config 'r' 'p').Path) -join '|')) '宣言順で結果が変わる'
}

Invoke-Case '名前の前半だけが同じパスは含めない' {
    $selection = Select-Path (Get-PathConfig $source @('town/models/', 'town/models.meta', 'town/models-old/')) 'r' 'p'
    Assert (@(Get-MinimalSelection $selection).Count -eq 3) '兄弟を子と扱った'
}

Invoke-Case '一覧からの期待の導出' {
    $files = [Collections.Generic.HashSet[string]]::new([string[]]@('town/models/a', 'town/models/a.meta', 'town/models.meta', 'town/Models2/b', 'solo'), [StringComparer]::Ordinal)
    $folders = [Collections.Generic.HashSet[string]]::new([string[]]@('town', 'town/models', 'town/Models2', 'hollow'), [StringComparer]::Ordinal)
    $resolve = { param($Paths) Get-ExpectedFile (Select-Path (Get-PathConfig $source $Paths) 'r' 'p') $files $folders }
    Assert-Set @('town/models/a', 'town/models/a.meta', 'solo') (& $resolve @('town/models/', 'solo')) '未指定の隣接ファイルが入った'
    Assert-Set @('town/models/a', 'town/models/a.meta', 'town/models.meta') (& $resolve @('town/models/', 'town/models.meta')) '明示した付随ファイルが無い'
    foreach ($bad in @('absent', '取得元に無い'), @('town/MODELS/', '取得元に無い'), @('town', 'フォルダ'), @('solo/', 'ファイル'), @('hollow/', '1 件も無い')) {
        $message = try { $null = & $resolve @('solo', $bad[0]); $null } catch { $_.Exception.Message }
        Assert ($message -match $bad[1]) "$($bad[0]) を見逃した: $message"
    }
}

Invoke-Case '形式の誤りを拒む' {
    $edit = { param([scriptblock]$Change) $config = Get-ExampleConfig $source.Clone(); & $Change $config; $config }
    Assert-Rejected (& $edit { param($c) $c.version = 2 }) 'version' '未知の版'
    Assert-Rejected (& $edit { param($c) $c.extra = 1 }) "未知の項目 'extra'" '未知の項目'
    Assert-Rejected (& $edit { param($c) $c.Remove('roles') }) "'roles' が在りません" '項目の不足'
    Assert-Rejected (& $edit { param($c) $c.roles.sound.town = @() }) '空' '空の組'
    Assert-Rejected (& $edit { param($c) $c.roles.sound = @{} }) '空' '空の職種'
    Assert-Rejected (& $edit { param($c) $c.groups.palette.paths = @() }) '空' '空の paths'
    Assert-Rejected (& $edit { param($c) $c.groups.palette.Remove('paths') }) "'paths' が在りません" 'paths の不足'
    Assert-Rejected (& $edit { param($c) $c.groups.palette.paths = 'x' }) '配列' '配列でない paths'
    Assert-Rejected (& $edit { param($c) $c.roles.sound.town = @('nothing') }) "未定義のグループ 'nothing'" '未知のグループ'
    Assert-Rejected (& $edit { param($c) $c.groups.palette.requires = @('Town-Art') }) '未定義のグループ' '大小文字違いの参照'
    Assert-Rejected (& $edit { param($c) $c.groups.palette.requires = @('town-art') }) '循環' '循環'
    Assert-Rejected (& $edit { param($c) $c.groups.palette.requires = @('palette') }) '循環' '自分への参照'
    Assert-Rejected '{"version":1,"version":1}' '同じキー' '重複キー'
    Assert-Rejected ((ConvertTo-Json (Get-ExampleConfig $source) -Depth 9) -replace '"palette": \{', '"palette": {"paths":["x"],') '同じキー' '入れ子の重複キー'
    Assert-Rejected '{' 'JSON' '壊れた JSON'
}

Invoke-Case '取得元の誤りを拒む' {
    foreach ($bad in 'http://example.org/a', 'ssh://example.org/a', 'C:/art', 'https://user:pw@example.org/a', 'https://example.org/a?token=x', '--upload-pack=x') {
        Assert-Rejected (Get-PathConfig @{ vcs = 'git'; url = $bad; branch = 'main' } @('a')) 'source\.url' $bad
    }
    foreach ($bad in '--all', 'a..b', 'a b', 'x*', 'a/', '/a', 'a.lock', 'a@{1}', '.a', '@', 'HEAD') {
        Assert-Rejected (Get-PathConfig @{ vcs = 'git'; url = $source.url; branch = $bad } @('a')) 'branch' "branch $bad"
    }
    # Git は大小文字を区別して判定する。似た名前の、使えるブランチまで拒まない。
    foreach ($good in 'main', 'feature/a.b', 'head', 'a.LOCK', 'HEAD2') { $null = Read-SourceAssetConfig (Save-Config $TestRoot (Get-PathConfig @{ vcs = 'git'; url = $source.url; branch = $good } @('a'))) }
    Assert-Rejected (Get-PathConfig @{ vcs = 'git'; url = $source.url } @('a')) 'branch' 'branch の無い Git'
    Assert-Rejected (Get-PathConfig @{ vcs = 'svn'; url = $source.url; branch = 'main' } @('a')) 'branch' 'branch の在る SVN'
    Assert-Rejected (Get-PathConfig @{ vcs = 'hg'; url = $source.url } @('a')) 'git か svn' '未知の VCS'
}

Invoke-Case '使えないパスを拒む' {
    foreach ($bad in '/a', 'C:/a', 'C:\a', 'a\b', '/') { Assert-PathRejected $bad '相対パス' }
    foreach ($bad in '../a', 'a/../b', './a', 'a/./b', 'a//b', 'a//', '..') { Assert-PathRejected $bad '空の要素' }
    foreach ($bad in '.git/config', 'a/.svn/', 'a/.GIT/x', '.git./x') { Assert-PathRejected $bad '管理領域' }
}

Invoke-Case 'plan は VCS も書き込みも使わない' {
    $folder = Join-Path $TestRoot 'plan'; [void][IO.Directory]::CreateDirectory($folder)
    $config = Save-Config $folder (Get-ExampleConfig $source)
    # クライアントが 1 つも見つからない環境で成功すれば、VCS を呼んでいない。
    $result = Invoke-Tool @('plan', '-Config', $config, '-Role', 'background', '-Profile', 'town') $folder @{ PATH = $folder }
    Assert-Success $result
    Assert ($result.Out -match 'town/models/\s+<- background/town > town-art' -and $result.Out -match 'shared/colors\.ase\s+<- .*town-art > palette') "選択と理由が無い: $($result.Out)"
    Assert ($result.Out -match '未確認' -and $result.Out -notmatch 'forest') '範囲外を表示したか、未確認と言っていない'
    Assert-Set @($config) ([IO.Directory]::GetFileSystemEntries($folder)) 'plan が書き込んだ'
    # checkout も、設定が不正なら VCS より前に止まる。
    $result = Invoke-Tool @('checkout', '-Config', $config, '-Role', 'sound', '-Profile', 'forest', '-Destination', (Join-Path $folder 'out')) $folder @{ PATH = $folder }
    Assert-Failure $result "設定 'forest' は在りません" (Join-Path $folder 'out')
}

Complete-Test

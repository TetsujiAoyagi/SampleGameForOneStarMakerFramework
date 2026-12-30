#requires -Version 7.4
param([string]$Case = '*', [string]$Record)
$script:CaseFilter = $Case
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
Start-Record $Record 'Selection'
foreach ($module in 'Config', 'Selection') { Import-Module (Join-Path $ToolRoot "$module.psm1") -Force }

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
    Assert-Rejected (& $edit { param($c) $c.version = 3 }) 'version' '未知の版'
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


# キー 1 つと、必須・任意のパスだけの version 2 の設定。
function Get-KeyConfig {
    param([string]$Key, [string[]]$Paths = @(), [string[]]$Optional = @())
    $config = Get-OptionalConfig $source $Paths $Optional; $config.roles = @{ r = @{ $Key = @('g') } }; $config
}

Invoke-Case '雛形・固定名・組から決まるパス' {
    $shared = 'areas/*', 'areas/kit/', 'areas/north/*'
    $two = 'areas/north/cells/north_1_2.bin', 'areas/north/cells/north_1_2/*', 'areas/north/cells/north_1_2/north_base_1_2/'
    $three = 'areas/north/cells/north_1_3.bin', 'areas/north/cells/north_1_3/*', 'areas/north/cells/north_1_3/north_base_1_3/'
    $lights = 'areas/north/cells/north_1_2/north_light_1_2/', 'areas/north/cells/north_1_3/north_light_1_3/'
    $config = Get-PlaceConfig $source
    $config.roles.builder['north/1_2'] = @('fixed'); $config.groups.fixed = @{ paths = @('fixed.bin') }
    foreach ($run in @('builder', 'north/1_3', ($shared + $three)), @('builder', 'north/1_2', @('fixed.bin')), @('lamp', 'north/1_2', ($shared + $two + $lights[0])),
        @('painter', 'north/1_2', ($shared + $two + $three + $lights)), @('painter', 'north/1_3', ($shared + $two + $three + $lights)), @('painter', 'north/9_9', ($shared + 'areas/north/cells/north_9_9.bin' + 'areas/north/cells/north_9_9/*' + 'areas/north/cells/north_9_9/north_base_9_9/' + 'areas/north/cells/north_9_9/north_light_9_9/'))) {
        $selection = Select-Path $config $run[0] $run[1]
        Assert-Set $run[2] $selection.Path "$($run[0]) $($run[1])"
        Assert-Set @($run[2] | Where-Object { $_ -like '*light*' }) @($selection | Where-Object Optional | ForEach-Object Path) "$($run[0]) $($run[1]) の任意"
    }
    $reasons = @((Select-Path $config painter 'north/1_2') | Where-Object Path -CEQ $three[0])[0].Reasons
    Assert-Set @('painter/north/1_3 > cell') $reasons '組の相手から来た理由'
    # 要素に文字どおりの名前を混ぜた雛形と、変数が複数の要素に散らばるパス。
    Assert-Set @('m/7/x_7_a/') (Select-Path (Get-KeyConfig 'map/{n}/{k}' @('m/{n}/x_{n}_{k}/')) r 'map/7/a').Path '文字どおりの要素を持つ雛形'
    # 大小文字だけが違う変数は、別の変数である。
    Assert-Set @('1/2/') (Select-Path (Get-KeyConfig '{a}/{A}' @('{a}/{A}/')) r '1/2').Path '大小文字違いの変数'
    Assert-Set @('p/q.bin') @(Get-MinimalSelection (Select-Path (Get-KeyConfig 'p' @('p/q.bin')) r p)).Path '固定名だけの version 2'
}

Invoke-Case '合わない場所の名前を拒む' {
    $config = Get-KeyConfig '{area}/{cell}' @('{area}/{cell}/')
    $config.roles.two = @{ 'a/{x}' = @('one'); '{y}/b' = @('other') }; $config.groups.one = @{ paths = @('{x}/') }; $config.groups.other = @{ paths = @('{y}/') }
    # 辞書のプロパティと同じ名前の変数。パスは、値の検査が無ければどの値でも通る形にする。
    $config.roles.named = @{ '{Values}/{cell}' = @('named') }; $config.groups.named = @{ paths = @('{Values}/x_{cell}/') }
    $settings = Read-SourceAssetConfig (Save-Config $TestRoot $config)
    foreach ($bad in @('r', 'north', '在りません'), @('r', 'a/b/c', '在りません'), @('r', '/1', '空にできず'), @('r', 'north/', '空にできず'), @('r', 'north/*', '含められません'), @('r', '{area}/{cell}', '含められません'), @('r', 'a/x{', '含められません'),
        @('named', 'north/', '空にできず'), @('named', 'north/*', '含められません'), @('named', 'north/{x}', '含められません'), @('named', '*/1', '含められません'),
        @('r', 'a/..', '\. と \.\.'), @('r', '.git/x', '管理領域'), @('r', 'a/b:c', '相対パス'), @('r', 'a/b\c', '相対パス'), @('two', 'a/b', '2 つ以上の雛形.*a/\{x\}, \{y\}/b'), @('two', 'A/c', '在りません')) {
        $message = Get-Message { Resolve-SourceSelection $settings $bad[0] $bad[1] }
        Assert ($message -match $bad[2]) "'$($bad[1])' の理由が '$($bad[2])' でない: $message"
    }
    Assert-Set @('c/') @(Resolve-SourceSelection $settings two 'a/c').Path '1 つの雛形にだけ合う名前'
    Assert-Set @('north/x_1/') @(Resolve-SourceSelection $settings named 'north/1').Path '辞書のプロパティと同じ名前の変数'
}

Invoke-Case '辞書のプロパティと同じ名前の職種・場所・グループ・パス' {
    # 置き換える前の名前。1 種類ずつ、プロパティと同じ名前に替える。ほかの名前も並べ、同名の 1 個だけを読んだ時に分かるようにする。
    $config = [ordered]@{
        version = 2; source = $source; together = @{ role1 = @(, @('x/1', 'x/2')) }
        roles = [ordered]@{ role1 = [ordered]@{ place1 = @('group1'); place2 = @('group2'); '{area1}/{cell}' = @('group3') }; role2 = @{ place2 = @('group2') } }
        groups = [ordered]@{ group1 = @{ paths = @('path1', 'side.bin'); requires = @('group2') }; group2 = @{ paths = @('more/') }; group3 = @{ paths = @('{area1}/{cell}/') } }
    }
    $text = ConvertTo-Json $config -Depth 9; $file = Join-Path $TestRoot 'names.json'
    $wrong = [Collections.Generic.List[string]]::new()
    foreach ($name in 'Keys', 'Values', 'Count', 'Item', 'Comparer', 'Length', 'IsReadOnly', 'SyncRoot') {
        foreach ($token in 'role1', 'place1', 'group1', 'path1', 'area1') {
            $put = { param($Value) $Value.Replace($token, $name) }; $role = & $put 'role1'
            [IO.File]::WriteAllText($file, (& $put $text))
            $message = Get-Message {
                $settings = Read-SourceAssetConfig $file
                Assert-Set @((& $put 'path1'), 'side.bin', 'more/') @(Resolve-SourceSelection $settings $role (& $put 'place1')).Path '固定の名前'
                Assert-Set @('x/1/', 'x/2/') @(Resolve-SourceSelection $settings $role 'x/1').Path '雛形と組'
                Assert ((Get-Message { Resolve-SourceSelection $settings none place2 }).EndsWith("在るのは: $role, role2")) '在る職種の一覧'
                $listed = (Get-Message { Resolve-SourceSelection $settings $role none }) -creplace '^.*在るのは: '
                Assert-Set @((& $put 'place1'), 'place2', (& $put '{area1}/{cell}')) ($listed -split ', ') '在る場所の一覧'
            }
            if ($message) { $wrong.Add("$token を $name に: $(($message -split "`n")[0])") }
        }
        $message = Get-Message { [IO.File]::WriteAllText($file, $text.Replace('"together"', "`"$name`"")); Read-SourceAssetConfig $file }
        if ($message -cne "設定 に未知の項目 '$name' が在ります。") { $wrong.Add("未知の項目 ${name}: $message") }
    }
    Assert (-not $wrong.Count) "読み違えた名前 $($wrong.Count) 件:`n  $($wrong -join "`n  ")"
    # 報告された入口。職種とグループの名前が Keys の設定で、plan が選択を表示する。
    [IO.File]::WriteAllText($file, $text.Replace('role1', 'Keys').Replace('group1', 'Keys'))
    $result = Invoke-Tool @('plan', '-Config', $file, '-Role', 'Keys', '-Profile', 'place1'); Assert-Success $result
    Assert ($result.Out -match 'path1\s+<- Keys/place1 > Keys' -and $result.Out -match 'more/\s+<- Keys/place1 > Keys > group2') "plan の表示: $($result.Out)"
}

Invoke-Case '雛形と変数の誤りを拒む' {
    foreach ($bad in '{a}{b}', 'x{a}', '{a', 'a}', '{}', '{a-b}', '{あ}', '{a}/', '/{a}', '{a}//{b}', '{{a}}') { Assert-Rejected (Get-KeyConfig $bad @('x/{a}/{b}/')) '設定名' "キー $bad" }
    Assert-Rejected (Get-KeyConfig '{a}/{a}' @('{a}/')) '同じ変数' '同じ変数のキー'
    Assert-Rejected (Get-KeyConfig '{a}' @('{a}/', '{b}/')) '\{b\} が決まりません' 'キーに無い変数'
    Assert-Rejected (Get-KeyConfig '{a}' @('{a}/') @('{b}/')) '\{b\} が決まりません' 'キーに無い変数の任意'
    Assert-Rejected (Get-KeyConfig 'fixed' @('{a}/')) '\{a\} が決まりません' '固定名の変数'
    $reason = '場所を見分ける必須のパス'
    Assert-Rejected (Get-KeyConfig '{a}/{b}' @('x/') @('{a}/{b}/')) $reason '任意にしか無い変数'
    Assert-Rejected (Get-KeyConfig '{a}/{b}' @('x/{a}/', 'y/{b}/')) $reason '別々のパスに分かれた変数'
    Assert-Rejected (Get-KeyConfig '{a}/{b}' @('x/{a}/*')) $reason '1 つの変数しか無い'
    # A/12 と A1/2 が、どちらも cells/A12/ になる。
    foreach ($bad in 'cells/{area}{cell}/', 'cells/{area}_{cell}/', '{area}{cell}/{cell}{area}/') { Assert-Rejected (Get-KeyConfig '{area}/{cell}' @($bad)) $reason $bad }
    foreach ($good in 'S/{area}/Cells/{area}_Cell_{cell}.meta', '{area}_{cell}/{cell}/*', '{area}{cell}{area}/{area}/') { $null = Read-SourceAssetConfig (Save-Config $TestRoot (Get-KeyConfig '{area}/{cell}' @('x/', $good))) }
    # requires で届くグループの変数も調べる。
    $config = Get-KeyConfig '{a}' @('x/'); $config.groups.g.requires = @('h'); $config.groups.h = @{ paths = @('{a}/') }
    Assert-Set @('x/', '1/') (Select-Path $config r '1').Path 'requires の先で場所を見分ける'
    $config.groups.h.paths = @('{a}/', '{c}/'); Assert-Rejected $config '\{c\} が決まりません' 'requires の先の変数'
}

Invoke-Case 'パスの書式と任意の誤りを拒む' {
    foreach ($bad in '*', 'a*/', 'a/*/b', 'a/**', '*/a', 'a/*.bin', 'a/*/', 'a*b/*') { Assert-Rejected (Get-OptionalConfig $source @($bad)) '末尾の /\*' "パス $bad" }
    foreach ($bad in 'x/{a', 'x/a}', 'x/{}/', 'x/{a b}/', 'x/{{a}}/') { Assert-Rejected (Get-OptionalConfig $source @($bad)) '\{名前\}' "パス $bad" }
    foreach ($bad in @('/*', '相対パス'), @('a//*', '空の要素'), @('../*', '空の要素'), @('.git/*', '管理領域')) { Assert-Rejected (Get-OptionalConfig $source @() @($bad[0])) $bad[1] "パス $($bad[0])" }
    $config = Get-OptionalConfig $source @('a'); $config.groups.h = @{ requires = @('g') }; Assert-Rejected $config 'paths か optional' 'パスの無いグループ'
    $config = Get-OptionalConfig $source @('a'); $config.groups.g.optional = @(); Assert-Rejected $config '空' '空の optional'
    $config = Get-OptionalConfig $source @('a'); $config.groups.g.Optional2 = @('x'); Assert-Rejected $config "未知の項目 'Optional2'" '未知の項目'
}

Invoke-Case '組の誤りを拒む' {
    $edit = { param($Together) $config = Get-PlaceConfig $source; $config.together = $Together; $config }
    foreach ($bad in @(@{ nobody = @(, @('north/1_2', 'north/1_3')) }, 'roles に在りません'), @(@{ painter = @(, @('north/1_2')) }, '2 か所以上'), @(@{ painter = @(, @('north/1_2', 'north/1_2')) }, '2 回'),
        @(@{ painter = @(@('north/1_2', 'north/1_3'), @('north/1_3', 'north/9_9')) }, '2 回'), @(@{ painter = @(, @('north/1_2', 'north')) }, '在りません'), @(@{ painter = @(, @('north/1_2', 'north/*')) }, '含められません'),
        @(@{ painter = @() }, '空'), @(@{}, '空'), @(@{ painter = @('north/1_2', 'north/1_3') }, '配列'), @(@{ painter = 'x' }, '配列')) { Assert-Rejected (& $edit $bad[0]) $bad[1] (ConvertTo-Json $bad[0] -Compress -Depth 4) }
    $config = Get-PlaceConfig $source; $config.roles.painter['{other}/1_2'] = @('other'); $config.groups.other = @{ paths = @('{other}/') }
    Assert-Rejected $config '2 つ以上の雛形' '2 つの雛形に合う組の場所'
}

Invoke-Case '直下・任意・必須の重なりと、一覧からの期待' {
    $files = [Collections.Generic.HashSet[string]]::new([string[]]@('a/1', 'a/2', 'a/b/3', 'a/b/c/4', 'a/bb/5', 'solo'), [StringComparer]::Ordinal)
    $folders = [Collections.Generic.HashSet[string]]::new([string[]]@('a', 'a/b', 'a/b/c', 'a/bb', 'hollow', 'hollow/in'), [StringComparer]::Ordinal)
    $resolve = { param($Paths, $Optional, $Absent = [Collections.Generic.List[string]]::new()) Get-ExpectedFile (Select-Path (Get-OptionalConfig $source $Paths $Optional) r p) $files $folders $Absent }
    Assert-Set @('a/1', 'a/2') (& $resolve @('a/*')) '直下だけ'
    Assert-Set @('a/1', 'a/2', 'a/b/c/4') (& $resolve @('a/*', 'a/b/c/')) '直下と深い選択'
    $absent = [Collections.Generic.List[string]]::new()
    Assert-Set @('a/1', 'a/2', 'a/b/3') (& $resolve @('a/*') @('a/b/*', 'none/', 'none', 'hollow/', 'hollow/*', 'a/B/*') $absent) '在る任意と無い任意'
    Assert-Set @('none/', 'none', 'hollow/', 'hollow/*', 'a/B/*') $absent '無い任意の名指し'
    foreach ($bad in @(@('solo', 'none/'), @('none/'), 'none/（取得元に無い'), @(@('solo', 'hollow/*'), @(), '直下にファイルが 1 件も無い'), @(@('solo'), @('a'), 'ファイルの指定だが'), @(@('solo'), @('a/1/'), 'フォルダの指定だが'), @(@('a/*'), @('solo/*'), 'フォルダの指定だが'), @(@(), @('none', 'hollow/'), 'none')) {
        $message = Get-Message { & $resolve $bad[0] $bad[1] }
        Assert ($message -match $bad[2]) "$($bad[2]) を見逃した: $message"
    }
    $minimal = { param($Paths) @(Get-MinimalSelection (Select-Path (Get-OptionalConfig $source $Paths) r p)).Path }
    Assert-Set @('a/*', 'a/b/') (& $minimal @('a/*', 'a/1', 'a/b/', 'a/b/*', 'a/b/3', 'a/b/c/*', 'a/b/c/')) '含まれる選択を除く'
    Assert-Set @('a/*', 'a/b/3', 'a/bb/*') (& $minimal @('a/*', 'a/b/3', 'a/bb/*')) '直下の指定は、下のフォルダを含まない'
}

Invoke-Case 'version 1 では * と {} は文字である' {
    $config = Get-PathConfig $source @('a/*', '{season}/', 'x{'); $config.roles = @{ r = @{ '{season}' = @('g') } }
    $selection = Select-Path $config r '{season}'
    Assert-Set @('a/*', '{season}/', 'x{') $selection.Path 'パスの文字'
    Assert-Set @('File', 'Folder', 'File') $selection.Kind 'パスの種類'
    Assert ((Get-Message { Select-Path $config r 'spring' }) -match '在りません') '雛形として働いた'
    $files = [Collections.Generic.HashSet[string]]::new([string[]]@('a/1', 'a/*', '{season}/s', 'x{', 'spring/s'), [StringComparer]::Ordinal); $folders = [Collections.Generic.HashSet[string]]::new([string[]]@('a', '{season}', 'spring'), [StringComparer]::Ordinal)
    Assert-Set @('a/*', '{season}/s', 'x{') (Get-ExpectedFile $selection $files $folders) '文字どおりのファイル'
    $config = Get-PathConfig $source @('a'); $config.groups.g.optional = @('b'); Assert-Rejected $config "未知の項目 'optional'" 'version 1 の optional'
    $config = Get-PathConfig $source @('a'); $config.together = @{ r = @(, @('p', 'q')) }; Assert-Rejected $config "未知の項目 'together'" 'version 1 の together'
}

Invoke-Case '場所と規則の誤りは VCS を呼ぶ前に止まる' {
    $folder = Join-Path $TestRoot 'before'; [void][IO.Directory]::CreateDirectory($folder); $out = Join-Path $folder 'out'
    # クライアントが見つからない環境では、VCS を呼べばその事が原因に出る。
    $run = { param($Config, $Role, $Name) Invoke-Checkout (Save-Config $folder $Config) $Role $Name $out @{ PATH = $folder } }
    $place = Get-PlaceConfig $source
    Assert-Failure (& $run $place lamp 'north') "設定 'north' は在りません" $out
    Assert-Failure (& $run $place lamp 'north/*') '含められません' $out
    $named = Get-KeyConfig '{Values}/{cell}' @('{Values}/x_{cell}/')
    foreach ($bad in 'north/', 'north/*', 'north/{x}') { Assert-Failure (& $run $named r $bad) '空にできず、\* \{ \} を含められません' $out }
    Assert-Failure (& $run (Get-KeyConfig '{area}/{cell}' @('cells/{area}{cell}/')) r 'A/12') '場所を見分ける' $out
    $twice = Get-PlaceConfig $source; $twice.roles.lamp['{other}/1_2'] = @('other'); $twice.groups.other = @{ paths = @('{other}/') }
    Assert-Failure (& $run $twice lamp 'north/1_2') '2 つ以上の雛形' $out
    # 対照: 正しい設定と場所なら、クライアントを探して失敗する。
    Assert-Failure (& $run $place lamp 'north/1_2') 'git が見つかりません' $out
    $result = Invoke-Tool @('plan', '-Config', (Save-Config $folder $place), '-Role', 'painter', '-Profile', 'north/1_2') $folder @{ PATH = $folder }
    Assert-Success $result
    Assert ($result.Out -match 'north_light_1_3/（任意）  <- painter/north/1_3 > light' -and $result.Out -match 'areas/\*  <- ') "plan の表示: $($result.Out)"
}

Invoke-Case '前の範囲と新しい選択の和' {
    $item = { param($Path) $name = $Path -creplace '/\*?$'; [pscustomobject]@{ Name = $name; Kind = $Path.EndsWith('/*') ? 'Direct' : ($Path.EndsWith('/') ? 'Folder' : 'File') } }
    $join = { param($Old, $New) Join-Selection @($Old | ForEach-Object { & $item $_ }) @($New | ForEach-Object { & $item $_ }) | ForEach-Object { $_.Name + @{ File = ''; Folder = '/'; Direct = '/*' }[$_.Kind] } }
    Assert-Set @('a/', 'b', 'c/*', 'd/') (& $join @('a/', 'b') @('a/', 'c/*', 'd/')) '足す'
    Assert-Set @('a/', 'b') (& $join @('a/', 'b') @('b')) '定義から減った物も残す'
    # ファイルの規則は、同じ名前のフォルダを外す行を伴う。残すと、新しいフォルダの選択が消える。
    Assert-Set @('a/', 'b/*', 'c') (& $join @('a', 'b', 'c') @('a/', 'b/*')) 'ファイルからフォルダへ'
    Assert-Set @('a', 'A/') (& $join @('a') @('A/')) '大小文字だけが違う名前は別の物'
}

Complete-Test

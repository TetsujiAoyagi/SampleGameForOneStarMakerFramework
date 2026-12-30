#requires -Version 7.4
param([string]$Case = '*', [string]$Record)
$script:CaseFilter = $Case
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
Start-Record $Record 'Workspace'
Import-Module (Join-Path $ToolRoot 'Workspace.psm1') -Force

# 保存先の扱いは VCS に依らない。準備の軽い SVN を取得元に使う。
$material = Get-Material
$repository = Join-Path $TestRoot 'repo'
$null = Invoke-Process 'svnadmin' @('create', $repository)
foreach ($path in $material.Keys) { Write-Content (Join-Path $TestRoot 'import') $path $material[$path] }
$null = Invoke-Process 'svn' @('import', '-q', '-m', 'one', (Join-Path $TestRoot 'import'), (Get-FileUrl $repository))
$source = @{ vcs = 'svn'; url = Get-FileUrl $repository }
$config = Save-Config $TestRoot (Get-ExampleConfig $source)

function New-Folder { param([string]$Name) [IO.Directory]::CreateDirectory((Join-Path $TestRoot $Name)).FullName }
function Get-PathWithout { param([string]$Client) @($env:PATH.Split(';', [StringSplitOptions]::RemoveEmptyEntries) | Where-Object { -not [IO.File]::Exists([IO.Path]::Combine($_, "$Client.exe")) }) -join ';' }

Invoke-Case '既存の保存先は変えない' {
    $parent = New-Folder 'existing'
    $empty = New-Folder 'existing/empty'
    $used = Join-Path $parent 'used'
    Assert-Success (Invoke-Checkout $config background town $used)
    [IO.File]::AppendAllText((Join-Path $used 'shared/colors.ase'), 'edited'); Write-Content $used 'note.bin' (New-Content 'note')
    $before = Get-WorkingFile $used
    foreach ($destination in $empty, $used) {
        $result = Invoke-Checkout $config sound town $destination
        Assert ($result.ExitCode -ne 0 -and $result.Err -match '既に在ります') "既存の保存先へ進んだ: $($result.Err)"
    }
    Assert ([IO.Directory]::GetFileSystemEntries($empty).Count -eq 0) '空のフォルダへ書いた'
    $after = Get-WorkingFile $used
    Assert-Set $before.Keys $after.Keys '既存のファイルの集合'
    foreach ($path in $before.Keys) { Assert ($before[$path] -ceq $after[$path]) "既存の内容が変わった: $path" }
    Assert-NoWorkArea $parent
}

Invoke-Case '使えない保存先' {
    $parent = New-Folder 'bad'
    $missing = Join-Path $parent 'none/out'
    $result = Invoke-Checkout $config sound town $missing
    Assert ($result.ExitCode -ne 0 -and $result.Err -match '親フォルダが在りません') "親の無い保存先: $($result.Err)"
    Assert (-not [IO.Path]::Exists((Join-Path $parent 'none'))) '親を作った'
    foreach ($bad in '\\localhost\share\out', (Join-Path $parent '.git/out'), (Join-Path $parent '.svn')) {
        $result = Invoke-Checkout $config sound town $bad
        Assert ($result.ExitCode -ne 0 -and $result.Err -match 'ローカルディスク|管理領域') "$bad を通した: $($result.Err)"
    }
    $result = Invoke-Tool @('checkout', '-Config', $config, '-Role', 'sound', '-Profile', 'town') $parent
    Assert ($result.ExitCode -ne 0 -and $result.Err -match '-Destination') '保存先の指定なしで進んだ'
    Assert-Set @() ([IO.Directory]::GetFileSystemEntries($parent)) '何かを書いた'
}

Invoke-Case '失敗の後の回収と再試行' {
    $parent = New-Folder 'retry'; $destination = Join-Path $parent 'out'
    # 前に中断した別の run の領域。
    $other = New-Folder 'retry/.sa-000000000000'; Write-Content $other 'half.bin' (New-Content 'half')
    $bad = Save-Config $TestRoot (Get-PathConfig $source @('town/audio/', 'town/none.bin'))
    $result = Invoke-Checkout $bad r p $destination
    Assert ($result.ExitCode -ne 0 -and $result.Err -match 'もう一度実行できます') "失敗の案内: $($result.Err)"
    Assert-Set @($other) ([IO.Directory]::GetFileSystemEntries($parent)) '自分の一時領域が残ったか、別の領域を消した'
    Assert-Success (Invoke-Checkout $config sound town $destination)
    Assert-WorkingFile $destination $material $ExpectedSelection['sound/town']
    Assert-Set @($other, $destination) ([IO.Directory]::GetFileSystemEntries($parent)) '再試行の後の親'
    Assert-Set @('half.bin') (Get-WorkingFile $other).Keys '別の領域の中身'
}

Invoke-Case '相対指定は今いるフォルダから' {
    $parent = New-Folder 'relative'
    Assert-Success (Invoke-Tool @('checkout', '-Config', $config, '-Role', 'sound', '-Profile', 'town', '-Destination', 'here') $parent)
    Assert-WorkingFile (Join-Path $parent 'here') $material $ExpectedSelection['sound/town']
}

Invoke-Case '親の綴りをディスクの名前へ揃える' {
    $parent = New-Folder 'Mixed Case'
    $resolved = Resolve-NewDestination (Join-Path $parent.ToLowerInvariant() 'Out')
    Assert ($resolved.Parent.EndsWith('\Mixed Case', [StringComparison]::Ordinal) -and $resolved.Name -ceq 'Out') "綴りが違う: $($resolved.Parent)"
}

Invoke-Case '外側を調べられない時は取得の前に止まる' {
    foreach ($client in 'git', 'svn') {
        $parent = New-Folder "blind-$client"; [void](New-Folder "blind-$client/.$client")
        $destination = Join-Path $parent 'out'
        # 取得元は、外側と違う方の VCS にする。
        $own = $client -eq 'git' ? $source : @{ vcs = 'git'; url = 'https://example.invalid/a.git'; branch = 'main' }
        $result = Invoke-Checkout (Save-Config $TestRoot (Get-ExampleConfig $own)) sound town $destination @{ PATH = Get-PathWithout $client }
        Assert-Failure $result "調べられない.*$client が見つかりません" $destination
        # クライアントが在っても、管理情報が壊れていれば止まる。
        Assert-Failure (Invoke-Checkout (Save-Config $TestRoot (Get-ExampleConfig $own)) sound town $destination) '調べられない' $destination
    }
}

Invoke-Case '不足・余分・リンクの照合と回収' {
    $area = New-Folder 'match'; $outside = New-Folder 'match-outside'
    Write-Content $area 'a.bin' (New-Content 'a'); Write-Content $area '.hidden/b.bin' (New-Content 'b'); Write-Content $area '.svn/x' (New-Content 'x')
    [IO.File]::SetAttributes((Join-Path $area '.hidden/b.bin'), 'Hidden, ReadOnly')
    Write-Content $outside 'keep.bin' (New-Content 'keep')
    Assert-ExpectedFile $area @('a.bin', '.hidden/b.bin') '.svn'
    foreach ($bad in @(@('a.bin'), '余分 1 件: \.hidden/b\.bin'), @(@('a.bin', '.hidden/b.bin', 'c.bin'), '不足 1 件: c\.bin'), @(@('A.bin', '.hidden/b.bin'), '不足 1 件: A\.bin.*余分 1 件: a\.bin')) {
        $message = try { Assert-ExpectedFile $area $bad[0] '.svn'; $null } catch { $_.Exception.Message }
        Assert ($message -match $bad[1]) "照合の結果: $message"
    }
    $null = New-Item -ItemType Junction -Path (Join-Path $area 'link') -Target $outside
    Assert-ExpectedFile $area @('a.bin', '.hidden/b.bin', 'link') '.svn'
    Assert ($null -eq (Remove-WorkArea $area) -and -not [IO.Directory]::Exists($area)) '読み取り専用を含む領域を消せない'
    Assert ([IO.File]::Exists((Join-Path $outside 'keep.bin'))) 'リンクの先を消した'
}

Invoke-Case '取得の間に作られた保存先へは公開しない' {
    $area = New-Folder 'race/.sa-1'; Write-Content $area 'a.bin' (New-Content 'a'); $taken = New-Folder 'race/out'
    $message = try { Publish-WorkArea $area ([pscustomobject]@{ FullName = $taken }); $null } catch { $_.Exception.Message }
    Assert ($message -match '取得の間に保存先が作られました' -and [IO.Directory]::GetFileSystemEntries($taken).Count -eq 0) "上書きした: $message"
}

Invoke-Case '職種と場所の記録' {
    $admin = New-Folder 'record'; $file = Join-Path $admin 'source-assets.json'
    Assert ($null -eq (Read-WorkspaceRecord $admin)) '無い記録を読んだ'
    Write-WorkspaceRecord $admin '背景 1' 'north/1_2'; $record = Read-WorkspaceRecord $admin
    Assert ($record.Role -ceq '背景 1' -and $record.ProfileName -ceq 'north/1_2') "読み戻した記録: $record"
    foreach ($bad in '', '{', '[]', 'null', '{"version":2,"role":"r","profile":"p"}', '{"version":1,"role":"r"}', '{"version":1,"role":"","profile":"p"}', '{"version":1,"role":["r"],"profile":"p"}') {
        [IO.File]::WriteAllText($file, $bad); Assert ($null -eq (Read-WorkspaceRecord $admin)) "壊れた記録を読んだ: $bad"
    }
}

Invoke-Case '足す位置に今在る物' {
    $root = New-Folder 'entry'; $outside = New-Folder 'entry-outside'; Write-Content $outside 'x.bin' (New-Content 'x'); Write-Content $root 'a/b/file.bin' (New-Content 'f'); Write-Content $root 'flat' (New-Content 'f')
    $null = New-Item -ItemType Junction -Path (Join-Path $root 'link') -Target $outside
    $look = { param($Path) @(Get-PathEntry $root @($Path) | ForEach-Object { "$($_.Path) $($_.Kind) $($_.IsTarget) $($_.SameName)" }) }
    foreach ($pair in @('a/b/none.bin', @()), @('none/x.bin', @()), @('a/b/file.bin', @('a/b/file.bin File True True')), @('a/b', @('a/b Folder True True')), @('flat/x.bin', @('flat File False True')),
        @('link/x.bin', @('link Link False True')), @('link', @('link Link True True')), @('A/b/none.bin', @('A Folder False False')), @('a/b/FILE.bin', @('a/b/FILE.bin File True False'))) { Assert-Set $pair[1] (& $look $pair[0]) $pair[0] }
}

Invoke-Case '定義が入っている作業コピーを見つける' {
    $root = New-Folder 'find/outer'; $inner = New-Folder 'find/outer/in/inner'; $null = New-Folder 'find/outer/.svn'; $null = New-Folder 'find/outer/in/inner/.svn'; $null = New-Folder 'find/outer/in/inner/def'
    Assert ((Find-Workspace (Join-Path $inner 'def/art.json') svn).Root -ceq $inner) '最も近い作業コピーでない'
    $found = Find-Workspace (Join-Path $root 'in/art.json') svn; Assert ($found.Root -ceq $root -and $found.Admin -ceq (Join-Path $root '.svn')) "根と管理領域: $found"
    Assert ((Get-Message { Find-Workspace (Join-Path $inner 'def/art.json') git }) -match 'source.vcs は git ですが.*svn') '種類の違いを見逃した'
    Assert ((Get-Message { Find-Workspace (Join-Path $TestRoot 'art.json') svn }) -match '作業コピーの中に在りません') '外の定義を通した'
}

Complete-Test

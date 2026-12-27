#requires -Version 7.0
<#
.SYNOPSIS
    offline-test-scope.ps1 を、一時 fixture と、この repo の本物の csproj・一覧で検証する。
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$scopePath = Join-Path $PSScriptRoot 'offline-test-scope.ps1'
$repoRoot = Split-Path -Parent $PSScriptRoot
$pwshPath = (Get-Process -Id $PID).Path
if ([IO.Path]::GetFileNameWithoutExtension($pwshPath) -eq 'dotnet') {
    # dotnet の global tool として入れた pwsh では、process の path が dotnet になる。
    $pwshPath = (Get-Command pwsh).Source
}
$fixturePrefix = 'osm-offline-test-scope-tests-'
$fixtureBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$fixtures = [System.Collections.Generic.List[string]]::new()
$passed = 0

function Write-FixtureFile {
    param([string]$Root, [string]$RelativePath, [string]$Content)

    $full = Join-Path $Root $RelativePath
    [void](New-Item -ItemType Directory -Force -Path (Split-Path -Parent $full))
    Set-Content -LiteralPath $full -Value $Content -Encoding utf8 -NoNewline
}

function New-Fixture {
    <# project A（file 2 つと wildcard の directory を link）と project B（file 1 つ）を持つ fixture。 #>
    $root = Join-Path $fixtureBase ($fixturePrefix + [guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $root)
    $fixtures.Add($root)

    Write-FixtureFile $root 'tools/offline-test-matrix.json' @'
{ "schemaVersion": 1, "scopeByInputs": ["AlphaOfflineTests", "BetaOfflineTests"], "entries": [
  { "project": "AlphaOfflineTests", "group": "g1" },
  { "project": "AlphaOfflineTests", "group": "g2" },
  { "project": "BetaOfflineTests" }
] }
'@
    Write-FixtureFile $root 'tools/AlphaOfflineTests/AlphaOfflineTests.csproj' @'
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <PackageReference Include="Some.Package" Version="1.0.0" />
    <Compile Include="../../unity/Runtime/Core/*.cs" Link="Linked/%(Filename)%(Extension)" />
    <Compile Include="..\..\unity\Runtime\Shared.cs;../../unity/Runtime/Other/Second.cs" />
  </ItemGroup>
</Project>
'@
    Write-FixtureFile $root 'tools/BetaOfflineTests/BetaOfflineTests.csproj' @'
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <Compile Include="../../unity/Runtime/Shared.cs" />
  </ItemGroup>
</Project>
'@
    return $root
}

function Invoke-Scope {
    <# script を別 process で呼び、選ばれた行（"project" か "project/group"）の一覧を返す。 #>
    param([string]$Root, [string[]]$Changed, [string]$BaseCommit = '', [switch]$UseGit)

    $outputFile = Join-Path $fixtureBase ($fixturePrefix + 'out-' + [guid]::NewGuid().ToString('N'))
    $fixtures.Add($outputFile)
    [void](New-Item -ItemType File -Path $outputFile)
    $arguments = @('-NoProfile', '-File', $scopePath, '-RepoRoot', $Root, '-GitHubOutputPath', $outputFile)
    if ($UseGit) {
        $arguments += @('-BaseCommit', $BaseCommit)
    }
    else {
        $changedFile = Join-Path $fixtureBase ($fixturePrefix + 'in-' + [guid]::NewGuid().ToString('N'))
        $fixtures.Add($changedFile)
        Set-Content -LiteralPath $changedFile -Value ($Changed -join "`n") -Encoding utf8
        $arguments += @('-ChangedFilesPath', $changedFile)
    }
    $log = & $pwshPath @arguments 2>&1
    $exit = $LASTEXITCODE
    $result = [pscustomobject]@{ ExitCode = $exit; Log = ($log -join "`n"); Rows = @(); Any = '' }
    if ($exit -ne 0) { return $result }
    foreach ($line in [IO.File]::ReadAllLines($outputFile)) {
        if ($line.StartsWith('matrix=')) {
            $rows = @(ConvertFrom-Json -InputObject $line.Substring(7))
            $result.Rows = @($rows | ForEach-Object {
                    if ($_.PSObject.Properties['group']) { "$($_.project)/$($_.group)" } else { $_.project }
                })
        }
        elseif ($line.StartsWith('any=')) { $result.Any = $line.Substring(4) }
    }
    return $result
}

function Assert-Rows {
    param([string]$Name, $Result, [string[]]$Expected)

    if ($Result.ExitCode -ne 0) { throw "${Name}: script が失敗した（exit $($Result.ExitCode)）`n$($Result.Log)" }
    $actual = ($Result.Rows | Sort-Object) -join ','
    $wanted = ($Expected | Sort-Object) -join ','
    if ($actual -ne $wanted) { throw "${Name}: 選ばれた行が違う。期待 [$wanted] 実際 [$actual]`n$($Result.Log)" }
    $wantedAny = if ($Expected.Count -gt 0) { 'true' } else { 'false' }
    if ($Result.Any -ne $wantedAny) { throw "${Name}: any が違う。期待 $wantedAny 実際 $($Result.Any)" }
    $script:passed++
}

function Assert-Fails {
    param([string]$Name, $Result, [string]$Pattern)

    if ($Result.ExitCode -eq 0) { throw "${Name}: 失敗するはずの script が成功した" }
    if ($Result.Log -notmatch $Pattern) { throw "${Name}: 失敗の理由が違う。期待 /$Pattern/`n$($Result.Log)" }
    $script:passed++
}

try {
    $alpha = @('AlphaOfflineTests/g1', 'AlphaOfflineTests/g2')
    $all = $alpha + @('BetaOfflineTests')

    # ── fixture: 入力の導き方 ─────────────────────────────────
    $root = New-Fixture
    Assert-Rows 'docs だけ' (Invoke-Scope $root @('docs/a.md', 'unity/Runtime/Unrelated/X.cs')) @()
    Assert-Rows '変更なし' (Invoke-Scope $root @()) @()
    Assert-Rows 'project の directory' (Invoke-Scope $root @('tools/BetaOfflineTests/Program.cs')) @('BetaOfflineTests')
    Assert-Rows 'project の directory の Markdown' (Invoke-Scope $root @('tools/BetaOfflineTests/README.md', 'tools/AlphaOfflineTests/Notes/Design.MD')) @()
    Assert-Rows 'project の directory の Markdown と code' (Invoke-Scope $root @('tools/BetaOfflineTests/README.md', 'tools/BetaOfflineTests/Program.cs')) @('BetaOfflineTests')
    Assert-Rows 'wildcard の directory の新しい file' (Invoke-Scope $root @('unity/Runtime/Core/New.cs')) $alpha
    Assert-Rows 'wildcard に合わない .meta と Markdown' (Invoke-Scope $root @('unity/Runtime/Core/New.cs.meta', 'unity/Runtime/Core/Notes.md')) @()
    Assert-Rows '* は下位の directory をまたがない' (Invoke-Scope $root @('unity/Runtime/Core/Sub/New.cs')) @()
    Assert-Rows 'wildcard の directory の外' (Invoke-Scope $root @('unity/Runtime/CoreExtra/New.cs')) @()
    Assert-Rows '2 つの project が link する file' (Invoke-Scope $root @('unity/Runtime/Shared.cs')) $all
    Assert-Rows '; で並べた 2 つ目' (Invoke-Scope $root @('unity/Runtime/Other/Second.cs')) $alpha
    Assert-Rows '大文字小文字の違い' (Invoke-Scope $root @('unity/runtime/shared.cs')) $all
    Assert-Rows 'workflow' (Invoke-Scope $root @('.github/workflows/offline-checks.yml')) $all
    Assert-Rows 'script 自身' (Invoke-Scope $root @('tools/offline-test-scope.ps1')) $all
    Assert-Rows '一覧' (Invoke-Scope $root @('tools/offline-test-matrix.json')) $all
    Assert-Rows 'repo の直下の Directory.Build.props' (Invoke-Scope $root @('Directory.Build.props')) $all
    Assert-Rows 'checkout 時の属性' (Invoke-Scope $root @('unity/.gitattributes')) $all
    Assert-Rows 'tools の直下の global.json' (Invoke-Scope $root @('tools/global.json')) $all
    Assert-Rows '別の道具の global.json' (Invoke-Scope $root @('tools/UnityNullAnalyzer/global.json')) @()

    # ── fixture: csproj が名指しした Markdown は入力 ─────────────────
    $root = New-Fixture
    Write-FixtureFile $root 'tools/BetaOfflineTests/BetaOfflineTests.csproj' '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><None Include="Data/Expected.md" CopyToOutputDirectory="PreserveNewest" /></ItemGroup></Project>'
    Assert-Rows 'csproj が名指しした Markdown' (Invoke-Scope $root @('tools/BetaOfflineTests/Data/Expected.md')) @('BetaOfflineTests')
    Assert-Rows 'csproj が名指ししていない Markdown' (Invoke-Scope $root @('tools/BetaOfflineTests/Data/Other.md')) @()

    $root = New-Fixture
    Write-FixtureFile $root 'tools/BetaOfflineTests/BetaOfflineTests.csproj' '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><None Update="Data/*.md" CopyToOutputDirectory="PreserveNewest" /></ItemGroup></Project>'
    Assert-Rows 'Update で出力にコピーする Markdown' (Invoke-Scope $root @('tools/BetaOfflineTests/Data/Expected.md')) @('BetaOfflineTests')
    Assert-Rows 'Update の対象外の Markdown' (Invoke-Scope $root @('tools/BetaOfflineTests/README.md')) @()

    # ── fixture: ** は下位の directory をまたぐ ─────────────────────
    $root = New-Fixture
    Write-FixtureFile $root 'tools/BetaOfflineTests/BetaOfflineTests.csproj' '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><Compile Include="../../unity/Runtime/Deep/**/*.cs" /></ItemGroup></Project>'
    Assert-Rows '** の直下' (Invoke-Scope $root @('unity/Runtime/Deep/A.cs')) @('BetaOfflineTests')
    Assert-Rows '** の下位' (Invoke-Scope $root @('unity/Runtime/Deep/X/Y/A.cs')) @('BetaOfflineTests')
    Assert-Rows '** でも名前が合わない' (Invoke-Scope $root @('unity/Runtime/Deep/X/A.cs.meta', 'unity/Runtime/DeepOther/A.cs')) @()

    # ── fixture: scopeByInputs に無い project は、常に流す ───────────
    $root = New-Fixture
    Write-FixtureFile $root 'tools/offline-test-matrix.json' '{ "schemaVersion": 1, "scopeByInputs": ["AlphaOfflineTests"], "entries": [ { "project": "AlphaOfflineTests", "group": "g1" }, { "project": "AlphaOfflineTests", "group": "g2" }, { "project": "BetaOfflineTests" } ] }'
    Assert-Rows '絞らない project: 文書だけ' (Invoke-Scope $root @('docs/a.md')) @('BetaOfflineTests')
    Assert-Rows '絞らない project: 変更なし' (Invoke-Scope $root @()) @('BetaOfflineTests')
    Assert-Rows '絞らない project と、入力が変わった project' (Invoke-Scope $root @('unity/Runtime/Core/New.cs')) $all
    $root = New-Fixture
    Write-FixtureFile $root 'tools/offline-test-matrix.json' '{ "schemaVersion": 1, "entries": [ { "project": "AlphaOfflineTests", "group": "g1" }, { "project": "AlphaOfflineTests", "group": "g2" }, { "project": "BetaOfflineTests" } ] }'
    Assert-Rows 'scopeByInputs が無ければ、全部を常に流す' (Invoke-Scope $root @('docs/a.md')) $all
    $root = New-Fixture
    Write-FixtureFile $root 'tools/offline-test-matrix.json' '{ "schemaVersion": 1, "scopeByInputs": ["GammaOfflineTests"], "entries": [ { "project": "BetaOfflineTests" } ] }'
    Assert-Fails 'scopeByInputs に、一覧に無い project' (Invoke-Scope $root @('docs/a.md')) 'scopeByInputs'

    # ── fixture: csproj を読み切れない時は、その project だけ常に流す ─────
    $cases = [ordered]@{
        'property の参照'        = '<Compile Include="$(Shared)/A.cs" />'
        '知らない項目'           = '<ProjectReference Include="../Other/Other.csproj" />'
        'repo の外'              = '<Compile Include="../../../outside/A.cs" />'
        'repo の直下の wildcard' = '<Compile Include="../../*.cs" />'
        '特殊な wildcard'       = '<Compile Include="../../unity/Runtime/Core/*.*" />'
        'エスケープされた path' = '<Compile Include="../../unity/Runtime/Core/Foo%3bBar.cs" />'
    }
    foreach ($case in $cases.GetEnumerator()) {
        $root = New-Fixture
        Write-FixtureFile $root 'tools/BetaOfflineTests/BetaOfflineTests.csproj' "<Project Sdk=`"Microsoft.NET.Sdk`"><ItemGroup>$($case.Value)</ItemGroup></Project>"
        Assert-Rows "読み切れない csproj: $($case.Key)" (Invoke-Scope $root @('docs/a.md')) @('BetaOfflineTests')
    }
    $root = New-Fixture
    Write-FixtureFile $root 'tools/BetaOfflineTests/BetaOfflineTests.csproj' '<Project Sdk="Microsoft.NET.Sdk"><Import Project="../Shared.props" /></Project>'
    Assert-Rows '読み切れない csproj: Import' (Invoke-Scope $root @('docs/a.md')) @('BetaOfflineTests')

    # ── fixture: 一覧の誤りは失敗にする（黙って流さない事にしない）─────
    $root = New-Fixture
    Remove-Item -LiteralPath (Join-Path $root 'tools/BetaOfflineTests/BetaOfflineTests.csproj')
    Assert-Fails '一覧の project の csproj が無い' (Invoke-Scope $root @('docs/a.md')) 'csproj が無い'
    $root = New-Fixture
    Write-FixtureFile $root 'tools/offline-test-matrix.json' '{ "schemaVersion": 1, "entries": [] }'
    Assert-Fails '一覧が空' (Invoke-Scope $root @('docs/a.md')) 'entries が空'
    $root = New-Fixture
    Write-FixtureFile $root 'tools/offline-test-matrix.json' '{ "schemaVersion": 1, "entries": [ { "project": "../Evil" } ] }'
    Assert-Fails '一覧の project の名前' (Invoke-Scope $root @('docs/a.md')) 'project の名前を読めない'

    # ── fixture: git から差分を取る ───────────────────────────
    $root = New-Fixture
    Write-FixtureFile $root 'unity/Runtime/Core/Old.cs' 'class Old { }'
    Write-FixtureFile $root 'docs/a.md' 'a'
    & git -C $root init -b develop --quiet
    if ($LASTEXITCODE -ne 0) { throw "fixture の git init に失敗した: $root" }
    & git -C $root config user.name 'Offline Test Scope Tests'
    & git -C $root config user.email 'offline-test-scope-tests@example.invalid'
    & git -C $root config core.autocrlf false
    & git -C $root add -A
    & git -C $root commit --quiet -m 'base'
    $base = (& git -C $root rev-parse HEAD).Trim()

    Write-FixtureFile $root 'docs/a.md' 'b'
    & git -C $root add -A
    & git -C $root commit --quiet -m 'docs'
    Assert-Rows 'git: docs だけの commit' (Invoke-Scope $root @() -BaseCommit $base -UseGit) @()
    Assert-Rows 'git: 第 1 親を基点にする' (Invoke-Scope $root @() -BaseCommit 'HEAD^1' -UseGit) @()

    # 入力の directory から外へ改名する。改名の先だけを見ると、入力の変更を見落とす。
    [void](New-Item -ItemType Directory -Force -Path (Join-Path $root 'unity/Runtime/Moved'))
    & git -C $root mv 'unity/Runtime/Core/Old.cs' 'unity/Runtime/Moved/Old.cs'
    & git -C $root commit --quiet -m 'move'
    Assert-Rows 'git: 入力の directory からの改名' (Invoke-Scope $root @() -BaseCommit 'HEAD^1' -UseGit) $alpha
    Assert-Rows 'git: 2 commit 分の差分' (Invoke-Scope $root @() -BaseCommit $base -UseGit) $alpha

    Assert-Rows 'git: 基点が空' (Invoke-Scope $root @() -BaseCommit '' -UseGit) $all
    Assert-Rows 'git: 基点が 0 だけ' (Invoke-Scope $root @() -BaseCommit ('0' * 40) -UseGit) $all
    Assert-Rows 'git: 基点を取れない' (Invoke-Scope $root @() -BaseCommit ('1' * 40) -UseGit) $all

    # ── この repo の本物の一覧と csproj ───────────────────────
    $matrix = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'offline-test-matrix.json')))
    $realAll = @($matrix.entries | ForEach-Object {
            if ($_.PSObject.Properties['group']) { "$($_.project)/$($_.group)" } else { $_.project }
        })
    $realKernel = @($realAll | Where-Object { $_.StartsWith('SceneKernelOfflineTests/') })
    if ($realKernel.Count -lt 2) { throw '本物の一覧に SceneKernelOfflineTests の群が無い' }
    # 中核の検査の外の project は、入力で絞らない（常に流す）。検査の code が実行時に repo の file を読むので、
    # csproj から入力を導けない（Sound・Input・DebugCommand・ContentResolution）。
    $realLight = @($realAll | Where-Object { -not $_.StartsWith('SceneKernelOfflineTests/') })
    if (@($matrix.scopeByInputs).Count -ne 1 -or $matrix.scopeByInputs[0] -ne 'SceneKernelOfflineTests') {
        throw '本物の一覧の scopeByInputs が SceneKernelOfflineTests だけでない。絞る project を足す時は、その検査が実行時に読む file が csproj の入力に入っている事を確かめ、下の見張りに足す'
    }

    # 絞る project の検査が、実行時に repo の file を読む箇所の見張り。csproj に現れない file を読み始めると、
    # その file だけを変えた時に検査が流れなくなる。箇所が変わったら、読む file が入力に入っている事を確かめてから、ここを直す。
    $fileReadPattern = '\b(File\.(ReadAll\w+|Open\w*|Exists)|Directory\.(GetFiles|EnumerateFiles|GetDirectories|EnumerateDirectories|Exists)|new (FileStream|StreamReader))\b'
    $expectedReads = @(
        # repo の根を探すために、既に入力に入っている csproj の存在を確認する。
        'KernelScriptGenerator.cs|while (dir != null && !File.Exists(Path.Combine(dir, "tools", "SceneKernelOfflineTests", "SceneKernelOfflineTests.csproj")))'
        # KernelComparison/Core/GeneratedCases.cs（csproj の wildcard の入力に入っている）。
        'KernelScriptGenerator.cs|if (!File.Exists(path)) return "生成した台本の file が無い: " + FileRelative;'
        'KernelScriptGenerator.cs|string onDisk = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n");'
    )
    $actualReads = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'SceneKernelOfflineTests') -Recurse -File -Filter '*.cs' |
            Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
            ForEach-Object { $file = $_; [IO.File]::ReadAllLines($file.FullName) | Where-Object { $_ -match $fileReadPattern } | ForEach-Object { "$($file.Name)|$($_.Trim())" } })
    if ((($actualReads | Sort-Object) -join "`n") -ne (($expectedReads | Sort-Object) -join "`n")) {
        throw "SceneKernelOfflineTests が実行時に file を読む箇所が変わった。読む file が csproj の入力に入っている事を確かめてから、この見張りを直す。`n実際:`n$($actualReads -join "`n")"
    }
    $passed++

    # 一覧と tools/*OfflineTests の directory が食い違えば落とす（project を足して一覧に入れ忘れると、CI で流れない）。
    $listed = @($matrix.entries | ForEach-Object { $_.project } | Select-Object -Unique | Sort-Object)
    $onDisk = @(Get-ChildItem -LiteralPath $PSScriptRoot -Directory -Filter '*OfflineTests' | ForEach-Object { $_.Name } | Sort-Object)
    if (($listed -join ',') -ne ($onDisk -join ',')) {
        throw "tools/offline-test-matrix.json の project と tools/*OfflineTests が食い違う。一覧 [$($listed -join ',')] directory [$($onDisk -join ',')]"
    }
    $passed++

    Assert-Rows '本物: 文書だけ' (Invoke-Scope $repoRoot @('docs/handoff/X.md', 'README.md', 'unity/Assets/Docs/Architecture/05-scene.md')) $realLight
    Assert-Rows '本物: 検査の project の README だけ' (Invoke-Scope $repoRoot @('tools/SceneKernelOfflineTests/README.md', 'tools/InputSystemOfflineTests/README.md')) $realLight
    Assert-Rows '本物: repo ルートの手順書だけ' (Invoke-Scope $repoRoot @('AGENTS.md')) $realLight
    Assert-Rows '本物: SampleGame の HP ゲージの台本だけ' (Invoke-Scope $repoRoot @('unity/Assets/SampleGame/OutGame/HpGauge/HpGaugeScriptProgram.cs')) $realLight
    Assert-Rows '本物: VfxSystem だけ' (Invoke-Scope $repoRoot @('unity/Assets/OneStarMaker/Scripts/Runtime/VfxSystem/Any.cs')) $realLight
    Assert-Rows '本物: Scene の Director' (Invoke-Scope $repoRoot @('unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.cs')) $realLight

    $scripts = 'unity/Assets/OneStarMaker/Scripts'
    $nonInputs = [ordered]@{
        UpdateSystem = 'Runtime/UpdateSystem/Hosting/UpdateSystemHost.cs'
        CameraSystem = 'Runtime/CameraSystem/Hosting/CameraSystemHost.cs'
        UISystem = 'Runtime/UISystem/UICommon.cs'
        AssetManagement = 'Runtime/AssetManagement/AssetManagement.cs'
        BuildSystem = 'Editor/Build/Content/BuildContentCoordinator.cs'
        SoundSystem = 'Runtime/SoundSystem/UnitySoundBackend.cs'
        InputSystem = 'Runtime/InputSystem/InputManager.cs'
        DebugCommands = 'Runtime/DebugCommands/Brand.New.cs'
        ContentResolution = 'Runtime/ContentResolution/Core/Sub/Brand.New.cs'
    }
    foreach ($case in $nonInputs.GetEnumerator()) {
        Assert-Rows "本物: $($case.Key) の実装だけ（中核の検査は流れない）" (Invoke-Scope $repoRoot @("$scripts/$($case.Value)")) $realLight
    }
    Assert-Rows '本物: Input の action の asset だけ' (Invoke-Scope $repoRoot @('unity/Assets/InputSystem_Actions.inputactions')) $realLight
    Assert-Rows '本物: 中核の directory の .meta だけ' (Invoke-Scope $repoRoot @("$scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs.meta")) $realLight

    Assert-Rows '本物: 中核の file' (Invoke-Scope $repoRoot @('unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs')) $realAll
    Assert-Rows '本物: 中核の新しい file' (Invoke-Scope $repoRoot @('unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/Brand.New.cs')) $realAll
    Assert-Rows '本物: 比べる道具の Core' (Invoke-Scope $repoRoot @('unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/Core/ComparisonCases.cs')) $realAll
    Assert-Rows '本物: gen-sync が読む生成台本' (Invoke-Scope $repoRoot @('unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/Core/GeneratedCases.cs')) $realAll
    Assert-Rows '本物: 中核の検査の project' (Invoke-Scope $repoRoot @('tools/SceneKernelOfflineTests/Program.cs')) $realAll
    Assert-Rows '本物: SceneLifecycleManager' (Invoke-Scope $repoRoot @("$scripts/Runtime/SceneSystem/SceneLifecycleManager.cs")) $realAll
    Assert-Rows '本物: workflow' (Invoke-Scope $repoRoot @('.github/workflows/offline-checks.yml')) $realAll
    Assert-Rows '本物: SceneState.cs は SceneKernel と InputSystem の共有入力' (Invoke-Scope $repoRoot @("$scripts/Runtime/SceneSystem/SceneState.cs")) $realAll

    Write-Host "offline-test-scope: $passed passed"
}
finally {
    foreach ($path in $fixtures) {
        $full = [IO.Path]::GetFullPath($path)
        if (-not $full.StartsWith($fixtureBase, [StringComparison]::OrdinalIgnoreCase) -or
            -not ([IO.Path]::GetFileName($full)).StartsWith($fixturePrefix, [StringComparison]::Ordinal)) {
            throw "fixture cleanup の対象外パスを拒否した: $full"
        }
        if (Test-Path -LiteralPath $full) {
            Remove-Item -LiteralPath $full -Recurse -Force
        }
    }
}

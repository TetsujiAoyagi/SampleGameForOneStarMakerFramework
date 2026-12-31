#requires -Version 7.0
<#
.SYNOPSIS
    contract-audit.ps1 の作業ツリー走査と既知の境界条件を一時 Git fixture で検証する。
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$auditPath = Join-Path $PSScriptRoot 'contract-audit.ps1'
# fixture も本物の予算の正本を写して使う。R の値をテストに複製しない。
$budgetText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'path-budget.json'))
$budgetR = [int](ConvertFrom-Json -InputObject $budgetText).maxRepoRelativePathLength
$pwshPath = (Get-Process -Id $PID).Path
$fixturePrefix = 'osm-contract-audit-tests-'
$fixtureBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$fixtures = [System.Collections.Generic.List[string]]::new()
$passed = 0
$buildDir = 'unity/Assets/OneStarMaker/Scripts/Editor/Build'

function Write-FixtureFile {
    param(
        [Parameter(Mandatory)] [string]$Root,
        [Parameter(Mandatory)] [string]$RelativePath,
        [Parameter(Mandatory)] [string]$Content
    )

    $full = Join-Path $Root $RelativePath
    $parent = Split-Path -Parent $full
    [void](New-Item -ItemType Directory -Force -Path $parent)
    Set-Content -LiteralPath $full -Value $Content -Encoding utf8 -NoNewline
}

function New-AuditFixture {
    $root = Join-Path $fixtureBase ($fixturePrefix + [guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $root)
    $fixtures.Add($root)

    & git -C $root init -b develop --quiet
    if ($LASTEXITCODE -ne 0) { throw "fixture の git init に失敗した: $root" }
    & git -C $root config user.name 'Contract Audit Tests'
    & git -C $root config user.email 'contract-audit-tests@example.invalid'
    & git -C $root config core.autocrlf false
    & git -C $root config core.longpaths true

    Write-FixtureFile $root 'tools/path-budget.json' $budgetText

    Write-FixtureFile $root 'unity/Assets/Game/Game.asmdef' @'
{
  "name": "Game.Runtime"
}
'@
    Write-FixtureFile $root 'unity/Assets/Game/RuntimeMarker.cs' @'
#nullable enable
public sealed class RuntimeMarker { }
'@
    Write-FixtureFile $root 'unity/Assets/Game/Tests/Game.Tests.asmdef' @'
{
  "name": "Game.Tests"
}
'@
    Write-FixtureFile $root 'unity/Assets/Game/Tests/BaselineTests.cs' @'
#nullable enable
public sealed class BaselineTests { }
'@
    Write-FixtureFile $root 'unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneState.cs' @'
#nullable enable
public enum SceneState
{
    None = 0,
    PreLoading = 1,
    PreLoaded = 2,
    Loading = 3,
    Loaded = 4,
    WaitLoadChildScene = 5,
    Initializing = 6,
    LoadCanceled = 7,
    Stable = 8,
    PreUnloading = 9,
    PreUnloaded = 10,
    Unloading = 11,
    Unloaded = 12,
    AfterUnloading = 13,
}
'@

    foreach ($part in @('Selection', 'Materialization')) {
        $name = "OneStarMaker.Build.$part"
        Write-FixtureFile $root "$buildDir/$part/$name.asmdef" "{`"name`":`"$name`",`"includePlatforms`":[`"Editor`"]}"
        $friends = @'
#nullable enable
using System.Runtime.CompilerServices;
// [assembly: InternalsVisibleTo("Commented.Production")]
/* [assembly: InternalsVisibleTo("AlsoCommented.Production")] */
[assembly:
    global::System.Runtime.CompilerServices.InternalsVisibleToAttribute(
        "SampleGame.Tests.Editor"), /* comment between attributes */
    InternalsVisibleTo("OneStarMaker.Tests.Editor")]
'@
        if ($part -ceq 'Selection') {
            $friends += "`n" + '[assembly: InternalsVisibleTo("OneStarMaker.Build.Materialization")]'
        }
        Write-FixtureFile $root "$buildDir/$part/AssemblyInfo.cs" $friends
    }
    $editorDir = Split-Path $buildDir
    Write-FixtureFile $root "$editorDir/OneStarMaker.Editor.asmdef" '{"name":"OneStarMaker.Editor","includePlatforms":["Editor"]}'
    Write-FixtureFile $root "$editorDir/AssemblyInfo.cs" @'
#nullable enable
using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("OneStarMaker.Tests.Editor")]
[assembly: InternalsVisibleTo("SampleGame.Tests.Editor")]
'@

    & git -C $root add -A
    if ($LASTEXITCODE -ne 0) { throw "fixture の git add に失敗した: $root" }
    & git -C $root commit --quiet -m 'baseline'
    if ($LASTEXITCODE -ne 0) { throw "fixture の git commit に失敗した: $root" }
    return $root
}

function Get-LengthPath {
    # 区切りを含めて repo 相対でちょうど $Length 文字になる path を作る。
    param([Parameter(Mandatory)] [string]$Prefix, [Parameter(Mandatory)] [int]$Length)
    $name = 'a' * ($Length - $Prefix.Length - '.txt'.Length)
    $path = "$Prefix$name.txt"
    if ($path.Length -ne $Length) { throw "長さ $Length の path を作れない: $Prefix" }
    return $path
}

function Invoke-FixtureAudit {
    param([Parameter(Mandatory)] [string]$Root)

    $output = & $pwshPath -NoProfile -File $auditPath -Root $Root -BaseRef develop 2>&1 |
        Out-String
    return [pscustomobject]@{
        ExitCode = $LASTEXITCODE
        Output = $output
    }
}

function Assert-AuditResult {
    param(
        [Parameter(Mandatory)] [string]$Name,
        [Parameter(Mandatory)] [int]$ExpectedExitCode,
        [Parameter(Mandatory)] [pscustomobject]$Result,
        [string]$ExpectedPattern = ''
    )

    if ($Result.ExitCode -ne $ExpectedExitCode) {
        throw "$Name`: exit $($Result.ExitCode), expected $ExpectedExitCode`n$($Result.Output)"
    }
    if ($ExpectedPattern -and $Result.Output -notmatch $ExpectedPattern) {
        throw "$Name`: expected pattern '$ExpectedPattern' was not found`n$($Result.Output)"
    }
    $script:passed++
    Write-Host "PASS $Name"
}

try {
    $root = New-AuditFixture
    Assert-AuditResult 'baseline' 0 (Invoke-FixtureAudit $root)

    $root = New-AuditFixture
    Write-FixtureFile $root 'unity/Assets/Game/UntrackedRecord.cs' @'
#nullable enable
public record UntrackedRecord { }
'@
    Assert-AuditResult 'untracked C# participates in full scan' 1 `
        (Invoke-FixtureAudit $root) '\[検査2\].*UntrackedRecord\.cs'

    $root = New-AuditFixture
    Write-FixtureFile $root 'unity/Assets/Game/EmptyRecord.cs' @'
#nullable enable
public record EmptyRecord;
'@
    Assert-AuditResult 'semicolon record declaration' 1 `
        (Invoke-FixtureAudit $root) '\[検査2\].*EmptyRecord\.cs'

    $root = New-AuditFixture
    Write-FixtureFile $root 'unity/Assets/Game/Tests/FqdnWaitTests.cs' @'
#nullable enable
public sealed class FqdnWaitTests
{
    public async System.Threading.Tasks.Task WaitAsync()
    {
        await System.Threading.Tasks.Task.Delay(10);
    }
}
'@
    Assert-AuditResult 'fully-qualified Task.Delay' 1 `
        (Invoke-FixtureAudit $root) '\[検査3\].*FqdnWaitTests\.cs'

    $root = New-AuditFixture
    Write-FixtureFile $root 'unity/Assets/Game/NewEditor/NewEditor.asmdef' @'
{
  "name": "Game.NewEditor",
  "includePlatforms": ["Editor"]
}
'@
    Write-FixtureFile $root 'unity/Assets/Game/NewEditor/NewEditorTool.cs' @'
#nullable enable
using UnityEditor;
public sealed class NewEditorTool { }
'@
    Assert-AuditResult 'untracked asmdef defines Editor boundary' 0 (Invoke-FixtureAudit $root)

    $root = New-AuditFixture
    Remove-Item -LiteralPath (Join-Path $root 'unity/Assets/Game/RuntimeMarker.cs')
    Write-FixtureFile $root 'unity/Assets/Game/RenamedRuntimeMarker.cs' @'
#nullable enable
public sealed class RenamedRuntimeMarker { }
'@
    Assert-AuditResult 'unstaged rename uses current worktree' 0 (Invoke-FixtureAudit $root)

    # --- 検査9: path 予算 ---------------------------------------------------
    $root = New-AuditFixture
    Write-FixtureFile $root (Get-LengthPath 'unity/Assets/Game/Long/' $budgetR) 'x'
    Assert-AuditResult 'path budget accepts exactly R' 0 (Invoke-FixtureAudit $root) 'AUDIT_RESULT .*checks=1,2,3,4,5,6,7,8,9,10,11 '

    $root = New-AuditFixture
    $over = Get-LengthPath 'unity/Assets/Game/Long/' ($budgetR + 1)
    Write-FixtureFile $root $over 'x'
    Assert-AuditResult 'path budget rejects untracked R + 1' 1 `
        (Invoke-FixtureAudit $root) "\[検査9\] $([regex]::Escape($over)) が $($budgetR + 1) 文字"

    $root = New-AuditFixture
    $over = Get-LengthPath 'tools/Long/' ($budgetR + 1)
    Write-FixtureFile $root $over 'x'
    & git -C $root add -A
    Assert-AuditResult 'path budget rejects tracked R + 1 outside unity' 1 `
        (Invoke-FixtureAudit $root) "\[検査9\] $([regex]::Escape($over))"

    $root = New-AuditFixture
    Write-FixtureFile $root (Get-LengthPath 'unity/Assets/Packages/Vendor/' ($budgetR + 1)) 'x'
    Assert-AuditResult 'path budget skips vendor allowlist' 0 (Invoke-FixtureAudit $root)

    # ignore 対象の生成物（Library/ など）は管理対象 (1) に入らない。
    $root = New-AuditFixture
    Write-FixtureFile $root '.gitignore' "unity/Library/`n"
    Write-FixtureFile $root (Get-LengthPath 'unity/Library/Generated/' ($budgetR + 1)) 'x'
    Assert-AuditResult 'path budget skips ignored files' 0 (Invoke-FixtureAudit $root)

    # 正本の欠落・不正は、検査を飛ばして成功にしない。fixture は 1 つを書き換えて使い回す。
    $root = New-AuditFixture
    $budgetFile = Join-Path $root 'tools/path-budget.json'
    Remove-Item -LiteralPath $budgetFile
    Assert-AuditResult 'path budget missing fails closed' 1 (Invoke-FixtureAudit $root) '\[検査9\] path 予算を判定できない'
    $invalidBudgets = [ordered]@{
        'syntax' = '{ "schemaVersion": 1,'
        'not object' = '[1]'
        'unknown key' = '{"schemaVersion":1,"maxRepoRelativePathLength":150,"vendorAllowlist":[],"extra":1}'
        'missing R' = '{"schemaVersion":1,"vendorAllowlist":[]}'
        'schema version' = '{"schemaVersion":2,"maxRepoRelativePathLength":150,"vendorAllowlist":[]}'
        'R string' = '{"schemaVersion":1,"maxRepoRelativePathLength":"150","vendorAllowlist":[]}'
        'R fraction' = '{"schemaVersion":1,"maxRepoRelativePathLength":150.5,"vendorAllowlist":[]}'
        'R decimal notation' = '{"schemaVersion":1,"maxRepoRelativePathLength":150.0,"vendorAllowlist":[]}'
        'R zero' = '{"schemaVersion":1,"maxRepoRelativePathLength":0,"vendorAllowlist":[]}'
        'R above 258' = '{"schemaVersion":1,"maxRepoRelativePathLength":259,"vendorAllowlist":[]}'
        'allowlist string' = '{"schemaVersion":1,"maxRepoRelativePathLength":150,"vendorAllowlist":"unity/Assets/Packages/"}'
        'allowlist unity' = '{"schemaVersion":1,"maxRepoRelativePathLength":150,"vendorAllowlist":["unity/"]}'
        'allowlist Assets' = '{"schemaVersion":1,"maxRepoRelativePathLength":150,"vendorAllowlist":["unity/Assets/"]}'
        'allowlist dotdot' = '{"schemaVersion":1,"maxRepoRelativePathLength":150,"vendorAllowlist":["unity/Assets/Packages/../"]}'
        'allowlist no trailing slash' = '{"schemaVersion":1,"maxRepoRelativePathLength":150,"vendorAllowlist":["unity/Assets/Packages"]}'
        'allowlist outside Assets' = '{"schemaVersion":1,"maxRepoRelativePathLength":150,"vendorAllowlist":["tools/Packages/"]}'
        'allowlist backslash' = '{"schemaVersion":1,"maxRepoRelativePathLength":150,"vendorAllowlist":["unity\Assets\Packages\\"]}'
    }
    foreach ($case in $invalidBudgets.GetEnumerator()) {
        Set-Content -LiteralPath $budgetFile -Value $case.Value -Encoding utf8 -NoNewline
        Assert-AuditResult "path budget $($case.Key) fails closed" 1 (Invoke-FixtureAudit $root) '\[検査9\] path 予算を判定できない'
    }

    # --- 検査10: Build の friend assembly ----------------------------------
    $root = New-AuditFixture
    Write-FixtureFile $root "$buildDir/Selection/Child/Child.asmdef" '{"name":"Child.Editor"}'
    Write-FixtureFile $root "$buildDir/Selection/Child/AssemblyInfo.cs" @'
#nullable enable
using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("Other.Production.Editor")]
'@
    Write-FixtureFile $root "$buildDir/Selection/Example.cs" @'
#nullable enable
public static class Example
{
    public const string Text = """[assembly: InternalsVisibleTo("Other.Production.Editor")]""";
}
'@
    Assert-AuditResult 'Build friends accept exact lists and respect source and assembly boundaries' 0 (Invoke-FixtureAudit $root)

    foreach ($part in @('Selection', 'Materialization')) {
        $root = New-AuditFixture
        Add-Content -LiteralPath (Join-Path $root "$buildDir/$part/AssemblyInfo.cs") -Value @'

[assembly: InternalsVisibleTo("SampleGame.DependOnAll.Editor")]
'@
        Assert-AuditResult "Build friends reject the old production friend in $part alone" 1 `
            (Invoke-FixtureAudit $root) "\[検査10\].*AssemblyInfo\.cs:\d+ OneStarMaker\.Build\.$part .*SampleGame\.DependOnAll\.Editor"
    }

    $materializationGuid = 'b35a183f6a6c482ba02c7c4aae162c93'
    $references = [ordered]@{
        Selection = 'OneStarMaker.Build.Selection'
        Materialization = 'GUID:B35a183F6a6c482Ba02c7C4aae162C93'
    }
    $externalDir = 'unity/Assets/Game/ExtraBuildSources'
    $additionalFriend = @'
#nullable enable
using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("AnotherGame.Build.Editor")]
'@
    foreach ($part in $references.Keys) {
        $root = New-AuditFixture
        Write-FixtureFile $root "$buildDir/Materialization/OneStarMaker.Build.Materialization.asmdef.meta" `
            "fileFormatVersion: 2`nguid: $materializationGuid`nAssemblyDefinitionImporter: {}"
        $reference = $references[$part]
        Write-FixtureFile $root "$externalDir/Build.asmref" "{`"reference`":`"$reference`"}"
        Write-FixtureFile $root "$externalDir/Nested/Extra.cs" $additionalFriend
        Assert-AuditResult "Build friends reject external $part sources via $reference" 1 `
            (Invoke-FixtureAudit $root) "\[検査10\].*ExtraBuildSources/Nested/Extra\.cs:\d+ OneStarMaker\.Build\.$part .*AnotherGame\.Build\.Editor"
    }

    $root = New-AuditFixture
    Write-FixtureFile $root "$externalDir/Editor.asmref" '{"reference":"OneStarMaker.Editor"}'
    Write-FixtureFile $root "$externalDir/Nested/Conditional.cs" @'
#nullable enable
using System.Runtime.CompilerServices;
#if EXTRA_FIXTURE
[assembly: InternalsVisibleTo("PlayEntryFixture.Tests")]
#endif
'@
    Assert-AuditResult 'Editor friends reject conditional fixture grants outside the Editor folder' 1 `
        (Invoke-FixtureAudit $root) '\[検査10\].*Conditional\.cs:\d+ OneStarMaker\.Editor .*PlayEntryFixture\.Tests'

    $root = New-AuditFixture
    Write-FixtureFile $root "$externalDir/Build.asmref" '{"reference":"OneStarMaker.Build.Selection"}'
    Write-FixtureFile $root "$externalDir/Nested/Local.asmdef" '{"name":"ExtraBuild.Local","includePlatforms":["Editor"]}'
    Write-FixtureFile $root "$externalDir/Nested/Extra.cs" $additionalFriend
    Write-FixtureFile $root "$buildDir/Selection/Other/Local.asmref" '{"reference":"ExtraBuild.Local"}'
    Write-FixtureFile $root "$buildDir/Selection/Other/Extra.cs" $additionalFriend
    Write-FixtureFile $root "$buildDir/Selection/UnrelatedConditionals.cs" @'
#nullable enable
#if A || B || C || D || E || F || G || H || I
namespace ConditionalDeclaration { }
#endif
'@
    Add-Content -LiteralPath (Join-Path $root "$buildDir/Selection/AssemblyInfo.cs") -Value @'

#if UNITY_EDITOR
namespace ConditionalDeclaration { }
#endif
'@
    Assert-AuditResult 'Build friends respect nearer asmdef and asmref boundaries' 0 (Invoke-FixtureAudit $root)

    $sourceCases = @(
        @{ Name = 'another production friend in a different source'; Source = @'
#if DIFFERENT_EDITOR_MODE
using Friend = System.Runtime.CompilerServices.InternalsVisibleToAttribute;
[assembly: Friend("AnotherGame.Build.Editor")]
#endif
'@; Pattern = '許可されていない friend: AnotherGame\.Build\.Editor' }
        @{ Name = 'a friend in an alternative to an earlier namespace'; Source = @'
#if !UNITY_EDITOR
namespace ConditionalDeclaration { }
#else
[assembly: global::System.Runtime.CompilerServices.InternalsVisibleToAttribute("ConditionalGame.Build.Editor")]
#endif
'@; Pattern = '許可されていない friend: ConditionalGame\.Build\.Editor' }
        @{ Name = 'the short form of a suffixed friend alias'; Source = @'
using ReviewFixtureAttribute = System.Runtime.CompilerServices.InternalsVisibleToAttribute;
[assembly: ReviewFixture("AliasGame.Build.Editor")]
'@; Pattern = '許可されていない friend: AliasGame\.Build\.Editor' }
        @{ Name = 'an attribute whose combinations exceed the analysis limit'; Source = @'
#if A || B || C || D || E || F || G || H || I
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ConditionalGame.Build.Editor")]
#endif
'@; Pattern = 'assembly 属性または global using の条件分岐を判定できない'; Diagnostic = 'Nested/追加\.cs の' }
        @{ Name = 'a duplicate allowed friend'; Source = '[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SampleGame.Tests.Editor")]'; Pattern = 'friend が重複: SampleGame\.Tests\.Editor' }
        @{ Name = 'an uninterpreted friend expression'; Source = '[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SampleGame." + "Tests.Editor")]'; Pattern = 'InternalsVisibleTo を解釈できない' }
    )
    foreach ($case in $sourceCases) {
        $root = New-AuditFixture
        Write-FixtureFile $root "$buildDir/Materialization/Nested/追加.cs" ("#nullable enable`n" + $case.Source)
        $diagnostic = if ($case.Diagnostic) { $case.Diagnostic } else { 'Nested/追加\.cs:\d+ OneStarMaker\.Build\.Materialization' }
        Assert-AuditResult "Build friends reject $($case.Name)" 1 `
            (Invoke-FixtureAudit $root) "\[検査10\].*$diagnostic .*($($case.Pattern))"
    }

    $root = New-AuditFixture
    Write-FixtureFile $root "$buildDir/Materialization/AssemblyInfo.cs" @'
#nullable enable
using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("SampleGame.Tests.Editor")]
#if !UNITY_EDITOR
[assembly: InternalsVisibleTo("OneStarMaker.Tests.Editor")]
#endif
'@
    Assert-AuditResult 'Build friends require each friend in Editor' 1 (Invoke-FixtureAudit $root) `
        '\[検査10\] OneStarMaker\.Build\.Materialization の必須 friend が無い: OneStarMaker\.Tests\.Editor'

    Write-FixtureFile $root "$buildDir/Materialization/AssemblyInfo.cs" @'
#nullable enable
using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("SampleGame.Tests.Editor")]
#if FRIEND_STYLE
[assembly: InternalsVisibleTo("OneStarMaker.Tests.Editor")]
#endif
'@
    Write-FixtureFile $root "$buildDir/Materialization/Alternative.cs" @'
#nullable enable
#if !FRIEND_STYLE
[assembly: TestFriend("OneStarMaker.Tests.Editor")]
#endif
'@
    Write-FixtureFile $root "$buildDir/Materialization/GlobalAliases.cs" @'
#nullable enable
#if !FRIEND_STYLE
global using TestFriendAttribute = System.Runtime.CompilerServices.InternalsVisibleToAttribute;
#endif
'@
    Assert-AuditResult 'Build friends accept one matching friend per Editor configuration across files' 0 (Invoke-FixtureAudit $root)

    $root = New-AuditFixture
    $info = Join-Path $root "$buildDir/Selection/AssemblyInfo.cs"
    $text = (Get-Content -LiteralPath $info -Raw).Replace('"SampleGame.Tests.Editor"', '"sampleGame.Tests.Editor"')
    Set-Content -LiteralPath $info -Value $text -NoNewline
    Assert-AuditResult 'Build friends reject a missing ordinal name' 1 (Invoke-FixtureAudit $root) `
        '\[検査10\] OneStarMaker\.Build\.Selection の必須 friend が無い: SampleGame\.Tests\.Editor'

    $root = New-AuditFixture
    Remove-Item -LiteralPath (Join-Path $root "$buildDir/Materialization/AssemblyInfo.cs")
    Assert-AuditResult 'Build friends require AssemblyInfo' 1 (Invoke-FixtureAudit $root) `
        '\[検査10\] OneStarMaker\.Build\.Materialization の .*AssemblyInfo\.cs が無い'

    $root = New-AuditFixture
    Remove-Item -LiteralPath (Join-Path $root "$buildDir/Selection/OneStarMaker.Build.Selection.asmdef")
    Assert-AuditResult 'Build friends require the expected asmdef' 1 (Invoke-FixtureAudit $root) `
        '\[検査10\] OneStarMaker\.Build\.Selection の asmdef は .*Selection\.asmdef に一意に必要'

    $root = New-AuditFixture
    Write-FixtureFile $root 'unity/Assets/Unexpected/Other.asmdef' '{"name":"OneStarMaker.Build.Materialization"}'
    Assert-AuditResult 'Build friends reject the same assembly at a second location' 1 (Invoke-FixtureAudit $root) `
        '\[検査10\] OneStarMaker\.Build\.Materialization の asmdef は .*Other\.asmdef'

    $scripts = 'unity/Assets/OneStarMaker/Scripts'
    $root = New-AuditFixture
    $vcsCases = @(
        @{ Name='a git executable in Runtime'; Path="$scripts/Runtime/Vcs.cs"; Source='class V { string F = "git"; }' }
        @{ Name='a command line in Play'; Path="$scripts/Editor/Play/Vcs.cs"; Source='class V { string F(string a) => $"svn update {a}"; }' }
        @{ Name='a full path in Build'; Path="$scripts/Editor/Build/Content/Vcs.cs"; Source='class V { string F = @"C:\tools\p4.exe"; }' }
        @{ Name='a shell command'; Path="$scripts/Runtime/Shell.cs"; Source='class V { string F = "/c hg id"; }' }
        @{ Name='an inactive branch'; Path="$scripts/Runtime/Branch.cs"; Source="class V {`n#if OTHER_PLATFORM`n string F = `"git.exe`";`n#endif`n}" }
        @{ Name='an SDK namespace'; Path="$scripts/Editor/Play/Sdk.cs"; Source='using LibGit2Sharp; class V { }' }
        @{ Name='the Unity VCS API'; Path="$scripts/Editor/Play/UnityVcs.cs"; Source='class V { object F() => UnityEditor.VersionControl.Provider.activeTask; }' }
    )
    foreach ($case in $vcsCases) { Write-FixtureFile $root $case.Path ("#nullable enable`n" + $case.Source) }
    Write-FixtureFile $root "$scripts/Runtime/Vcs/Vcs.asmdef" '{"name":"OneStarMaker.Vcs","precompiledReferences":["LibGit2Sharp.dll"]}'
    $result = Invoke-FixtureAudit $root
    foreach ($case in $vcsCases) { Assert-AuditResult "Core rejects $($case.Name)" 1 $result ('\[検査11\] ' + [regex]::Escape($case.Path) + ':\d+ ') }
    Assert-AuditResult 'Core rejects an SDK in an asmdef' 1 $result '\[検査11\] .*Vcs\.asmdef .*LibGit2Sharp\.dll'

    $root = New-AuditFixture
    Write-FixtureFile $root "$scripts/Runtime/Clean.cs" @'
#nullable enable
// The hook runs git, then "svn" or p4.
/* using LibGit2Sharp; Process.Start("git"); */
/// <summary>git の commit とは結ばない。</summary>
public sealed class Clean { string digit = "legit"; string text = "Write the pin with a git hook."; string file = "x.gitignore"; }
'@
    Write-FixtureFile $root "$scripts/Editor/Build/Variants/Label.cs" "#nullable enable`nclass Label { string F = `"git`"; }"
    Assert-AuditResult 'Core accepts VCS words in comments and prose, and the build label' 0 (Invoke-FixtureAudit $root)

    Write-Host "contract-audit fixtures: $passed passed"
}
finally {
    foreach ($root in $fixtures) {
        $full = [IO.Path]::GetFullPath($root)
        if (-not $full.StartsWith($fixtureBase, [StringComparison]::OrdinalIgnoreCase) -or
            -not ([IO.Path]::GetFileName($full)).StartsWith($fixturePrefix, [StringComparison]::Ordinal)) {
            throw "fixture cleanup の対象外パスを拒否した: $full"
        }
        if (Test-Path -LiteralPath $full) {
            Remove-Item -LiteralPath $full -Recurse -Force
        }
    }
}

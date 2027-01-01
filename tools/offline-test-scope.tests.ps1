#requires -Version 7.0
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-StrictMode -Version Latest

$scopePath = Join-Path $PSScriptRoot 'offline-test-scope.ps1'
. $scopePath
$repo = Split-Path -Parent $PSScriptRoot
$fixture = [IO.Directory]::CreateTempSubdirectory('osm-offline-scope-').FullName
$counts = [ordered]@{}
$category = ''

function Assert-Equal {
    param([string]$Name, $Actual, $Expected)
    if (($Actual -join '|') -cne ($Expected -join '|')) {
        throw "$category/$Name expected [$($Expected -join '|')], got [$($Actual -join '|')]"
    }
    $counts[$category]++
}

function Assert-Rejected {
    param([string]$Name, [scriptblock]$Action, [string]$Reason)
    try { $null = & $Action }
    catch {
        if ($_.Exception.Message -notmatch $Reason) { throw "$category/$Name failed for the wrong reason: $_" }
        $counts[$category]++
        return
    }
    throw "$category/$Name unexpectedly succeeded"
}

function Assert-Selection {
    param([string]$Name, $Result, [string[]]$Rows = @(), [bool]$Analyzer = $false, [bool]$Harness = $false)
    $actual = @($Result.Matrix | ForEach-Object { if ($_['group']) { "$($_.project)/$($_.group)" } else { $_.project } } | Sort-Object)
    Assert-Equal "$Name / matrix" $actual @($Rows | Sort-Object)
    Assert-Equal "$Name / Analyzer" ([bool]$Result.Analyzer) $Analyzer
    Assert-Equal "$Name / Harness" ([bool]$Result.Harness) $Harness
}

function Assert-CheckoutSelection {
    param([string]$Name, [string[]]$Paths, [string[]]$Rows = @(), [bool]$Analyzer = $false, [bool]$Harness = $false)
    $expectedRows = @(($Rows + $checkoutAlwaysRows) | Sort-Object -Unique)
    Assert-Selection $Name (Select-Paths $repo $matching $Paths) $expectedRows `
        ($Analyzer -or $checkoutAlwaysAnalyzer) ($Harness -or $checkoutAlwaysHarness)
}

function Write-Fixture {
    param([string]$Root, [string]$Path, [string]$Content)
    $file = Join-Path $Root $Path
    $null = [IO.Directory]::CreateDirectory((Split-Path -Parent $file))
    [IO.File]::WriteAllText($file, $Content)
}

function Invoke-Git {
    $root = $args[0]
    $arguments = $args[1..($args.Count - 1)]
    & git -C $root @arguments
}

function Save-Fixture {
    param([string]$Root, [string]$Name)
    Invoke-Git $Root add -A
    Invoke-Git $Root commit -qm $Name
    Invoke-Git $Root rev-parse HEAD
}

function Select-Paths {
    param([string]$Root, $Inventory, [string[]]$Paths)
    Get-OfflineSelection $Root $Inventory @{ Paths = $Paths; Reason = '' }
}

function Add-GitIndexRecord {
    param([string]$Root, [string]$Mode, [string]$Id, [byte[]]$Path)
    # Git supports byte paths that cannot be materialized by the Windows filesystem.
    $start = [Diagnostics.ProcessStartInfo]::new('git')
    $start.UseShellExecute = $false
    $start.RedirectStandardInput = $true
    foreach ($arg in @('-C', $Root, 'update-index', '-z', '--index-info')) { $start.ArgumentList.Add($arg) }
    $process = [Diagnostics.Process]::Start($start)
    try {
        $inputBytes = [Text.Encoding]::ASCII.GetBytes("$Mode $Id`t") + $Path + [byte]0
        $process.StandardInput.BaseStream.Write($inputBytes, 0, $inputBytes.Length)
        $process.StandardInput.Close()
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw 'Could not write Git index fixture' }
    }
    finally { $process.Dispose() }
}


function New-NameFixtureCommit {
    param([string]$Root, [string]$Parent, [string]$Blob, [byte[]]$Name, [string]$Directory = 'ScriptCommandOfflineTests')
    $remainder = Invoke-ScopeGit $Root @('ls-tree', '-z', "$Parent`:tools/$directory")
    $added = [byte[]]([Text.Encoding]::UTF8.GetBytes($remainder + "100644 blob $Blob`t") + $Name + [byte]0)
    $tree = Write-GitTree $Root $added
    foreach ($location in @("$Parent`:tools", $Parent)) {
        $records = @(Split-GitRecords (Invoke-ScopeGit $Root @('ls-tree', '-z', $location)))
        $remaining = @($records | Where-Object { -not $_.EndsWith("`t$directory", 'Ordinal') })
        $entries = $remaining + "040000 tree $tree`t$directory"
        $tree = Write-GitTree $Root ([Text.Encoding]::UTF8.GetBytes(($entries -join [char]0) + [char]0))
        $directory = 'tools'
    }
    Invoke-Git $Root commit-tree $tree -p $Parent -m 'synthetic filename'
}

function Write-GitTree {
    param([string]$Root, [byte[]]$Bytes)
    $start = [Diagnostics.ProcessStartInfo]::new('git')
    $start.UseShellExecute = $false
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    foreach ($arg in @('-C', $Root, 'mktree', '-z')) { $start.ArgumentList.Add($arg) }
    $process = [Diagnostics.Process]::Start($start)
    try {
        $process.StandardInput.BaseStream.Write($Bytes, 0, $Bytes.Length)
        $process.StandardInput.Close()
        $tree = $process.StandardOutput.ReadToEnd().Trim()
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw 'Could not write Git tree fixture' }
        return $tree
    }
    finally { $process.Dispose() }
}


function Get-ReadSignatures {
    param([string]$Root, [string[]]$Paths)
    # Match I/O types as well as known path-building sites; retain multiline arguments.
    $io = '\b(?:System\s*\.\s*IO|File|Directory|FileInfo|DirectoryInfo|FileStream|StreamReader|StreamWriter|FileSystemInfo|FileSystemWatcher|DriveInfo|BinaryReader|BinaryWriter|RandomAccess|AppContext|CallerFilePath|FileRelative|CoreDirectory|FindRepoRoot)\b|\bPath\s*\.\s*(?:Combine|Join|GetFullPath|GetDirectoryName)\b'
    [Array]::Sort($Paths, [StringComparer]::Ordinal)
    foreach ($path in $Paths) {
        $lines = [IO.File]::ReadAllLines((Join-Path $Root $path))
        for ($i = 0; $i -lt $lines.Length; $i++) {
            $line = $lines[$i].Trim()
            if ($line.StartsWith('//') -or $line -cnotmatch $io) { continue }
            $statement = $line
            while ($statement -match '[,(]\s*$' -and ($i + 1) -lt $lines.Length) { $statement += ' ' + $lines[++$i].Trim() }
            "$path|$statement"
        }
    }
}

function Get-ReadDigest {
    param([string[]]$Signatures)
    if ($Signatures.Count -eq 0) { return '' }
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($Signatures -join "`n")))
}

try {
    $head = Invoke-Git $repo rev-parse HEAD
    $real = Get-OfflineInventory $repo $head
    $groups = @('k1a', 'k1a-incremental', 'k1a-chain', 'k1a-grid', 'k2a', 'k2a-late', 'k2a-never', 'k2a-never-grid', 'k3')
    $kernel = @($groups | ForEach-Object { "SceneKernelOfflineTests/$_" })
    $light = @('ContentResolutionOfflineTests', 'DebugCommandOfflineTests', 'InputSystemOfflineTests', 'ScriptCommandOfflineTests', 'SoundSystemOfflineTests')
    $all = $light + $kernel

    # A stale reviewed digest is allowed in real CI. Isolate the matching-state selection cases
    # from it, and independently test the real manifest's current state and all failure states below.
    $matching = $real.Clone()
    $matching.ReviewedDigest = $matching.HarnessDigest
    # Exercise the historical six-project cohort even after a new project opts in.
    $matching.Projects = [ordered]@{}
    foreach ($name in ($light + 'SceneKernelOfflineTests')) { $matching.Projects.Add($name, $real.Projects[$name]) }
    $matching.Entries = @($real.Entries | Where-Object { $matching.Projects.Contains($_.project) })

    # A live checkout can legitimately require extra jobs. Account for these inputs before
    # checking path routing; the fixed Git fixture below checks exact selections in each state.
    $checkoutAlwaysProjects = @(foreach ($name in $matching.Projects.Keys) {
        $project = $matching.Projects[$name]
        if ($matching.UnsupportedMode -or -not $matching.Runtime.ContainsKey($name) -or
            (Read-ProjectInputs $repo $project $matching.Runtime[$name]).Always -or
            (Get-BuildInputs @($project) $matching.Tracked @())) { $name }
    })
    $checkoutAlwaysRows = @($all | Where-Object { ($_ -split '/', 2)[0] -cin $checkoutAlwaysProjects })
    $analyzerPath = 'tools/UnityNullAnalyzer/Tests/Probe.csproj'
    $analyzerProjects = @('tools/UnityNullAnalyzer/UnityNullAnalyzer.csproj', $analyzerPath)
    $unsupportedAnalyzer = @($analyzerProjects | Where-Object { (Read-ProjectInputs $repo $_ @() $analyzerProjects).Always })
    $checkoutAlwaysAnalyzer = $matching.UnsupportedMode -or $unsupportedAnalyzer.Count -gt 0 -or
        [bool](Get-BuildInputs $analyzerProjects $matching.Tracked @())
    $checkoutAlwaysHarness = $matching.UnsupportedMode -or -not $matching.HarnessDigest

    $category = 'Scope.DocumentAndEmpty / RealPullRequests'
    $counts[$category] = 0
    $pr365 = @('docs/README.md', 'docs/handoff/SCENE_SYSTEM_PROGRAM.md')
    $pr366 = @('docs/README.md', 'docs/handoff/HLOD_PROGRAM.md', 'docs/handoff/SCENE_SYSTEM_PROGRAM.md',
        'docs/handoff/SEASON_WORLD_DESIGN.md', 'docs/handoff/STREAMING_S9_PROGRAM.md', 'docs/handoff/STREAMING_S9_REDESIGN_PROPOSAL.md',
        'docs/streaming/STREAMING_CURRENT_SPEC.md', 'unity/Assets/Docs/Architecture/21-scene-streaming.md')
    $pr362 = @('.agents/skills/osm-workflow/references/flow.md', '.github/workflows/offline-checks.yml',
        'docs/handoff/OFFLINE_TEST_SCOPE.md', 'tools/SceneKernelOfflineTests/KernelScriptGenerator.cs', 'tools/SceneKernelOfflineTests/README.md',
        'tools/offline-test-matrix.json', 'tools/offline-test-scope.ps1', 'tools/offline-test-scope.tests.ps1')
    Assert-CheckoutSelection '#365 (previously five light rows)' $pr365
    Assert-CheckoutSelection '#366 (previously five light rows)' $pr366
    Assert-CheckoutSelection '#362' $pr362 $all $true $true
    Assert-CheckoutSelection 'empty' @()
    Assert-CheckoutSelection 'project README' @('tools/SceneKernelOfflineTests/README.md')

    $category = 'Scope.SingleMultipleShared'
    $counts[$category] = 0
    $runtime = 'unity/Assets/OneStarMaker/Scripts/Runtime'
    $singles = [ordered]@{
        "$runtime/InputSystem/InputManager.cs" = 'InputSystemOfflineTests'
        'unity/Assets/InputSystem_Actions.inputactions' = 'InputSystemOfflineTests'
        "$runtime/SoundSystem/UnitySoundBackend.cs" = 'SoundSystemOfflineTests'
        "$runtime/DebugCommands/Brand.New.cs" = 'DebugCommandOfflineTests'
        "$runtime/DebugCommands/DebugCommandCatalog.cs" = 'DebugCommandOfflineTests'
        "$runtime/ContentResolution/Core/Sub/Brand.New.cs" = 'ContentResolutionOfflineTests'
        'unity/Assets/SampleGame/OutGame/HpGauge/HpGaugeScriptProgram.cs' = 'ScriptCommandOfflineTests'
        'unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Contracts/UpdateFrameContext.cs' = 'ScriptCommandOfflineTests'
        'tools/InputSystemOfflineTests/Program.cs' = 'InputSystemOfflineTests'
        'tools/ContentResolutionOfflineTests/ContentResolutionOfflineTests.csproj' = 'ContentResolutionOfflineTests'
        'tools/DebugCommandOfflineTests/Data/expected.json' = 'DebugCommandOfflineTests'
        "$runtime/SceneSystem/Kernel/Brand.New.cs" = $kernel
        "$runtime/SceneSystem/SceneLifecycleManager.cs" = $kernel
        'unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/Core/GeneratedCases.cs' = $kernel
        "$runtime/SceneSystem/SceneState.cs" = ($kernel + 'InputSystemOfflineTests')
    }
    foreach ($case in $singles.GetEnumerator()) {
        Assert-CheckoutSelection $case.Key @($case.Key) $case.Value
    }
    Assert-CheckoutSelection 'Input and Sound' @("$runtime/InputSystem/InputManager.cs", "$runtime/SoundSystem/UnitySoundBackend.cs") @('InputSystemOfflineTests', 'SoundSystemOfflineTests')
    Assert-CheckoutSelection 'unlinked lower path, meta and unrelated' @(
        "$runtime/SceneSystem/Kernel/SceneKernel.cs.meta", "$runtime/SceneSystem/Kernel/Sub/New.cs", "$runtime/VfxSystem/Any.cs",
        "$runtime/SceneSystem/SceneDirector.cs", "$runtime/CameraSystem/Hosting/CameraSystemHost.cs")

    $category = 'Scope.GlobAndProjectInputs'
    $counts[$category] = 0
    $root = Join-Path $fixture 'paths'
    $alpha = 'tools/ScriptCommandOfflineTests/ScriptCommandOfflineTests.csproj'
    $beta = 'tools/BetaOfflineTests/BetaOfflineTests.csproj'
    # Pin the reviewed project shapes so a parser regression cannot turn the live checkout's
    # conservative selections into an expected result without failing the normal routing cases.
    $baseXml = @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <LangVersion>9.0</LangVersion>
    <ImplicitUsings>disable</ImplicitUsings>
    <RootNamespace>OneStarMaker.ScriptCommandOfflineTests</RootNamespace>
    <AssemblyName>ScriptCommandOfflineTests</AssemblyName>
    <ServerGarbageCollection>true</ServerGarbageCollection>
    <ConcurrentGarbageCollection>false</ConcurrentGarbageCollection>
    <DefineConstants>$(DefineConstants);OSM_KERNEL_SCAN_PROBE</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="../../unity/Core/*.cs;..\..\unity\Shared.cs" Link="Logical.cs" />
    <Compile Include="../../unity/Source.cs" Update="../../unity/Updated.cs" Exclude="../../unity/Source.cs" />
    <Compile Remove="../../unity/Source.cs" />
    <None Update="Data/*.md" />
    <Compile Include="../../unity/Deep/**/*.cs" />
  </ItemGroup>
</Project>
'@
    $fixtureManifest = [ordered]@{ schemaVersion = 2; projects = [ordered]@{
        ScriptCommandOfflineTests = @{ runtimeInputs = @() }; BetaOfflineTests = @{ runtimeInputs = @() }
    }; harness = [ordered]@{ inputs = @('tools/Harness/**/*', 'tools/driver.ps1'); reviewedDigest = $null } }
    $manifestPath = 'tools/offline-test-matrix.json'
    Write-Fixture $root $manifestPath (ConvertTo-Json -Depth 8 $fixtureManifest)
    Write-Fixture $root $alpha $baseXml
    Write-Fixture $root $beta '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><Compile Include="../../unity/Shared.cs" /></ItemGroup></Project>'
    Write-Fixture $root $analyzerProjects[0] @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <AssemblyName>OSM.UnityNullAnalyzer</AssemblyName>
    <LangVersion>9.0</LangVersion>
    <Nullable>enable</Nullable>
    <Deterministic>true</Deterministic>
    <PathMap>$(MSBuildProjectDirectory)=/_/UnityNullAnalyzer</PathMap>
    <DebugType>none</DebugType>
    <IncludeSourceRevisionInInformationalVersion>false</IncludeSourceRevisionInInformationalVersion>
    <EnforceExtendedAnalyzerRules>true</EnforceExtendedAnalyzerRules>
    <NoWarn>$(NoWarn);RS2008</NoWarn>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.CodeAnalysis.CSharp" Version="[4.8.0]" PrivateAssets="all" />
    <Compile Remove="Tests/**/*.cs" />
  </ItemGroup>
</Project>
'@
    Write-Fixture $root $analyzerPath @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../UnityNullAnalyzer.csproj" />
    <PackageReference Include="Microsoft.CodeAnalysis.CSharp" Version="[4.8.0]" />
  </ItemGroup>
</Project>
'@
    Write-Fixture $root 'tools/Harness/ScenarioUnity.psm1' '# reviewed'
    Invoke-Git $root init -q -b develop
    Invoke-Git $root config user.name 'Offline Scope Tests'
    Invoke-Git $root config user.email 'offline-scope@example.invalid'
    Invoke-Git $root config core.autocrlf false
    $base = Save-Fixture $root 'base'
    $inventory = Get-OfflineInventory $root $base
    $fixtureManifest.harness.reviewedDigest = $inventory.HarnessDigest
    Write-Fixture $root $manifestPath (ConvertTo-Json -Depth 8 $fixtureManifest)
    $base = Save-Fixture $root 'reviewed'
    $inventory = Get-OfflineInventory $root $base
    Assert-Equal 'reviewed OfflineTests properties are supported' (Read-ProjectInputs $root $alpha @()).Always ''
    foreach ($project in $analyzerProjects) {
        Assert-Equal "reviewed Analyzer configuration is supported: $project" (Read-ProjectInputs $root $project @() $analyzerProjects).Always ''
    }
    Assert-Selection 'reviewed fixture #365' (Select-Paths $root $inventory $pr365)
    Assert-Selection 'reviewed fixture #366' (Select-Paths $root $inventory $pr366)
    Assert-Selection 'reviewed fixture empty difference' (Select-Paths $root $inventory @())
    foreach ($path in @('unity/Core/New.cs', 'UNITY/Core/NEW.CS', 'unity/Source.cs', 'unity/Updated.cs', 'unity/Deep/A.cs', 'unity/Deep/a/b/A.cs', 'tools/ScriptCommandOfflineTests/Data/Expected.md')) {
        Assert-Selection $path (Select-Paths $root $inventory @($path)) @('ScriptCommandOfflineTests')
    }
    Assert-Selection 'no false matches' (Select-Paths $root $inventory @('unity/Logical.cs', 'unity/Core/L1/New.cs', 'unity/Core/New.cs.meta', 'unity/CoreExtra/New.cs', 'tools/ScriptCommandOfflineTests/README.md'))
    Assert-Selection 'shared Compile link' (Select-Paths $root $inventory @('unity/Shared.cs')) @('ScriptCommandOfflineTests', 'BetaOfflineTests')
    foreach ($xml in @(
        '<ItemGroup><Compile Include="$(Shared)/A.cs" /></ItemGroup>',
        '<ItemGroup><Compile Include="../../../outside/A.cs" /></ItemGroup>',
        '<ItemGroup><Compile Include="../../*.cs" /></ItemGroup>',
        '<ItemGroup><Compile Include="../../unity/Core/*.*" /></ItemGroup>',
        '<ItemGroup><Compile Include="../../unity/Core/A%3bB.cs" /></ItemGroup>',
        '<ItemGroup><ProjectReference Include="../BetaOfflineTests/BetaOfflineTests.csproj" /></ItemGroup>',
        '<ItemGroup><Unknown Include="file" /></ItemGroup>',
        '<ItemGroup><PackageReference Include="Unknown.Package" Version="1.0.0" /></ItemGroup>',
        '<ItemGroup><Analyzer Include="Hook.dll" /></ItemGroup>',
        '<PropertyGroup><ApplicationIcon>../../outside.ico</ApplicationIcon></PropertyGroup>',
        '<Import Project="../Shared.props" />', '<Target Name="Hook" />', '<broken'
    )) {
        Write-Fixture $root $alpha "<Project Sdk=`"Microsoft.NET.Sdk`">$xml</Project>"
        Assert-Selection $xml (Select-Paths $root $inventory @('docs/later.md')) @('ScriptCommandOfflineTests')
    }
    Write-Fixture $root $alpha $baseXml
    foreach ($config in @('Directory.Build.props', 'tools/Directory.Build.targets', 'tools/MSBuild.rsp', 'tools/Directory.Packages.props')) {
        Assert-Selection "$config addition/deletion" (Select-Paths $root $inventory @($config)) @('ScriptCommandOfflineTests', 'BetaOfflineTests') $true $true
        $null = $inventory.Tracked.Add($config)
        Assert-Selection "$config persists" (Select-Paths $root $inventory @('unity/OnlyReadFromConfig.cs')) @('ScriptCommandOfflineTests', 'BetaOfflineTests') $true
        $null = $inventory.Tracked.Remove($config)
    }
    $userConfig = "$alpha.user"
    Assert-Selection 'project user config change' (Select-Paths $root $inventory @($userConfig)) @('ScriptCommandOfflineTests')
    Write-Fixture $root $userConfig '<Project><ItemGroup><Compile Include="../../unity/External.cs"/></ItemGroup></Project>'
    $userHead = Save-Fixture $root 'implicit import'
    Assert-Selection 'later external input from .csproj.user' (Select-Paths $root (Get-OfflineInventory $root $userHead) @('unity/External.cs')) @('ScriptCommandOfflineTests')
    Invoke-Git $root reset --hard -q $base
    foreach ($change in @('added', 'edited', 'deleted')) {
        Assert-CheckoutSelection "physical .editorconfig $change" @("$runtime/SceneSystem/.editorconfig") $all $true
    }
    $originalProbe = [IO.File]::ReadAllText((Join-Path $root $analyzerPath))
    Write-Fixture $root $analyzerPath ($originalProbe.Replace('../UnityNullAnalyzer.csproj', '../../ScriptCommandOfflineTests/ScriptCommandOfflineTests.csproj'))
    Assert-Selection 'Analyzer references out of its tree' (Select-Paths $root $inventory @('docs/later.md')) @() $true
    Write-Fixture $root $analyzerPath $originalProbe

$category = 'Scope.InventoryAndRuntimeReads'
    $counts[$category] = 0
    Assert-CheckoutSelection 'all fixed rows and groups' @('tools/offline-test-matrix.json') $all $true $true
    $newProj = 'tools/NewOfflineTests/NewOfflineTests.csproj'
    Write-Fixture $root $newProj '<Project Sdk="Microsoft.NET.Sdk" />'
    $newHead = Save-Fixture $root 'unregistered project'
    Assert-Selection 'new project without declaration' (Select-Paths $root (Get-OfflineInventory $root $newHead) @('docs/later.md')) @('NewOfflineTests')
    Invoke-Git $root reset --hard -q $base
    Write-Fixture $root 'elsewhere/NewOfflineTests.csproj' '<Project Sdk="Microsoft.NET.Sdk" />'
    $badHead = Save-Fixture $root 'misplaced project'
    Assert-Rejected 'misplaced project' { Get-OfflineInventory $root $badHead } 'placement'
    Invoke-Git $root reset --hard -q $base
    Write-Fixture $root $manifestPath '{broken'
    Assert-Rejected 'broken manifest' { Get-OfflineInventory $root $base } 'JSON|property'
    $broken = ConvertFrom-Json -AsHashtable (ConvertTo-Json -Depth 8 $fixtureManifest)
    $broken.projects['GhostOfflineTests'] = @{ runtimeInputs = @() }
    Write-Fixture $root $manifestPath (ConvertTo-Json -Depth 8 $broken)
    Assert-Rejected 'stale manifest project' { Get-OfflineInventory $root $base } 'missing from inventory'
    $broken.projects.Remove('GhostOfflineTests')
    $broken.projects.ScriptCommandOfflineTests.groups = @('k1a', 'K1A')
    Write-Fixture $root $manifestPath (ConvertTo-Json -Depth 8 $broken)
    Assert-Rejected 'duplicate groups' { Get-OfflineInventory $root $base } 'duplicate matrix group'
    $broken.projects.ScriptCommandOfflineTests.groups = @('')
    Write-Fixture $root $manifestPath (ConvertTo-Json -Depth 8 $broken)
    Assert-Rejected 'unspecified group' { Get-OfflineInventory $root $base } 'Invalid or duplicate matrix group'
    Write-Fixture $root $manifestPath (ConvertTo-Json -Depth 8 $fixtureManifest)

    # Expected signatures are fixed after auditing the runtime roots and I/O calls.
    $reviewedReads = @{
        ContentResolutionOfflineTests = '97441B7C4B35AAF4073DAB724BEE0828F02C99EE21D7E225BD0E368B8D277AE3'
        DebugCommandOfflineTests = 'BB53DA675D1459F9640FFE9CE0270DE2801C510F0530CC392FA61EA0B382D96E'
        InputSystemOfflineTests = 'BAACB189383A0FF9B09C3A951C4995AFEF4379890FDF772BBDFFBE872CE952EB'
        SceneKernelOfflineTests = 'A6A4513E1BBD7FEF285FA792463AA01CCA87CE46B61DC209F3FB5EEE8E04CB33'
        ScriptCommandOfflineTests = ''
        SoundSystemOfflineTests = 'F98C27F236A6AB0340F081B2CDA1BCE756A0C75151558BC47A86D627A6ED25F1'
    }
    foreach ($project in $real.Runtime.Keys) {
        $inputs = Read-ProjectInputs $repo $real.Projects[$project] $real.Runtime[$project]
        if ($inputs.Always) { continue }
        if (-not $reviewedReads.ContainsKey($project)) { throw "Review runtime I/O for $project before opting into selection" }
        $sources = @($real.Tracked | Where-Object { $_.EndsWith('.cs', 'OrdinalIgnoreCase') -and
            ($inputs.Compile.IsMatch($_) -or $_.StartsWith($inputs.Directory, 'OrdinalIgnoreCase')) })
        $signature = @(Get-ReadSignatures $repo $sources)
        $digest = Get-ReadDigest $signature
        if ($digest -cne $reviewedReads[$project]) { throw "Review runtime declarations for $project (I/O signature $digest)`n$($signature -join "`n")" }
        $counts[$category]++
    }
    $inputActions = @('unity/Assets/InputSystem_Actions.inputactions')
    Assert-Selection 'standalone fixture data is outside compile inputs' (Select-Paths $root $inventory $inputActions)
    $registeredInput = $inventory.Clone()
    $registeredInput.Runtime = $inventory.Runtime.Clone()
    $registeredInput.Runtime.ScriptCommandOfflineTests = [string[]]$inputActions
    Assert-Selection 'runtime declaration covers standalone fixture data' (Select-Paths $root $registeredInput $inputActions) @('ScriptCommandOfflineTests')
    foreach ($source in @('tools/ScriptCommandOfflineTests/New.cs', 'unity/Core/Linked.cs')) {
        Write-Fixture $root $source 'var value = new System.IO.FileInfo("unity/external.json").Length;'
        $codeHead = Save-Fixture $root 'first ScriptCommand runtime read'
        $inputs = Read-ProjectInputs $root $alpha @()
        if (-not ($source.StartsWith($inputs.Directory) -or $inputs.Compile.IsMatch($source))) { throw 'Invalid I/O fixture' }
        $signatures = @(Get-ReadSignatures $root @($source))
        Assert-Rejected 'empty ScriptCommand I/O review rejects first read' {
            Assert-Equal 'I/O review' (Get-ReadDigest $signatures) $reviewedReads.ScriptCommandOfflineTests
        } 'expected'
        Write-Fixture $root 'unity/external.json' '{}'
        $dataHead = Save-Fixture $root 'later standalone external data'
        $delta = Get-OfflineChanges $root $dataHead push '' $codeHead
        Assert-Equal 'external data alone after first runtime read' $delta.Paths @('unity/external.json')
        Assert-Selection 'missing declaration loses standalone data change' (Get-OfflineSelection $root $inventory $delta)
        $inventory.Runtime.ScriptCommandOfflineTests = [string[]]@('unity/external.json')
        Assert-Selection 'reviewed runtime data selects ScriptCommand' (Get-OfflineSelection $root $inventory $delta) @('ScriptCommandOfflineTests')
        $inventory.Runtime.ScriptCommandOfflineTests = [string[]]@()
        Invoke-Git $root reset --hard -q $base
    }


    $category = 'Scope.GitEvents'
    $counts[$category] = 0
    $branchBase = Invoke-Git $root rev-parse HEAD
    Invoke-Git $root checkout -qb pr
    Write-Fixture $root 'docs/only.md' 'PR'
    $pr = Save-Fixture $root 'PR change'
    Invoke-Git $root checkout -q develop
    Write-Fixture $root 'unity/Core/BaseOnly.cs' 'base change'
    $advanced = Save-Fixture $root 'advanced base'
    Invoke-Git $root merge -q --no-ff pr -m 'PR merge'
    $merge = Invoke-Git $root rev-parse HEAD
    $changes = Get-OfflineChanges $root $merge pull_request $pr ''
    Assert-Equal 'PR merge parents' $changes.Parents @($advanced, $pr)
    Assert-Equal 'PR uses advanced first parent' $changes.Base $advanced
    Assert-Equal 'PR docs only despite stale event base' $changes.Paths @('docs/only.md')
    Assert-Selection 'PR docs only' (Get-OfflineSelection $root $inventory $changes)
    Assert-Selection 'old event base would select ScriptCommand' (Get-OfflineSelection $root $inventory (Get-OfflineChanges $root $merge push '' $branchBase)) @('ScriptCommandOfflineTests')
    Assert-Selection 'wrong second parent' (Get-OfflineSelection $root $inventory (Get-OfflineChanges $root $merge pull_request $branchBase '')) @('ScriptCommandOfflineTests', 'BetaOfflineTests') $true $true
    Assert-Rejected 'expected checkout mismatch' { & $scopePath -RepoRoot $root -EventName push -ExpectedSha $pr } 'checkout SHA'
    Assert-Rejected 'missing checkout SHA' { & $scopePath -RepoRoot $root -EventName push } 'checkout SHA'
    foreach ($before in @('', ('0' * 40), 'HEAD^1', ('1' * 40))) {
        Assert-Selection "invalid before $before" (Get-OfflineSelection $root $inventory (Get-OfflineChanges $root $merge push '' $before)) @('ScriptCommandOfflineTests', 'BetaOfflineTests') $true $true
    }
    Assert-Equal 'empty diff' (Get-OfflineChanges $root $merge push '' $merge).Paths.Count 0

    Invoke-Git $root checkout -qb former $branchBase
    Write-Fixture $root 'unity/Core/Old.cs' 'old'
    $old = Save-Fixture $root 'former before'
    Invoke-Git $root checkout -q develop
    $changes = Get-OfflineChanges $root $merge push '' $old
    Assert-Equal 'divergent before contributes deletion' ('unity/Core/Old.cs' -cin $changes.Paths) $true
    $shallow = Join-Path $fixture 'shallow'
    $remote = [uri]::new($root).AbsoluteUri
    Invoke-Git $root clone -q --depth 1 --branch develop $remote $shallow
    $changes = Get-OfflineChanges $shallow $merge push '' $old
    Assert-Equal 'shallow fetch retrieves only before' ('unity/Core/Old.cs' -cin $changes.Paths) $true
    Invoke-Git $shallow remote set-url origin (Join-Path $fixture 'missing-origin')
    Assert-Selection 'shallow fetch failure' (Get-OfflineSelection $root $inventory (Get-OfflineChanges $shallow $merge push '' $branchBase)) @('ScriptCommandOfflineTests', 'BetaOfflineTests') $true $true

    Invoke-Git $root checkout -q former
    $null = [IO.Directory]::CreateDirectory((Join-Path $root 'unity/Moved'))
    Invoke-Git $root mv unity/Core/Old.cs unity/Moved/Old.cs
    $moved = Save-Fixture $root 'move out'
    Assert-Equal 'rename emits both ends' (Get-OfflineChanges $root $moved push '' $old).Paths @('unity/Core/Old.cs', 'unity/Moved/Old.cs')
    Assert-Selection 'move out' (Get-OfflineSelection $root $inventory (Get-OfflineChanges $root $moved push '' $old)) @('ScriptCommandOfflineTests')
    Assert-Selection 'move in' (Get-OfflineSelection $root $inventory (Get-OfflineChanges $root $old push '' $moved)) @('ScriptCommandOfflineTests')

    $blob = Invoke-Git $root rev-parse "$moved`:unity/Moved/Old.cs"
    Add-GitIndexRecord $root '120000' $blob ([Text.Encoding]::UTF8.GetBytes('docs/link.md'))
    $linkTree = Invoke-Git $root write-tree
    $withLink = Invoke-Git $root commit-tree $linkTree -p $moved -m 'synthetic symlink'
    Invoke-Git $root read-tree $moved
    Assert-Selection 'tracked symlink fails safe' (Select-Paths $root (Get-OfflineInventory $root $withLink) $pr365) @('ScriptCommandOfflineTests', 'BetaOfflineTests') $true $true
    Assert-Selection 'removing a symlink fails safe' (Get-OfflineSelection $root $inventory (Get-OfflineChanges $root $moved push '' $withLink)) @('ScriptCommandOfflineTests', 'BetaOfflineTests') $true $true

    $odd = "Odd`nName.cs"
    $oddCommit = New-NameFixtureCommit $root $moved $blob ([Text.Encoding]::UTF8.GetBytes($odd))
    Assert-Equal 'NUL-delimited newline path' (Get-OfflineChanges $root $oddCommit push '' $moved).Paths @("tools/ScriptCommandOfflineTests/$odd")
    Assert-Selection 'newline name in project' (Get-OfflineSelection $root $inventory (Get-OfflineChanges $root $oddCommit push '' $moved)) @('ScriptCommandOfflineTests')
    $invalid = [byte[]]([Text.Encoding]::ASCII.GetBytes('bad-') + [byte]0xff + [Text.Encoding]::ASCII.GetBytes('.cs'))
    $invalidCommit = New-NameFixtureCommit $root $oddCommit $blob $invalid
    Assert-Selection 'invalid UTF-8 changes fail safe' (Get-OfflineSelection $root $inventory (Get-OfflineChanges $root $invalidCommit push '' $oddCommit)) @('ScriptCommandOfflineTests', 'BetaOfflineTests') $true $true
    $readableDiff = Get-OfflineChanges $root $invalidCommit push '' $invalidCommit
    Assert-Equal 'invalid tree with readable diff' $readableDiff.Reason ''
    $selection = Get-OfflineSelection $root (Get-OfflineInventory $root $invalidCommit) $readableDiff
    Assert-Equal 'invalid tree digest is uncomputable' $selection.HarnessState 'uncomputable'
    Assert-Selection 'uncomputable digest selects Harness with readable diff' $selection @() $false $true

    Invoke-Git $root checkout -q develop
    Invoke-Git $root reset --hard -q $base

$category = 'Scope.HarnessReviewedInputs'
    $counts[$category] = 0
    Assert-Equal 'registered fixture digest' $inventory.HarnessDigest $inventory.ReviewedDigest
    $listed = & $scopePath -RepoRoot $root -PrintHarnessInputs | ConvertFrom-Json -AsHashtable
    Assert-Equal 'lists reviewed rules in order' $listed.rules @('tools/Harness/**/*', 'tools/driver.ps1')
    $harnessPath = 'tools/Harness/ScenarioUnity.psm1'
    $harnessBlob = Invoke-Git $root rev-parse "$base`:$harnessPath"
    Assert-Equal 'lists Git input metadata' $listed.files[$harnessPath] "100644 $harnessBlob"
    Assert-Equal 'digest-only output stays a single value' (& $scopePath -RepoRoot $root -PrintHarnessDigest) $inventory.ReviewedDigest
    foreach ($case in @(
        @{ State='match'; Value=$inventory.HarnessDigest; Digest=$inventory.HarnessDigest },
        @{ State='unregistered'; Value=$null; Digest=$inventory.HarnessDigest },
        @{ State='mismatch'; Value=('0' * 64); Digest=$inventory.HarnessDigest },
        @{ State='uncomputable'; Value=$inventory.HarnessDigest; Digest=$null }
    )) {
        $view = $inventory.Clone()
        $view.ReviewedDigest = $case.Value
        $view.HarnessDigest = $case.Digest
        $change = @{ Paths=$pr365; Base=$base; Parents=@(); Reason='' }
        $selection = Get-OfflineSelection $root $view $change
        Assert-Equal 'comparison state' $selection.HarnessState $case.State
        Assert-Selection $case.State $selection @() $false ($case.State -cne 'match')
        $summary = @(Format-OfflineSummary push $base $change $view $selection)
        Assert-Equal 'summary exposes comparison and checkout' ((("Harness reviewed inputs: $($case.State)" -cin $summary)) -and ("Checkout: $base" -cin $summary)) $true
        if ($case.State -ceq 'mismatch') {
            Assert-Equal 'summary shows both digest values' ($summary -cmatch '^Harness (reviewed|computed) digest: ') @(
                "Harness reviewed digest: $($case.Value)", "Harness computed digest: $($case.Digest)")
        }
        $disposition = if ($case.State -ceq 'match') { 'skipped' } else { 'selected' }
        Assert-Equal 'summary exposes disposition' ([bool]($summary -cmatch "^Harness $disposition ")) $true
    }
    foreach ($content in @('# standalone', '# changed standalone')) {
        Write-Fixture $root 'tools/standalone.ps1' $content
        Write-Fixture $root 'tools/standalone.psm1' $content
        $previous = Invoke-Git $root rev-parse HEAD
        $standalone = Save-Fixture $root $content
        $view = Get-OfflineInventory $root $standalone
        $selection = Get-OfflineSelection $root $view (Get-OfflineChanges $root $standalone push '' $previous)
        Assert-Equal "unrelated tools match after $content" $selection.HarnessState 'match'
        Assert-Selection "unrelated tools skip after $content" $selection
    }
    Invoke-Git $root reset --hard -q $base

    foreach ($change in @(
        @{ Path='tools/Harness/ScenarioUnity.psm1'; Code='$root = Join-Path $PSScriptRoot "../.."; Get-Content (Join-Path $root "unity/Packages/manifest.json")'; Data='unity/Packages/manifest.json' },
        @{ Path='tools/driver.ps1'; Code='git -C $Root show HEAD:external/value'; Data='external/value' },
        @{ Path='tools/Harness/ScenarioUnity.psm1'; Code='Get-ChildItem -LiteralPath (Join-Path $root "external") -Recurse'; Data='external/nested/item' }
    )) {
        Write-Fixture $root $change.Path $change.Code
        $changedCode = Save-Fixture $root 'unreviewed new read'
        Write-Fixture $root $change.Data 'external data only'
        $changedData = Save-Fixture $root 'next standalone data change'
        $view = Get-OfflineInventory $root $changedData
        $delta = Get-OfflineChanges $root $changedData push '' $changedCode
        Assert-Equal 'follow-up diff is only external data' $delta.Paths @($change.Data)
        $selection = Get-OfflineSelection $root $view $delta
        Assert-Equal 'digest remains mismatched' $selection.HarnessState 'mismatch'
        Assert-Selection 'follow-up still runs Harness' $selection @() $false $true

        $fixtureManifest.harness.inputs += $change.Data
        Write-Fixture $root $manifestPath (ConvertTo-Json -Depth 8 $fixtureManifest)
        $fixtureManifest.harness.reviewedDigest = (Get-OfflineInventory $root $changedData).HarnessDigest
        Write-Fixture $root $manifestPath (ConvertTo-Json -Depth 8 $fixtureManifest)
        $reviewedHead = Save-Fixture $root 'reviewed external input'
        $view = Get-OfflineInventory $root $reviewedHead
        Assert-Equal 'restored match' (Select-Paths $root $view @('docs/later.md')).HarnessState 'match'
        Assert-Selection 'restored doc skip' (Select-Paths $root $view @('docs/later.md'))
        Assert-Selection 'restored data runs' (Select-Paths $root $view @($change.Data)) @() $false $true
        Invoke-Git $root reset --hard -q $base
        $fixtureManifest.harness.inputs = @('tools/Harness/**/*', 'tools/driver.ps1')
        $fixtureManifest.harness.reviewedDigest = $inventory.HarnessDigest
    }

    foreach ($entry in @(
        @{ Mode='100755'; Path=$harnessPath; State='mismatch' },
        @{ Mode='000000'; Path=$harnessPath; State='mismatch' },
        @{ Mode='100644'; Path='tools/Harness/Added.ps1'; State='mismatch' },
        @{ Mode='120000'; Path=$harnessPath; State='uncomputable' }
    )) {
        $id = if ($entry.Mode -eq '000000') { '0' * 40 } else { $harnessBlob }
        Add-GitIndexRecord $root $entry.Mode $id ([Text.Encoding]::UTF8.GetBytes($entry.Path))
        $tree = Invoke-Git $root write-tree
        $altered = Invoke-Git $root commit-tree $tree -p $base -m 'tree change'
        $view = Get-OfflineInventory $root $altered
        Assert-Equal "changed input $($entry.Mode)" (Select-Paths $root $view @('docs/later.md')).HarnessState $entry.State
        Invoke-Git $root read-tree $base
    }
    Add-GitIndexRecord $root '000000' ('0' * 40) ([Text.Encoding]::UTF8.GetBytes($harnessPath))
    Add-GitIndexRecord $root '100644' $harnessBlob ([Text.Encoding]::UTF8.GetBytes('tools/Harness/Moved.psm1'))
    $tree = Invoke-Git $root write-tree
    $altered = Invoke-Git $root commit-tree $tree -p $base -m 'moved reviewed input'
    Assert-Equal 'move changes digest even with same mode and blob' (Select-Paths $root (Get-OfflineInventory $root $altered) @('docs/later.md')).HarnessState 'mismatch'
    Invoke-Git $root read-tree $base
    # Construct the Git tree directly because Git for Windows can reject this name in its index.
    $newlineName = "Added`nName.ps1"
    $altered = New-NameFixtureCommit $root $base $harnessBlob ([Text.Encoding]::UTF8.GetBytes($newlineName)) -Directory Harness
    Assert-Equal 'newline Harness path exists in the fixture diff' (Get-OfflineChanges $root $altered push '' $base).Paths @("tools/Harness/$newlineName")
    $view = Get-OfflineInventory $root $altered
    Assert-Equal 'newline name changes the reviewed inventory' ($view.HarnessDigest -cne $inventory.ReviewedDigest) $true

    $category = 'Scope.CheckJobsAndOutputs'
    $counts[$category] = 0
    foreach ($row in $matching.Entries | Where-Object { $_['group'] }) {
        Assert-Equal 'grouped jobs use ordered matrix rows' ($row -is [Collections.Specialized.OrderedDictionary]) $true
        Assert-Equal 'grouped job name lists the project before the group' @($row.Keys) @('project', 'group')
    }
    foreach ($path in @('tools/UnityNullAnalyzer/Tests/Probe.cs', 'tools/UnityNullAnalyzer/global.json',
        'unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll', 'unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll.meta')) {
        Assert-CheckoutSelection $path @($path) @() $true
    }
    foreach ($path in @('tools/Harness/ScenarioUnity.psm1', 'tools/Harness/tests/Harness.Tests.ps1', "tools/Harness/Added`nName.ps1",
            'tools/Workflow/WindowsStoreRoot.psm1', 'tools/run-tests.ps1', 'tools/s43d-base-selection.ps1',
            'tools/s43b-lan-server.ps1', 'tools/content-acquire-request.ps1', 'tools/path-budget.json')) {
        Assert-CheckoutSelection $path @($path) @() $false $true
    }
    foreach ($path in @('tools/unit-closure.ps1', 'tools/unrelated.ps1', 'tools/unrelated.psm1', 'tools/DebugStudio/src/Changed.cs')) {
        Assert-CheckoutSelection $path @($path)
    }
    Assert-CheckoutSelection 'similar paths do not match' @('tools/HarnessElse/new.psm1', 'tools/path-budget.json.md', 'unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll.example')
    foreach ($path in @('.lfsconfig', '.gitmodules', 'unity/.gitattributes', '.github/workflows/offline-checks.yml', 'tools/offline-test-inputs.ps1', 'tools/offline-test-scope.tests.ps1', 'tools/offline-test-scope.ps1')) {
        Assert-CheckoutSelection $path @($path) $all $true $true
    }

    $env:GITHUB_OUTPUT = Join-Path $fixture 'outputs'
    $env:GITHUB_STEP_SUMMARY = Join-Path $fixture 'summary'
    $null = & $scopePath -RepoRoot $root -EventName push -ExpectedSha $base -PushBefore $base 6>$null
    $written = ConvertFrom-StringData -StringData ([IO.File]::ReadAllText($env:GITHUB_OUTPUT))
    $env:OFFLINE_MATRIX = $written.matrix
    $env:RUN_ANALYZER = $written.analyzer
    $env:RUN_HARNESS = $written.harness
    & $scopePath -CheckOutputs
    Assert-Equal 'real step JSON size' (ConvertFrom-Json $written.matrix).count 0
    Assert-Equal 'real step flags' @($written.analyzer, $written.harness) @('false', 'false')
    Assert-Equal 'real step summary records checkout' ([IO.File]::ReadAllText($env:GITHUB_STEP_SUMMARY).Contains("Checkout: $base")) $true
    foreach ($value in @('', '{"matrix":[],"count":1}', '{"matrix":{},"count":0}', '{"matrix":[{"project":"../BadOfflineTests"}],"count":1}')) {
        $env:OFFLINE_MATRIX = $value
        Assert-Rejected 'exit 0 but emitted missing/invalid matrix' { & $scopePath -CheckOutputs } 'matrix output|matrix row|JSON'
    }
    $env:OFFLINE_MATRIX = $written.matrix
    foreach ($value in @('', 'False', 'TRUE', ' false', 'no')) {
        $env:RUN_ANALYZER = $value
        Assert-Rejected 'requires exact Analyzer step flag' { & $scopePath -CheckOutputs } 'step output'
        $env:RUN_ANALYZER = $written.analyzer
        $env:RUN_HARNESS = $value
        Assert-Rejected 'requires exact Harness step flag' { & $scopePath -CheckOutputs } 'step output'
        $env:RUN_HARNESS = $written.harness
    }

    $yaml = [IO.File]::ReadAllText((Join-Path $repo '.github/workflows/offline-checks.yml')).Replace("`r`n", "`n")
    $job = @{}
    foreach ($block in [regex]::Matches($yaml, '(?ms)^  ([a-z-]+):\n(.*?)(?=^  [a-z-]+:\n|\z)')) {
        $job[$block.Groups[1].Value] = $block.Groups[2].Value
    }
    $scope = $job['offline-test-scope']
    $audit = $job['audit']
    $dotnet = $job['dotnet-offline-tests']
    foreach ($line in @(
        '    outputs:', '      matrix: ${{ steps.scope.outputs.matrix }}', '      analyzer: ${{ steps.scope.outputs.analyzer }}',
        '      harness: ${{ steps.scope.outputs.harness }}', '          OFFLINE_MATRIX: ${{ steps.scope.outputs.matrix }}',
        '          RUN_ANALYZER: ${{ steps.scope.outputs.analyzer }}', '          RUN_HARNESS: ${{ steps.scope.outputs.harness }}',
        '        run: pwsh -NoProfile -File ./tools/offline-test-scope.ps1 -CheckOutputs'
    )) { Assert-Equal "workflow required line $line" ($line -cin ($scope -split "`n")) $true }
    Assert-Equal 'scope uses event fields separately' ($scope.Contains('EXPECTED_SHA: ${{ github.sha }}') -and
        $scope.Contains('PR_HEAD: ${{ github.event.pull_request.head.sha }}') -and $scope.Contains('PUSH_BEFORE: ${{ github.event.before }}')) $true
    Assert-Equal 'scope validation must succeed' ($scope -cnotmatch '(?m)continue-on-error|^\s*if:') $true
    Assert-Equal 'matrix condition reaches strategy for missing output or positive count' @(
        $dotnet -csplit "`n" -cmatch '^    if:'
    ) @("    if: needs.offline-test-scope.outputs.matrix == '' || fromJSON(needs.offline-test-scope.outputs.matrix).count > 0")
    Assert-Equal 'matrix strategy parses the output without an empty fallback' (
        $dotnet -csplit "`n" -ccontains '        include: ${{ fromJSON(needs.offline-test-scope.outputs.matrix).matrix }}') $true
    foreach ($line in @(
        '          OFFLINE_PROJECT: ${{ matrix.project }}', '          OFFLINE_GROUP: ${{ matrix.group }}',
        '          $arguments = @(''run'', ''-c'', ''Release'', ''--project'', "tools/$env:OFFLINE_PROJECT/$env:OFFLINE_PROJECT.csproj")',
        '          if ($env:OFFLINE_GROUP) { $arguments += @(''--'', ''--group'', $env:OFFLINE_GROUP) }',
        '          dotnet @arguments'
    )) { Assert-Equal "workflow .NET argument contract $line" ($line -cin ($dotnet -split "`n")) $true }
    foreach ($pair in @(@('unity-null-analyzer','analyzer'), @('harness-tests','harness'))) {
        Assert-Equal "only explicit false skips $($pair[1])" ($job[$pair[0]] -csplit "`n" -ccontains "    if: needs.offline-test-scope.outputs.$($pair[1]) != 'false'") $true
    }
    foreach ($name in @('unity-null-analyzer', 'harness-tests', 'dotnet-offline-tests')) {
        Assert-Equal "$name independent of audit failure" @($job[$name] -csplit "`n" -cmatch '^    needs:') @('    needs: offline-test-scope')
    }
    $condition = '        if: ${{ !cancelled() && steps.checkout.outcome == ''success'' }}'
    $suiteIndex = $audit.IndexOf('name: Offline test scope tests', [StringComparison]::Ordinal)
    Assert-Equal 'suite follows audits and is enabled after successful checkout' (
        $audit.Contains("id: checkout") -and
        $suiteIndex -gt $audit.IndexOf('Docs audit', [StringComparison]::Ordinal) -and
        $audit.Substring($suiteIndex).Contains("$condition`n        timeout-minutes: 5")
    ) $true

    Assert-Equal 'audit failure remains a workflow failure' ($audit -cnotmatch 'continue-on-error') $true
    foreach ($result in @(@($false, 'success', 'failure', $true), @($false, 'failure', 'failure', $false), @($true, 'success', 'success', $false))) {
        $cancelled, $checkout, $priorAudit, $expected = $result
        Assert-Equal "audit suite condition $cancelled/$checkout/$priorAudit" (-not $cancelled -and $checkout -ceq 'success') $expected
    }

    foreach ($entry in $counts.GetEnumerator()) { Write-Host "$($entry.Key): $($entry.Value) passed" }
    Write-Host "offline-test-scope: $(($counts.Values | Measure-Object -Sum).Sum) assertions passed"
}
finally {
    $safeRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    $full = [IO.Path]::GetFullPath($fixture)
    if (-not $full.StartsWith($safeRoot, 'OrdinalIgnoreCase') -or -not ([IO.Path]::GetFileName($full)).StartsWith('osm-offline-scope-', 'Ordinal')) {
        throw 'Refusing to clean a path outside the fixture'
    }
    Remove-Item -LiteralPath $full -Recurse -Force
}

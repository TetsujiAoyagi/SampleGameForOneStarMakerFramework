<#
.SYNOPSIS
    AssetManagement（U-A）と BuildSystem（U-B）を、それぞれ単独で使う形のソース集合が、OneStarMaker の他の部分なしでコンパイルできるかを調べる。
.DESCRIPTION
    U-A: Runtime の AssetManagement・AssetDescriptions・AssetBuildContracts の全 .cs。
    U-B: Runtime の BuildContent・AssetBuildContracts の全 .cs と、Editor の Build/Selection・Materialization・Content。
    Runtime の集合には名指しの除外を設けない。除外できると、集合の外への依存を file の除外で隠せるため。
    Materialization だけは、OSM の SceneResource と起動 Scene を読む file を $osmMaterialization で除く（OSM 固有で、単独では使わない）。

    Unity 同梱の csc で、この checkout の OneStarMaker の DLL を渡さずにコンパイルする。集合の外の型を参照すれば失敗する。
    U-B は DLL を分け、後の DLL には、この実行が同じ集合から作った前の DLL だけを渡す。
    同じ asmdef の中の参照なので、Unity のコンパイルはこの依存の戻りを止めない。集合か、集合に触れる接続を変えたら流す。

    U-A の define は集合の中の #if が見る 3 通り（Editor、Player、Scene の load の幅の測定用 Player）、U-B の Runtime は Editor と Player。
    U-B の Editor の 3 つは Editor だけ。全部で 8 つのコンパイルが成功した時だけ合格。
    Editor は Windows の Editor の define で見る（UNITY_EDITOR_WIN の区間も入る）。ほかの OS の Editor だけの区間は見ない。
    `using` の検索で代えないのは、親の namespace から `using` なしで解決される参照を見逃すため。

    package の DLL は unity/Library/ScriptAssemblies から取る。Unity で一度開いた checkout にだけ在るので、
    無ければ検査せずに失敗する。CI には Unity が無いので、手元で流す。
.PARAMETER UnityRoot
    ProjectVersion.txt の版を探す Unity インストール親ディレクトリ。
.PARAMETER ScriptAssemblies
    package の DLL の取得元。既定はこの checkout の unity/Library/ScriptAssemblies。
.PARAMETER OutputRoot
    保存先の親ディレクトリ。既定はリポジトリ直下 TestResults/unit-closure。呼び出しごとに新しいディレクトリを作る。
.OUTPUTS
    コンパイルごとの入力の一覧、全入力の SHA-256、コマンド、終了コード、診断を result.json と <名前>/ の .rsp / .log に残す。
    exit 0 = 8 つとも成功。exit 1 = 1 つ以上失敗、前の DLL が無くてコンパイルできない、または検査できない。
.EXAMPLE
    pwsh tools/unit-closure.ps1
#>
[CmdletBinding()]
param(
    [string]$UnityRoot = 'D:\UnityEditor',
    [string]$ScriptAssemblies = '',
    [string]$OutputRoot = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/UnityProcess.psm1') -Force

$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$scripts = Join-Path $repo 'unity/Assets/OneStarMaker/Scripts'
$editorDlls = 'UnityEngine*.dll', 'UnityEditor*.dll'
$playerDlls = @('UnityEngine*.dll')
# Editor の条件は 1 か所で決める。単位ごとに書くと、#if が増えた時に、その区間が黙って検査から漏れる。
$editorDefine = 'UNITY_EDITOR;UNITY_EDITOR_WIN'
$assetPackages = 'UniTask', 'UniTask.Addressables', 'Unity.Addressables', 'Unity.ResourceManager'
$assetFolders = 'Runtime/AssetManagement', 'Runtime/AssetDescriptions', 'Runtime/AssetBuildContracts'
$buildFolders = 'Runtime/BuildContent', 'Runtime/AssetBuildContracts'

# OSM の SceneResource の宣言と起動 Scene を、BuildSystem の入力へ写す側。単独で使う人は自分の入力を写すので、集合に含めない。
$osmMaterialization = 'BootstrapAssetReader.cs', 'BootstrapAssets.cs', 'BootstrapComposer.cs', 'ScenePayloadMappingPolicy.cs',
    'SceneResourceBuildPreparation.cs', 'SceneResourceContentMaterializer.cs', 'SceneResourceUnitLayout.cs'

# Runtime の AssemblyInfo は集合の外に在り、test と OSM の Editor へも internal を開く。ここでは、BuildSystem の中の DLL に要る物だけを開く。
$runtimeFriend = 'OneStarMaker.Build.Content'

# Assembly は出力の名前。InternalsVisibleTo が名前で相手を決めるので、U-B は実際の asmdef と同じ名前で作る。
# Needs は、先に作る同じ実行の中の DLL。
function New-Unit([string]$Name, [string]$Assembly, [string[]]$Folders, [string]$Define, [string[]]$Unity, [string[]]$Packages,
    [string[]]$Exclude = @(), [string]$Friend = '', [string[]]$Needs = @()) {
    [pscustomobject]@{ Name = $Name; Assembly = $Assembly; Folders = $Folders; Define = $Define; Unity = $Unity; Packages = $Packages
        Exclude = $Exclude; Friend = $Friend; Needs = $Needs }
}
$units = @(
    New-Unit 'U-A.Editor' 'U-A' $assetFolders $editorDefine $editorDlls $assetPackages
    New-Unit 'U-A.Player' 'U-A' $assetFolders '' $playerDlls $assetPackages
    New-Unit 'U-A.PlayerWidth' 'U-A' $assetFolders 'OSM_SCENE_LOAD_WIDTH_MEASUREMENT' $playerDlls $assetPackages
    New-Unit 'U-B.Runtime.Editor' 'OneStarMaker.Runtime' $buildFolders $editorDefine $editorDlls 'UniTask' -Friend $runtimeFriend
    New-Unit 'U-B.Runtime.Player' 'OneStarMaker.Runtime' $buildFolders '' $playerDlls 'UniTask' -Friend $runtimeFriend
    New-Unit 'U-B.Selection' 'OneStarMaker.Build.Selection' 'Editor/Build/Selection' $editorDefine $editorDlls @()
    New-Unit 'U-B.Materialization' 'OneStarMaker.Build.Materialization' 'Editor/Build/Materialization' $editorDefine $editorDlls @() `
        -Exclude $osmMaterialization -Needs 'U-B.Runtime.Editor', 'U-B.Selection'
    New-Unit 'U-B.Content' 'OneStarMaker.Build.Content' 'Editor/Build/Content' $editorDefine $editorDlls @() `
        -Needs 'U-B.Runtime.Editor', 'U-B.Selection', 'U-B.Materialization'
)

function Get-RequiredFile([string]$Path) {
    if (-not [IO.File]::Exists($Path)) { throw "検査に要る file がありません: $Path" }
    return [IO.Path]::GetFullPath($Path)
}

function Get-InputRecord([string]$Path) {
    [ordered]@{ path = $Path.Replace('\', '/'); sha256 = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }
}

$version = Get-UnityRequestedVersion (Join-Path $repo 'unity')
$data = Join-Path $UnityRoot "$version/Editor/Data"
$dotnet = Get-RequiredFile (Join-Path $data 'DotNetSdk/dotnet.exe')
$compilers = @(Get-ChildItem -Path (Join-Path $data 'DotNetSdk/sdk/*/Roslyn/bincore/csc.dll') -File)
if ($compilers.Count -ne 1) { throw "Unity 同梱の csc が 1 つに決まりません（$($compilers.Count) 件）: $data" }
$compiler = $compilers[0].FullName
if (-not $ScriptAssemblies) { $ScriptAssemblies = Join-Path $repo 'unity/Library/ScriptAssemblies' }

$netstandard = Get-RequiredFile (Join-Path $data 'NetStandard/ref/2.1.0/netstandard.dll')
if (-not $OutputRoot) { $OutputRoot = Join-Path $repo 'TestResults/unit-closure' }
$output = [IO.Path]::GetFullPath((Join-Path $OutputRoot ([guid]::NewGuid().ToString('N'))), $PWD.Path)
[void][IO.Directory]::CreateDirectory($output)

function Get-UnitSource($Unit) {
    $files = @(foreach ($folder in $Unit.Folders) {
        $path = Join-Path $scripts $folder
        if (-not [IO.Directory]::Exists($path)) { throw "集合のフォルダがありません: $path" }
        $found = @([IO.Directory]::GetFiles($path, '*.cs', [IO.SearchOption]::AllDirectories))
        if ($found.Count -eq 0) { throw "集合のフォルダに .cs がありません: $path" }
        $found
    })
    # 除外の名前が実在しないのは、改名か移動の後で一覧が古い印。黙って通すと、除外の意味が変わる。
    foreach ($name in $Unit.Exclude) {
        if (@($files | Where-Object { [IO.Path]::GetFileName($_) -eq $name }).Count -ne 1) { throw "$($Unit.Name): 除外する file が 1 つに決まりません: $name" }
    }
    @($files | Where-Object { [IO.Path]::GetFileName($_) -notin $Unit.Exclude } | Sort-Object)
}

function New-Job($Unit, [string[]]$Built) {
    $references = @($netstandard) + @($Unit.Packages | ForEach-Object { Get-RequiredFile (Join-Path $ScriptAssemblies "$_.dll") })
    foreach ($pattern in $Unit.Unity) {
        $found = @(Get-ChildItem -Path (Join-Path $data "Managed/UnityEngine/$pattern") -File)
        if ($found.Count -eq 0) { throw "Unity の参照 DLL がありません: $pattern" }
        $references += $found.FullName
    }
    # checkout の path にも OneStarMaker の語が入るので、file 名だけで見る。この実行が作った DLL は、この後に足す。
    $forbidden = @($references | Where-Object { [IO.Path]::GetFileName($_) -like '*OneStarMaker*' })
    if ($forbidden.Count -gt 0) { throw "OneStarMaker の DLL を渡そうとしました: $($forbidden -join ', ')" }
    $references += $Built

    $folder = Join-Path $output $Unit.Name
    [void][IO.Directory]::CreateDirectory($folder)
    $sources = @(Get-UnitSource $Unit)
    $generated = @()
    if ($Unit.Friend) {
        $generated = @(Join-Path $folder 'Friend.cs')
        [IO.File]::WriteAllText($generated[0], "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(`"$($Unit.Friend)`")]`n")
    }
    $dll = Join-Path $folder "$($Unit.Assembly).dll"
    # 9.0 は Unity が OneStarMaker.Runtime をコンパイルする時の値。LangVersion.props の 10.0 は IDE 用で、使うと Unity が拒む構文を通す。
    $arguments = @('-target:library', '-nullable:enable', '-langversion:9.0', '-nostdlib+', '-nologo', '-utf8output', '-preferreduilang:en-US', "-out:`"$dll`"")
    if ($Unit.Define) { $arguments += "-define:$($Unit.Define)" }
    $arguments += $references | ForEach-Object { "-r:`"$_`"" }
    $arguments += @($sources) + $generated | ForEach-Object { "`"$_`"" }
    $response = Join-Path $folder 'compile.rsp'
    [IO.File]::WriteAllLines($response, [string[]]$arguments)
    [pscustomobject]@{ Unit = $Unit; Dll = $dll; Sources = $sources; Generated = $generated; References = $references; Response = $response }
}

# 互いに待たない物を並べ、要る DLL が揃った物から次の組で流す。要る DLL を作れなかった物は、流さずに失敗とする。
$jobs = @()
$results = @()
$dlls = @{}
$remaining = $units
while ($remaining.Count -gt 0) {
    $ready = @($remaining | Where-Object { @($_.Needs | Where-Object { -not $dlls.ContainsKey($_) }).Count -eq 0 })
    if ($ready.Count -eq 0) {
        foreach ($unit in $remaining) {
            $missing = @($unit.Needs | Where-Object { -not $dlls.ContainsKey($_) })
            $results += [ordered]@{ unit = $unit.Name; define = $unit.Define; command = @(); exitCode = $null
                errors = @("not compiled: $($missing -join ', ') was not built"); warnings = @(); sourceCount = 0; sources = @(); generated = @(); references = @() }
        }
        break
    }
    $batch = @($ready | ForEach-Object { New-Job $_ @($_.Needs | ForEach-Object { $dlls[$_] }) })
    $jobs += $batch
    $finished = @($batch | ForEach-Object -ThrottleLimit 4 -Parallel {
        [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
        $lines = @(& $using:dotnet exec $using:compiler /noconfig "@$($_.Response)" 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
        [IO.File]::WriteAllLines([IO.Path]::ChangeExtension($_.Response, '.log'), [string[]]$lines)
        $diagnostics = @($lines | Where-Object { $_ -match '\b(?:error|warning) CS\d+' } | Select-Object -Unique)
        [ordered]@{
            unit = $_.Unit.Name
            define = $_.Unit.Define
            command = @($using:dotnet, 'exec', $using:compiler, '/noconfig', "@$($_.Response)")
            exitCode = $code
            errors = @($diagnostics | Where-Object { $_ -match '\berror CS\d+' })
            warnings = @($diagnostics | Where-Object { $_ -match '\bwarning CS\d+' })
            sourceCount = $_.Sources.Count
            sources = @($_.Sources)
            generated = @($_.Generated)
            references = @($_.References)
        }
    })
    $results += $finished
    foreach ($job in $batch) {
        $result = $finished | Where-Object { $_.unit -eq $job.Unit.Name }
        if ($result.exitCode -eq 0 -and [IO.File]::Exists($job.Dll)) { $dlls[$job.Unit.Name] = $job.Dll }
    }
    $remaining = @($remaining | Where-Object { $_.Name -notin $ready.Name })
}
$results = @($results | Sort-Object { $_.unit })

$passed = $results.Count -eq $units.Count -and @($results | Where-Object { $_.exitCode -ne 0 }).Count -eq 0
$head = & git -C $repo rev-parse HEAD
$dirty = @(& git -C $repo status --porcelain -- unity/Assets/OneStarMaker/Scripts tools/unit-closure.ps1)
$record = [ordered]@{
    schemaVersion = 2
    status = $passed ? 'passed' : 'failed'
    unityVersion = $version
    head = $head
    uncommitted = $dirty
    compiler = Get-InputRecord $compiler
    sources = @($jobs.Sources | Sort-Object -Unique | ForEach-Object { Get-InputRecord $_ })
    references = @($jobs.References | Sort-Object -Unique | ForEach-Object { Get-InputRecord $_ })
    results = $results
}
$resultPath = Join-Path $output 'result.json'
[IO.File]::WriteAllText($resultPath, ($record | ConvertTo-Json -Depth 6))

foreach ($result in $results) {
    Write-Output "$($result.unit): exit=$($result.exitCode) sources=$($result.sourceCount) errors=$($result.errors.Count) warnings=$($result.warnings.Count)"
    $result.errors | Select-Object -First 20 | ForEach-Object { Write-Output "  $_" }
}
Write-Output "UNIT_CLOSURE_RESULT $resultPath"
exit ($passed ? 0 : 1)

<#
.SYNOPSIS
    AssetManagement を単独で使う形のソース集合が、OneStarMaker の他の部分なしでコンパイルできるかを調べる。
.DESCRIPTION
    対象は Runtime の AssetManagement・AssetDescriptions・AssetBuildContracts の全 .cs。名指しの除外は設けない。
    Unity 同梱の csc で、OneStarMaker の DLL を渡さずにコンパイルする。集合の外の型を参照すれば失敗する。
    同じ asmdef の中の参照なので、Unity のコンパイルはこの依存の戻りを止めない。集合か、集合に触れる接続を変えたら流す。

    define は集合の中の #if が見る 3 通り（Editor、Player、Scene の load の幅の測定用 Player）で、3 つとも成功した時だけ合格。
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
    全入力の一覧と SHA-256、コマンド、終了コード、診断を result.json と <define>.rsp / <define>.log に残す。
    exit 0 = 3 つとも成功。exit 1 = 1 つ以上失敗、または検査できない。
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
$runtime = Join-Path $repo 'unity/Assets/OneStarMaker/Scripts/Runtime'
$unit = 'AssetManagement', 'AssetDescriptions', 'AssetBuildContracts'
$packages = 'UniTask', 'UniTask.Addressables', 'Unity.Addressables', 'Unity.ResourceManager'
$conditions = @(
    [pscustomobject]@{ Name = 'Editor'; Define = 'UNITY_EDITOR'; Unity = 'UnityEngine*.dll', 'UnityEditor*.dll' }
    [pscustomobject]@{ Name = 'Player'; Define = ''; Unity = @('UnityEngine*.dll') }
    [pscustomobject]@{ Name = 'PlayerWidth'; Define = 'OSM_SCENE_LOAD_WIDTH_MEASUREMENT'; Unity = @('UnityEngine*.dll') }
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

$sources = @(foreach ($folder in $unit) {
    $path = Join-Path $runtime $folder
    if (-not [IO.Directory]::Exists($path)) { throw "集合のフォルダがありません: $path" }
    $files = @([IO.Directory]::GetFiles($path, '*.cs', [IO.SearchOption]::AllDirectories))
    if ($files.Count -eq 0) { throw "集合のフォルダに .cs がありません: $path" }
    $files
}) | Sort-Object
$common = @(Get-RequiredFile (Join-Path $data 'NetStandard/ref/2.1.0/netstandard.dll')) +
    @($packages | ForEach-Object { Get-RequiredFile (Join-Path $ScriptAssemblies "$_.dll") })

if (-not $OutputRoot) { $OutputRoot = Join-Path $repo 'TestResults/unit-closure' }
$output = [IO.Path]::GetFullPath((Join-Path $OutputRoot ([guid]::NewGuid().ToString('N'))), $PWD.Path)
[void][IO.Directory]::CreateDirectory($output)

$jobs = foreach ($condition in $conditions) {
    $unityReferences = @($condition.Unity | ForEach-Object {
        $found = @(Get-ChildItem -Path (Join-Path $data "Managed/UnityEngine/$_") -File)
        if ($found.Count -eq 0) { throw "Unity の参照 DLL がありません: $_" }
        $found.FullName
    })
    $references = @($common + $unityReferences)
    # checkout の path にも OneStarMaker の語が入るので、file 名だけで見る。
    $forbidden = @($references | Where-Object { [IO.Path]::GetFileName($_) -like '*OneStarMaker*' })
    if ($forbidden.Count -gt 0) { throw "OneStarMaker の DLL を渡そうとしました: $($forbidden -join ', ')" }
    # 9.0 は Unity が OneStarMaker.Runtime をコンパイルする時の値。LangVersion.props の 10.0 は IDE 用で、使うと Unity が拒む構文を通す。
    $arguments = @('-target:library', '-nullable:enable', '-langversion:9.0', '-nostdlib+', '-nologo', '-utf8output', '-preferreduilang:en-US',
        "-out:`"$(Join-Path $output "$($condition.Name).dll")`"")
    if ($condition.Define) { $arguments += "-define:$($condition.Define)" }
    $arguments += $references | ForEach-Object { "-r:`"$_`"" }
    $arguments += $sources | ForEach-Object { "`"$_`"" }
    $response = Join-Path $output "$($condition.Name).rsp"
    [IO.File]::WriteAllLines($response, [string[]]$arguments)
    [pscustomobject]@{ Condition = $condition; References = $references; Response = $response }
}

$results = @($jobs | ForEach-Object -ThrottleLimit 3 -Parallel {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    $lines = @(& $using:dotnet exec $using:compiler /noconfig "@$($_.Response)" 2>&1 | ForEach-Object { "$_" })
    $code = $LASTEXITCODE
    [IO.File]::WriteAllLines([IO.Path]::ChangeExtension($_.Response, '.log'), [string[]]$lines)
    $diagnostics = @($lines | Where-Object { $_ -match '\b(?:error|warning) CS\d+' } | Select-Object -Unique)
    [ordered]@{
        condition = $_.Condition.Name
        define = $_.Condition.Define
        command = @($using:dotnet, 'exec', $using:compiler, '/noconfig', "@$($_.Response)")
        exitCode = $code
        errors = @($diagnostics | Where-Object { $_ -match '\berror CS\d+' })
        warnings = @($diagnostics | Where-Object { $_ -match '\bwarning CS\d+' })
        references = @($_.References)
    }
} | Sort-Object { $_.condition })

$passed = $results.Count -eq $conditions.Count -and @($results | Where-Object { $_.exitCode -ne 0 }).Count -eq 0
$head = & git -C $repo rev-parse HEAD
$dirty = @(& git -C $repo status --porcelain -- unity/Assets/OneStarMaker/Scripts/Runtime tools/unit-closure.ps1)
$record = [ordered]@{
    schemaVersion = 1
    status = $passed ? 'passed' : 'failed'
    unityVersion = $version
    head = $head
    uncommitted = $dirty
    compiler = Get-InputRecord $compiler
    sources = @($sources | ForEach-Object { Get-InputRecord $_ })
    references = @($jobs.References | Sort-Object -Unique | ForEach-Object { Get-InputRecord $_ })
    results = $results
}
$resultPath = Join-Path $output 'result.json'
[IO.File]::WriteAllText($resultPath, ($record | ConvertTo-Json -Depth 6))

foreach ($result in $results) {
    Write-Output "$($result.condition): exit=$($result.exitCode) sources=$($sources.Count) errors=$($result.errors.Count) warnings=$($result.warnings.Count)"
    $result.errors | Select-Object -First 20 | ForEach-Object { Write-Output "  $_" }
}
Write-Output "UNIT_CLOSURE_RESULT $resultPath"
exit ($passed ? 0 : 1)

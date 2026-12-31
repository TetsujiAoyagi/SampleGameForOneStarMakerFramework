#requires -Version 7.0
<#
.SYNOPSIS
    AGENTS.md の常時契約のうち、機械で判定できるものだけを検査する。

.DESCRIPTION
    Phase B は必要なら Editor を起動しコンパイル確認できるが、常に行うとは限らない。
    コンパイラが捕まえる違反も、確認しなければ発見が Phase C まで遅れる。
    その遅れを埋めるのがこのスクリプトで、狙いは条文を増やすことではなく、
    AGENTS.md 側の「読んで守る」条文を「書いたら弾かれる」に置き換えて
    常時契約の本数を増やさずに済ませること。

    したがって、人間のレビューでしか判定できない契約は対象にしない。
    責務配置、寿命スコープの妥当性、asmdef 参照の追加可否、UpdateSystem への
    登録漏れ、参照 0 の削除可否は、どれも設計判断なので Phase A / C に残す。

      検査1  #nullable enable が無い          差分に入った Unity側 .cs    → エラー
      検査2  record 宣言                      Unity側 .cs 全体            → エラー
      検査3  テストの実時間待ち               Task.Delay / Thread.Sleep   → エラー
      検査4  SceneState の14値と順序          減らす・並べ替えるを禁止    → エラー
      検査5  Runtime アセンブリの Editor 依存 asmdef 単位で判定           → エラー
      検査6  GetInstanceID()                  Unity 6.5 で CS0619         → エラー
      検査7  公開面への ZLogger 型漏れ        判断が要るので              → 警告
      検査8  生成証拠の Git 追加            適用 task の base..HEAD と index → エラー
      検査9  repo 相対 path の予算超過        tracked + 未追跡の非 ignore → エラー
      検査10 Build の friend assembly         Selection / Materialization → エラー
      検査11 core が VCS を知らない           Runtime / Play / Build      → エラー

    検査8 は -HarnessTask を渡した適用作業だけが対象。途中 commit で足して後から
    消した証拠も、commit ごとの追加として残る。未指定の通常検査は not-applicable
    とし、その緑を適用作業の合格根拠に流用させない。

    検査9 の予算（R と vendor の allowlist）の正本は tools/path-budget.json だけ。判定は
    tools/Harness/PathBudget.psm1 にあり、run-tests.ps1 の起動前検査と同じ関数を使う。
    正本の欠落・不正は、検査を飛ばして緑にせずエラーにする。

    検査11 は、VCS の実行 file（git・svn・p4・hg）を指す文字列と SDK の参照を見る。注釈は見ない。
    範囲は OneStarMaker の Runtime/・Editor/Play/・Editor/Build/ で、build の表示名のために git を起動する
    Editor/Build/Variants/ だけを外す。版と Content を結ぶのは core の外の道具（tools/ContentPin）の責務。

    検査1 だけが差分限定。未対応の既存ファイルが残っており（一括整備は別スライス）、
    全体検査にすると常時赤になって他の検査ごと無視されるため。
    「既存から外さない」側は、外したファイルが差分に入る以上、同じ検査で捕まる。

    検査対象は、作業ツリーに実在する追跡済み・未追跡ファイルの両方。Phase B が
    commit / stage より前に実行しても、新規 .cs、.asmdef、.asmref を検査へ含める。
    HEAD から削除・rename された旧パスは、現在の作業ツリーには無いので対象外。

    検査2 と 検査6 は Unity のコンパイラも捕まえる。それでも入れているのは
    Editor のコンパイル確認を行わない場合にも早く発見するため。実測でどちらも Phase C まで
    生き残った実績がある（record は IsExternalInit が無くプロジェクト全体が
    コンパイル不能、GetInstanceID は obsolete-as-error で CS0619）。
    どちらも静的レビューでは指摘が出ない種類の違反。

    意図的に対象外：
      - Unity の偽 null（`== null` を使う契約）。静的型で判定できる式は
        tools/UnityNullAnalyzer の Roslyn 診断が担当する。対象外の同一性比較や
        局所抑制の妥当性は Phase C の目視に残す。
      - UniTask.Delay を使ったテストの待機。実質は Task.Delay と同じ失敗だが、
        AGENTS.md の条文は Task.Delay / Thread.Sleep しか禁じていない。
        条文に無いものをここで足すと、正本が2箇所になって腐る。
      - PR の base が develop か。ここは git の状態ではなく GitHub 側の属性。

    exit 0 = エラー 0 件。警告は exit code に影響しない。

.PARAMETER Root
    検査対象のリポジトリルート。既定はこのスクリプトの親の親。

.PARAMETER BaseRef
    検査1 の差分の基点。既定は origin/develop、無ければ develop。
    解決できない場合、検査1 を飛ばして緑にはせず、エラーとして報告する。

.EXAMPLE
    pwsh tools/contract-audit.ps1
.EXAMPLE
    pwsh tools/contract-audit.ps1 -BaseRef origin/main
#>
[CmdletBinding()]
param(
    [string]$Root = (Split-Path -Parent (Split-Path -Parent $PSCommandPath)),
    [string]$BaseRef = '',
    [string]$HarnessTask = ''
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path (Join-Path $Root '.git'))) {
    Write-Error "git リポジトリではない: $Root"
}

$errors = @()
$warnings = @()
$harnessAudit = [ordered]@{ Applicable = $false; CheckedCommits = 0; CheckedIndex = 0; Rejected = 0; Base = $null; Head = $null }

# 適用作業のときだけ、凍結 base から HEAD までと index の追加を検査する。
# 呼び出し側が別の -BaseRef を渡しても、承認済み仕様の base へ寄せてから見る。
if ($HarnessTask) {
    Import-Module (Join-Path $PSScriptRoot 'Harness/RecordStore.psm1') -Force
    Import-Module (Join-Path $PSScriptRoot 'Harness/GatePolicy.psm1') -Force
    Import-Module (Join-Path $PSScriptRoot 'Harness/Adapters/LocalChecks.psm1') -Force
    $taskDirectory = Get-TaskDirectory $Root $HarnessTask
    $current = Read-Current $taskDirectory
    $specRecord = Read-Record $taskDirectory 'specifications' $current.specId
    $spec = $specRecord.content
    Assert-ApprovedSpec $HarnessTask $spec
    if ($BaseRef -and $BaseRef -cne $spec.base) { throw '-BaseRefがA3固定baseと異なります。' }
    $BaseRef = $spec.base
    $headSha = (& git -C $Root rev-parse HEAD).Trim()
    [void](Get-GitScope $Root $spec.base $headSha)
    $harnessAudit.Applicable = $true
    $harnessAudit.Base = $spec.base
    $harnessAudit.Head = $headSha
    $additions = Find-GeneratedEvidenceAdds $Root $spec.base $headSha
    $harnessAudit.CheckedCommits = $additions.commits
    $harnessAudit.CheckedIndex = $additions.indexAdds
    foreach ($finding in $additions.findings) {
        $errors += "[検査8] $($finding.source) が生成証拠をGitへ追加: $($finding.path)"
        $harnessAudit.Rejected++
    }
} else {
    Write-Host '検査8: not-applicable（-HarnessTaskを指定した適用taskだけ検査）'
}

# --- 検査対象の確定 ---------------------------------------------------------
# ベンダー / Unity テンプレート同梱は対象外。こちらの契約を適用する筋合いが無く、
# TutorialInfo/ は asmdef を持たないので検査5 が構造的に赤くなる。
$vendorPrefixes = @(
    'unity/Assets/Packages/',
    'unity/Assets/MobileDependencyResolver/',
    'unity/Assets/TutorialInfo/'
)

function Test-InScope {
    param([string]$Rel)
    if (-not $Rel.EndsWith('.cs', 'OrdinalIgnoreCase')) { return $false }
    if (-not $Rel.StartsWith('unity/', 'OrdinalIgnoreCase')) { return $false }  # tools/DebugStudio は .NET 8
    foreach ($v in $vendorPrefixes) {
        if ($Rel.StartsWith($v, 'OrdinalIgnoreCase')) { return $false }
    }
    return $true
}

# C# の非 ASCII パスも末尾の拡張子と祖先ディレクトリで判定できるよう、Git の引用を外す。
$tracked = @(git -C $Root -c core.quotepath=false ls-files)
if ($LASTEXITCODE -ne 0) { Write-Error "git ls-files に失敗した: $Root" }

$untracked = @(git -C $Root -c core.quotepath=false ls-files --others --exclude-standard)
if ($LASTEXITCODE -ne 0) { Write-Error "git ls-files --others に失敗した: $Root" }

# index ではなく、現在の作業ツリーを検査する。これにより、stage 前の新規ファイルを
# 検査2〜7へ含め、削除・rename 済みの旧パスを部分 checkout 失敗と誤認しない。
# リポジトリ全体への Test-Path は遅いので、HEAD との差分から削除済みパスを除外する。
$deleted = @(git -C $Root -c core.quotepath=false diff --name-only --diff-filter=D HEAD --)
if ($LASTEXITCODE -ne 0) { Write-Error "git diff による削除一覧の取得に失敗した: $Root" }
$deletedSet = [System.Collections.Generic.HashSet[string]]::new(
    [string[]]$deleted, [System.StringComparer]::OrdinalIgnoreCase)
$worktreeFiles = @(($tracked + $untracked) |
    Sort-Object -Unique |
    Where-Object { -not $deletedSet.Contains($_) })

$csFiles = @($worktreeFiles | Where-Object { Test-InScope $_ })
if ($csFiles.Count -eq 0) {
    # 「検査対象が無いので違反も無い」を成功と報告しない（docs-audit.ps1 と同じ理由）
    Write-Error "検査対象の Unity側 .cs が 0 件。checkout に失敗している: $Root"
}

# --- assembly 所属の解決 ---------------------------------------------------
# .cs の所属は、最も近い祖先ディレクトリの .asmdef または .asmref で決まる。
# 検査5 の「Runtime アセンブリか否か」はこの対応でしか判定できない
# （実測: パス名に Editor が含まれるかで判定すると、Editor 専用 asmdef を
#   持つ SampleGame.DependOnAll.Editor/ が丸ごと誤検知になる）。
$assemblyByDir = @{}
$asmdefs = [System.Collections.Generic.List[object]]::new()
foreach ($rel in @($worktreeFiles | Where-Object { $_.EndsWith('.asmdef', 'OrdinalIgnoreCase') })) {
    $full = Join-Path $Root $rel
    $json = Get-Content -LiteralPath $full -Encoding utf8 -Raw | ConvertFrom-Json
    $dir = ($rel -replace '/[^/]+$', '')
    $definition = [pscustomobject]@{
        Name       = [string]$json.name
        EditorOnly = (@($json.includePlatforms) -contains 'Editor')
        Path       = $rel
        Directory  = $dir
    }
    $asmdefs.Add($definition)
    $assemblyByDir[$dir] = $definition
}

$asmrefs = @($worktreeFiles | Where-Object {
    $_.StartsWith('unity/', 'OrdinalIgnoreCase') -and $_.EndsWith('.asmref', 'OrdinalIgnoreCase')
})
if ($asmrefs.Count -gt 0) {
    $referenceTargets = [System.Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    foreach ($definition in $asmdefs) {
        $referenceTargets[$definition.Name] = $definition
        $meta = Join-Path $Root "$($definition.Path).meta"
        if ((Test-Path -LiteralPath $meta -PathType Leaf) -and
            ((Get-Content -LiteralPath $meta -Encoding utf8 -Raw) -match '(?m)^guid:[ \t]*([0-9a-fA-F]{32})[ \t]*\r?$')) {
            $referenceTargets["GUID:$($Matches[1].ToLowerInvariant())"] = $definition
        }
    }

    foreach ($rel in $asmrefs) {
        try {
            $json = Get-Content -LiteralPath (Join-Path $Root $rel) -Encoding utf8 -Raw | ConvertFrom-Json
        } catch {
            $errors += "[検査10] $rel の assembly 参照を読み取れない: $($_.Exception.Message)"
            continue
        }
        $reference = [string]$json.reference
        if ($reference -cmatch '^GUID:([0-9a-fA-F]{32})$') {
            $reference = "GUID:$($Matches[1].ToLowerInvariant())"
        }
        if ($referenceTargets.ContainsKey($reference)) {
            $dir = ($rel -replace '/[^/]+$', '')
            $assemblyByDir[$dir] = $referenceTargets[$reference]
        }
    }
}

function Get-Assembly {
    param([string]$Rel)
    $parts = $Rel -split '/'
    for ($i = $parts.Count - 2; $i -ge 0; $i--) {
        $dir = ($parts[0..$i] -join '/')
        if ($assemblyByDir.ContainsKey($dir)) { return $assemblyByDir[$dir] }
    }
    # 所属先が無ければ Assembly-CSharp = Runtime 扱い（Editor 隔離が効いていない）
    return [pscustomobject]@{ Name = 'Assembly-CSharp'; EditorOnly = $false }
}

# --- 行の正規化 -------------------------------------------------------------
# コメントと文字列リテラルを落としてから検査する。落とさないと、契約を説明した
# コメント自身が違反として出る（実測: `GetInstanceID は使わない` と書いた
# XML doc コメントが検査6 に引っかかった）。
function Get-CodeLines {
    param([string[]]$Lines)
    $out = [System.Collections.Generic.List[string]]::new()
    $inBlock = $false
    foreach ($raw in $Lines) {
        $l = $raw
        if ($inBlock) {
            $end = $l.IndexOf('*/')
            if ($end -lt 0) { $out.Add(''); continue }
            $l = $l.Substring($end + 2)
            $inBlock = $false
        }
        $l = $l -replace '/\*.*?\*/', ' '
        $start = $l.IndexOf('/*')
        if ($start -ge 0) { $l = $l.Substring(0, $start); $inBlock = $true }
        $l = $l -replace '@"[^"]*"', '""'
        $l = $l -replace '"(\\.|[^"\\])*"', '""'
        $slash = $l.IndexOf('//')
        if ($slash -ge 0) { $l = $l.Substring(0, $slash) }
        $out.Add($l)
    }
    return $out.ToArray()
}

# --- 検査1: #nullable enable（差分限定） ------------------------------------
$baseCandidates = if ($BaseRef) { @($BaseRef) } else { @('origin/develop', 'develop') }
$baseCommit = $null
foreach ($cand in $baseCandidates) {
    $mb = git -C $Root merge-base $cand HEAD 2>$null
    if ($LASTEXITCODE -eq 0 -and $mb) { $baseCommit = $mb.Trim(); $baseName = $cand; break }
}

$changed = @()
if (-not $baseCommit) {
    # 基点が無いのを「差分 0 件 = 違反 0 件」にすると、検査していないことを緑と誤報する
    $errors += "[検査1] 差分の基点を解決できなかった（試した: $($baseCandidates -join ', ')）。-BaseRef を指定する"
} else {
    # git diff <commit> は作業ツリーまで含む。コミット前の Phase B でも効かせるため。
    $diff = @(git -C $Root -c core.quotepath=false diff --name-only --diff-filter=ACMR $baseCommit --)
    if ($LASTEXITCODE -ne 0) { Write-Error "git diff に失敗した: $baseCommit" }
    $changed = @(($diff + $untracked) | Sort-Object -Unique | Where-Object { Test-InScope $_ })

    foreach ($rel in $changed) {
        $full = Join-Path $Root $rel
        if (-not (Test-Path $full)) { continue }
        # 先頭 5 行まで許容（BOM 直後の空行とファイル冒頭の空行を通すため）
        $head = @(Get-Content -LiteralPath $full -Encoding utf8 -TotalCount 5)
        if (-not ($head | Where-Object { $_.Trim() -eq '#nullable enable' })) {
            $errors += "[検査1] $rel の先頭に #nullable enable が無い"
        }
    }
}

# --- 検査2・3・5・6・7（全体を1パスで） -------------------------------------
$recordPattern  = [regex]'(^|[^\w.])record\s+(class\s+|struct\s+)?[A-Za-z_]\w*\s*($|[({:<;])'
$realWaitPattern = [regex]'(?<!\w)(Task\.Delay|Thread\.Sleep)\s*\('
$editorPattern  = [regex]'(^|[^\w.])UnityEditor\s*[.;]'
$instanceIdPattern = [regex]'\.GetInstanceID\s*\('
$zloggerPublicPattern = [regex]'^\s*(public|protected)\b.*\bI?ZLogger\w*\b'

# 検査7 の対象外。ZLogger を実装・適合させている層そのものなので、ここに型名が
# 出るのは当然。契約が守りたいのは「この層より外へ出さない」ほう。
$zloggerAdapterPrefixes = @(
    'unity/Assets/OneStarMaker/Scripts/Foundation/Logging/',
    'unity/Assets/OneStarMaker/Scripts/Foundation/Telemetry/'
)

$testAssemblies = 0
foreach ($rel in $csFiles) {
    $full = Join-Path $Root $rel
    $asm = Get-Assembly $rel
    $isTest = ($asm.Name -match 'Tests|TestSupport')
    if ($isTest) { $testAssemblies++ }
    $isZLoggerAdapter = [bool](@($zloggerAdapterPrefixes | Where-Object { $rel.StartsWith($_, 'OrdinalIgnoreCase') }))

    $code = Get-CodeLines -Lines @(Get-Content -LiteralPath $full -Encoding utf8)
    for ($i = 0; $i -lt $code.Count; $i++) {
        $line = $code[$i]
        if ($line -eq '') { continue }
        $lineNo = $i + 1

        if ($recordPattern.IsMatch($line)) {
            $errors += "[検査2] ${rel}:${lineNo} Unity側で record を宣言している（IsExternalInit が無くコンパイル不能）"
        }
        if ($isTest -and $realWaitPattern.IsMatch($line)) {
            $errors += "[検査3] ${rel}:${lineNo} テストが実時間で待っている（シグナル待機か時間注入にする）"
        }
        if (-not $asm.EditorOnly -and $editorPattern.IsMatch($line)) {
            $errors += "[検査5] ${rel}:${lineNo} Runtime アセンブリ $($asm.Name) が UnityEditor に依存している"
        }
        if ($instanceIdPattern.IsMatch($line)) {
            $errors += "[検査6] ${rel}:${lineNo} GetInstanceID は Unity 6.5 で CS0619。EntityId.ToULong(GetEntityId()) を使う"
        }
        if (-not $isTest -and -not $isZLoggerAdapter -and $zloggerPublicPattern.IsMatch($line)) {
            $warnings += "[検査7] ${rel}:${lineNo} 公開面に ZLogger 型が出ている。ILogger<T> に留められないか確認する"
        }
    }
}

if ($testAssemblies -eq 0) {
    Write-Error "テストアセンブリの .cs が 0 件。検査3 が実行されていない: $Root"
}

# --- 検査4: SceneState の14値と順序 -----------------------------------------
# enum 順序は整数比較のガードに使われる。減らす・並べ替えるは、コンパイルも
# 通りテストも通ったうえで、実行時のガードだけが静かに壊れる。
$sceneStateRel = 'unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneState.cs'
$expectedStates = @(
    'None=0', 'PreLoading=1', 'PreLoaded=2', 'Loading=3', 'Loaded=4',
    'WaitLoadChildScene=5', 'Initializing=6', 'LoadCanceled=7', 'Stable=8',
    'PreUnloading=9', 'PreUnloaded=10', 'Unloading=11', 'Unloaded=12',
    'AfterUnloading=13'
)
$sceneStateFull = Join-Path $Root $sceneStateRel
if (-not (Test-Path $sceneStateFull)) {
    $errors += "[検査4] $sceneStateRel が無い。移動したなら contract-audit.ps1 の \$sceneStateRel も直す"
} else {
    $actual = @()
    $inEnum = $false
    foreach ($line in (Get-CodeLines -Lines @(Get-Content -LiteralPath $sceneStateFull -Encoding utf8))) {
        if (-not $inEnum) {
            if ($line -match '\benum\s+SceneState\b') { $inEnum = $true }
            continue
        }
        if ($line -match '^\s*\}') { break }
        if ($line -match '^\s*([A-Za-z_]\w*)\s*=\s*(\d+)\s*,?\s*$') {
            $actual += "$($Matches[1])=$($Matches[2])"
        }
    }
    if ($actual.Count -eq 0) {
        $errors += "[検査4] $sceneStateRel から enum の値を1件も読めなかった（検査が壊れている）"
    } else {
        $head = @($actual | Select-Object -First $expectedStates.Count)
        for ($i = 0; $i -lt $expectedStates.Count; $i++) {
            $got = if ($i -lt $head.Count) { $head[$i] } else { '(欠落)' }
            if ($got -ne $expectedStates[$i]) {
                $errors += "[検査4] SceneState の $($i + 1) 番目が $($expectedStates[$i]) でなく $got。既存14値は減らさず並べ替えない"
            }
        }
        if ($actual.Count -gt $expectedStates.Count) {
            $warnings += "[検査4] SceneState が $($actual.Count) 値ある。追加は Phase A の設計判断。HANDOFF に根拠があるか確認する"
        }
    }
}

# --- 検査9: repo 相対 path の予算 ------------------------------------------
# Unity 同梱の Mono は 260 文字以上の path を File.OpenRead などで開けない。repo 相対の長さを
# 予算内に保てば、どの checkout のルートでも同じ IO が通る（ルートの上限は run-tests が見る）。
# ほかの検査とは独立させ、正本を読めない・git が失敗した場合もここだけのエラーにする。
Import-Module (Join-Path $PSScriptRoot 'Harness/PathBudget.psm1') -Force
$pathBudgetFiles = 0
try {
    $pathBudget = Read-PathBudget $Root
    $managedPaths = @(Get-PathBudgetManagedPaths $Root)
    $pathBudgetFiles = $managedPaths.Count
    foreach ($item in (Find-PathBudgetViolations $managedPaths $pathBudget)) {
        $errors += "[検査9] $($item.Path) が $($item.Length) 文字。repo 相対 path は tools/path-budget.json の予算（$($pathBudget.MaxRepoRelativePathLength) 文字）以内にする"
    }
} catch {
    $errors += "[検査9] path 予算を判定できない: $($_.Exception.Message)"
}

# --- 検査10: Build と Editor の friend assembly -----------------------------
function Get-FriendConditionSymbols {
    param($Syntax)

    $Syntax.DescendantTrivia() | Where-Object { $_.HasStructure } | ForEach-Object {
        $_.GetStructure()
    } | Where-Object {
        $_ -is [Microsoft.CodeAnalysis.CSharp.Syntax.IfDirectiveTriviaSyntax] -or
        $_ -is [Microsoft.CodeAnalysis.CSharp.Syntax.ElifDirectiveTriviaSyntax]
    } | ForEach-Object { $_.Condition.DescendantNodesAndSelf() } | Where-Object {
        $_ -is [Microsoft.CodeAnalysis.CSharp.Syntax.IdentifierNameSyntax]
    } | ForEach-Object { $_.Identifier.ValueText } | Where-Object { $_ -cne 'UNITY_EDITOR' }
}

function Get-FriendAliases {
    param($Usings, [string[]]$FriendTypes)

    foreach ($directive in $Usings) {
        if (-not $directive.Alias -or -not $directive.Name -or
            $directive.Name.GetLastToken().ValueText -cnotin $FriendTypes) { continue }
        $alias = $directive.Alias.Name.Identifier.ValueText
        $alias
        if ($alias.EndsWith('Attribute', 'Ordinal')) {
            $alias.Substring(0, $alias.Length - 'Attribute'.Length)
        }
    }
}

function Find-FriendViolationsForConfiguration {
    param([string]$Name, [string[]]$Expected, $Sources)

    $friendTypes = @('InternalsVisibleTo', 'InternalsVisibleToAttribute')
    $globalUsings = $Sources.Syntax.Usings | Where-Object { $_.GlobalKeyword.ValueText -ceq 'global' }
    $globalAliases = @(Get-FriendAliases $globalUsings $friendTypes)
    $seen = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($source in $Sources) {
        $syntax = $source.Syntax
        $names = $friendTypes + $globalAliases + @(Get-FriendAliases $syntax.Usings $friendTypes)
        $lists = $syntax.AttributeLists | Where-Object { $_.Target.Identifier.ValueText -ceq 'assembly' }
        foreach ($attribute in $lists.Attributes) {
            if ($attribute.Name.GetLastToken().ValueText -cnotin $names) { continue }
            $line = $attribute.GetLocation().GetLineSpan().StartLinePosition.Line + 1
            $location = "$($source.Path):${line}"
            $arguments = $attribute.ArgumentList.Arguments
            if ($attribute.ContainsDiagnostics -or $arguments.Count -ne 1 -or
                $arguments[0].NameEquals -or
                $arguments[0].Expression.Token.Value -isnot [string]) {
                "[検査10] $location $Name の InternalsVisibleTo を解釈できない。単一の文字列リテラルが必要"
                continue
            }
            $identity = $arguments[0].Expression.Token.Value
            try {
                $friend = [System.Reflection.AssemblyName]::new($identity).Name
            } catch {
                "[検査10] $location $Name の InternalsVisibleTo を解釈できない: $identity"
                continue
            }
            if ($friend -cnotin $Expected) {
                "[検査10] $location $Name に許可されていない friend: $friend"
            } elseif (-not $seen.Add($friend)) {
                "[検査10] $location $Name の friend が重複: $friend"
            }
        }
    }
    foreach ($friend in $Expected) {
        if (-not $seen.Contains($friend)) { "[検査10] $Name の必須 friend が無い: $friend" }
    }
}

function Find-EditorFriendViolations {
    $editorDir = 'unity/Assets/OneStarMaker/Scripts/Editor'
    $definitionsByName = [ordered]@{
        'OneStarMaker.Build.Selection' = "$editorDir/Build/Selection"
        'OneStarMaker.Build.Materialization' = "$editorDir/Build/Materialization"
        'OneStarMaker.Editor' = $editorDir
    }
    $testFriends = @('OneStarMaker.Tests.Editor', 'SampleGame.Tests.Editor')
    $editorDefines = [string[]]@('UNITY_EDITOR')
    $parseOptions = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default
    $editorOptions = $parseOptions.WithPreprocessorSymbols($editorDefines)
    $maxSymbols = 8
    # 検査10は配置場所で除外せず、対象 assembly に属する Unity 側ソース全体を検査する。
    $unitySources = $worktreeFiles | Where-Object {
        $_.StartsWith('unity/', 'OrdinalIgnoreCase') -and $_.EndsWith('.cs', 'OrdinalIgnoreCase')
    }
    foreach ($name in $definitionsByName.Keys) {
        $dir = $definitionsByName[$name]
        $asmdef = "$dir/$name.asmdef"
        $definitions = @($asmdefs | Where-Object { $_.Name -eq $name -or $_.Directory -eq $dir })
        if ($definitions.Count -ne 1 -or $definitions[0].Name -cne $name -or $definitions[0].Path -cne $asmdef) {
            "[検査10] $name の asmdef は $asmdef に一意に必要。検出: $($definitions.Path -join ', ')"
            continue
        }

        $assemblyInfo = "$dir/AssemblyInfo.cs"
        if ($assemblyInfo -cnotin $csFiles) {
            "[検査10] $name の $assemblyInfo が無い"
        }

        $sources = foreach ($path in $unitySources | Where-Object { (Get-Assembly $_).Path -ceq $asmdef }) {
            $text = Get-Content -LiteralPath (Join-Path $Root $path) -Encoding utf8 -Raw
            # 属性・global using の候補だけを Roslyn で解析する。Unicode escape や書式文字も候補に含める。
            if ($text -cnotmatch 'assembly|\bglobal(?!\s*::)|\\[uU]|\p{Cf}') { continue }
            $syntax = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text, $editorOptions).GetRoot()
            [pscustomobject]@{ Path = $path; Text = $text; Syntax = $syntax; Symbols = @(Get-FriendConditionSymbols $syntax) }
        }
        $symbols = @($sources.Symbols | Where-Object { $_ } | Sort-Object -CaseSensitive -Unique)
        if ($symbols.Count -gt $maxSymbols) {
            $conditionalPaths = ($sources | Where-Object { $_.Symbols.Count -gt 0 }).Path -join ', '
            "[検査10] $conditionalPaths の assembly 属性または global using の条件分岐を判定できない（$name の define が $($symbols.Count) 個、上限 $maxSymbols）"
            continue
        }

        $expected = $testFriends
        if ($name -ceq 'OneStarMaker.Build.Selection') { $expected = $expected + 'OneStarMaker.Build.Materialization' }
        $reported = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        $combinationCount = 1 -shl $symbols.Count
        # 条件を消すと別の枝の宣言が属性を隠す。Editor 構成ごとに assembly 全体へ同じ define を使う。
        for ($mask = 0; $mask -lt $combinationCount; $mask++) {
            $defined = [string[]]@($editorDefines; for ($index = 0; $index -lt $symbols.Count; $index++) {
                if ($mask -band (1 -shl $index)) { $symbols[$index] }
            })
            $options = $parseOptions.WithPreprocessorSymbols($defined)
            $configuration = foreach ($source in $sources) {
                if ($mask -eq 0 -or $source.Symbols.Count -eq 0) {
                    $source
                } else {
                    $syntax = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($source.Text, $options).GetRoot()
                    [pscustomobject]@{ Path = $source.Path; Syntax = $syntax }
                }
            }
            foreach ($finding in (Find-FriendViolationsForConfiguration $name $expected $configuration)) {
                if ($reported.Add($finding)) { "${finding}（define: $($defined -join ', ')）" }
            }
        }
    }
}

try {
    $errors += @(Find-EditorFriendViolations)
} catch {
    $errors += "[検査10] Build と Editor の friend を判定できない: $($_.Exception.Message)"
}

function Find-VcsReferences {
    $scripts = 'unity/Assets/OneStarMaker/Scripts/'
    $scope = '^' + [regex]::Escape($scripts) + '(Runtime/|Editor/Play/|Editor/Build/(?!Variants/))'
    $sdk = '(?i)\A(LibGit2Sharp|SharpSvn|Perforce|P4API|P4Connect|Mercurial|VersionControl)(\.|\z)'
    # 実行 file の名前だけ・path の最後の段・引数つきの command line・cmd /c の後のどれか。文の途中の語は当てない。
    $command = '(?i)(\A\s*"?(?:[^"\r\n]*[\\/])?|/c\s+"?)(git|svn|p4|hg)(\.exe|\.cmd|\.bat)?"?(\s|\z)'
    $strings = @('StringLiteralToken', 'InterpolatedStringTextToken', 'SingleLineRawStringLiteralToken', 'MultiLineRawStringLiteralToken')
    foreach ($path in $csFiles | Where-Object { $_ -match $scope }) {
        $text = Get-Content -LiteralPath (Join-Path $Root $path) -Encoding utf8 -Raw
        if ($text -notmatch '(?i)git|svn|p4|hg|Perforce|Mercurial|VersionControl') { continue }
        # 条件で外れた枝も見るため、directive の行を消してから token に分ける。注釈は token に入らない。
        $code = [regex]::Replace($text, '(?m)^[ \t]*#[^\r\n]*', '')
        $syntax = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($code)
        foreach ($token in $syntax.GetRoot().DescendantTokens()) {
            $kind = [Microsoft.CodeAnalysis.CSharp.CSharpExtensions]::Kind($token).ToString()
            $hit = if ($kind -ceq 'IdentifierToken') { $token.ValueText -match $sdk } elseif ($kind -cin $strings) { $token.ValueText -match $command } else { $false }
            if ($hit) {
                $line = $syntax.GetLineSpan($token.Span).StartLinePosition.Line + 1
                "[検査11] ${path}:$line core から VCS を参照している: $($token.ValueText.Trim())"
            }
        }
    }
    foreach ($asmdef in $asmdefs | Where-Object { $_.Path.StartsWith($scripts, [StringComparison]::OrdinalIgnoreCase) }) {
        $json = Get-Content -LiteralPath (Join-Path $Root $asmdef.Path) -Encoding utf8 -Raw | ConvertFrom-Json -AsHashtable
        foreach ($reference in @($json['references']) + @($json['precompiledReferences'])) {
            if ($reference -match $sdk) { "[検査11] $($asmdef.Path) が VCS の SDK を参照している: $reference" }
        }
    }
}

try {
    $errors += @(Find-VcsReferences)
} catch {
    $errors += "[検査11] core の VCS の参照を判定できない: $($_.Exception.Message)"
}

# --- 報告 -------------------------------------------------------------------
Write-Host ''
Write-Host "対象: $Root"
Write-Host ("Unity側 .cs（ベンダー同梱を除く）: {0} ファイル" -f $csFiles.Count)
Write-Host ("検査9 の対象: {0} ファイル（tracked + 未追跡の非 ignore）" -f $pathBudgetFiles)
Write-Host ("検査8: applicable={0} commits={1} indexAdds={2} rejected={3}" -f $harnessAudit.Applicable, $harnessAudit.CheckedCommits, $harnessAudit.CheckedIndex, $harnessAudit.Rejected)
# Harness はこの1行だけを成否の機械入力にする。トークンの形を変えると、exit 0 でも失敗になる。
Write-Host ("AUDIT_RESULT kind=contract files={0} errors={1} warnings={2} checks=1,2,3,4,5,6,7,8,9,10,11 applicable8={3}" -f $csFiles.Count, $errors.Count, $warnings.Count, $harnessAudit.Applicable)
if ($baseCommit) {
    Write-Host ("検査1 の差分: {0} ファイル（基点 {1} = {2}）" -f $changed.Count, $baseName, $baseCommit.Substring(0, 7))
}
Write-Host ''

foreach ($w in $warnings) { Write-Host "WARN  $w" -ForegroundColor Yellow }
foreach ($e in $errors)   { Write-Host "ERROR $e" -ForegroundColor Red }

if ($errors.Count -gt 0) {
    Write-Host ''
    Write-Host ("違反 {0} 件。契約は AGENTS.md。" -f $errors.Count) -ForegroundColor Red
    exit 1
}

Write-Host '機械で判定できる契約に違反なし。' -ForegroundColor Green
Write-Host '設計判断（責務配置・寿命・依存・UpdateSystem 登録・偽 null）は対象外。' -ForegroundColor DarkGray
if ($warnings.Count -gt 0) {
    Write-Host ("警告 {0} 件（exit code には影響しない）。" -f $warnings.Count) -ForegroundColor Yellow
}
exit 0

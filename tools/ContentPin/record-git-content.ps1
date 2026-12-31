#requires -Version 7.4
<#
.SYNOPSIS
    CI が、publish した Content と今の commit の対応を、取得元の root の .git-commits/<commit>.json に書く。
.DESCRIPTION
    batch の結果の file（SampleGameContentBatch か SampleGameUnitReleaseBatch の形）を、その commit で配る宣言の分だけ全部渡し、
    全ての publish が終わった後に 1 回だけ呼ぶ。対応の file が在る事が、その commit の Content が揃った事を示す。
    contentSet・target・revision は revision の入口の file（transport.json か revision.json）から読み、その SHA-256 を結果の値と比べる。
    同じ commit の前の対応は置き換える。次の時は何も書かず非 0 で終わる: 結果の exitCode が 0 でない、入口の file が無いか SHA-256 か
    revision が結果と違う、publish した directory の名前が revision と違う、Commit が HEAD と違う、同じ宣言と target が 2 件、同じ revision が別の commit の対応に在る（前の commit の
    結果の file が残っている）、結果どうしの取得元の root が違う。
.PARAMETER ResultPath
    結果の file の path（1 つ以上）。
.PARAMETER Commit
    build した commit。渡すと、HEAD と同じ事を確かめる。
.PARAMETER CheckoutRoot
    build した checkout。省けば、今の directory の checkout。
.EXAMPLE
    ./record-git-content.ps1 -Commit $env:CI_COMMIT_SHA results/spring-full.json results/units.json
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Mandatory, ValueFromRemainingArguments)] [string[]]$ResultPath,
    [string]$Commit = '',
    [string]$CheckoutRoot = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'ContentPin.psm1')

function Read-Json {
    # Body に root の要素を渡し、その結果を返す。読めない理由に file の path を付ける。
    param([string]$Path, [scriptblock]$Body)
    $document = $null
    try {
        $document = ConvertFrom-StrictJson ([IO.File]::ReadAllBytes($Path))
        return & $Body $document.RootElement
    }
    catch { throw "$Path を使えません: $($_.Exception.GetBaseException().Message)" }
    finally { if ($null -ne $document) { $document.Dispose() } }
}

function Resolve-Commit {
    param([string]$Revision)
    $output = & git -C $root rev-parse --verify --end-of-options "$Revision^{commit}" 2>&1
    if ($LASTEXITCODE -ne 0) { throw "commit を読めません: $Revision（$(@($output) -join ' ')）" }
    return [string](@($output)[-1])
}

function Read-Result {
    # 結果の file 1 つから、取得元の root・revision の名前・入口の file の名前・その digest。
    param([string]$Path)
    Read-Json $Path {
        param($result)
        $code = Get-JsonInteger $result 'exitCode'
        if ($code -ne 0) { throw "成功した結果ではありません（exitCode が 0 でない）" }
        if ($null -ne (Find-JsonProperty $result 'publishPath')) {
            $revision = Get-JsonString $result 'identity' '結果'
            $directory = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath((Get-JsonString $result 'publishPath' '結果')))
            # 取得する側は root の下を revision の名前で探す。別の名前の directory は見つけられない。
            if ([IO.Path]::GetFileName($directory) -cne $revision) { throw "publish した directory の名前が revision と違います: $directory と $revision" }
            [pscustomobject]@{ Root=[IO.Path]::GetDirectoryName($directory); Revision=$revision; EntryName='transport.json'; Digest=(Get-JsonString $result 'manifestSha256' '結果') }
        }
        else {
            $revision = Get-JsonString $result 'revision' '結果'
            Assert-ContentSegment $revision '結果.revision'
            $origin = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath((Get-JsonString $result 'originRoot' '結果')))
            [pscustomobject]@{ Root=$origin; Revision=$revision; EntryName='revision.json'
                Digest=(Get-JsonString $result 'indexSha256' '結果') }
        }
    }
}

try {
    $root = if ($CheckoutRoot) { [IO.Path]::GetFullPath($CheckoutRoot) } else { (Get-Location).ProviderPath }
    $head = Resolve-Commit 'HEAD'
    if ($Commit -and (Resolve-Commit $Commit) -cne $head) { throw "Commit が HEAD と違います: $Commit（HEAD は $head）" }

    $originRoot = ''
    $keys = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $contents = foreach ($path in $ResultPath) {
        $result = Read-Result ($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($path))
        if (-not $originRoot) { $originRoot = $result.Root }
        # 対応を書く root の下の file を読む。大小文字だけが違う root が同じ所かは、OS と directory の設定で変わるので、file の有無で決める。
        $entryPath = [IO.Path]::Combine($originRoot, $result.Revision, $result.EntryName)
        $exists = [IO.File]::Exists($entryPath)
        if (-not [string]::Equals($originRoot, $result.Root, $(if ($exists) { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }))) {
            throw "結果どうしの取得元の root が違います: $originRoot と $($result.Root)"
        }
        if (-not $exists) { throw "revision の入口の file がありません: $entryPath" }
        $bytes = [IO.File]::ReadAllBytes($entryPath)
        $digest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
        if ($digest -cne $result.Digest) { throw "入口の file の SHA-256 が結果と違います: $entryPath（$digest、結果は $($result.Digest)）" }
        $entry = Read-Json $entryPath {
            param($manifest)
            [pscustomobject]@{ ContentSet=(Get-JsonString $manifest 'contentSet' '入口'); Target=(Get-JsonString $manifest 'target' '入口')
                Revision=(Get-JsonString $manifest 'revision' '入口'); ManifestSha256=$digest }
        }
        foreach ($name in 'ContentSet', 'Target', 'Revision') { Assert-ContentSegment $entry.$name "$entryPath の $name" }
        if ($entry.Revision -cne $result.Revision) { throw "入口の file の revision が結果と違います: $($entry.Revision) と $($result.Revision)" }
        if (-not $keys.Add("$($entry.ContentSet) $($entry.Target)")) { throw "同じ宣言と target の結果が 2 件あります: $($entry.ContentSet) $($entry.Target)" }
        $entry
    }
    $contents = @($contents)

    # revision の名前は build ごとに変わるので、別の commit の対応に在れば、前の build の結果の file を渡されている。
    $directory = [IO.Path]::Combine($originRoot, '.git-commits')
    $destination = [IO.Path]::Combine($directory, "$head.json")
    if ([IO.Directory]::Exists($directory)) {
        foreach ($other in [IO.Directory]::EnumerateFiles($directory, '*.json')) {
            if ([IO.Path]::GetFileName($other) -ceq "$head.json") { continue }
            $text = [IO.File]::ReadAllText($other)
            $suspects = @($contents | Where-Object { $text.Contains($_.Revision, [StringComparison]::Ordinal) })
            if ($suspects.Count -eq 0) { continue }
            $listed = @(Read-Json $other { param($record) ConvertTo-ContentPinList (Find-JsonProperty $record 'contents') 'contents' } | ForEach-Object { $_.Revision })
            foreach ($suspect in $suspects) {
                if ($listed -ccontains $suspect.Revision) { throw "revision $($suspect.Revision) は別の commit の対応に在ります: $other。build の前に結果の file を消しているか確かめてください" }
            }
        }
    }

    $bytes = ConvertTo-JsonBytes {
        param($writer)
        $writer.WriteStartObject()
        $writer.WriteNumber('version', 1)
        $writer.WriteString('commit', $head)
        $writer.WritePropertyName('contents')
        $writer.WriteStartArray()
        foreach ($entry in $contents) { Write-ContentPinEntry $writer $entry }
        $writer.WriteEndArray()
        $writer.WriteEndObject()
    }
    Write-FileAtomically $destination $bytes
    foreach ($entry in $contents) { Write-Host "[content-record] $($entry.ContentSet) $($entry.Target) -> $($entry.Revision)" }
    Write-Host "[content-record] $head -> $destination"
}
catch {
    Write-Error "[content-record] $($_.Exception.GetBaseException().Message)" -ErrorAction Continue
    exit 1
}
exit 0

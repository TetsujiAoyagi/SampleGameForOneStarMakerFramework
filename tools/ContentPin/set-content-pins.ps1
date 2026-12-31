#requires -Version 7.4
<#
.SYNOPSIS
    Unity project の pin の file（UserSettings/OSMContentPin.json）を書き換え、取得を依頼する。VCS を知らない。
.DESCRIPTION
    道具が書いた entry（key source を持つ物）を全部、渡した内容で入れ替える。source の無い entry（手で書いた物）と、知らない key は残す。
    同じ宣言と target の手書きの entry が在れば、手書きを残して表示する。
    Contents なら版 1 の pin を、Unresolved なら「合う版が不明」の版 2 を書く。版 2 の間、entry の無い宣言は取得も経路 Built の Play も
    止まる（取得元の head へは進まない）。
    今の file が壊れている時（JSON として読めない、key の重複、version が 1 でも 2 でもない、pins が object の配列でない）は、
    bytes を変えずに失敗する。置き換えの後に tools/content-acquire-request.ps1 で取得を依頼する。
    終了コードは、書けて依頼も出せた時だけ 0。
.PARAMETER ProjectPath
    Unity project の directory（ProjectSettings/ProjectVersion.txt がある所）。
.PARAMETER Source
    誰がどの版から書いたか（例 git:<commit>、svn:1234）。書く entry の source になる。
.PARAMETER Contents
    {"contentSet","target","revision","manifestSha256"} の配列の JSON の本文。
.PARAMETER Unresolved
    合う版が不明な理由と、次にする事。Editor の Console と Play の拒否の理由にそのまま出る。
.PARAMETER NoRequest
    取得を依頼しない。
.PARAMETER RequestSource
    依頼に書く名前。省けば Source。
.EXAMPLE
    ./set-content-pins.ps1 -ProjectPath ./unity -Source 'svn:1234' -Contents '[{"contentSet":"spring-full","target":"StandaloneWindows64-Player","revision":"r1","manifestSha256":"<64 桁>"}]'
#>
[CmdletBinding(DefaultParameterSetName = 'Contents')]
param(
    [Parameter(Mandatory)] [string]$ProjectPath,
    [Parameter(Mandatory)] [string]$Source,
    [Parameter(Mandatory, ParameterSetName = 'Contents')] [string]$Contents,
    [Parameter(Mandatory, ParameterSetName = 'Unresolved')] [string]$Unresolved,
    [switch]$NoRequest,
    [string]$RequestSource = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'ContentPin.psm1')

# 失敗の理由は英語で書く（理由は sync-git-content-pins.ps1）。
$path = Get-ContentPinPath $ProjectPath
$current = $null
$given = $null
try {
    $project = Resolve-FullPath $ProjectPath
    if (-not [IO.File]::Exists([IO.Path]::Combine($project, 'ProjectSettings/ProjectVersion.txt'))) {
        throw "not a Unity project (ProjectSettings/ProjectVersion.txt does not exist): $project"
    }
    if ([string]::IsNullOrWhiteSpace($Source)) { throw 'Source is empty.' }
    $isUnresolved = $PSCmdlet.ParameterSetName -ceq 'Unresolved'
    $entries = @()
    if ($isUnresolved) { if ([string]::IsNullOrWhiteSpace($Unresolved)) { throw 'Unresolved is empty.' } }
    else {
        $given = ConvertFrom-StrictJson ([Text.UTF8Encoding]::new($false).GetBytes($Contents))
        $entries = @(ConvertTo-ContentPinList $given.RootElement 'Contents')
    }

    try { $current = Read-ContentPinDocument $path }
    catch { throw "the pin file cannot be read, so it was not changed. Fix it and run again: $path ($($_.Exception.GetBaseException().Message))" }
    # 手で書いた名前と、未知の key は ordinal で比べる（-ccontains は、表示されない文字の違いを見ない）。
    $handwritten = [Collections.Generic.HashSet[string]]::new([string[]]@(if ($null -ne $current) { Get-ContentPinEntryKeys $current }), [StringComparer]::Ordinal)
    $known = [Collections.Generic.HashSet[string]]::new([string[]]('version', 'unresolved', 'pins'), [StringComparer]::Ordinal)
    $previous = @(if ($null -ne $current) { Get-ContentPinEntryKeys $current -Owned })
    $written = @($entries | Where-Object { -not $handwritten.Contains("$($_.ContentSet) $($_.Target)") })

    $bytes = ConvertTo-JsonBytes {
        param($writer)
        $writer.WriteStartObject()
        $writer.WriteNumber('version', [int]$(if ($isUnresolved) { 2 } else { 1 }))
        if ($isUnresolved) { $writer.WriteString('unresolved', $Unresolved) }
        $writer.WritePropertyName('pins')
        $writer.WriteStartArray()
        if ($null -ne $current) {
            foreach ($entry in (Find-JsonProperty $current.RootElement 'pins').EnumerateArray()) {
                if ($null -eq (Find-JsonProperty $entry 'source')) { $entry.WriteTo($writer) }
            }
        }
        foreach ($entry in $written) { Write-ContentPinEntry $writer $entry $Source }
        $writer.WriteEndArray()
        if ($null -ne $current) {
            foreach ($property in $current.RootElement.EnumerateObject()) {
                if (-not $known.Contains($property.Name)) { $property.WriteTo($writer) }
            }
        }
        $writer.WriteEndObject()
    }
    Write-FileAtomically $path $bytes

    if ($isUnresolved) { Write-Host "[content-pin] 合う版が不明と書きました: $path（$Unresolved）" }
    else {
        foreach ($entry in $written) { Write-Host "[content-pin] $($entry.ContentSet) $($entry.Target) -> $($entry.Revision)（$Source）" }
        foreach ($entry in $entries) {
            $key = "$($entry.ContentSet) $($entry.Target)"
            if ($handwritten.Contains($key)) { Write-Host "[content-pin] 手書きの pin を残しました: $key（$Source の $($entry.Revision) は使いません）" }
        }
        $now = @($entries | ForEach-Object { "$($_.ContentSet) $($_.Target)" })
        foreach ($key in $previous) { if ($now -cnotcontains $key) { Write-Host "[content-pin] pin が無くなりました: $key（$Source に載っていません）" } }
    }
}
catch {
    Write-Error "[content-pin] $($_.Exception.GetBaseException().Message)" -ErrorAction Continue
    exit 1
}
finally {
    if ($null -ne $current) { $current.Dispose() }
    if ($null -ne $given) { $given.Dispose() }
}

if (-not $NoRequest) {
    & ([IO.Path]::Combine($PSScriptRoot, '..', 'content-acquire-request.ps1')) -ProjectPath $project -Source $(if ($RequestSource) { $RequestSource } else { $Source })
    if ($LASTEXITCODE -ne 0) {
        Write-Error "[content-pin] the pin was written, but the acquire request could not be written: $project" -ErrorAction Continue
        exit 1
    }
}
exit 0

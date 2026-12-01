#requires -Version 7.0
<#
.SYNOPSIS
    Unity project に取得の依頼の file を書く（checkout の hook と、手で checkout した後に呼ぶ公開入口）。
.DESCRIPTION
    `<project>/UserSettings/OSMContentAcquireRequest.json` を、呼び出しごとの一時名（同じ directory）に書いてから元の名前へ上書きの
    rename で置き換える。Unity を起動せず、cache・設定・source に触れない。開いている Editor は数秒以内に依頼を拾って取得を 1 回走らせ、
    閉じていれば次の起動の後に拾う。依頼は合流する通知で、まだ処理されていない古い依頼は新しい依頼に置き換わる（取得は処理の時点の
    checkout と Play Entry の RunPurpose で行う）。

    最小の hook は、VCS の checkout の後に `pwsh <repo>/tools/content-acquire-request.ps1` を呼ぶ 1 行。
.PARAMETER ProjectPath
    Unity project の directory（`ProjectSettings/ProjectVersion.txt` がある所）。省けば、この script と同じ checkout の `unity`。
.PARAMETER Source
    依頼を書いた者の名前（記録だけに使う）。既定は `script`。
#>
[CmdletBinding()]
param(
    [string]$ProjectPath = '',
    [string]$Source = 'script'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not $ProjectPath) { $ProjectPath = Join-Path (Split-Path -Parent $PSScriptRoot) 'unity' }
$project = [IO.Path]::GetFullPath($ProjectPath)
if (-not [IO.File]::Exists((Join-Path $project 'ProjectSettings/ProjectVersion.txt'))) {
    Write-Error "Unity project ではありません（ProjectSettings/ProjectVersion.txt がありません）: $project" -ErrorAction Continue
    exit 1
}

$directory = Join-Path $project 'UserSettings'
[void][IO.Directory]::CreateDirectory($directory)
$destination = Join-Path $directory 'OSMContentAcquireRequest.json'
$requestId = [Guid]::NewGuid().ToString('N')
$temporary = Join-Path $directory "OSMContentAcquireRequest.$requestId.tmp"
$request = [ordered]@{ version=1; requestId=$requestId; requestedUtc=[DateTime]::UtcNow.ToString('o'); source=$Source }
try {
    [IO.File]::WriteAllText($temporary, (ConvertTo-Json -InputObject $request), [Text.UTF8Encoding]::new($false))
    # 同時に起動した script の一時名は衝突せず、最後に置き換えた依頼が残る。
    [IO.File]::Move($temporary, $destination, $true)
}
finally {
    if ([IO.File]::Exists($temporary)) { [IO.File]::Delete($temporary) }
}
Write-Host "[content-acquire-request] $requestId -> $destination"
exit 0

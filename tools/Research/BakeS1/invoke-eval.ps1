# Bake Pipeline S1 の eval を 1 回送る（research spike。製品の道具ではない）。
#
#   pwsh tools/Research/BakeS1/invoke-eval.ps1 -Body <eval/*.csx> -OutDir <証拠の dir> -Name <名前> [-Arg <置換する文字列>]
#
# body は string を返す C# の method の中身。`__ARG__` を -Arg の値で、`__OUT__` を OutDir の絶対 path（/ 区切り）で置き換える。
# 送った code と応答を OutDir に保存する。送り直しはしない（timeout の応答は結果不明として扱う。editor-eval-facts.md）。
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$Body,
    [Parameter(Mandatory)] [string]$OutDir,
    [Parameter(Mandatory)] [string]$Name,
    [string]$Arg = ''
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$out = (Resolve-Path $OutDir).Path -replace '\\', '/'
$bodyText = [IO.File]::ReadAllText((Resolve-Path $Body).Path, [Text.Encoding]::UTF8)
$bodyText = $bodyText.Replace('__ARG__', $Arg).Replace('__OUT__', $out)
$callId = [Guid]::NewGuid().ToString('N')
$code = @"
string __S1Body() {
$bodyText
}
return "S1EVAL|$callId|" + System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(__S1Body() ?? ""));
"@
$stamp = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssZ')
[IO.File]::WriteAllText((Join-Path $OutDir "$stamp-$Name.cs"), $code, [Text.UTF8Encoding]::new($false))
$encoded = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($code))
# tools/unity-editor.cmd は cmd.exe の 8191 字の上限で長い body を送れないので、同じ wrapper の .ps1 を直接呼ぶ
$raw = & pwsh -NoLogo -NoProfile -File (Join-Path $repo 'tools/unity-editor.ps1') eval $encoded 2>&1 | Out-String
$exit = $LASTEXITCODE
[IO.File]::WriteAllText((Join-Path $OutDir "$stamp-$Name.response.txt"), "exit=$exit`n$raw", [Text.UTF8Encoding]::new($false))
$m = [regex]::Match($raw, 'S1EVAL\|' + $callId + '\|([A-Za-z0-9+/=]*)')
if (-not $m.Success) {
    Write-Output "S1EVAL 応答なし（exit=$exit）。結果は不明として扱う:"
    Write-Output ($raw.Substring(0, [Math]::Min(1500, $raw.Length)))
    exit 3
}
$value = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($m.Groups[1].Value))
[IO.File]::WriteAllText((Join-Path $OutDir "$stamp-$Name.value.txt"), $value, [Text.UTF8Encoding]::new($false))
Write-Output $value

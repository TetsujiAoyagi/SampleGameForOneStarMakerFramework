#requires -Version 7.4
<#
.SYNOPSIS
    職種と設定に応じて、Git か SVN から必要な元アセットだけを取得する。
.EXAMPLE
    pwsh tools/SourceAssets/source-assets.ps1 plan -Config art.json -Role background -Profile town
.EXAMPLE
    pwsh tools/SourceAssets/source-assets.ps1 checkout -Config art.json -Role background -Profile town -Destination work-town
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory, Position = 0)][ValidateSet('plan', 'checkout')][string]$Command,
    [Parameter(Mandatory)][string]$Config,
    [Parameter(Mandatory)][string]$Role,
    # $Profile は PowerShell の自動変数なので、変数の名前だけを変える。
    [Parameter(Mandatory)][Alias('Profile')][string]$ProfileName,
    [string]$Destination
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
# 出力を file や別の process へ渡す時、既定の code page ではパスの文字が欠ける。
if ([Console]::IsOutputRedirected) { [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false) }
foreach ($module in 'Config', 'Selection', 'GitCheckout', 'SvnCheckout', 'Workspace') { Import-Module (Join-Path $PSScriptRoot "$module.psm1") }

$area = $null
$leftover = $null
try {
    try {
        if ($Command -eq 'checkout' -and -not $Destination) { throw 'checkout には -Destination（新しいフォルダ）が要ります。' }
        if ($Command -eq 'plan' -and $Destination) { throw 'plan は保存先を使いません。-Destination を外してください。' }
        $settings = Read-SourceAssetConfig (Convert-Path -LiteralPath $Config)
        $source = $settings.Source
        $selection = @(Resolve-SourceSelection $settings $Role $ProfileName)
        $lines = @("取得元: $($source.Vcs) $($source.Url)$(if ($source.Branch) { " ($($source.Branch))" })")
        $chosen = @('選択:') + @($selection | ForEach-Object { "  $($_.Path)$($_.Optional ? '（任意）' : '')  <- $($_.Reasons -join ' | ')" })

        if ($Command -eq 'plan') {
            $lines + $chosen + '取得元には接続していません。パスの実在と件数は未確認です。'
            exit 0
        }

        $target = Resolve-NewDestination $Destination
        $area = New-WorkArea $target
        if ($source.Vcs -ceq 'git') {
            $checkout = Invoke-GitCheckout $source $selection $area $target.Parent
            Assert-ExpectedFile $area $checkout.Files '.git'
            Assert-GitCheckout $checkout $area $target.Parent
        }
        else {
            $checkout = Invoke-SvnCheckout $source $selection $area
            Assert-ExpectedFile $area $checkout.Files '.svn'
            Assert-SvnCheckout $checkout $selection $area
        }
        Publish-WorkArea $area $target
        $area = $null
    }
    finally {
        # 中断（Ctrl+C）でもここを通る。
        if ($area) { $leftover = Remove-WorkArea $area }
    }
}
catch {
    [Console]::Error.WriteLine("失敗: $($_.Exception.Message)")
    if ($Command -eq 'checkout') { [Console]::Error.WriteLine('この実行は保存先を作っていません。原因を直した後、同じコマンドをもう一度実行できます。') }
    if ($leftover) { [Console]::Error.WriteLine("一時領域を消せませんでした。不要なら手で消してください: $leftover") }
    exit 1
}
$absent = @(if ($checkout.Absent.Count) { '取得元に無い（任意）:'; $checkout.Absent | ForEach-Object { "  $_" } })
'取得しました。'
$lines + "版: $($checkout.Version)" + "ファイル: $($checkout.Files.Count) 件" + "保存先: $($target.FullName)" + $chosen + $absent + $checkout.Notices
exit 0

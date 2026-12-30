#requires -Version 7.4
<#
.SYNOPSIS
    職種と設定に応じて、Git か SVN から必要な元アセットだけを取得し、定義に足された物を今の作業コピーへ足す。
.EXAMPLE
    pwsh tools/SourceAssets/source-assets.ps1 plan -Config art.json -Role background -Profile town
.EXAMPLE
    pwsh tools/SourceAssets/source-assets.ps1 checkout -Config art.json -Role background -Profile town -Destination work-town
.EXAMPLE
    pwsh tools/SourceAssets/source-assets.ps1 update -Config tools/SourceAssets/art.json
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory, Position = 0)][ValidateSet('plan', 'checkout', 'update')][string]$Command,
    [Parameter(Mandatory)][string]$Config,
    # -Role と -Profile は、plan と checkout では必須で、update では省ける。Mandatory にすると update でも要り、
    # 省いた時に入力を待つので、下で自分で確かめる。
    [string]$Role,
    # $Profile は PowerShell の自動変数なので、変数の名前だけを変える。
    [Alias('Profile')][string]$ProfileName,
    [string]$Destination
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
# 出力を file や別の process へ渡す時、既定の code page ではパスの文字が欠ける。
if ([Console]::IsOutputRedirected) { [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false) }
foreach ($module in 'Config', 'Selection', 'GitCheckout', 'SvnCheckout', 'Workspace') { Import-Module (Join-Path $PSScriptRoot "$module.psm1") }

# 今在る作業コピーへ、今の版の定義で足りない物を足す。$writing を立てるまでは、記録のほかは何も変えない。
function Update-SourceAsset {
    param([string]$ConfigPath)
    $settings = Read-SourceAssetConfig $ConfigPath
    $workspace = Find-Workspace $ConfigPath $settings.Source.Vcs
    $record = Read-WorkspaceRecord $workspace.Admin
    if (-not $record -and -not $Role) { throw 'この作業コピーには、取得した時の職種と場所の記録が在りません。最初の 1 回だけ、取得した時と同じ -Role と -Profile を付けて実行してください。' }
    if ($record -and $Role -and ($Role -cne $record.Role -or $ProfileName -cne $record.ProfileName)) {
        throw "指定した職種と場所（$Role / $ProfileName）が、取得した時の記録（$($record.Role) / $($record.ProfileName)）と違います。別の職種や場所が要る時は、新しい保存先へ取得してください。"
    }
    $chosen = $record ?? [pscustomobject]@{ Role = $Role; ProfileName = $ProfileName }
    $selection = @(Resolve-SourceSelection $settings $chosen.Role $chosen.ProfileName)

    $isGit = $settings.Source.Vcs -ceq 'git'
    $update = $isGit ? (Get-GitUpdate $workspace.Root $workspace.Admin $selection) : (Get-SvnUpdate $workspace.Root $selection)
    $entries = @(Get-PathEntry $workspace.Root @($isGit ? ($update.Added + $update.Placed) : ($update.Added + $update.Folders)))
    if ($isGit) { Assert-GitUpdate $update $entries } else { Assert-SvnUpdate $update $entries }
    if (-not $record) {
        if ($update.Leftover.Count) {
            throw "今の作業コピーに、指定した職種と場所では選ばれない物が在ります: $(@($update.Leftover | Select-Object -First 10) -join '、')。職種か場所が取得した時と違うか、定義から減った物が在ります。取得した時の指定が分からない時は、手元の編集を commit して取り直してください。"
        }
        # 範囲を書く前に残す。後にすると、途中で失敗した時に、次の回が上の確認で止まり得る。
        Write-WorkspaceRecord $workspace.Admin $chosen.Role $chosen.ProfileName
    }
    # 足す物が無い回は何も書かない。その回に LFS の実体の欠けなどで止まっても、途中まで広げた事にはならない。
    $script:writing = $update.Needed
    $result = $isGit ? (Invoke-GitUpdate $update) : (Invoke-SvnUpdate $update)
    $result.Widened ? '足された範囲を、今の作業コピーへ入れました。' : '今の版の定義では、足す物は無い。更新がまだなら先に更新する。'
    "職種と場所: $($chosen.Role) / $($chosen.ProfileName)"
    "版: $($result.Version)（変えていません）"
    "作業コピー: $($workspace.Root)"
    "足したファイル: $($result.Added.Count) 件"
    $result.Added | ForEach-Object { "  $_" }
    if ($result.Absent.Count) { '取得元に無い（任意）:'; $result.Absent | ForEach-Object { "  $_" } }
    if ($result.Leftover.Count) { '今の定義では選ばれないが、残した物:'; $result.Leftover | ForEach-Object { "  $_" } }
    $result.Notices
}

$area = $null
$leftover = $null
$writing = $false
try {
    try {
        if ($Command -eq 'checkout' -and -not $Destination) { throw 'checkout には -Destination（新しいフォルダ）が要ります。' }
        if ($Command -ne 'checkout' -and $Destination) { throw "$Command は保存先を使いません。-Destination を外してください。" }
        if ([bool]$Role -ne [bool]$ProfileName -or ($Command -ne 'update' -and -not $Role)) { throw "$Command の -Role と -Profile は、$($Command -eq 'update' ? '両方を渡すか、両方を省いて' : '両方を渡して')ください。" }
        $configPath = Convert-Path -LiteralPath $Config
        if ($Command -eq 'update') { Update-SourceAsset $configPath; exit 0 }
        $settings = Read-SourceAssetConfig $configPath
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
        # 公開の移動が確定点なので、記録はその前に書く。
        Write-WorkspaceRecord ([IO.Path]::Combine($area, ".$($source.Vcs)")) $Role $ProfileName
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
    if ($writing) { [Console]::Error.WriteLine('範囲を広げる途中で止まりました。足す物の一部だけが入っている事が在ります。原因を直した後、commit の前に、同じコマンドをもう一度実行してください。') }
    elseif ($Command -eq 'update') { [Console]::Error.WriteLine('作業コピーのファイルと範囲は変えていません。原因を直した後、同じコマンドをもう一度実行できます。') }
    if ($leftover) { [Console]::Error.WriteLine("一時領域を消せませんでした。不要なら手で消してください: $leftover") }
    exit 1
}
$absent = @(if ($checkout.Absent.Count) { '取得元に無い（任意）:'; $checkout.Absent | ForEach-Object { "  $_" } })
'取得しました。'
$lines + "版: $($checkout.Version)" + "ファイル: $($checkout.Files.Count) 件" + "保存先: $($target.FullName)" + $chosen + $absent + $checkout.Notices
exit 0

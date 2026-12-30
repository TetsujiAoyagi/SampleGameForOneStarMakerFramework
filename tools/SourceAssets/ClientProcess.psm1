#requires -Version 7.4
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# 標準エラーの文字。Git は UTF-8 で書く。svn は、Windows が返す文と日本語の名前を、Windows の ANSI の code page で書く
# （console の code page を変えても、同じ bytes だった）。番号の 0 は、その code page を指す。
function ConvertFrom-ErrorByte {
    param([byte[]]$Bytes)
    try { [Text.UTF8Encoding]::new($false, $true).GetString($Bytes) }
    catch [Text.DecoderFallbackException] { [Text.Encoding]::GetEncoding(0).GetString($Bytes) }
}

# Git と SVN のクライアントを、シェルを通さず非対話で起動する。
# 引数は 1 個ずつ ArgumentList へ入れる。文字列に連結すると、空白・角括弧・日本語を含むパスが
# 別の引数に割れ、SVN はそれを「Skipped、終了 0」で受け流すためである。
function Invoke-ClientProcess {
    param(
        [Parameter(Mandatory)][ValidateSet('git', 'svn')][string]$Client,
        [Parameter(Mandatory)][string[]]$Arguments,
        [Parameter(Mandatory)][string]$WorkingDirectory,
        # 値が $null の項目は、子 process の環境から取り除く。
        [Collections.IDictionary]$Environment = @{},
        [AllowEmptyCollection()][byte[]]$InputBytes = @()
    )
    # .cmd や .ps1 の shim は引数を解釈し直すので、実行ファイルだけを探す。
    $command = Get-Command "$Client.exe" -CommandType Application -TotalCount 1 -ErrorAction Ignore
    if (-not $command) { throw "$Client が見つかりません。$Client のコマンドラインクライアントを導入し、PATH に入れてください。" }

    $start = [Diagnostics.ProcessStartInfo]::new($command.Source)
    $start.WorkingDirectory = $WorkingDirectory
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    foreach ($name in $Environment.Keys) {
        if ($null -eq $Environment[$name]) { [void]$start.Environment.Remove($name) }
        else { $start.Environment[$name] = [string]$Environment[$name] }
    }

    $process = [Diagnostics.Process]::Start($start)
    try {
        # 標準出力はバイト列で受ける。Git の blob とパスは、改行や文字コードの変換を受けると照合できない。
        $output = [IO.MemoryStream]::new()
        $copy = $process.StandardOutput.BaseStream.CopyToAsync($output)
        $errorOutput = [IO.MemoryStream]::new()
        $errorCopy = $process.StandardError.BaseStream.CopyToAsync($errorOutput)
        try {
            $process.StandardInput.BaseStream.Write($InputBytes, 0, $InputBytes.Length)
            $process.StandardInput.Close()
        }
        catch [IO.IOException] {
            # 入力を読み切らずに終わった子は、終了コードで失敗を伝える。
        }
        $process.WaitForExit()
        [void]$copy.GetAwaiter().GetResult(); [void]$errorCopy.GetAwaiter().GetResult()
        [pscustomobject]@{
            ExitCode = $process.ExitCode
            Bytes    = $output.ToArray()
            Text     = [Text.Encoding]::UTF8.GetString($output.GetBuffer(), 0, [int]$output.Length)
            Error    = ConvertFrom-ErrorByte $errorOutput.ToArray()
        }
    }
    finally {
        if (-not $process.HasExited) { $process.Kill($true) }
        $process.Dispose()
    }
}

# 失敗の説明に使う末尾の数行。packet trace（通信の記録）は落とす。
function Get-ClientErrorSummary {
    param([Parameter(Mandatory)]$Result)
    $lines = @($Result.Error -split "`r?`n" | Where-Object { $_.Trim() -and $_ -notmatch '\bpacket:' } | Select-Object -Last 5)
    "終了 $($Result.ExitCode)" + $(if ($lines.Count) { ': ' + ($lines -join ' / ') })
}

Export-ModuleMember -Function Invoke-ClientProcess, Get-ClientErrorSummary

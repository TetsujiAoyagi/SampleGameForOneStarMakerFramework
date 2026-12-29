# 4 つのテストが共に使う、実行の枠と素材。取得元と環境は、ツールを起動する前に作り終える。
# 期待値は、ここで作った元データから導く。ツールの出力を正解に使わない。
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:ToolRoot = Split-Path -Parent $PSScriptRoot
$script:ToolPath = Join-Path $ToolRoot 'source-assets.ps1'
$script:TestRoot = [IO.Path]::Combine([IO.Path]::GetTempPath(), 'sat-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
$script:ShardCount = 0; $script:ShardIndex = 0; $script:CaseIndex = 0
$script:Results = [Collections.Generic.List[object]]::new()
[void][IO.Directory]::CreateDirectory($TestRoot)

function Assert { param([bool]$Condition, [string]$Message) if (-not $Condition) { throw $Message } }

function Assert-Set {
    param([AllowEmptyCollection()][AllowNull()][object[]]$Expected, [AllowEmptyCollection()][AllowNull()][object[]]$Actual, [string]$Message)
    $left = [string[]]@($Expected | ForEach-Object { $_ } | Where-Object { $null -ne $_ }); $right = [string[]]@($Actual | ForEach-Object { $_ } | Where-Object { $null -ne $_ })
    [Array]::Sort($left, [StringComparer]::Ordinal); [Array]::Sort($right, [StringComparer]::Ordinal)
    Assert (($left -join "`n") -ceq ($right -join "`n")) "$Message`n  期待: $($left -join ' | ')`n  実際: $($right -join ' | ')"
}

function Invoke-Case {
    param([string]$Name, [scriptblock]$Body)
    if ($Name -notlike $script:CaseFilter) { return }
    if ($script:ShardCount -and ($script:CaseIndex++ % $script:ShardCount) -ne $script:ShardIndex) { return }
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $failure = $null
    try { $null = & $Body } catch { $failure = "$($_.Exception.Message)`n  $(@($_.ScriptStackTrace -split "`n" | Select-Object -First 4) -join "`n  ")" }
    $script:Results.Add([pscustomobject]@{ Name = $Name; Failure = $failure })
    Write-Host ('{0} {1} ({2:n1}s)' -f $(if ($failure) { 'FAIL' } else { 'PASS' }), $Name, $clock.Elapsed.TotalSeconds)
    if ($failure) { Write-Host "  $failure" }
}

# 対象 0 件は成功にしない。分けて流す時の 0 件は、起動した側が合計で見る。
function Complete-Test {
    foreach ($file in [IO.Directory]::EnumerateFiles($TestRoot, '*', [IO.SearchOption]::AllDirectories)) {
        if ([IO.File]::GetAttributes($file).HasFlag([IO.FileAttributes]::ReadOnly)) { [IO.File]::SetAttributes($file, 'Normal') }
    }
    try { [IO.Directory]::Delete($TestRoot, $true) } catch { Write-Host "一時領域が残りました: $TestRoot" }
    $failed = @($Results | Where-Object Failure).Count
    Write-Host "実行 $($Results.Count) 件、失敗 $failed 件"
    exit $(if ($failed -or -not ($Results.Count -or $script:ShardCount)) { 1 } else { 0 })
}

function Invoke-Process {
    param([string]$File, [string[]]$Arguments, [string]$WorkingDirectory = $TestRoot, [hashtable]$Environment = @{}, [switch]$AllowFailure)
    $start = [Diagnostics.ProcessStartInfo]::new($File)
    $start.WorkingDirectory = $WorkingDirectory
    $start.UseShellExecute = $false; $start.CreateNoWindow = $true
    $start.RedirectStandardInput = $true; $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    $start.StandardOutputEncoding = $start.StandardErrorEncoding = [Text.UTF8Encoding]::new($false)
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    foreach ($name in $Environment.Keys) { $start.Environment[$name] = $Environment[$name] }
    $process = [Diagnostics.Process]::Start($start)
    $process.StandardInput.Close()
    $errorText = $process.StandardError.ReadToEndAsync()
    $output = $process.StandardOutput.ReadToEnd()
    $process.WaitForExit()
    $result = [pscustomobject]@{ ExitCode = $process.ExitCode; Out = $output; Err = $errorText.GetAwaiter().GetResult() }
    if (-not $AllowFailure -and $result.ExitCode) { throw "$File $($Arguments -join ' '): 終了 $($result.ExitCode) $($result.Err)" }
    $result
}

function Invoke-Tool {
    param([string[]]$Arguments, [string]$WorkingDirectory = $TestRoot, [hashtable]$Environment = @{})
    Invoke-Process ([Environment]::ProcessPath) (@('-NoProfile', '-File', $ToolPath) + $Arguments) $WorkingDirectory $Environment -AllowFailure
}

function Invoke-Checkout {
    param([string]$Config, [string]$Role, [string]$ProfileName, [string]$Destination, [hashtable]$Environment = @{})
    Invoke-Tool @('checkout', '-Config', $Config, '-Role', $Role, '-Profile', $ProfileName, '-Destination', $Destination) -Environment $Environment
}

function Assert-Success { param($Result) Assert ($Result.ExitCode -eq 0) "成功するはずが、終了 $($Result.ExitCode): $($Result.Err)" }

# 失敗は、非 0 と、原因を示す文と、保存先・一時領域が残らない事の 3 つで見る。
function Assert-Failure {
    param($Result, [string]$Reason, [string]$Destination)
    Assert ($Result.ExitCode -ne 0) "失敗するはずが成功した: $($Result.Out)"
    Assert ($Result.Err -match $Reason) "原因が '$Reason' でない: $($Result.Err)"
    Assert ($Result.Out -notmatch '取得しました') '失敗なのに成功を表示した'
    Assert (-not [IO.Path]::Exists($Destination)) '失敗なのに保存先が在る'
    Assert-NoWorkArea (Split-Path -Parent $Destination)
}

function Assert-NoWorkArea { param([string]$Parent) Assert (@([IO.Directory]::GetDirectories($Parent, '.sa-*')).Count -eq 0) "一時領域が残っている: $Parent" }

function New-Content {
    param([string]$Seed, [int]$Size = 600)
    # NUL を含むバイナリにして、改行の変換と差分の圧縮に左右されないようにする。
    $bytes = [byte[]]::new($Size)
    [Random]::new([BitConverter]::ToInt32([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($Seed)), 0)).NextBytes($bytes)
    $bytes[0] = 0
    , $bytes
}

function Write-Content {
    param([string]$Root, [string]$Path, [byte[]]$Bytes)
    $file = [IO.Path]::Combine($Root, $Path)
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
    [IO.File]::WriteAllBytes($file, $Bytes)
}

function Get-Sha256 { param([byte[]]$Bytes) [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes)).ToLowerInvariant() }

# 両 VCS に置く同じ素材。.psd は Git では LFS で管理する。選択の内と外に、LFS と大きいファイルを置く。
function Get-Material {
    $material = [ordered]@{}
    foreach ($path in 'root.bin', 'town/readme.bin', 'town/models/deep/roof.bin', 'town/audio/bell.wav', 'forest/readme.bin',
        'shared/colors.ase', 'shared/other.ase') { $material[$path] = New-Content $path }
    foreach ($path in 'town/models/house.fbx', 'forest/models/tree.fbx') { $material[$path] = New-Content $path 200000 }
    foreach ($path in 'town/models/house.psd', 'forest/models/tree.psd') { $material[$path] = New-Content $path 5000 }
    $material
}

# 計画 §1 の表から人が書き写した、3 組の期待。
$script:ExpectedSelection = [ordered]@{
    'background/town'   = 'town/models/house.fbx', 'town/models/house.psd', 'town/models/deep/roof.bin', 'shared/colors.ase'
    'background/forest' = 'forest/models/tree.fbx', 'forest/models/tree.psd', 'shared/colors.ase'
    'sound/town'        = , 'town/audio/bell.wav'
}

function Get-ExampleConfig {
    param([hashtable]$Source)
    [ordered]@{
        version = 1
        source  = $Source
        roles   = [ordered]@{ background = [ordered]@{ town = @('town-art'); forest = @('forest-art') }; sound = @{ town = @('town-sound') } }
        groups  = [ordered]@{
            'palette'    = @{ paths = @('shared/colors.ase') }
            'town-art'   = @{ paths = @('town/models/'); requires = @('palette') }
            'forest-art' = @{ paths = @('forest/models/'); requires = @('palette') }
            'town-sound' = @{ paths = @('town/audio/') }
        }
    }
}

# 1 職種・1 設定で、渡したパスだけを選ぶ設定。
function Get-PathConfig {
    param([hashtable]$Source, [string[]]$Paths)
    [ordered]@{ version = 1; source = $Source; roles = @{ r = @{ p = @('g') } }; groups = @{ g = @{ paths = $Paths } } }
}

function Save-Config {
    param([string]$Folder, $Config)
    $path = Join-Path $Folder ('config-' + [Guid]::NewGuid().ToString('N').Substring(0, 6) + '.json')
    [IO.File]::WriteAllText($path, (ConvertTo-Json $Config -Depth 10))
    $path
}

function Get-FileUrl { param([string]$Path) 'file:///' + $Path.Replace('\', '/') }

# 作業コピーの実ファイル。管理領域を除く。値は SHA-256。
function Get-WorkingFile {
    param([string]$Root)
    $files = @{}
    foreach ($file in [IO.Directory]::EnumerateFiles($Root, '*', [IO.EnumerationOptions]@{ RecurseSubdirectories = $true; AttributesToSkip = 0 })) {
        $path = [IO.Path]::GetRelativePath($Root, $file).Replace('\', '/')
        if ($path -notmatch '^\.(git|svn)(/|$)') { $files[$path] = Get-Sha256 ([IO.File]::ReadAllBytes($file)) }
    }
    $files
}

function Assert-WorkingFile {
    param([string]$Root, $Material, [string[]]$Paths)
    $actual = Get-WorkingFile $Root
    Assert-Set $Paths $actual.Keys '実ファイルの集合'
    foreach ($path in $Paths) { Assert ($actual[$path] -ceq (Get-Sha256 $Material[$path])) "内容が違う: $path" }
}

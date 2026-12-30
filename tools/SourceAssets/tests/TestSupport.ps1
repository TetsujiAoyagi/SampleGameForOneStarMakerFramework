# 5 つのテストが共に使う、実行の枠と素材。取得元と環境は、ツールを起動する前に作り終える。
# 期待値は、ここで作った元データから導く。ツールの出力を正解に使わない。
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:ToolRoot = Split-Path -Parent $PSScriptRoot
$script:ToolPath = Join-Path $ToolRoot 'source-assets.ps1'
$script:TestRoot = [IO.Path]::Combine([IO.Path]::GetTempPath(), 'sat-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
$script:ShardCount = 0; $script:ShardIndex = 0; $script:CaseIndex = 0
$script:Results = [Collections.Generic.List[object]]::new()
$script:RecordFile = $null
$script:Checking = $false; $script:AssertFailed = $false
[void][IO.Directory]::CreateDirectory($TestRoot)

# 判定の担当が後から期待と実際を照合できるように、原記録を 1 行 1 件の JSON で残す。-Record を渡した時だけ書く。
# 一時領域は最後に消すので、照合に要る値はここに写す。素材の本体は写さない。
function Write-Record {
    param([string]$Kind, [Collections.IDictionary]$Data)
    if (-not $RecordFile) { return }
    $line = [ordered]@{ time = [DateTime]::UtcNow.ToString('o'); kind = $Kind }
    foreach ($key in $Data.Keys) { $line[$key] = $Data[$key] }
    [IO.File]::AppendAllText($RecordFile, (ConvertTo-Json $line -Depth 5 -Compress) + "`n")
}

function Start-Record {
    param([string]$Folder, [string]$Name)
    if (-not $Folder) { return }
    $full = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Folder)
    [void][IO.Directory]::CreateDirectory($full)
    $path = Join-Path $full "$Name.jsonl"
    # 前の run の記録に足すと、どちらの run の物か分からなくなる。
    if ([IO.File]::Exists($path)) { throw "記録が既に在ります。新しいフォルダを指定してください: $path" }
    $script:RecordFile = $path
    # 版の取得は、記録だけに要る。クライアントが無くても、その事を記録して進む。
    $ask = { param($File, $Arguments) try { (Invoke-Process $File $Arguments $ToolRoot -AllowFailure).Out.Trim() } catch { "取得できない: $($_.Exception.Message)" } }
    Write-Record 'run' ([ordered]@{
            command = [Environment]::CommandLine; head = (& $ask git @('rev-parse', 'HEAD')); changed = (& $ask git @('status', '--porcelain', '--', '.'))
            os = [Environment]::OSVersion.VersionString; powershell = "$($PSVersionTable.PSVersion)"; git = (& $ask git @('--version')); lfs = (& $ask git @('lfs', 'version')); svn = (& $ask svn @('--version', '--quiet'))
        })
}

# failure は、成り立たない時に出す文。成り立った時も、何を見たかの印として残す。
function Assert { param([bool]$Condition, [string]$Message) Write-Record 'assert' ([ordered]@{ holds = $Condition; failure = $Message }); if (-not $Condition) { $script:AssertFailed = $true; throw $Message } }

function Assert-Set {
    param([AllowEmptyCollection()][AllowNull()][object[]]$Expected, [AllowEmptyCollection()][AllowNull()][object[]]$Actual, [string]$Message)
    $left = [string[]]@($Expected | ForEach-Object { $_ } | Where-Object { $null -ne $_ }); $right = [string[]]@($Actual | ForEach-Object { $_ } | Where-Object { $null -ne $_ })
    [Array]::Sort($left, [StringComparer]::Ordinal); [Array]::Sort($right, [StringComparer]::Ordinal)
    Write-Record 'compare' ([ordered]@{ what = $Message; expected = $left; actual = $right })
    Assert (($left -join "`n") -ceq ($right -join "`n")) "$Message`n  期待: $($left -join ' | ')`n  実際: $($right -join ' | ')"
}

# -Judged のケースは、準備の失敗と製品の違反を分ける。Enter-Check は「前提が成り立った」印で、印の後の検査の
# 不成立だけを FAIL とする。準備の失敗、検査でない例外、印の無いまま終わった回は、何も確かめていないので UNKNOWN。
function Enter-Setup { param([string]$What) $script:Checking = $false; Write-Record 'stage' ([ordered]@{ stage = 'setup'; what = $What }) }
function Enter-Check { param([string]$What) $script:Checking = $true; Write-Record 'stage' ([ordered]@{ stage = 'check'; what = $What }) }

function Invoke-Case {
    param([string]$Name, [scriptblock]$Body, [switch]$Judged)
    if ($Name -notlike $script:CaseFilter) { return }
    if ($script:ShardCount -and ($script:CaseIndex++ % $script:ShardCount) -ne $script:ShardIndex) { return }
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $failure = $null
    $script:Checking = $false; $script:AssertFailed = $false
    Write-Record 'case' ([ordered]@{ name = $Name })
    try { $null = & $Body } catch { $failure = "$($_.Exception.Message)`n  $(@($_.ScriptStackTrace -split "`n" | Select-Object -First 4) -join "`n  ")" }
    $word = $failure ? 'FAIL' : 'PASS'
    if ($Judged -and -not $failure -and -not $script:Checking) { $failure = '前提が成り立った印が無いまま終わった' }
    if ($Judged -and $failure -and -not ($script:Checking -and $script:AssertFailed)) { $word = 'UNKNOWN' }
    $script:Results.Add([pscustomobject]@{ Name = $Name; Failure = $failure })
    Write-Record 'result' ([ordered]@{ name = $Name; result = $word; failure = $failure })
    Write-Host ('{0} {1} ({2:n1}s)' -f $word, $Name, $clock.Elapsed.TotalSeconds)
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
    $code = $(if ($failed -or -not ($Results.Count -or $script:ShardCount)) { 1 } else { 0 })
    Write-Record 'end' ([ordered]@{ count = $Results.Count; failed = $failed; exitCode = $code })
    exit $code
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
    Write-Record 'process' ([ordered]@{ file = $File; arguments = $Arguments; folder = $WorkingDirectory; environment = $Environment; exitCode = $result.ExitCode; out = $result.Out; err = $result.Err })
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

function Get-Message { param([scriptblock]$Body) try { $null = & $Body; $null } catch { $_.Exception.Message } }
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

# 場所の雛形（version 2）の素材。区画 north に 1_2・1_3・9_9、south に 5_5 が在る。light は 1_2 にだけ在り、9_9 には base が無い。
function Get-PlaceMaterial {
    $material = [ordered]@{}
    foreach ($path in 'areas/common.bin', 'areas/kit/a.bin', 'areas/kit/deep/b.bin', 'areas/spare/s.bin', 'areas/deep/only/d.bin',
        'areas/north/info.bin', 'areas/north/glow/g.psd', 'areas/north/spare/s.psd', 'areas/north/cells/list.bin', 'areas/south/info.bin', 'areas/south/glow/g.psd',
        'areas/north/cells/north_1_2/north_light_1_2/l.psd', 'areas/north/cells/north_9_9.bin', 'areas/north/cells/north_9_9/cell.bin') { $material[$path] = New-Content $path 2000 }
    foreach ($place in @('north', '1_2'), @('north', '1_3'), @('south', '5_5')) {
        $area, $cell = $place; $root = "areas/$area/cells/${area}_$cell"
        foreach ($path in "$root.bin", "$root/cell.bin", "$root/${area}_base_$cell/b.bin", "$root/${area}_base_$cell/deep/c.bin", "$root/notes/n.bin") { $material[$path] = New-Content $path 2000 }
    }
    $material
}

# 上の素材から人が書き写した期待。
$script:PlaceShared = 'areas/common.bin', 'areas/kit/a.bin', 'areas/kit/deep/b.bin', 'areas/north/info.bin'
$script:PlaceCell = @{
    '1_2' = 'areas/north/cells/north_1_2.bin', 'areas/north/cells/north_1_2/cell.bin', 'areas/north/cells/north_1_2/north_base_1_2/b.bin', 'areas/north/cells/north_1_2/north_base_1_2/deep/c.bin'
    '1_3' = 'areas/north/cells/north_1_3.bin', 'areas/north/cells/north_1_3/cell.bin', 'areas/north/cells/north_1_3/north_base_1_3/b.bin', 'areas/north/cells/north_1_3/north_base_1_3/deep/c.bin'
}
$script:PlaceLight = 'areas/north/cells/north_1_2/north_light_1_2/l.psd'

# lamp と painter は同じ素材を選び、painter だけが場所の組を持つ。
function Get-PlaceConfig {
    param([hashtable]$Source)
    $cell = 'areas/{area}/cells/{area}_{cell}'
    [ordered]@{
        version  = 2
        source   = $Source
        roles    = [ordered]@{
            builder = [ordered]@{ '{area}/{cell}' = @('shared', 'cell') }
            lamp    = [ordered]@{ '{area}/{cell}' = @('shared', 'cell', 'light') }
            painter = [ordered]@{ '{area}/{cell}' = @('shared', 'cell', 'light') }
        }
        together = @{ painter = @(, @('north/1_2', 'north/1_3')) }
        groups   = [ordered]@{
            shared = @{ paths = @('areas/*', 'areas/kit/', 'areas/{area}/*') }
            cell   = @{ paths = @("$cell.bin", "$cell/*", "$cell/{area}_base_{cell}/") }
            light  = @{ optional = @("$cell/{area}_light_{cell}/") }
        }
    }
}

# 1 職種・1 設定で、必須と任意のパスをそのまま選ぶ version 2 の設定。
function Get-OptionalConfig {
    param([hashtable]$Source, [string[]]$Paths = @(), [string[]]$Optional = @())
    $group = @{}; if ($Paths) { $group.paths = $Paths }; if ($Optional) { $group.optional = $Optional }
    [ordered]@{ version = 2; source = $Source; roles = @{ r = @{ p = @('g') } }; groups = @{ g = $group } }
}

# 無い物の扱い。両方の VCS で、同じ期待を確かめる。
function Assert-PlaceFailure {
    param($Source, [string]$Folder, [string]$Destination)
    $place = Save-Config $Folder (Get-PlaceConfig $Source)
    # 区画も番地も在るが、その組み合わせが無い場所と、綴りの誤り。
    foreach ($bad in 'north/5_5', 'north/1-2', 'North/1_2') {
        $area, $cell = $bad.Split('/')
        Assert-Failure (Invoke-Checkout $place lamp $bad $Destination) ([regex]::Escape("areas/$area/cells/${area}_$cell.bin（取得元に無い）")) $Destination
    }
    # 組のうち、指定していない側にだけ必須の欠けが在る。
    $config = Get-PlaceConfig $Source; $config.together.painter = @(, @('north/1_2', 'north/9_9')); $pair = Save-Config $Folder $config
    Assert-Failure (Invoke-Checkout $pair painter 'north/1_2' $Destination) 'areas/north/cells/north_9_9/north_base_9_9/（取得元に無い）' $Destination
    # 種類の違う任意、直下が 0 件の必須、任意だけで全部無い選択。
    foreach ($bad in @(@(), @('areas/kit', 'areas/common.bin'), 'areas/kit（ファイルの指定だが'), @(@(), @('areas/common.bin/', 'areas/kit/'), 'areas/common\.bin/（フォルダの指定だが'),
        @(@(), @('areas/common.bin/*', 'areas/kit/'), 'areas/common\.bin/\*（フォルダの指定だが'), @(@('areas/north/cells/north_1_2/*', 'areas/north/cells/north_1_2/north_light_1_2/none/*'), @(), 'none/\*（取得元に無い'),
        @(@('areas/kit/', 'town/*', 'forest/*', 'shared/*', 'areas/deep/*'), @(), 'areas/deep/\*（直下にファイルが 1 件も無い'), @(@(), @('areas/none/', 'areas/deep/*'), '任意の物も含めて.*areas/deep/\*、areas/none/')) {
        Assert-Failure (Invoke-Checkout (Save-Config $Folder (Get-OptionalConfig $Source $bad[0] $bad[1])) r p $Destination) $bad[2] $Destination
    }
}

# 結果の「取得元に無い（任意）」の下に並ぶパスを比べる。Head を渡すと、その見出しの下を比べる。
function Assert-AbsentNotice {
    param($Result, [string[]]$Paths, [string]$Head = '取得元に無い（任意）:')
    $lines = @($Result.Out -split "`r?`n"); $start = [Array]::IndexOf($lines, $Head)
    $shown = @(if ($start -ge 0) { for ($i = $start + 1; $i -lt $lines.Count -and $lines[$i].StartsWith('  '); $i++) { $lines[$i].Trim() } })
    Assert-Set $Paths $shown "「$Head」の表示"
}
$script:SubmoduleHead = '取得元に在るが、submodule なので取得しない（任意）:'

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

# 作業コピーの元の状態。管理領域の外の全パスの SHA-256（フォルダとリンクは種類だけ）と、status の全行と、staged の中身。
# Git の status は、index を書くと試験の条件が変わるので、必ず --no-optional-locks で取る。
# SVN の status は、未管理のフォルダを 1 行にまとめるので、中のファイルに開いて比べる。
function Get-WorkState {
    param([string]$Root, [string]$Vcs)
    $paths = @{}; $pending = [Collections.Generic.Stack[IO.DirectoryInfo]]::new(); $pending.Push([IO.DirectoryInfo]::new($Root))
    while ($pending.Count) {
        foreach ($entry in $pending.Pop().EnumerateFileSystemInfos()) {
            $path = [IO.Path]::GetRelativePath($Root, $entry.FullName).Replace('\', '/')
            if ($path -in '.git', '.svn') { continue }
            if ($entry.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) { $paths[$path] = 'リンク' }
            elseif ($entry -is [IO.DirectoryInfo]) { $paths["$path/"] = 'フォルダ'; $pending.Push($entry) }
            else { $paths[$path] = Get-Sha256 ([IO.File]::ReadAllBytes($entry.FullName)) }
        }
    }
    if ($Vcs -ceq 'git') {
        $status = @((Invoke-Process 'git' @('--no-optional-locks', 'status', '--porcelain=v1', '-z', '-uall', '--ignored', '--no-renames') $Root).Out.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)) +
            @((Invoke-Process 'git' @('--no-optional-locks', 'diff-index', '--cached', '-z', '--no-renames', 'HEAD') $Root).Out.Replace("`0:", "`n:").Trim([char]0).Split("`n") | ForEach-Object { 'staged ' + $_.Replace([char]0, ' ') })
    }
    else {
        $status = @((Invoke-Process 'svn' @('status', '--non-interactive', '--no-ignore', '--ignore-externals') $Root).Out -split "`r?`n" | Where-Object { $_.Trim() } | ForEach-Object {
                $line = $_.Replace('\', '/'); $path = $line.Length -gt 8 ? $line.Substring(8) : ''
                if ($line -cmatch '^[?I]' -and $paths.ContainsKey("$path/")) { $paths.get_Keys() | Where-Object { $_.StartsWith("$path/", [StringComparison]::Ordinal) -and -not $_.EndsWith('/') } | ForEach-Object { $line.Substring(0, 8) + $_ } } else { $line }
            })
    }
    [pscustomobject]@{ Paths = $paths; Status = $status }
}

# 元の状態が全部同じで、増分が期待と一致する事を確かめる。Added は、足されるはずのパス → SHA-256。
function Assert-WorkState {
    param($Before, $After, [Collections.IDictionary]$Added = @{}, [string]$Message = '作業コピー')
    Assert-Set @($Before.Paths.get_Keys() | ForEach-Object { "$_ $($Before.Paths[$_])" }) @($Before.Paths.get_Keys() | ForEach-Object { "$_ $($After.Paths[$_] ?? '無し')" }) "${Message}: 元の状態のパスと SHA-256"
    Assert-Set $Before.Status $After.Status "${Message}: status と staged"
    $wanted = @{}; foreach ($path in $Added.get_Keys()) { $wanted[$path] = $Added[$path]; for ($i = $path.LastIndexOf('/', $path.Length - 2); $i -gt 0; $i = $path.LastIndexOf('/', $i - 1)) { $wanted[$path.Substring(0, $i + 1)] = 'フォルダ' } }
    Assert-Set @($wanted.get_Keys() | Where-Object { -not $Before.Paths.ContainsKey($_) } | ForEach-Object { "$_ $($wanted[$_])" }) @($After.Paths.get_Keys() | Where-Object { -not $Before.Paths.ContainsKey($_) } | ForEach-Object { "$_ $($After.Paths[$_])" }) "${Message}: 増分のパスと SHA-256"
}

# 外側の追跡ファイルの内容。値は SHA-256。ディスクに無い事も値として比べる。
function Get-TrackedFile { param([string]$Outer, [string[]]$Paths) foreach ($path in $Paths) { $file = Join-Path $Outer $path; "$path = $([IO.File]::Exists($file) ? (Get-Sha256 ([IO.File]::ReadAllBytes($file))) : '無し')" } }

# 外側の Git の設定と追跡ファイル。公開に成功しても変わらない物だけで、未追跡の 1 項目が増える status は含めない。
function Get-OuterGitContent {
    param([string]$Outer)
    foreach ($name in '.git/config', '.git/config.worktree', '.git/info/sparse-checkout') { $path = Join-Path $Outer $name; "$name = $([IO.File]::Exists($path) ? [IO.File]::ReadAllText($path) : '無し')" }
    Get-TrackedFile $Outer (Invoke-Process 'git' @('ls-files', '-z') $Outer).Out.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)
}

function Assert-WorkingFile {
    param([string]$Root, $Material, [string[]]$Paths)
    $actual = Get-WorkingFile $Root
    Assert-Set @($Paths | ForEach-Object { "$_ $(Get-Sha256 $Material[$_])" }) @($actual.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) "実ファイルの集合と SHA-256（$Root）"
}

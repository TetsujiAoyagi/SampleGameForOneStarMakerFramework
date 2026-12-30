[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$IdentityLock,
    [Parameter(Mandatory)][string]$PathLock,
    [Parameter(Mandatory)][string]$Signals,
    [Parameter(Mandatory)][string]$Revision,
    [ValidateRange(1, 720)][int]$HoldSeconds = 300
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$folder = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'OneStarMaker/RevisionLocks/v1'
$locks = @($IdentityLock, $PathLock) | Sort-Object -Unique
if ($locks.Count -ne 2) { throw 'The fixture requires both existing lease files.' }
$held = [Collections.Generic.List[IO.FileStream]]::new()
$watcher = [IO.FileSystemWatcher]::new($Signals, 'lease-release')
try {
    foreach ($lock in $locks) {
        if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($lock)) -ine $folder -or
            [IO.Path]::GetFileName($lock) -cnotmatch '^[a-f0-9]{64}\.lock$') { throw 'The lease path is outside the revision lock directory.' }
        $held.Add([IO.File]::Open($lock, 'Open', 'Read', 'Read'))
    }
    $ready = @{ pid = $PID; revision = $Revision; locks = $locks } | ConvertTo-Json
    $temporary = Join-Path $Signals 'lease-ready.tmp'
    [IO.File]::WriteAllText($temporary, $ready)
    [IO.File]::Move($temporary, (Join-Path $Signals 'lease-ready.json'))
    $deadline = [DateTime]::UtcNow.AddSeconds($HoldSeconds)
    $release = Join-Path $Signals 'lease-release'
    while (!(Test-Path -LiteralPath $release -PathType Leaf)) {
        if ([DateTime]::UtcNow -ge $deadline) { throw 'Lease release signal timed out.' }
        [void]$watcher.WaitForChanged([IO.WatcherChangeTypes]::Created, 500)
    }
}
finally {
    foreach ($stream in $held) { $stream.Dispose() }
    $watcher.Dispose()
}
[IO.File]::WriteAllText((Join-Path $Signals 'lease-released'), $Revision)

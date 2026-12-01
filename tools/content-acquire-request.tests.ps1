#requires -Version 7.0
<#
.SYNOPSIS
    content-acquire-request.ps1（取得の依頼の公開入口）を一時 directory の fixture で検証する。Unity を使わない。
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$scriptPath = Join-Path $PSScriptRoot 'content-acquire-request.ps1'
$pwshPath = (Get-Process -Id $PID).Path
$fixtureBase = Join-Path ([IO.Path]::GetTempPath()) ('osm-acquire-request-tests-' + [Guid]::NewGuid().ToString('N'))
$passed = 0
$failed = 0

function New-Project([string]$Name, [switch]$NotAProject) {
    $root = Join-Path $fixtureBase $Name
    [void][IO.Directory]::CreateDirectory((Join-Path $root 'ProjectSettings'))
    if (-not $NotAProject) { [IO.File]::WriteAllText((Join-Path $root 'ProjectSettings/ProjectVersion.txt'), "m_EditorVersion: 6000.6.9f1`n") }
    return $root
}

function Invoke-Request([string[]]$Arguments) {
    $output = & $pwshPath -NoProfile -File $scriptPath @Arguments 2>&1
    return [pscustomobject]@{ ExitCode=$LASTEXITCODE; Output=($output -join "`n") }
}

function Test-Case([string]$Name, [scriptblock]$Body) {
    try {
        & $Body
        $script:passed++
        Write-Host "PASS $Name"
    }
    catch {
        $script:failed++
        Write-Host "FAIL ${Name}: $_"
    }
}

function Assert([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }

try {
    Test-Case 'writes a version 1 request into the project UserSettings only, through a temporary name' {
        $project = New-Project 'one'
        $result = Invoke-Request @('-ProjectPath', $project)
        Assert ($result.ExitCode -eq 0) "exit $($result.ExitCode): $($result.Output)"
        $files = @(Get-ChildItem -LiteralPath $project -Recurse -File | ForEach-Object { [IO.Path]::GetRelativePath($project, $_.FullName).Replace('\', '/') } | Sort-Object)
        Assert ((($files) -join ',') -ceq 'ProjectSettings/ProjectVersion.txt,UserSettings/OSMContentAcquireRequest.json') "files: $($files -join ',')"
        $request = Get-Content -Raw -LiteralPath (Join-Path $project 'UserSettings/OSMContentAcquireRequest.json') | ConvertFrom-Json
        Assert ($request.version -eq 1 -and $request.requestId -match '^[0-9a-f]{32}$' -and $request.source -ceq 'script' -and $request.requestedUtc) "request: $(ConvertTo-Json $request -Compress)"
        Assert (@($request.PSObject.Properties.Name) -join ',' -ceq 'version,requestId,requestedUtc,source') 'the request carries target values'
    }

    Test-Case 'a later request replaces the earlier one' {
        $project = New-Project 'replace'
        [void](Invoke-Request @('-ProjectPath', $project, '-Source', 'first'))
        [void](Invoke-Request @('-ProjectPath', $project, '-Source', 'hook'))
        $request = Get-Content -Raw -LiteralPath (Join-Path $project 'UserSettings/OSMContentAcquireRequest.json') | ConvertFrom-Json
        Assert ($request.source -ceq 'hook') "source $($request.source)"
    }

    Test-Case 'two concurrent invocations both succeed and leave one readable request and no temporary file' {
        $project = New-Project 'concurrent'
        $jobs = 1..2 | ForEach-Object {
            Start-Job -ScriptBlock { param($pwsh, $script, $project) & $pwsh -NoProfile -File $script -ProjectPath $project *> $null; $LASTEXITCODE } -ArgumentList $pwshPath, $scriptPath, $project
        }
        $codes = @($jobs | Wait-Job | Receive-Job)
        $jobs | Remove-Job
        Assert ((($codes) -join ',') -ceq '0,0') "exit codes $($codes -join ',')"
        $files = @(Get-ChildItem -LiteralPath (Join-Path $project 'UserSettings') -File | ForEach-Object Name)
        Assert ((($files) -join ',') -ceq 'OSMContentAcquireRequest.json') "files: $($files -join ',')"
        $request = Get-Content -Raw -LiteralPath (Join-Path $project 'UserSettings/OSMContentAcquireRequest.json') | ConvertFrom-Json
        Assert ($request.version -eq 1 -and $request.requestId) 'unreadable request'
    }

    Test-Case 'a path that is not a Unity project is refused without writing' {
        $project = New-Project 'notproject' -NotAProject
        $result = Invoke-Request @('-ProjectPath', $project)
        Assert ($result.ExitCode -ne 0) 'exit 0 for a non-project'
        Assert (-not [IO.Directory]::Exists((Join-Path $project 'UserSettings'))) 'wrote into a non-project'
    }

    Test-Case 'the default project is the unity directory of the same checkout' {
        $checkout = Join-Path $fixtureBase 'checkout'
        [void][IO.Directory]::CreateDirectory((Join-Path $checkout 'tools'))
        Copy-Item -LiteralPath $scriptPath -Destination (Join-Path $checkout 'tools/content-acquire-request.ps1')
        $unity = Join-Path $checkout 'unity'
        [void][IO.Directory]::CreateDirectory((Join-Path $unity 'ProjectSettings'))
        [IO.File]::WriteAllText((Join-Path $unity 'ProjectSettings/ProjectVersion.txt'), "m_EditorVersion: 6000.6.9f1`n")
        & $pwshPath -NoProfile -File (Join-Path $checkout 'tools/content-acquire-request.ps1') *> $null
        Assert ($LASTEXITCODE -eq 0 -and [IO.File]::Exists((Join-Path $unity 'UserSettings/OSMContentAcquireRequest.json'))) 'default project'
    }
}
finally {
    if ([IO.Directory]::Exists($fixtureBase)) { Remove-Item -LiteralPath $fixtureBase -Recurse -Force }
}

Write-Host "content-acquire-request offline: $($passed + $failed) executed, $failed failed"
if ($failed -ne 0) { exit 1 }
exit 0

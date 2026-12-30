#requires -Version 7.4
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# 設定から「何を取るか」を決める。VCS もディスク上の素材も見ない。設定の書式は Config.psm1 が解釈する。
# 名前とパスは大文字小文字を区別するので、PowerShell の既定の比較（区別しない）を使わない。
Import-Module (Join-Path $PSScriptRoot 'Config.psm1')

# plan と checkout が共に使う唯一の選択。パスごとに、どの場所の、どのグループを経て選ばれたかを残す。
function Resolve-SourceSelection {
    param([Parameter(Mandatory)]$Config, [Parameter(Mandatory)][string]$Role, [Parameter(Mandatory)][string]$ProfileName)
    if (-not $Config.Roles.ContainsKey($Role)) { throw "職種 '$Role' は設定に在りません。在るのは: $($Config.Roles.get_Keys() -join ', ')" }
    $places = @($ProfileName)
    if ($Config.Together -and $Config.Together.ContainsKey($Role)) {
        foreach ($set in $Config.Together[$Role]) { if ($ProfileName -cin $set) { $places += @($set | Where-Object { $_ -cne $ProfileName }) } }
    }

    $selected = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::Ordinal)
    foreach ($place in $places) {
        $found = Find-SourceProfile $Config.Roles[$Role] $place "職種 '$Role'"
        foreach ($step in Get-GroupTrail $Config.Groups $found.Groups) {
            $reason = "$Role/$place > $($step.Trail)"
            foreach ($item in $step.Group.Paths) {
                $path = Expand-SourcePath $item $found.Values "場所 '$place' の groups.$($step.Name)"
                if (-not $selected.ContainsKey($path.Text)) {
                    $selected.Add($path.Text, [pscustomobject]@{ Path = $path.Text; Kind = $path.Kind; Name = $path.Name; Optional = $true; Reasons = [Collections.Generic.List[string]]::new() })
                }
                # 1 か所でも必須なら、必須である。
                if (-not $path.Optional) { $selected[$path.Text].Optional = $false }
                if (-not $selected[$path.Text].Reasons.Contains($reason)) { $selected[$path.Text].Reasons.Add($reason) }
            }
        }
    }
    # .Values と書くと、'Values' という名前のパスが在る時に、それだけを返す（Config.psm1 の先頭）。
    $selected.get_Values()
}

# 前の選択に、新しい選択を足す。種類と名前が同じ物は重ねない。
# 前にファイルだった名前を、新しい選択がフォルダとして選ぶ時は、前の方を落とす。取得元ではもうフォルダなので
# 何も選んでおらず、残すと、Git の規則の「同名のフォルダを外す」行が新しい選択を打ち消す。
function Join-Selection {
    param([Parameter(Mandatory)][AllowEmptyCollection()][object[]]$First, [Parameter(Mandatory)][AllowEmptyCollection()][object[]]$Second)
    $folders = [Collections.Generic.HashSet[string]]::new([string[]]@($Second | Where-Object Kind -CNE 'File' | ForEach-Object Name), [StringComparer]::Ordinal)
    $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($item in @($First | Where-Object { $_.Kind -cne 'File' -or -not $folders.Contains($_.Name) }) + $Second) {
        if ($seen.Add("$($item.Kind) $($item.Name)")) { $item }
    }
}

# ほかの選択が必ず含む物を除く。フォルダは配下の全部を、直下の指定は直下のファイルを含む。
function Get-MinimalSelection {
    param([Parameter(Mandatory)][object[]]$Selection)
    $folders = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $directs = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($item in $Selection) { if ($item.Kind -ceq 'Folder') { [void]$folders.Add($item.Name) } elseif ($item.Kind -ceq 'Direct') { [void]$directs.Add($item.Name) } }
    foreach ($item in $Selection) {
        $parent = Get-ParentName $item.Name
        $covered = ($item.Kind -ceq 'File' -and $directs.Contains($parent)) -or ($item.Kind -ceq 'Direct' -and $folders.Contains($item.Name))
        for (; $parent -and -not $covered; $parent = Get-ParentName $parent) { $covered = $folders.Contains($parent) }
        if (-not $covered) { $item }
    }
}

function Get-ParentName { param([string]$Name) $Name.Substring(0, [Math]::Max(0, $Name.LastIndexOf('/'))) }

# 固定した版の一覧から、展開されるはずのファイルを導く。取得後の実ファイルとの照合の基準になる。
# Folders は末尾の / を付けない名前。取得元に無い任意のパスは、失敗にせず Absent へ足す。
# Submodules は、在っても取得しない Git の submodule の名前。それを指す任意のパスは、Absent と分けて Skipped へ足す。
function Get-ExpectedFile {
    param(
        [Parameter(Mandatory)][object[]]$Selection,
        [Parameter(Mandatory)][AllowEmptyCollection()][Collections.Generic.HashSet[string]]$Files,
        [Parameter(Mandatory)][AllowEmptyCollection()][Collections.Generic.HashSet[string]]$Folders,
        [AllowEmptyCollection()][Collections.Generic.List[string]]$Absent = [Collections.Generic.List[string]]::new(),
        [AllowEmptyCollection()][Collections.Generic.HashSet[string]]$Submodules = [Collections.Generic.HashSet[string]]::new(),
        [AllowEmptyCollection()][Collections.Generic.List[string]]$Skipped = [Collections.Generic.List[string]]::new()
    )
    $problems = [Collections.Generic.List[string]]::new()
    $expected = [Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
    foreach ($item in $Selection) {
        $missing = $null
        if ($Submodules.Contains($item.Name)) {
            if ($item.Optional) { $Skipped.Add($item.Path) } else { $problems.Add("$($item.Path)（取得元に在るが、submodule なので取得しない）") }
        }
        elseif ($item.Kind -ceq 'File') {
            if ($Files.Contains($item.Name)) { [void]$expected.Add($item.Name) }
            elseif ($Folders.Contains($item.Name)) { $problems.Add("$($item.Path)（ファイルの指定だが、取得元ではフォルダ。フォルダは末尾に / を付ける）") }
            else { $missing = '取得元に無い' }
        }
        elseif ($Files.Contains($item.Name)) { $problems.Add("$($item.Path)（フォルダの指定だが、取得元ではファイル）") }
        elseif (-not $Folders.Contains($item.Name)) { $missing = '取得元に無い' }
        else {
            $prefix = "$($item.Name)/"; $direct = $item.Kind -ceq 'Direct'; $count = 0
            foreach ($file in $Files) {
                if ($file.StartsWith($prefix, [StringComparison]::Ordinal) -and -not ($direct -and $file.IndexOf('/', $prefix.Length) -ge 0)) { [void]$expected.Add($file); $count++ }
            }
            if ($count -eq 0) { $missing = $direct ? '直下にファイルが 1 件も無い' : 'ファイルが 1 件も無い' }
        }
        if ($missing) { if ($item.Optional) { $Absent.Add($item.Path) } else { $problems.Add("$($item.Path)（$missing）") } }
    }
    if ($problems.Count) { throw "選択したパスを取得できません: $($problems -join '、')" }
    if (-not $expected.Count) { throw "選択したパスに、取得できる物が、任意の物も含めて取得元に 1 つも在りません: $(@($Absent) + @($Skipped | ForEach-Object { "$_（submodule なので取得しない）" }) -join '、')" }
    , [string[]]$expected
}

Export-ModuleMember -Function Resolve-SourceSelection, Join-Selection, Get-MinimalSelection, Get-ExpectedFile, Get-ParentName

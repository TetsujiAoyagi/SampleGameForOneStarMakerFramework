#requires -Version 7.4
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# pin の file と対応の file を扱う 3 つの script が共有する、path と外の command の扱い、読みの検査、書き込み。VCS を知らない。

$script:PinFileRelativePath = 'UserSettings/OSMContentPin.json'

function Resolve-FullPath {
    # 相対の path は PowerShell の今の directory から読む。GetFullPath だけだと process の directory が基準になり、Set-Location の後に別の checkout を指す。
    param([Parameter(Mandatory)] [string]$Path)
    return [IO.Path]::GetFullPath($Path, (Get-Location -PSProvider FileSystem).ProviderPath)
}

function Get-ContentPinPath {
    param([Parameter(Mandatory)] [string]$ProjectPath)
    return Resolve-FullPath ([IO.Path]::Combine($ProjectPath, $script:PinFileRelativePath))
}

function Invoke-Utf8Command {
    # UTF-8 で出力する command を動かし、終了コード・標準出力の行・標準エラーの本文（1 行につなぐ）を返す。
    # `&` は出力を console の code page で読むので、日本語の Windows の既定（932）では path が化ける。console の設定は、変えると
    # 呼び出し元の端末に残りうるので触れず、この process の読みだけを UTF-8 にする。
    param([Parameter(Mandatory)] [string]$Name, [Parameter(Mandatory)] [string[]]$Arguments)
    $start = [Diagnostics.ProcessStartInfo]::new((Get-Command $Name -CommandType Application -TotalCount 1).Source)
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.StandardOutputEncoding = $start.StandardErrorEncoding = [Text.UTF8Encoding]::new($false)
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    $process = [Diagnostics.Process]::Start($start)
    try {
        # 片方の pipe が一杯になって止まらないように、両方を同時に読む。
        $errors = $process.StandardError.ReadToEndAsync()
        $text = $process.StandardOutput.ReadToEnd().TrimEnd("`r", "`n")
        $process.WaitForExit()
        return [pscustomobject]@{ ExitCode=$process.ExitCode; Lines=[string[]]@(if ($text) { $text -split "`r?`n" }); ErrorText=($errors.GetAwaiter().GetResult().Trim() -replace '\s*\n\s*', ' ') }
    }
    finally { $process.Dispose() }
}

function Assert-DecidableJson {
    # JsonDocument は、重複した key と、文字列に戻せない escape（"\ud800"）を受け入れる。どちらも読めない側に倒す。
    # pin の file では、Editor の読み（ContentPinFile）も同じ物を拒む。片方だけが拒むと、書き手が止まって残した旧い pin で Play に入る。
    param([Parameter(Mandatory)] [Text.Json.JsonElement]$Element, [Parameter(Mandatory)] [string]$At)
    if ($Element.ValueKind -eq [Text.Json.JsonValueKind]::Object) {
        $names = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($property in $Element.EnumerateObject()) {
            # PowerShell は property の例外を $null にする。
            if ($null -eq $property.Name) { throw "$At has a property name that is not a valid string" }
            if (-not $names.Add($property.Name)) { throw "$At has more than one `"$($property.Name)`"" }
            Assert-DecidableJson $property.Value "$At.$($property.Name)"
        }
    }
    elseif ($Element.ValueKind -eq [Text.Json.JsonValueKind]::Array) {
        $index = 0
        foreach ($item in $Element.EnumerateArray()) { Assert-DecidableJson $item "$At[$index]"; $index++ }
    }
    elseif ($Element.ValueKind -eq [Text.Json.JsonValueKind]::String) { [void]$Element.GetString() }
}

function ConvertFrom-StrictText {
    # BOM が在ればその文字コードで、無ければ UTF-8 で読む。文字にならない bytes は例外（StreamReader は、BOM を見つけると置き換える読みに変わる）。
    # Editor の読み（ContentPinFile.Decode）と同じ規則。UTF-16 LE の BOM は UTF-32 LE の BOM の頭と同じなので、UTF-32 を先に見る。
    param([Parameter(Mandatory)] [AllowEmptyCollection()] [byte[]]$Bytes)
    foreach ($encoding in [Text.UTF8Encoding]::new($true, $true), [Text.UTF32Encoding]::new($false, $true, $true), [Text.UTF32Encoding]::new($true, $true, $true),
        [Text.UnicodeEncoding]::new($false, $true, $true), [Text.UnicodeEncoding]::new($true, $true, $true)) {
        $mark = $encoding.GetPreamble()
        if ($Bytes.Length -ge $mark.Length -and [Linq.Enumerable]::SequenceEqual([byte[]]$mark, [byte[]]@($Bytes | Select-Object -First $mark.Length))) {
            return $encoding.GetString($Bytes, $mark.Length, $Bytes.Length - $mark.Length)
        }
    }
    return [Text.UTF8Encoding]::new($false, $true).GetString($Bytes)
}

function ConvertFrom-StrictJson {
    # 返した JsonDocument は呼び出し側が Dispose する。comment・末尾のカンマ・root の後の余分な文字・文字にならない bytes は例外。
    param([Parameter(Mandatory)] [AllowEmptyCollection()] [byte[]]$Bytes)
    $document = [Text.Json.JsonDocument]::Parse((ConvertFrom-StrictText $Bytes), [Text.Json.JsonDocumentOptions]::new())
    try { Assert-DecidableJson $document.RootElement 'the JSON' } catch { $document.Dispose(); throw }
    return $document
}

function Find-JsonProperty {
    # object の property の値。無ければ $null（重複は ConvertFrom-StrictJson が先に拒んでいる）。
    # 比較は Equals（ordinal）。-ceq は、表示されない文字だけが違う名前を同じとし、Editor の読みと食い違う。
    param([Parameter(Mandatory)] [Text.Json.JsonElement]$Element, [Parameter(Mandatory)] [string]$Name)
    if ($Element.ValueKind -ne [Text.Json.JsonValueKind]::Object) { return $null }
    foreach ($property in $Element.EnumerateObject()) { if ($property.Name.Equals($Name)) { return $property.Value } }
    return $null
}

function Get-JsonString {
    # object の文字列の値。無い・文字列でない時は例外。
    param([Parameter(Mandatory)] [Text.Json.JsonElement]$Element, [Parameter(Mandatory)] [string]$Name, [Parameter(Mandatory)] [string]$At)
    $value = Find-JsonProperty $Element $Name
    if ($null -eq $value) { throw "$At has no `"$Name`"" }
    if ($value.ValueKind -ne [Text.Json.JsonValueKind]::String) { throw "$At.$Name is not a string" }
    return $value.GetString()
}

function Get-JsonInteger {
    # object の整数の値。無い・整数でない時は $null。
    param([Parameter(Mandatory)] [Text.Json.JsonElement]$Element, [Parameter(Mandatory)] [string]$Name)
    $value = Find-JsonProperty $Element $Name
    $number = 0
    if ($null -eq $value -or $value.ValueKind -ne [Text.Json.JsonValueKind]::Number -or -not $value.TryGetInt32([ref]$number)) { return $null }
    return $number
}

function Assert-ContentSegment {
    # 取得元の path の 1 段になる値。Editor の取得と同じ規則（通らない値を pin に書くと、Editor が file 全体を読めない pin にする）。
    param([Parameter(Mandatory)] [AllowEmptyString()] [string]$Value, [Parameter(Mandatory)] [string]$At)
    $ok = $Value -cmatch '\A[A-Za-z0-9._-]{1,128}\z' -and $Value -cne '.' -and $Value -cne '..' -and -not $Value.EndsWith('.') -and
        ($Value.Split('.')[0]) -notmatch '\A(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])\z'
    if (-not $ok) { throw "$At is not a valid name: '$Value'" }
}

function ConvertTo-ContentPinList {
    # 4 つの値の object の配列を検査して返す。空の配列は通すので、空を認めない呼び出し側が件数を見る。
    param([Parameter(Mandatory)] [Text.Json.JsonElement]$Element, [Parameter(Mandatory)] [string]$At)
    if ($Element.ValueKind -ne [Text.Json.JsonValueKind]::Array) { throw "$At is not an array" }
    $keys = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $index = 0
    foreach ($item in $Element.EnumerateArray()) {
        $here = "$At[$index]"
        $index++
        if ($item.ValueKind -ne [Text.Json.JsonValueKind]::Object) { throw "$here is not an object" }
        $entry = [pscustomobject]@{
            ContentSet     = Get-JsonString $item 'contentSet' $here
            Target         = Get-JsonString $item 'target' $here
            Revision       = Get-JsonString $item 'revision' $here
            ManifestSha256 = Get-JsonString $item 'manifestSha256' $here
        }
        Assert-ContentSegment $entry.ContentSet "$here.contentSet"
        Assert-ContentSegment $entry.Target "$here.target"
        Assert-ContentSegment $entry.Revision "$here.revision"
        if ($entry.ManifestSha256 -cnotmatch '\A[0-9a-f]{64}\z') { throw "$here.manifestSha256 is not 64 lowercase hex characters" }
        if (-not $keys.Add("$($entry.ContentSet) $($entry.Target)")) { throw "$At has more than one entry for $($entry.ContentSet) $($entry.Target)" }
        $entry
    }
}

function ConvertTo-JsonBytes {
    # Body が Utf8JsonWriter に書いた物の bytes。改行は OS によらず LF（同じ入力から同じ bytes を作る）。
    param([Parameter(Mandatory)] [scriptblock]$Body)
    $options = [Text.Json.JsonWriterOptions]::new()
    $options.Indented = $true
    $options.Encoder = [Text.Encodings.Web.JavaScriptEncoder]::UnsafeRelaxedJsonEscaping
    $buffer = [IO.MemoryStream]::new()
    $writer = [Text.Json.Utf8JsonWriter]::new($buffer, $options)
    try {
        & $Body $writer
        $writer.Flush()
        $text = [Text.UTF8Encoding]::new($false, $true).GetString($buffer.ToArray()).Replace("`r`n", "`n") + "`n"
        return , [Text.UTF8Encoding]::new($false).GetBytes($text)
    }
    finally { $writer.Dispose(); $buffer.Dispose() }
}

function Write-ContentPinEntry {
    param([Parameter(Mandatory)] [Text.Json.Utf8JsonWriter]$Writer, [Parameter(Mandatory)] [psobject]$Entry, [string]$Source = '')
    $Writer.WriteStartObject()
    $Writer.WriteString('contentSet', [string]$Entry.ContentSet)
    $Writer.WriteString('target', [string]$Entry.Target)
    $Writer.WriteString('revision', [string]$Entry.Revision)
    $Writer.WriteString('manifestSha256', [string]$Entry.ManifestSha256)
    if ($Source) { $Writer.WriteString('source', $Source) }
    $Writer.WriteEndObject()
}

function Write-FileAtomically {
    # 同じ directory の一時名に全部書いてから、上書きの rename で置き換える。途中で止まっても、前の file か新しい file の全体が残る。
    # 読まれている間の置き換えは Windows では失敗するので、短い間だけ再試行する。
    param([Parameter(Mandatory)] [string]$Path, [Parameter(Mandatory)] [byte[]]$Bytes)
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path))
    $temporary = "$Path.$([Guid]::NewGuid().ToString('N')).tmp"
    try {
        [IO.File]::WriteAllBytes($temporary, $Bytes)
        for ($attempt = 1; ; $attempt++) {
            try { [IO.File]::Move($temporary, $Path, $true); return }
            catch {
                $cause = $_.Exception.GetBaseException()
                if ($attempt -ge 20 -or -not ($cause -is [IO.IOException] -or $cause -is [UnauthorizedAccessException])) { throw }
                Start-Sleep -Milliseconds 50
            }
        }
    }
    finally { if ([IO.File]::Exists($temporary)) { [IO.File]::Delete($temporary) } }
}

function Read-ContentPinDocument {
    # 今の pin の file。無ければ $null。書き手が中身を保てない file（JSON として読めない、key の重複、文字列に戻せない escape、版が 1 でも 2 でもない、
    # pins が object の配列でない）は例外にする。直すと、手で書いた entry を失いうるため。
    param([Parameter(Mandatory)] [string]$Path)
    try { $bytes = [IO.File]::ReadAllBytes($Path) }
    catch {
        $cause = $_.Exception.GetBaseException()
        if ($cause -is [IO.FileNotFoundException] -or $cause -is [IO.DirectoryNotFoundException]) { return $null }
        throw
    }
    $document = ConvertFrom-StrictJson $bytes
    try {
        $root = $document.RootElement
        if ($root.ValueKind -ne [Text.Json.JsonValueKind]::Object) { throw 'it is not a JSON object' }
        $version = Get-JsonInteger $root 'version'
        if ($version -ne 1 -and $version -ne 2) { throw 'its version is not 1 or 2' }
        $pins = Find-JsonProperty $root 'pins'
        if ($null -eq $pins -or $pins.ValueKind -ne [Text.Json.JsonValueKind]::Array) { throw '"pins" is not an array' }
        foreach ($entry in $pins.EnumerateArray()) {
            if ($entry.ValueKind -ne [Text.Json.JsonValueKind]::Object) { throw '"pins" has an element that is not an object' }
        }
        return $document
    }
    catch { $document.Dispose(); throw }
}

function Get-ContentPinEntryKeys {
    # pin の file の entry の「contentSet target」。Owned なら道具が書いた entry（key source を持つ）だけ、でなければ手書きの entry だけ。
    param([Parameter(Mandatory)] [Text.Json.JsonDocument]$Document, [switch]$Owned)
    foreach ($entry in (Find-JsonProperty $Document.RootElement 'pins').EnumerateArray()) {
        if (($null -ne (Find-JsonProperty $entry 'source')) -ne [bool]$Owned) { continue }
        $values = foreach ($name in 'contentSet', 'target') {
            $value = Find-JsonProperty $entry $name
            if ($null -ne $value -and $value.ValueKind -eq [Text.Json.JsonValueKind]::String) { $value.GetString() } else { '?' }
        }
        $values -join ' '
    }
}

Export-ModuleMember -Function Resolve-FullPath, Get-ContentPinPath, Invoke-Utf8Command, ConvertFrom-StrictJson, Find-JsonProperty, Get-JsonString, Get-JsonInteger, Assert-ContentSegment,
    ConvertTo-ContentPinList, ConvertTo-JsonBytes, Write-ContentPinEntry, Write-FileAtomically, Read-ContentPinDocument, Get-ContentPinEntryKeys

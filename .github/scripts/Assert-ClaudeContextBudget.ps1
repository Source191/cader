#Requires -Version 7
<#
.SYNOPSIS
    Fails when CLAUDE.md or a rule in .claude\rules outgrows the budget Claude Code reads it under.

.DESCRIPTION
    Claude Code reads CLAUDE.md in every session and a rule whenever a file its paths match is read, so their size is
    paid on every turn. Each must be at most 12,288 UTF-8 bytes (about 3,000 tokens) and hold no line longer than 600
    characters, front matter included. The rules one tracked file loads, those whose paths match it and those with none,
    must be at most 28,672 bytes together, and the files under src must load at most 9,216 on average. Paths are matched
    as Claude Code documents them: ** is any folders, * is within one, {a,b} is either; the figures guard size and do not prove
    that Claude Code loads a rule. The generated skills and commands under .claude are not measured. pipeline.yml
    runs it before the documentation-only skip, so a pull request that changes only these files is still checked.
    Exit code 0 means every file fits; 1 means at least one does not, each breach printed as an ::error:: line.

.EXAMPLE
    .github\scripts\Assert-ClaudeContextBudget.ps1 -Root .
#>
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidUsingWriteHost', '',
    Justification = 'Workflow commands such as ::error:: go to the console, as in pipeline.yml.')]
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Root
)

$ErrorActionPreference = 'Stop'
$maximumBytes = 12288
$maximumLine = 600
$maximumRead = 28672
$maximumAverage = 9216

# The size as the repository stores it, with LF endings: a Windows checkout with core.autocrlf adds a byte a line.
function Get-StoredBytes([string] $File) {
    [Text.Encoding]::UTF8.GetByteCount([IO.File]::ReadAllText($File).Replace("`r`n", "`n"))
}

# The globs in a rule's front matter, or none for a rule every session loads.
function Get-RulePaths([string] $File) {
    $front = [regex]::Match([IO.File]::ReadAllText($File).Replace("`r`n", "`n"), '\A---\n(.*?)^---', 'Singleline, Multiline')
    foreach ($line in $front.Groups[1].Value.Split("`n")) {
        if ($line -match '^\s*-\s*["'']?(.+?)["'']?\s*$') {
            $Matches[1]
        }
    }
}

# A glob as a regular expression over a path with forward slashes.
function ConvertTo-PathPattern([string] $Glob) {
    $pattern = [regex]::Replace($Glob, '\*\*/|\*\*|\*|\{[^}]*\}|[^*{]+', {
            param($part)
            switch -Regex ($part.Value) {
                '^\*\*/$' { '(?:.*/)?'; break }
                '^\*\*$' { '.*'; break }
                '^\*$' { '[^/]*'; break }
                '^\{' { '(?:' + (($part.Value.Trim('{', '}').Split(',') | ForEach-Object { [regex]::Escape($_) }) -join '|') + ')'; break }
                default { [regex]::Escape($part.Value) }
            }
        })
    "^$pattern`$"
}

$root = (Resolve-Path -LiteralPath $Root).Path
$files = @(
    Join-Path $root 'CLAUDE.md' | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf }
    $rules = Join-Path $root '.claude/rules'
    if (Test-Path -LiteralPath $rules -PathType Container) {
        Get-ChildItem -LiteralPath $rules -Filter '*.md' -File | ForEach-Object FullName
    }
)

$breaches = 0
foreach ($file in $files) {
    $relative = [IO.Path]::GetRelativePath($root, $file).Replace('\', '/')
    $bytes = Get-StoredBytes $file
    if ($bytes -gt $maximumBytes) {
        Write-Host "::error file=$relative::$relative is $bytes bytes; the budget is $maximumBytes. Move evidence to docs\verified-facts or split it by section."
        $breaches++
    }
    $lines = [IO.File]::ReadAllLines($file)
    for ($index = 0; $index -lt $lines.Length; $index++) {
        if ($lines[$index].Length -gt $maximumLine) {
            Write-Host "::error file=$relative,line=$($index + 1)::Line $($index + 1) is $($lines[$index].Length) characters; the budget is $maximumLine. Split it."
            $breaches++
        }
    }
}

$rules = @($files | Where-Object { (Split-Path -Leaf (Split-Path $_)) -eq 'rules' } | ForEach-Object {
        $paths = @(Get-RulePaths $_)
        [pscustomobject]@{
            Name    = Split-Path -Leaf $_
            Bytes   = Get-StoredBytes $_
            Pattern = [regex]::new($paths.Count -eq 0 ? '' : (($paths | ForEach-Object { ConvertTo-PathPattern $_ }) -join '|'), 'CultureInvariant')
        }
    })
$tracked = @(git -C $root -c core.quotePath=false ls-files)
if ($LASTEXITCODE -ne 0) {
    throw "git could not list the files of $root."
}

$underSource = [Collections.Generic.List[int]]::new()
foreach ($path in $tracked) {
    $loaded = @($rules | Where-Object { $_.Pattern.IsMatch($path) } | Sort-Object Bytes -Descending)
    $bytes = [int]($loaded | Measure-Object Bytes -Sum).Sum
    if ($path.StartsWith('src/', [StringComparison]::Ordinal)) {
        $underSource.Add($bytes)
    }
    if ($bytes -gt $maximumRead) {
        $sizes = ($loaded | ForEach-Object { "$($_.Name) $($_.Bytes)" }) -join ', '
        Write-Host "::error file=$path::Reading $path loads $bytes bytes of rules ($sizes); the budget is $maximumRead. Narrow a rule's paths or split it."
        $breaches++
    }
}

$average = $underSource.Count -eq 0 ? 0 : [int][Math]::Ceiling(($underSource | Measure-Object -Sum).Sum / $underSource.Count)
if ($average -gt $maximumAverage) {
    Write-Host "::error::A file under src loads $average bytes of rules on average; the budget is $maximumAverage. Narrow a rule's paths or split it."
    $breaches++
}

if ($breaches -gt 0) {
    Write-Host "$breaches breach(es) of the Claude context budget."
    exit 1
}
Write-Host "All $($files.Count) files are within the Claude context budget; a file under src loads $average bytes of rules on average."

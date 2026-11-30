#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0.0' }

BeforeAll {
    $script:Script = Join-Path $PSScriptRoot '..\..\.github\scripts\Assert-ClaudeContextBudget.ps1'

    # A new, empty repository in the test drive.
    function New-Root {
        $root = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $root | Out-Null
        git -C $root init -q
        $root
    }

    # A rule of exactly the given number of bytes, loaded by a file its paths match.
    function Write-Rule([string] $Root, [string] $Name, [string[]] $Paths, [int] $Bytes) {
        $front = "---`npaths:`n" + (($Paths | ForEach-Object { "  - `"$_`"`n" }) -join '') + "---`n"
        Write-Text (Join-Path $Root ".claude\rules\$Name.md") ($front + (New-TextOfBytes ($Bytes - $front.Length)))
    }

    function Add-TrackedFile([string] $Root, [string] $Relative) {
        Write-Text (Join-Path $Root $Relative) 'x'
        git -C $Root -c core.autocrlf=false add -- $Relative
    }

    # Writes text as UTF-8 without a byte order mark, creating the folder it goes in.
    function Write-Text([string] $Path, [string] $Text) {
        New-Item -ItemType Directory -Path (Split-Path $Path) -Force | Out-Null
        [IO.File]::WriteAllText($Path, $Text, [Text.UTF8Encoding]::new($false))
    }

    # Text of exactly the given number of UTF-8 bytes with LF endings, as the repository stores it, in lines of 100.
    function New-TextOfBytes([int] $Bytes) {
        $line = ('a' * 99) + "`n"
        $whole = [math]::Floor($Bytes / $line.Length)
        ($line * $whole) + ('b' * ($Bytes - ($whole * $line.Length)))
    }

    function Invoke-Budget([string] $Root) {
        $output = & pwsh -NoProfile -File $script:Script -Root $Root 2>&1
        [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = ($output | Out-String).Trim() }
    }
}

Describe 'Assert-ClaudeContextBudget' {
    It 'passes CLAUDE.md and a rule of exactly 12,288 bytes' {
        $root = New-Root
        Write-Text (Join-Path $root 'CLAUDE.md') (New-TextOfBytes 12288)
        Write-Text (Join-Path $root '.claude\rules\area.md') (New-TextOfBytes 12288)

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 0
    }

    It 'fails a file one byte over, naming it' -ForEach @(
        @{ Relative = 'CLAUDE.md' }
        @{ Relative = '.claude\rules\area.md' }
    ) {
        $root = New-Root
        Write-Text (Join-Path $root $Relative) (New-TextOfBytes 12289)

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match ([regex]::Escape("::error file=$($Relative.Replace('\', '/'))::"))
        $result.Output | Should -Match '12289 bytes'
    }

    It 'counts bytes, not characters' {
        $root = New-Root
        # 41 lines of 100 three-byte characters: 4,141 characters but 12,341 bytes.
        $text = (('€' * 100) + "`n") * 41
        Write-Text (Join-Path $root 'CLAUDE.md') $text

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 1
    }

    It 'counts a CRLF checkout as the LF the repository stores' {
        $root = New-Root
        # 12,288 bytes with LF endings, 12,288 plus one per line with CRLF.
        $lf = ((('a' * 99) + "`n") * 122) + ('b' * 88)
        Write-Text (Join-Path $root 'CLAUDE.md') ($lf -replace "`n", "`r`n")

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 0
    }

    It 'fails a line of 601 characters, naming the file and line' {
        $root = New-Root
        Write-Text (Join-Path $root '.claude\rules\area.md') ("---`n---`n" + ('x' * 601) + "`n")

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match ([regex]::Escape('::error file=.claude/rules/area.md,line=3::'))
    }

    It 'passes a line of 600 characters' {
        $root = New-Root
        Write-Text (Join-Path $root 'CLAUDE.md') (('x' * 600) + "`r`n")

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 0
    }

    It 'passes a root with no .claude\rules' {
        $root = New-Root
        Write-Text (Join-Path $root 'CLAUDE.md') "# Short`n"

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 0
    }

    It 'fails a file whose rules pass 28 KB together, naming it and each rule with its size' {
        $root = New-Root
        Write-Rule $root 'one' @('src/**') 12000
        Write-Rule $root 'two' @('**/*Dialog*.cs') 12000
        Write-Rule $root 'three' @('src/Tui/NameDialog.cs') 4673
        Add-TrackedFile $root 'src/Tui/NameDialog.cs'
        Add-TrackedFile $root 'docs/a.md'

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match ([regex]::Escape('::error file=src/Tui/NameDialog.cs::'))
        $result.Output | Should -Match '28673 bytes'
        $result.Output | Should -Match 'one\.md 12000, two\.md 12000, three\.md 4673'
        $result.Output | Should -Match '28672'
    }

    It 'counts a rule for <Path> only where its glob <Glob> matches' -ForEach @(
        @{ Glob = 'src/**'; Path = 'src/a/b/c.cs'; Matches = $true }
        @{ Glob = 'src/**'; Path = 'test/a.cs'; Matches = $false }
        @{ Glob = 'src/*.cs'; Path = 'src/a.cs'; Matches = $true }
        @{ Glob = 'src/*.cs'; Path = 'src/a/b.cs'; Matches = $false }
        @{ Glob = '**/*Dialog*.cs'; Path = 'src/a/NameDialogShould.cs'; Matches = $true }
        @{ Glob = '**/Name.cs'; Path = 'Name.cs'; Matches = $true }
        @{ Glob = '**/Name.cs'; Path = 'src/MyName.cs'; Matches = $false }
        @{ Glob = 'src/**/*.csproj'; Path = 'src/a/b.csproj'; Matches = $true }
        @{ Glob = 'src/**/*.csproj'; Path = 'src/b.csproj'; Matches = $true }
        @{ Glob = 'install.ps1'; Path = 'install.ps1'; Matches = $true }
        @{ Glob = 'install.ps1'; Path = 'tools/install.ps1'; Matches = $false }
        @{ Glob = 'src/a.b/**'; Path = 'src/aXb/c.cs'; Matches = $false }
        @{ Glob = 'src/{One,Two}*.cs'; Path = 'src/TwoShould.cs'; Matches = $true }
        @{ Glob = 'src/{One,Two}*.cs'; Path = 'src/Three.cs'; Matches = $false }
    ) {
        $root = New-Root
        # Three rules of one glob pass the limit for one file when, and only when, the glob matches it.
        foreach ($name in 'one', 'two', 'three') {
            Write-Rule $root $name @($Glob) 10000
        }
        Add-TrackedFile $root $Path

        (Invoke-Budget $root).ExitCode | Should -Be ([int]$Matches)
    }

    It 'never counts an untracked file' {
        $root = New-Root
        foreach ($name in 'one', 'two', 'three') {
            Write-Rule $root $name @('src/**') 10000
        }
        Write-Text (Join-Path $root 'src\a.cs') 'x'

        (Invoke-Budget $root).ExitCode | Should -Be 0
    }

    It 'counts a rule without paths for every file, as Claude Code loads it at the start' {
        $root = New-Root
        foreach ($name in 'one', 'two', 'three') {
            Write-Text (Join-Path $root ".claude\rules\$name.md") (New-TextOfBytes 10000)
        }
        Add-TrackedFile $root 'docs/a.md'

        (Invoke-Budget $root).ExitCode | Should -Be 1
    }

    It 'fails when the files under src load more than 9 KB on average, and only those' {
        $root = New-Root
        Write-Rule $root 'half' @('src/a.cs', 'docs/**') 12000
        Write-Rule $root 'other' @('src/a.cs') 6434
        Add-TrackedFile $root 'src/a.cs'
        Add-TrackedFile $root 'src/b.cs'
        Add-TrackedFile $root 'docs/a.md'

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match '9217 bytes'
        $result.Output | Should -Match '9216'
    }

    It 'passes an average of exactly 9 KB' {
        $root = New-Root
        Write-Rule $root 'half' @('src/a.cs', 'docs/**') 12000
        Write-Rule $root 'other' @('src/a.cs') 6432
        Add-TrackedFile $root 'src/a.cs'
        Add-TrackedFile $root 'src/b.cs'

        (Invoke-Budget $root).ExitCode | Should -Be 0
    }

    It 'never reads the generated skills and commands' {
        $root = New-Root
        Write-Text (Join-Path $root '.claude\skills\big\SKILL.md') (New-TextOfBytes 20000)
        Write-Text (Join-Path $root '.claude\commands\big.md') ('x' * 2000)

        $result = Invoke-Budget $root

        $result.ExitCode | Should -Be 0
    }
}

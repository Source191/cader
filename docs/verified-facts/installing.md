# Installing and updating: the evidence

The probes behind `.claude\rules\installing.md`, from the `install-from-github-releases` change (29 November 2026).

## `$MyInvocation.InvocationName` (pwsh 7.7.0, Windows PowerShell 5.1, Windows 11 26100)

A one-line script printing `$MyInvocation.InvocationName` answered:

- `''` through `'<text>' | Invoke-Expression` from `pwsh -NoProfile -Command` and from `powershell.exe -NoProfile -Command`, as `irm | iex` runs at a prompt;
- the script's full path through `pwsh -NoProfile -File <script>`;
- `&` through `& ([scriptblock]::Create((Get-Content <script> -Raw)))`.

So the scripts' guard, `if ($MyInvocation.InvocationName -ne '.')`, runs the install in each of those and only defines the functions when a test dot-sources the script. A text starting with a `param(...)` block runs under `Invoke-Expression` in both editions.

## Pester mocks and scriptblocks (Pester 6.2.0)

In a throwaway test folder, a script defined `Invoke-Thing` and called it behind the same guard. With `Mock Invoke-Thing { "mocked $Flag" }`, `& ([scriptblock]::Create($text)) -Flag` answered `mocked True`: the mock (an alias) beat the function the scriptblock had just defined, and received its parameter. The same text through `Invoke-Expression` inside an `It` answered nothing, because Pester runs the `It` block dot-sourced, so `InvocationName` was `.`.

## The prerequisites' winget packages (winget 1.29.380, x64)

`winget show --id <id> --exact --source winget`, with and without `--scope user` and `--scope machine`:

- `Microsoft.WindowsTerminal` 1.25.3131.0: an MSIX bundle.
- `Microsoft.PowerShell` 7.7.0.0: the same MSIX bundle (`PowerShell-7.7.0.msixbundle`) for the default, user and machine scopes.
- `Git.Git` 2.56.1: an Inno Setup installer (`Git-2.56.1-64-bit.exe`) for the default scope and for `--scope user`, the same URL as `--scope machine`.

So `install.ps1` asks for `--scope user` for git and PowerShell 7, and the offer still says those two installers may ask for an administrator.

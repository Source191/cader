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

## wt.exe is a windowed program (Windows Terminal 1.25.3131.0, Windows 11 26100)

- Read without running it on 30 November 2026: the `wt.exe` in `C:\Program Files\WindowsApps\Microsoft.WindowsTerminal_1.25.3131.0_x64__8wekyb3d8bbwe` has PE subsystem 2 (`IMAGE_SUBSYSTEM_WINDOWS_GUI`, the 16-bit value at the optional header's offset 68). The PATH's `%LOCALAPPDATA%\Microsoft\WindowsApps\wt.exe` is the app execution alias for it.
- So PowerShell starts it from `&` without waiting and leaves `$LASTEXITCODE` as it was; the update tab's success branch therefore runs it and exits with no check of its result. `WindowsTerminal.OpenTabAsync` does read an exit code, because `IProcessRunner` redirects the output and waits.

## GitHub's release list is not in version order (13 December 2026)

`gh api --paginate 'repos/Source191/cader/releases?per_page=100'` listed the repository's 208 releases as `v0.27.0-preview.9`, `.8` down to `.3`, then `.15` down to `.10`, then `.2`, `.1`, `v0.26.1-preview.1`, `v0.26.0` and older by date, after two stacks of pull requests merged within an hour. Neither the release's `created_at` nor its `published_at` (preview.15: 18:14 and 18:18; preview.9: 17:45 and 17:50) nor the tag's text (`v0.4.11` before `v0.4.10` before `v0.4.9`) explains the order, and GitHub documents none, so `install.ps1 -Prerelease`, which took the first non-draft entry, installed 0.27.0-preview.9 while .15 was out.

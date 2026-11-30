# Monitoring Cader's performance

How to watch it during a normal working day and find what makes it slow. Everything here runs on your own machine and nothing leaves it. There are three layers, from cheapest to most detailed:

1. **All day:** its own diagnostic log and the .NET runtime counters, both written to files.
2. **When something feels slow:** a short trace of its threads, or of every process on the machine.
3. **Afterwards:** reading the files to decide what to change.

## Contents

- [What to expect](#what-to-expect)
- [All day: the log and the counters](#all-day-the-log-and-the-counters)
- [When something feels slow: traces](#when-something-feels-slow-traces)
- [Reading the results](#reading-the-results)
- [The lines the log writes](#the-lines-the-log-writes)

## What to expect

Most of the cost is in the programs it runs, not in its own process:

- **The Sessions tab:** every 30 seconds by default, and within about two seconds of a change Claude Code records, it runs `claude agents --json --all` (about 1.6 to 2 seconds, and a Node process of about 190 MB while it runs), then reads git and the process table for each row.
- **The Worktrees tab:** every 15 seconds by default while it is shown, and for a change its folder watches hear, it runs git's status for each worktree, and lists again only the repositories that changed.
- **Pull requests:** at most once a minute per repository with a row on screen, `gh` or `az` lists its latest 100 pull requests, four at a time; a branch missing from a listing of exactly 100 is looked up on its own at most every 15 minutes.
- **Cader itself:** about 35 MB of private memory, flat over hours (measured 29 October 2026). Memory is not worth chasing.

So the first question is usually which child program, how often and how long, and the log answers that.

## All day: the log and the counters

Start it from a plain Windows Terminal tab. Never start it from inside a Claude Code session: the tabs it opens would inherit Claude Code's environment and run monochrome.

```powershell
cader
```

Then turn the log on: on the Config tab select Diagnostic log and press Enter (the row reads `on`, and its tooltip names the file). It takes effect from the next event, with no restart, and Enter turns it off again. The setting is kept in `config.json`, so it stays on until you turn it off; `cader here` reads it as it starts.

The file is `%LOCALAPPDATA%\Cader\cader.log`. When a line would take it past 10 MB it is renamed `cader.log.1`, replacing any older one, and a new `cader.log` starts, so at most about 20 MB is ever kept; copy a day's file elsewhere before it rolls if you want it whole. Counts and events are only written while the setting is on, so turn it on before the day you want to watch.

The file gets every line of the diagnostic log as it happens: the start (versions and terminal size), each view and dialog, each key's effect with its duration, failures, Terminal.Gui's warnings, any child program slower than 5 seconds, any part of a refresh slower than 3 seconds and any time the screen's thread ran more than half a second late. Every 10 minutes, and again when you quit with `q`, it also gets the counts: the child programs, the refresh parts and the screen thread's stalls, each with the number of runs, the median, the 95th percentile and the longest. Closing the tab without `q` loses at most the last 10 minutes of counts.

In a second tab, record the .NET runtime counters to a CSV file every 10 seconds. `dnx` runs the tool without installing it (.NET 10 SDK or later); `dotnet tool install --global dotnet-counters` installs it if you prefer. `dnx` keeps a few options for itself, such as `--help` and `--version`, so ask an installed tool for those.

```powershell
$cader = Get-Process -Name cader | Sort-Object -Property StartTime | Select-Object -First 1
dnx dotnet-counters collect --process-id $cader.Id `
    --refresh-interval 10 `
    --counters System.Runtime `
    --format csv `
    --output "$env:TEMP\cader-counters-$(Get-Date -Format yyyy-MM-dd).csv"
```

Pick the process by id rather than by name: `cader here` and the hidden `claim-tab` command are also `cader` processes, and the console is normally the oldest. Press `q` in that tab to stop recording. A day at 10 seconds is a few megabytes.

The counters worth looking at in the CSV:

| Counter | What it tells you |
| --- | --- |
| dotnet.process.cpu.time | Cader's own CPU; a steady climb while idle means a loop doing too much |
| dotnet.thread_pool.queue.length | Work waiting for a thread; anything above a handful for long means blocking calls |
| dotnet.monitor.lock_contentions | Threads waiting on each other's locks |
| dotnet.exceptions | Exceptions thrown, by type; a steady rate means a failure being retried quietly |
| dotnet.gc.heap.total_allocated | Allocation; its slope matters more than its value |
| dotnet.process.memory.working_set | Should stay flat; a slope is a leak |

Each row names the counter with its unit and attributes, such as `dotnet.process.cpu.time (s / 10 sec)[cpu.mode=user]`, so filter by the start of the name:

```powershell
Import-Csv -Path "$env:TEMP\cader-counters-$(Get-Date -Format yyyy-MM-dd).csv" |
    Where-Object -Property 'Counter Name' -Like 'dotnet.thread_pool.queue.length*' |
    Sort-Object -Property { [double]$_.'Mean/Increment' } -Descending |
    Select-Object -First 10
```

Make a short note of anything unusual you did (a big build, a rebase across many worktrees, a sleep) and when, so a spike can be matched to a cause.

## When something feels slow: traces

### Cader's own threads

When a key or a refresh feels slow, take a one-minute trace while you repeat it:

```powershell
$cader = Get-Process -Name cader | Sort-Object -Property StartTime | Select-Object -First 1
dnx dotnet-trace collect --process-id $cader.Id `
    --profile dotnet-sampled-thread-time,dotnet-common `
    --duration 00:00:01:00 `
    --output "$env:TEMP\cader-$(Get-Date -Format HHmmss).nettrace"
```

The `dotnet-sampled-thread-time` profile samples every thread's stack about a hundred times a second, so it shows where time goes, including time spent waiting; `dotnet-common` adds garbage collection, JIT and exception events. (Older guides name a `cpu-sampling` profile: it has been removed from `dotnet-trace`.)

A minute is about 70 MB. Open the `.nettrace` file in Visual Studio or [PerfView](https://github.com/microsoft/perfview). For a quick answer in the terminal, list the methods where the samples landed:

```powershell
dnx dotnet-trace report "$env:TEMP\cader-<time>.nettrace" topN --number 25
```

Most samples land in waits (`LowLevelLifoSemaphore.WaitForSignal`, `WaitHandle.WaitOneNoCheck`): idle pool threads, which are not a cost. Look past them, and in Visual Studio or PerfView at the UI thread first (the one in Terminal.Gui's main loop): time it spends in anything but waiting for input is time the screen cannot answer a key. `--inclusive` ranks by time on the stack instead, which is mostly thread start-up frames.

### Every process on the machine

`dotnet-trace` sees only Cader's own threads, not git, Claude Code, `gh` or `az`. To see them, record with the Windows Performance Recorder, which is part of Windows, from an elevated PowerShell:

```powershell
wpr -start GeneralProfile -filemode
# use Cader for a few minutes
wpr -stop "$env:TEMP\cader-$(Get-Date -Format HHmmss).etl"
```

Open the `.etl` file in Windows Performance Analyzer (from the Microsoft Store or the Windows Assessment and Deployment Kit). The Processes table, filtered to children of `cader.exe`, shows each program's start, lifetime and CPU; it is the best view of how much the refresh cadence costs the whole machine. Keep these recordings short: a few minutes is hundreds of megabytes.

## Reading the results

The log is plain text, one line per event, each starting with its UTC time and the id of the Cader process that wrote it. A few ways in:

```powershell
$log = "$env:TEMP\cader-$(Get-Date -Format yyyy-MM-dd).log"

# Every child program that took over 5 seconds, and every refresh part over 3 seconds
Select-String -Path $log -Pattern ' slow ' | ForEach-Object Line

# The slowest key effects
Select-String -Path $log -Pattern ' effect (\S+) -> (\S+) in (\d+) ms' |
    ForEach-Object { [pscustomobject]@{ Effect = $_.Matches.Groups[1].Value; Outcome = $_.Matches.Groups[2].Value; Milliseconds = [int]$_.Matches.Groups[3].Value } } |
    Sort-Object -Property Milliseconds -Descending |
    Select-Object -First 20

# The last set of child program counts
Select-String -Path $log -Pattern ' counts ' | Select-Object -Last 40 | ForEach-Object Line
```

Questions worth answering from a day's files:

- **Which child program costs most:** runs times a typical duration. A program run thousands of times at a modest cost usually beats a rare slow one.
- **Whether a refresh overlaps the next:** a `sessions listing` 95th percentile near or over the Sessions refresh setting means the Sessions tab is always refreshing.
- **Whether the screen froze:** the `stalls` line and the `stalled` events, matched against what you were doing.
- **Whether effects are slow or their programs are:** compare a slow effect's time with the slow child lines around it.
- **Whether Cader itself is busy:** the CPU and thread-pool counters while you were not touching it.

Bring the log, the counters file and any trace to a change (see [CONTRIBUTING.md](../CONTRIBUTING.md)) rather than tuning by feel; a change should say which figure it moves.

## The lines the log writes

Every line starts with its UTC time and, in brackets, the id of the Cader process that wrote it, so the lines of two consoles (or a console and `cader here`) sharing the file can be told apart; each process's `started` line names its version. The word after the id says what kind of line it is, so one `Select-String` per kind pulls them apart. The counts are written as a set every 10 minutes and at exit, each line stamped with the time of the set and saying `since start`: the latest set holds the figures for the whole run so far (the number of runs and the longest over every run, the median and the 95th percentile over each key's latest 1,000).

```
2026-11-01T10:00:00.000Z [4120] counts since start claude agents --json exit 0: 120 runs, median 1650 ms, p95 2100 ms, longest 4900 ms
2026-11-01T10:00:00.000Z [4120] refreshes since start sessions listing: 120 runs, median 1700 ms, p95 2200 ms, longest 5000 ms
2026-11-01T10:00:00.000Z [4120] stalls since start ui thread: 3 stalls, median 180 ms, p95 820 ms, longest 820 ms
2026-11-01T10:00:00.000Z [4120] draws since start console: 2000 runs, median 3 ms, p95 18 ms, longest 240 ms
2026-11-01T10:03:12.417Z [4120] slow refresh worktrees scan in 3400 ms
2026-11-01T10:04:55.002Z [4120] stalled ui thread for 820 ms, longest marked work WorktreeRowsLoaded 610 ms, gc paused 3 ms
2026-11-01T10:07:41.250Z [4120] stalled ui thread for 700 ms, no marked work, gc paused 550 ms
2026-11-01T10:09:02.731Z [4120] not started git rev-parse: Win32Exception (error 267) at ...
2026-11-01T10:12:18.904Z [4120] terminal.gui Warning from AnsiResponseParser.ReleaseHeld
```

- **counts:** one line per child program, subcommand and exit code.
- **refreshes:** one line per part of a refresh that has run: `sessions listing` (the `claude agents` run), `sessions enrichment` (git, transcripts and processes for the rows), `worktrees scan` (not counting the first scan's wait for the first listing) and `pull-request refresh` (from a refresh that starts a lookup until its last lookup lands). A cancelled or failed part is not counted.
- **stalls:** how late the screen's thread ran a heartbeat it is asked to run four times a second, for every beat more than 100 ms late. The line is written even with `0 stalls`, so a file shows the heartbeat ran. A gap over 30 seconds is the machine sleeping and is ignored.
- **draws:** each pass in which the console drew, from the start of the window's drawing until the screen has been written, so a drawing cost that never reaches a freeze still shows. Written once the console has drawn.
- **slow refresh** and **stalled:** a single refresh part over 3 seconds, and a single beat more than 500 ms late, as events in the log at the moment they happen. A stall names the longest piece of marked work the screen's thread ran since the beat before (a refresh's rows, a key, an effect's outcome, a row's detail being shown, or the console's layout or drawing) and how long it ran, or says no marked work ran, and then how long the garbage collector paused the whole process since the beat before (`gc paused`), so a freeze the collector caused is told apart from one Cader's code or Terminal.Gui caused.
- **not started:** a child program that could not be started, with Windows' error number (267 is a folder that has gone, 2 a missing file), written once per command and folder until that command starts there again.
- **terminal.gui:** a Terminal.Gui warning or error, naming the method that raised it and never its message.

```powershell
$log = "$env:TEMP\cader-$(Get-Date -Format yyyy-MM-dd).log"

# How the refresh parts have gone, set by set through the day
Select-String -Path $log -Pattern ' refreshes ' | ForEach-Object Line

# The stall counts, and every freeze with its time
Select-String -Path $log -Pattern ' stalls since start ui thread' | ForEach-Object Line
Select-String -Path $log -Pattern ' stalled ui thread for (\d+) ms' |
    ForEach-Object { [pscustomobject]@{ At = $_.Line.Substring(0, 24); Milliseconds = [int]$_.Matches.Groups[1].Value } }

# The freezes grouped by the work named in them, and the Terminal.Gui warnings by their method
Select-String -Path $log -Pattern ' stalled ui thread .*(longest marked work \S+|no marked work)' |
    Group-Object { $_.Matches.Groups[1].Value -replace '^longest marked work ' } | Sort-Object Count -Descending
Select-String -Path $log -Pattern ' terminal\.gui \w+( from [^\s:]+)?' |
    Group-Object { $_.Matches.Groups[0].Value } | Sort-Object Count -Descending

# The sessions listing's 95th percentile in each set, to see it drift
Select-String -Path $log -Pattern '^(\S+) \[\d+\] refreshes since start sessions listing: .* p95 (\d+) ms' |
    ForEach-Object { [pscustomobject]@{ At = $_.Matches.Groups[1].Value; NinetyFifth = [int]$_.Matches.Groups[2].Value } }
```

A median near the 95th percentile means a part is steadily that slow; a 95th percentile far above the median means occasional slow runs, worth matching against the `slow` lines and your notes.
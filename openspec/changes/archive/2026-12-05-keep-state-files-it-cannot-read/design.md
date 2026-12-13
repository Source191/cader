# Design

## Context

Step 2 of `openspec\implementation-plan.md`: five possible bugs where a state file is written over or left without its content. Each is confirmed with a red test first; a row whose test passes is dropped.

## Decisions

- **The guard sits in the store's write, not in a new read result.** `JsonFileStore.WriteConfigAsync` reads `config.json` again just before writing; a file that exists and does not read (any reason `ReadConfigAsync` treats as missing) is refused with an `IOException`. The plan's `CurrentSettingsShould.NotOverwriteAConfigItCouldNotRead` was weighed: telling unreadable from missing through `IUserConfig.ReadConfigAsync` would touch about forty tests and every `IUserConfig` fake for the same protection, and the store is the one place that knows the file. `CurrentSettings` already keeps its settings when a save throws (a change that failed saved nothing), so the refusal changes nothing in memory. Reading just before writing also means a file the user has fixed since Cader started is written over again normally, with the change applied to the settings Cader holds, as any save from the console does.
- **The words travel in the exception, as `FolderDeletion`'s do.** The status line shows a failed action's message (`StatusMessage.Failed`); the message names the file and says to fix or remove it, written for the user. The diagnostic log records only the exception's type, as for every failure.
- **Accounts are read entry by entry.** `AccountsFile` holds its entries as `JsonElement`s, each deserialised on its own; one that fails is skipped like an entry whose id or label is not one. A file that is not an object with an `accounts` array still reads as no accounts.
- **Forgetting clears read-only.** `TryDelete` catches `UnauthorizedAccessException` too; on it, a read-only file has the attribute cleared and is deleted once more, and any further failure leaves it, as a locked file is left now. These are Cader's own state files, so clearing the attribute changes nothing the user set elsewhere.
- **`ClaudeSettings` deletes its temporary file when the move fails,** then lets the failure reach the caller as now.
- **`TerminalSettings` is left as it is.** Holding the temporary file, the settings file or the backup open, making each read-only, or making the backup a folder all made `File.Replace` fail before it touched anything. The half-way stop the review describes (`ERROR_UNABLE_TO_MOVE_REPLACEMENT_2`) is documented for cases a test cannot set up on one local disc.

## Risks

- **A config read twice per save:** a few kilobytes, once per save.
- **A file that cannot be read but should be replaced:** the user removes or fixes it; Cader then saves as before. The message says so.

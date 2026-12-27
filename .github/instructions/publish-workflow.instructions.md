---
applyTo: "**/PublishManager.Core/Services/*.cs,**/PublishManager.Core/Models/PublishProject.cs,**/PublishManager.Avalonia/ViewModels/MainWindowViewModel.cs"
---

# Publish Workflow Instructions

## Discovery and execution

- `PublishProjectDiscovery` recursively finds `publish.ps1` below the selected root, excludes the root-level orchestrator, groups scripts by their first relative directory, and selects the shallowest script in each group.
- A sibling `publish.json` may provide a non-empty `pipelineName` for the project display name.
- `PowerShellPublishScriptRunner` invokes `pwsh` with the project directory as its working directory and the selected script in `PUBLISH_MANAGER_SCRIPT`. It captures standard output, standard error, and the exit code.
- `MainWindowViewModel` runs selected projects sequentially and updates current and last-run status. Keep process execution in the runner and presentation state in the ViewModel.

## Logs and history

- `PublishLogService` creates logs in `<repository-root>/_publish`.
- Standard run logs use `publish_*.log`; error-only output uses `publish_errors_*.log`.
- `PublishRunHistoryReader` reads the standard logs, ignores error-only logs, matches normalized project paths, and supports current English and legacy German log messages.
- The execution time shown in history is the timestamp of the project's start record.
- `scripts/self-update.ps1` writes compatible start/result entries to `_publish`, waits for the current process to exit, then invokes `scripts/publish.ps1` and restarts the configured runtime executable.

If changing a log message, filename, path convention, or result status, update the reader and focused tests in the same change. Do not silently ignore unreadable files or parsing failures; preserve established error reporting.

## Safety and tests

Publish scripts are repository-controlled executable code. Do not run discovered scripts without an explicit user request. For implementation tests, substitute `IPublishScriptRunner` or use temporary directories; never run scripts from the user's repositories as a test side effect.

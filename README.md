# Publish Manager

Publish Manager is a .NET 11 desktop application built with Avalonia. It discovers repository `publish.ps1` scripts and lets you run them individually or sequentially.

## Features

- Discover publish scripts below a selected repository root.
- Group related scripts and use an optional sibling `publish.json` `pipelineName` as the project name.
- Run selected projects or all eligible projects, and view current status and previous results.
- Keep run history and output under the selected root's `_publish` directory.
- Update Publish Manager itself with **Update app**. An external helper waits for the app to close, publishes the configured runtimes, and restarts the app. **Publish all** does not run the self-update script.

## Requirements

- .NET SDK `11.0.101` (pinned in `global.json`).
- PowerShell 7 (`pwsh`) to execute discovered publish scripts.

## Build, test, and run

Run these commands from the repository root:

```powershell
dotnet restore PublishManager.slnx
dotnet build PublishManager.slnx
dotnet test PublishManager.slnx
dotnet run --project src/PublishManager.Avalonia/PublishManager.Avalonia.csproj
```

## Publish the application

The configured profiles are in `scripts/publish.json`. The publish script stages each runtime build before replacing its configured output. The current profiles target `win-x64` and `win-arm64` under `C:\Apps\PublishManager.Avalonia`.

```powershell
.\scripts\publish.ps1
```

This replaces the configured runtime outputs after successful staged publishes. The normal publish script also updates AppLauncher when configured. The in-app **Update app** flow skips AppLauncher, since it may be in use, and starts the runtime executable directly.

## Repository layout

- `src/PublishManager.Core` — discovery, process execution, logging, run-history parsing, and project model.
- `src/PublishManager.Avalonia` — desktop UI and ViewModel.
- `tests` — Core and Avalonia unit tests.
- `scripts` — application publish configuration and scripts.

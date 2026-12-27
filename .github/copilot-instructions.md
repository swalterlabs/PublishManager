# PublishManager Repository Instructions

## Purpose and structure

PublishManager is a .NET 11 Avalonia desktop application for discovering and running repository `publish.ps1` scripts. The solution is split into:

- `src/PublishManager.Core`: project discovery, PowerShell execution, logging, run-history parsing, and the `PublishProject` model.
- `src/PublishManager.Avalonia`: the desktop UI, `MainWindowViewModel`, application startup, and UI-specific dependency injection.
- `tests/PublishManager.Core.Tests` and `tests/PublishManager.Avalonia.Tests`: unit and headless UI tests.
- `scripts/publish.ps1` and `scripts/publish.json`: configured application publishing.

Use the existing Core/Avalonia boundaries. Keep filesystem and process work in Core services, UI state in the ViewModel, and presentation in AXAML/code-behind. Follow established interfaces and dependency injection where services cross boundaries; do not add abstractions without a need.

## Build and test

Run commands from the repository root. `global.json` pins the .NET SDK to `11.0.101`; `Directory.Build.props` sets `net11.0`, nullable reference types, implicit usings, and preview C#.

```powershell
dotnet build PublishManager.slnx
dotnet test PublishManager.slnx
```

NuGet versions are centrally managed in `Directory.Packages.props`. Add a package version there and keep project references versionless. Tests use xUnit v3 with Microsoft Testing Platform; use the repository's existing test packages and assertion conventions.

## C# and UI conventions

- Use file-scoped namespaces; `.editorconfig` treats block-scoped namespaces as an error.
- Keep nullable annotations enabled. Guard public inputs with the appropriate `ArgumentNullException` or `ArgumentException` helper.
- Prefer focused classes and explicit constructor injection. The current UI uses `INotifyPropertyChanged`; it does not use a ViewLocator, `ViewModelBase`, or ReactiveUI commands.
- Keep user-facing labels and status text in English.
- Preserve the DataGrid-based project list and the equal flexible sizing of the discovered-projects and output areas.
- Add or update focused tests for behavior changes. Avoid tests that only restate implementation details.

## Publish workflow

Project discovery searches below the selected repository root for `publish.ps1` scripts and excludes the root orchestrator. Each discovered project runs in its own directory through `pwsh`; standard output, standard error, and exit status are recorded. Run logs and errors are written under the selected root's `_publish` directory. Historical results are reconstructed from regular `publish_*.log` files, not `publish_errors_*.log`.

Preserve the current log format and compatibility with older English and German records unless the history reader and its tests are updated together.

The configured app-publish script writes to `C:\Apps`, stages each runtime build, and replaces its existing output only after the staged publish succeeds. Treat running it as an operation that replaces installed files: explain the affected output locations and obtain confirmation before execution. The UI's **Update app** action uses `scripts/self-update.ps1` to wait for the app to exit before publishing and restarting it. See `.github/skills/publish-app/SKILL.md` for details.

## Source of truth

When guidance and implementation differ, verify the relevant project files, `Directory.Build.props`, `Directory.Packages.props`, `global.json`, and tests; update this guidance rather than perpetuating stale assumptions.

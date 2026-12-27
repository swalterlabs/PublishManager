---
applyTo: "**/*.{sln,slnx,csproj,props,targets}"
---

# .NET Project Structure

## Current layout

```text
PublishManager.slnx
Directory.Build.props
Directory.Build.targets
Directory.Packages.props
global.json
scripts/
  publish.ps1
  publish.json
  self-update.ps1
src/
  PublishManager.Core/
  PublishManager.Avalonia/
tests/
  PublishManager.Core.Tests/
  PublishManager.Avalonia.Tests/
```

Keep product code under `src/` and tests under `tests/`. The Avalonia application references Core; each test project references its matching production project. Use the existing `.slnx` solution folders and relative project paths.

## Project configuration

- Shared framework, nullable, analyzer, and test settings belong in the root `Directory.Build.props`.
- NuGet package versions belong in `Directory.Packages.props`; project files should not repeat package versions.
- Add project-specific references and settings only to the relevant `.csproj`.
- Keep the shared dependency direction one-way: Core must not depend on Avalonia.

## Scripts and generated output

Keep operational scripts under `scripts/` and their configuration beside them. The publish script uses `scripts/publish.json` and stages builds before replacing the configured runtime outputs under `C:\Apps`. `self-update.ps1` waits for the UI process to exit before invoking the publish script. Do not add or run scripts that overwrite output locations without documenting the exact effects and getting user confirmation.

Do not create conventional folders such as `build/`, `docs/`, or `deployments/` unless the repository needs them. Keep generated build and test output out of source control.

## Validation

After project or solution changes, run from the repository root:

```powershell
dotnet build PublishManager.slnx
dotnet test PublishManager.slnx
```

---
applyTo: "**/*.csproj,**/Directory.Build.props,**/Directory.Build.targets,**/Directory.Packages.props,**/global.json,**/*.slnx"
---

# Build System Instructions

## SDK and framework

- `global.json` pins SDK `11.0.101`.
- `Directory.Build.props` sets the target framework to `net11.0`, C# language version to `preview`, nullable reference types on, implicit usings on, and single-file publishing on.
- Keep the SDK and target framework aligned when intentionally changing .NET versions.

## Shared build configuration

- `Directory.Build.props` supplies shared metadata, analyzers, common package references, global usings, and settings for projects ending in `.Tests`.
- `Directory.Build.targets` excludes `TestResults` from compilation and resources.
- `Directory.Packages.props` is the source of truth for NuGet versions. Keep `PackageReference` entries in project files versionless.
- `global.json` selects Microsoft Testing Platform for `dotnet test`; preserve the existing runner configuration.

## Solution layout

- Product projects live under `src/`; tests live under `tests/`.
- The current solution is `PublishManager.slnx` and explicitly lists the Core, Avalonia, and two test projects.
- Core owns non-UI behavior. Avalonia references Core; tests reference the corresponding product project.
- Keep project files minimal and add project-specific settings only when required by that project.

## Publishing configuration

`scripts/publish.json` configures `PublishManager.Avalonia` for `win-x64` and `win-arm64`, targeting `net11.0` as a framework-dependent application and enabling the AppLauncher step. `scripts/publish.ps1` cleans, restores, builds, stages each runtime publish, then replaces the corresponding output under `C:\Apps` only after that runtime succeeds. Do not run it without user confirmation; use `scripts/self-update.ps1` through the UI's **Update app** action when updating the running application.

## Validation

Run from the repository root:

```powershell
dotnet build PublishManager.slnx
dotnet test PublishManager.slnx
```

Follow `.editorconfig`; in particular, C# namespaces must be file-scoped.

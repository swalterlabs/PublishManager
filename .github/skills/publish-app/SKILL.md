---
name: publish-app
description: 'Publish the configured PublishManager runtime builds with scripts/publish.ps1. Use when the user explicitly asks to publish the app or create its configured runtime builds.'
---

# Publish PublishManager

Use this workflow only when the user explicitly requests an application publish. Do not run the script merely to build or test the solution.

## Important: output replacement

The configured `scripts/publish.ps1` removes each runtime output directory before publishing. The current profiles target:

- `C:\Apps\PublishManager.Avalonia\win-x64`
- `C:\Apps\PublishManager.Avalonia\win-arm64`

Before running the script, tell the user these exact output locations will be replaced and obtain confirmation. Do not run it if the user has not confirmed this destructive effect.

## Preconditions and procedure

1. Work from the repository root and inspect `scripts/publish.json` to confirm the current projects, runtimes, framework, and launcher settings.
2. When the configured AppLauncher step is enabled, verify that `C:\Apps\AppLauncher\win-x64\AppLauncher.exe` exists and that the configured trusted signer thumbprint is present. Do not expose or repeat the thumbprint in the response.
3. After the user confirms the output replacement, run `.\scripts\publish.ps1` in PowerShell from the repository root.
4. The script runs `dotnet clean`, `dotnet restore`, and `dotnet build`, then publishes every configured profile. The current profile targets `net11.0`, is framework-dependent, and publishes `win-x64` and `win-arm64`.
5. The script removes PDB files, signs the published EXE/DLL files if a matching current-user certificate is available, and copies/verifies the AppLauncher at `C:\Apps\PublishManager.Avalonia\PublishManager.Avalonia.exe` when configured. The AppLauncher source is external to this solution.
6. Review the full output for failures; do not trust only the script's final exit code. Verify the expected executable and publish files exist in both runtime directories and report any missing output or signing/launcher issue clearly.

If the user requests only one runtime or a different output location, do not run the all-profile script unchanged. Confirm the requested target and use a direct `dotnet publish` command with an output path approved by the user.

Report the runtimes, verified output locations, and any signing or launcher caveats. Never claim success unless the outputs were checked.

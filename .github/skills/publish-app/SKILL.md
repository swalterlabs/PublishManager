---
name: publish-app
description: 'Publish the configured PublishManager runtime builds with scripts/publish.ps1. Use when the user explicitly asks to publish the app or create its configured runtime builds.'
---

# Publish PublishManager

Use this workflow only when the user explicitly requests an application publish. Do not run the script merely to build or test the solution.

## Important: output replacement

The configured script stages each runtime build and replaces the matching installed directory only after `dotnet publish` and any available signing step succeed. The current profiles target:

- `C:\Apps\PublishManager.Avalonia\win-x64`
- `C:\Apps\PublishManager.Avalonia\win-arm64`

Before running a manual publish, explain that these locations will be replaced and obtain confirmation. The app must not be running from one of these runtime folders while they are swapped. For an update initiated by the running app, use its **Update app** action; that starts `scripts/self-update.ps1`, which waits for the app to exit.

## Preconditions and procedure

1. Work from the repository root and inspect `scripts/publish.json` to confirm the current projects, runtimes, framework, and launcher settings.
2. For a manual publish, ensure the app is closed. When the configured AppLauncher step is enabled, verify that `C:\Apps\AppLauncher\win-x64\AppLauncher.exe` exists and that the configured trusted signer thumbprint is present. Do not expose or repeat the thumbprint in the response.
3. After the user confirms output replacement, run `.\scripts\publish.ps1` in PowerShell from the repository root.
4. The script runs `dotnet clean`, `dotnet restore`, and `dotnet build`, then publishes every configured profile. The current profile targets `net11.0`, is framework-dependent, and publishes `win-x64` and `win-arm64`.
5. Each runtime is first published to a unique staging directory. The previous runtime output is retained until the staged publish succeeds; if replacement fails, the script attempts to restore the previous directory.
6. The script removes PDB files and signs the published EXE/DLL files if a matching current-user certificate is available. It also copies/verifies the external AppLauncher at `C:\Apps\PublishManager.Avalonia\PublishManager.Avalonia.exe` when configured.
7. Review the full output for failures; do not trust only the script's final exit code. Verify the expected executable and publish files exist in both runtime directories and report any missing output or signing/launcher issue clearly.

The self-update helper uses `-SkipAppLauncherUpdate` because AppLauncher is an external executable and may still be in use. It restarts the newly published runtime executable directly. The normal publish script updates AppLauncher as configured.

If the user requests only one runtime or a different output location, do not run the all-profile script unchanged. Confirm the requested target and use a direct `dotnet publish` command with an output path approved by the user.

Report the runtimes, verified output locations, and any signing or launcher caveats. Never claim success unless the outputs were checked.

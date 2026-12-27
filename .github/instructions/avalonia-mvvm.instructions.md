---
applyTo: "**/ViewModels/**/*.cs,**/Views/**/*.cs,**/*.axaml"
---

# Avalonia UI Instructions

## Existing UI pattern

- The main view is `Views/MainWindow.axaml`, implemented by `Views/MainWindow.axaml.cs` as a FluentAvalonia `FAAppWindow`.
- `App.CreateMainWindow` resolves `MainWindowViewModel` through `ApplicationServices` and assigns it as the window's `DataContext`. There is no `ViewLocator`.
- `MainWindowViewModel` implements `INotifyPropertyChanged` directly. Keep UI state and orchestration there; use code-behind for window and control events, storage pickers, and dialogs.
- Bindings use the existing model and ViewModel properties. Use `SetProperty`/`OnPropertyChanged` patterns already present when adding notifying state.

Do not introduce `ViewModelBase`, ReactiveUI command classes, or a new view-resolution convention unless the application is deliberately being migrated to that architecture.

## AXAML and interaction

- Keep visible labels and status text in English.
- The project list is a `DataGrid` with explicit columns for selection, project, repository path, publish script, current status, last run result, and last execution. Preserve read-only behavior for display columns and two-way binding for selection.
- The project list and output log use flexible `*` rows so they share available vertical space equally.
- Use FluentAvalonia windowing and the existing title-bar/about services. Keep controls and styling consistent with nearby AXAML.
- Use async event handlers for asynchronous Avalonia operations, following the existing `MainWindow` patterns. Dialogs must be shown against the owning window.

## UI tests

Use the existing Avalonia headless test setup and `SWalter.Testing.Avalonia` helpers where relevant. Test observable UI behavior rather than framework internals.

---
applyTo: "**/DependencyInjection/*.cs"
---

# Dependency Injection Instructions

Register services through the existing `IServiceCollection` extension modules:

- `PublishManager.Core.DependencyInjection.ConfigurePublishCoreServices.AddPublishCoreServices`
- `PublishManager.Avalonia.DependencyInjection.ConfigurePublishAvaloniaServices.AddPublishAvaloniaServices`

Each registration method validates `services` with `ArgumentNullException.ThrowIfNull`. Keep Core services in Core and UI-specific registrations in Avalonia. Register interface-backed application services as singletons unless their state or lifetime requires otherwise; the desktop application currently has no scoped service pattern.

When adding a service:

1. Add an interface when it is a meaningful service boundary or dependency that needs substitution in tests.
2. Put the interface and implementation in separate files, following existing naming and namespace conventions.
3. Register it in the appropriate module and keep registrations ordered consistently by service interface.
4. Add focused tests for its behavior and, when registration behavior matters, for its DI registration.

`Program.BuildAvaloniaApp` composes Core services, About services, and Avalonia services. `App.CreateMainWindow` resolves `MainWindowViewModel` from `ApplicationServices`; preserve this startup flow unless changing the application composition deliberately.

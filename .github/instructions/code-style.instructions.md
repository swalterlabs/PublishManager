---
applyTo: "**/*.cs"
---

# C# Code Style

- Use file-scoped namespaces. This is enforced as an error by `.editorconfig`.
- Preserve nullable reference types and implicit usings as configured in `Directory.Build.props`.
- Follow local naming and formatting: PascalCase for public members and types, camelCase for locals and parameters, and `_camelCase` for private fields.
- Use constructor injection for services and guard required public inputs with `ArgumentNullException.ThrowIfNull` or `ArgumentException.ThrowIfNullOrWhiteSpace`.
- Use interfaces for service boundaries where the application already depends on abstractions. Do not require every model or UI class to implement a new interface.
- Keep interfaces and their implementations in separate files when both are needed; follow the neighboring project structure.
- Prefer small, single-purpose services and preserve the Core/Avalonia separation. Avoid introducing parallel abstractions for behavior already handled by an existing service.
- Follow existing async, cancellation, logging, and exception-handling patterns. Do not swallow failures or convert them into success-shaped results.

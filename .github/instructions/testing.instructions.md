---
applyTo: "**/*Tests.cs"
---

# Unit Testing Instructions

The solution uses xUnit v3, AwesomeAssertions, AutoFixture helpers from `SWalter.Testing`, and NSubstitute. Use the existing packages and patterns; do not add test tooling unless a concrete need requires it.

## Test design

- Add focused tests for behavior introduced or fixed, including relevant edge cases and failure paths.
- Use `[Fact]` for a single case and `[Theory]` for related input cases. Use `NSubstituteOmitAutoPropertiesTrueAutoData` and `GuardClauseAssertion` for constructor/method guard checks where they fit the type.
- Use AwesomeAssertions for assertions. Use NSubstitute to verify interactions at service boundaries.
- Keep tests independent. Use temporary directories for filesystem/log tests and clean them up in `finally`.
- Test ViewModel/UI outcomes rather than Avalonia implementation details; use the existing Avalonia headless test setup for UI-specific behavior.
- Prefer behavior-focused test names such as `LoadFor_WithExistingLogs_RestoresLatestResultAndRunTime`.

## Project-specific behavior

When changing project discovery or publishing, cover the relevant script selection, grouping, process result, and error behavior. When changing run-history parsing, use isolated `_publish` test directories and cover newer and legacy log records, latest-result selection, excluded error logs, and projects with no previous run as applicable.

Use `dotnet test PublishManager.slnx` from the repository root. The runner is Microsoft Testing Platform as configured in `global.json`.

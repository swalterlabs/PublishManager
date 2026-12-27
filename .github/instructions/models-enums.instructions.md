---
applyTo: "**/Models/*.cs"
---

# Models Instructions

`PublishProject` is the current UI-bound project model. It contains the discovered project's name, directory path, and `publish.ps1` path; selection state; current status; and last-run status/time. It implements `INotifyPropertyChanged`, and `LastRunAt` also notifies `LastExecutionText`.

When changing this model:

- Keep discovery and process execution in Core services rather than adding filesystem or process work to the model.
- Preserve property-change notifications for mutable UI-bound properties.
- Keep last-run time nullable; a null time represents a project with no recorded run.
- Preserve the status values consumed by the view and the run-history reader, or update both callers and focused tests together.
- Keep visible text in English.

There are no domain enums in the current `Models` directory. Do not introduce an enum solely to replace existing status strings without updating the UI, history mapping, and tests consistently.

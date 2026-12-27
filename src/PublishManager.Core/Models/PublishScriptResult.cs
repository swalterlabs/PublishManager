namespace PublishManager.Core.Models;

public sealed record PublishScriptResult(
    int ExitCode,
    string StandardOutput,
    string StandardError);

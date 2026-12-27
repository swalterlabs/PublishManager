using System.Globalization;
using System.Text.RegularExpressions;
using PublishManager.Core.Models;

namespace PublishManager.Core.Services;

public sealed class PublishRunHistoryReader : IPublishRunHistoryReader
{
    private static readonly Regex ExitCodeRegex = new(
        @"(?:exited with code|mit Exitcode)\s+(?<code>-?\d+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public void LoadFor(IReadOnlyList<PublishProject> projects, string rootPath)
    {
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);

        var logDirectory = Path.Combine(Path.GetFullPath(rootPath), "_publish");
        if (!Directory.Exists(logDirectory))
        {
            return;
        }

        var pathComparer = OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
        var latestRuns = new Dictionary<string, RunHistory>(pathComparer);
        var logFiles = Directory
                       .EnumerateFiles(logDirectory, "publish_*.log", SearchOption.TopDirectoryOnly)
                       .Where(path => !Path.GetFileName(path).StartsWith(
                                  "publish_errors_",
                                  StringComparison.OrdinalIgnoreCase))
                       .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);

        foreach (var logFile in logFiles)
        {
            ReadLogFile(logFile, latestRuns);
        }

        foreach (var project in projects)
        {
            var normalizedPath = NormalizePath(project.Path);
            if (latestRuns.TryGetValue(normalizedPath, out var runHistory))
            {
                project.LastRunStatus = runHistory.Status;
                project.LastRunAt = runHistory.ExecutedAt;
            }
        }
    }

    private static void ReadLogFile(
        string logFile,
        Dictionary<string, RunHistory> latestRuns)
    {
        string? currentProjectPath = null;
        DateTimeOffset currentRunStartedAt = default;

        foreach (var line in File.ReadLines(logFile))
        {
            if (!TryParseEntry(line, out var timestamp, out var message))
            {
                continue;
            }

            if (TryParseProjectStart(message, out var projectPath))
            {
                currentProjectPath = NormalizePath(projectPath);
                currentRunStartedAt = timestamp;
                continue;
            }

            if (currentProjectPath is null
                || !TryParseRunResult(message, out var result))
            {
                continue;
            }

            if (!latestRuns.TryGetValue(currentProjectPath, out var existing)
                || currentRunStartedAt >= existing.ExecutedAt)
            {
                latestRuns[currentProjectPath] = new(
                    result,
                    currentRunStartedAt);
            }

            currentProjectPath = null;
        }
    }

    private static bool TryParseEntry(
        string line,
        out DateTimeOffset timestamp,
        out string message)
    {
        timestamp = default;
        message = string.Empty;

        const int timestampLength = 19;
        if (line.Length <= timestampLength
            || !DateTimeOffset.TryParseExact(
                line.AsSpan(0, timestampLength),
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out timestamp))
        {
            return false;
        }

        var messageStart = line.IndexOf("] ", StringComparison.Ordinal);
        if (messageStart < 0 || messageStart + 2 >= line.Length)
        {
            return false;
        }

        message = line[(messageStart + 2)..];
        return true;
    }

    private static bool TryParseProjectStart(string message, out string projectPath)
    {
        projectPath = string.Empty;

        var marker = message.IndexOf(" (path: ", StringComparison.OrdinalIgnoreCase);
        var markerLength = " (path: ".Length;
        if (marker < 0)
        {
            marker = message.IndexOf(" (Pfad: ", StringComparison.OrdinalIgnoreCase);
            markerLength = " (Pfad: ".Length;
        }

        if (marker <= 0 || !message.EndsWith(')'))
        {
            return false;
        }

        var start = message.StartsWith("Starting ", StringComparison.OrdinalIgnoreCase)
                    || message.StartsWith("Starte ", StringComparison.OrdinalIgnoreCase);
        if (!start)
        {
            return false;
        }

        projectPath = message[(marker + markerLength)..^1];
        return !string.IsNullOrWhiteSpace(projectPath);
    }

    private static bool TryParseRunResult(string message, out string result)
    {
        result = string.Empty;

        if (message.StartsWith("SUCCESS:", StringComparison.OrdinalIgnoreCase)
            || message.StartsWith("ERFOLG:", StringComparison.OrdinalIgnoreCase))
        {
            result = "Succeeded";
            return true;
        }

        if (!message.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase)
            && !message.StartsWith("FEHLER:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var exitCode = ExitCodeRegex.Match(message);
        result = exitCode.Success
            ? $"Failed ({exitCode.Groups["code"].Value})"
            : "Failed";
        return true;
    }

    private static string NormalizePath(string path) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    private sealed record RunHistory(string Status, DateTimeOffset ExecutedAt);
}
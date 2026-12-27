namespace PublishManager.Core.Services;

public sealed class PublishLogSession : IPublishLogSession
{
    private readonly StreamWriter _logWriter;
    private readonly StreamWriter _errorLogWriter;
    private bool _disposed;

    public PublishLogSession(string logPath, string errorLogPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(errorLogPath);

        LogPath = logPath;
        ErrorLogPath = errorLogPath;
        _logWriter = new StreamWriter(logPath, append: false);
        _errorLogWriter = new StreamWriter(errorLogPath, append: false);
    }

    public string LogPath { get; }
    public string ErrorLogPath { get; }

    public string Write(string message, string level = "INFO")
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(level);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var entry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
        _logWriter.WriteLine(entry);
        _logWriter.Flush();
        if (level is "ERROR" or "WARNING")
        {
            _errorLogWriter.WriteLine(entry);
            _errorLogWriter.Flush();
        }

        return entry;
    }

    public IReadOnlyList<string> WriteScriptOutput(
        string projectName,
        string output,
        string streamName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentException.ThrowIfNullOrWhiteSpace(streamName);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var entries = new List<string>();
        using var reader = new StringReader(output);
        while (reader.ReadLine() is { } line)
        {
            var isWarning =
                (line.Contains("warning", StringComparison.OrdinalIgnoreCase)
                 || line.Contains("warn", StringComparison.OrdinalIgnoreCase))
                && !line.Contains("0 warning", StringComparison.OrdinalIgnoreCase);
            entries.Add(Write(
                $"[{projectName}] [{streamName}] {line}",
                isWarning ? "WARNING" : "INFO"));
        }

        return entries;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _logWriter.Dispose();
        _errorLogWriter.Dispose();
        _disposed = true;
    }
}

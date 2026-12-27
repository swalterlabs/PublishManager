using System.Globalization;

namespace PublishManager.Core.Services;

public sealed class PublishLogService : IPublishLogService
{
    public IPublishLogSession CreateSession(string rootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);

        var logDirectory = Path.Combine(rootPath, "_publish");
        Directory.CreateDirectory(logDirectory);

        var timestamp = DateTime.Now.ToString(
            "yyyyMMdd_HHmmss",
            CultureInfo.InvariantCulture);
        var logPath = Path.Combine(logDirectory, $"publish_{timestamp}.log");
        var errorLogPath = Path.Combine(
            logDirectory,
            $"publish_errors_{timestamp}.log");

        return new PublishLogSession(logPath, errorLogPath);
    }
}

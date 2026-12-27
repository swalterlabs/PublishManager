namespace PublishManager.Core.Services;

public interface IPublishLogSession : IDisposable
{
    string LogPath { get; }
    string ErrorLogPath { get; }

    string Write(string message, string level = "INFO");
    IReadOnlyList<string> WriteScriptOutput(string projectName, string output, string streamName);
}

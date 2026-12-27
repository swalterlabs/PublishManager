using System.Text.Json;
using PublishManager.Core.Models;

namespace PublishManager.Core.Services;

public sealed class PublishProjectDiscovery : IPublishProjectDiscovery
{
    public IReadOnlyList<PublishProject> Discover(string rootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);

        var fullRootPath = Path.GetFullPath(rootPath);
        if (!Directory.Exists(fullRootPath))
        {
            throw new DirectoryNotFoundException($"Directory not found: {fullRootPath}");
        }

        var orchestratorPath = Path.Combine(fullRootPath, "publish.ps1");
        return
        [
            .. Directory
               .EnumerateFiles(fullRootPath, "publish.ps1", SearchOption.AllDirectories)
               .Where(path => !string.Equals(
                          Path.GetFullPath(path),
                          orchestratorPath,
                          StringComparison.OrdinalIgnoreCase))
               .Select(path => new
                               {
                                   ScriptPath = Path.GetFullPath(path),
                                   RelativePath = Path.GetRelativePath(fullRootPath, path)
                               })
               .Select(item => new
                               {
                                   item.ScriptPath,
                                   item.RelativePath,
                                   Group = item.RelativePath.Split(
                                       [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                                       StringSplitOptions.RemoveEmptyEntries)[0]
                               })
               .GroupBy(item => item.Group, StringComparer.OrdinalIgnoreCase)
               .Select(group => group
                                .OrderBy(item => item.RelativePath.Count(character => character is '\\' or '/'))
                                .First())
               .OrderBy(item => item.Group, StringComparer.OrdinalIgnoreCase)
               .Select(item => CreateProject(item.ScriptPath))
        ];
    }

    private static PublishProject CreateProject(string scriptPath)
    {
        var directory = Path.GetDirectoryName(scriptPath)
                        ?? throw new InvalidOperationException(
                            $"No directory found for {scriptPath}.");
        var configPath = Path.Combine(directory, "publish.json");
        var name = Path.GetFileName(directory);

        if (!File.Exists(configPath))
        {
            return new(name, directory, scriptPath);
        }

        using var config = JsonDocument.Parse(File.ReadAllText(configPath));
        if (config.RootElement.TryGetProperty("pipelineName", out var pipelineName)
            && pipelineName.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(pipelineName.GetString()))
        {
            name = pipelineName.GetString()!;
        }

        return new(name, directory, scriptPath);
    }
}
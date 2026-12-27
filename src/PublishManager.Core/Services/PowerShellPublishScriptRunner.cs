using System.Diagnostics;
using PublishManager.Core.Models;

namespace PublishManager.Core.Services;

public sealed class PowerShellPublishScriptRunner : IPublishScriptRunner
{
    public async Task<PublishScriptResult> RunAsync(
        PublishProject project,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);

        // ReSharper disable once UseObjectOrCollectionInitializer
        var startInfo = new ProcessStartInfo
                        {
                            FileName = "pwsh",
                            WorkingDirectory = project.Path,
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };
        startInfo.Environment["PUBLISH_MANAGER_SCRIPT"] = project.ScriptPath;
        startInfo.ArgumentList.Add("-NoLogo");
        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-NonInteractive");
        startInfo.ArgumentList.Add("-Command");
        startInfo.ArgumentList.Add(
            "& $env:PUBLISH_MANAGER_SCRIPT; if ($LASTEXITCODE) { exit $LASTEXITCODE }");

        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException("PowerShell konnte nicht gestartet werden.");
        }

        var standardOutputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardErrorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        return new PublishScriptResult(
            process.ExitCode,
            await standardOutputTask,
            await standardErrorTask);
    }
}
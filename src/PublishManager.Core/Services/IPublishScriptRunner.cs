using PublishManager.Core.Models;

namespace PublishManager.Core.Services;

public interface IPublishScriptRunner
{
    Task<PublishScriptResult> RunAsync(
        PublishProject project,
        CancellationToken cancellationToken);
}

using PublishManager.Core.Models;

namespace PublishManager.Core.Services;

public interface IPublishProjectDiscovery
{
    IReadOnlyList<PublishProject> Discover(string rootPath);
}

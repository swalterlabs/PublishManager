using PublishManager.Core.Models;

namespace PublishManager.Core.Services;

public interface IPublishRunHistoryReader
{
    void LoadFor(IReadOnlyList<PublishProject> projects, string rootPath);
}

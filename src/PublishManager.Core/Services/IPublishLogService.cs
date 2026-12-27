namespace PublishManager.Core.Services;

public interface IPublishLogService
{
    IPublishLogSession CreateSession(string rootPath);
}

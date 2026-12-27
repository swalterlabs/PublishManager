using PublishManager.Core.Services;

namespace PublishManager.Core.DependencyInjection;

public static class ConfigurePublishCoreServices
{
    public static void AddPublishCoreServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IPublishLogService, PublishLogService>();
        services.AddSingleton<IPublishProjectDiscovery, PublishProjectDiscovery>();
        services.AddSingleton<IPublishRunHistoryReader, PublishRunHistoryReader>();
        services.AddSingleton<IPublishScriptRunner, PowerShellPublishScriptRunner>();
    }
}

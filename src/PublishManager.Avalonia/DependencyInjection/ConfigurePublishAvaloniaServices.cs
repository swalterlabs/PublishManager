using PublishManager.Avalonia.ViewModels;

namespace PublishManager.Avalonia.DependencyInjection;

public static class ConfigurePublishAvaloniaServices
{
    public static void AddPublishAvaloniaServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<MainWindowViewModel>();
    }
}

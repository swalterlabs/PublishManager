using Avalonia;
using PublishManager.Avalonia.DependencyInjection;
using PublishManager.Core.DependencyInjection;
using SWalter.About.Avalonia.DependencyInjection;
using SWalter.Core.Avalonia.AppBuilderImplementations;

namespace PublishManager.Avalonia;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp()
        => new AppBuilderImplementationToUseReactiveUIWithMicrosoftDependencyResolver<App>()
           .ValueFor(serviceCollection =>
                     {
                         serviceCollection.AddPublishCoreServices();
                         serviceCollection.AddAboutServices();
                         serviceCollection.AddPublishAvaloniaServices();
                     })
#if DEBUG
           .WithDeveloperTools()
#endif
    ;
}
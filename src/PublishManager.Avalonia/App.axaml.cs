using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using PublishManager.Avalonia.ViewModels;
using PublishManager.Avalonia.Views;
using SWalter.Core.Avalonia.DependencyInjection;
using SWalter.Core.Avalonia.Lifetime;

namespace PublishManager.Avalonia;

public class App : ApplicationWithSplash
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    protected override bool ResizeWithBorder400 => false;

    protected override void PreMainWindowCreation()
    {
        ApplicationServices.AppName = Current?.Name;
    }

    protected override Window CreateMainWindow() => new MainWindow
                                                    {
                                                        DataContext = ApplicationServices.GetRequiredService<MainWindowViewModel>()
                                                    };
}
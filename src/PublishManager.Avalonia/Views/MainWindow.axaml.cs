using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using FluentAvalonia.UI.Controls;
using FluentAvalonia.UI.Windowing;
using PublishManager.Avalonia.ViewModels;
using SWalter.About.Avalonia;
using SWalter.Core.Avalonia.DependencyInjection;

namespace PublishManager.Avalonia.Views;

public partial class MainWindow : FAAppWindow
{
    public MainWindow()
    {
        InitializeComponent();
        Opened += async (_, _) =>
                  {
                      if (DataContext is MainWindowViewModel viewModel)
                      {
                          await viewModel.DiscoverAsync();
                      }
                  };
    }

    private async void ShowAbout(object? sender, RoutedEventArgs e)
    {
        var aboutWindow = ApplicationServices.GetRequiredService<AboutWindow>();
        await aboutWindow.ShowDialog(this);
    }

    private async void BrowseRoot(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions
            {
                Title = "Select repository root folder",
                AllowMultiple = false
            });

        if (folders.Count > 0 && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.RootPath = folders[0].Path.LocalPath;
            await viewModel.DiscoverAsync();
        }
    }

    private async void RefreshProjects(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DiscoverAsync();
        }
    }

    private void SelectAll(object? sender, RoutedEventArgs e)
        => SetAllSelected(true);

    private void ClearSelection(object? sender, RoutedEventArgs e)
        => SetAllSelected(false);

    private async void PublishSelected(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var selected = viewModel.Projects
                                .Where(project => project.IsSelected)
                                .ToArray();
        if (selected.Length == 0)
        {
            viewModel.Status = "Select at least one project.";
            return;
        }

        await viewModel.PublishAsync(selected);
    }

    private async void PublishAll(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (viewModel.Projects.Count == 0)
        {
            viewModel.Status = "No publish scripts found.";
            return;
        }

        var dialog = new FAContentDialog
                     {
                         Title = "Publish all discovered projects?",
                         Content = $"All {viewModel.Projects.Count} discovered sub-publish scripts will run sequentially.",
                         PrimaryButtonText = "Publish all",
                         CloseButtonText = "Cancel",
                         DefaultButton = FAContentDialogButton.Close
                     };

        if (await dialog.ShowAsync(this) == FAContentDialogResult.Primary)
        {
            await viewModel.PublishAsync([.. viewModel.Projects]);
        }
    }

    private void SetAllSelected(bool isSelected)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.SetAllSelected(isSelected);
        }
    }
}
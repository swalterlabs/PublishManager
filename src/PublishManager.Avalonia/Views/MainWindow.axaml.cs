using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia.Interactivity;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.TextMate;
using FluentAvalonia.UI.Controls;
using FluentAvalonia.UI.Windowing;
using PublishManager.Avalonia.ViewModels;
using SWalter.About.Avalonia;
using SWalter.Core.Avalonia.DependencyInjection;
using TextMateSharp.Grammars;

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

        var registryOptions = new RegistryOptions(ThemeName.DarkPlus);

        var textMateInstallation = LogOutput.InstallTextMate(registryOptions);
        textMateInstallation.SetGrammar(registryOptions.GetScopeByLanguageId(registryOptions.GetLanguageByExtension(".log").Id));
    }

    private async void ShowAbout(object? sender, RoutedEventArgs e)
    {
        var aboutWindow = ApplicationServices.GetRequiredService<AboutWindow>();
        await aboutWindow.ShowDialog(this);
    }

    private async void BrowseRoot(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(
            new()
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

        if (viewModel.SelfUpdateProject is { } selfUpdateProject
            && selected.Contains(selfUpdateProject))
        {
            if (selected.Length == 1)
            {
                await UpdatePublishManagerAsync();
            }
            else
            {
                viewModel.Status = "Update Publish Manager separately with the Update app button.";
            }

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

        var projectsToPublish = viewModel.Projects
                                         .Where(project => !ReferenceEquals(
                                                    project,
                                                    viewModel.SelfUpdateProject))
                                         .ToArray();
        if (projectsToPublish.Length == 0)
        {
            viewModel.Status = viewModel.CanSelfUpdate
                ? "Use Update app to update Publish Manager."
                : "No publish scripts found.";
            return;
        }

        var dialog = new FAContentDialog
                     {
                         Title = "Publish all discovered projects?",
                         Content = $"All {projectsToPublish.Length} other discovered sub-publish scripts will run sequentially. Use Update app to update Publish Manager.",
                         PrimaryButtonText = "Publish all",
                         CloseButtonText = "Cancel",
                         DefaultButton = FAContentDialogButton.Close
                     };

        if (await dialog.ShowAsync(this) == FAContentDialogResult.Primary)
        {
            await viewModel.PublishAsync(projectsToPublish);
        }
    }

    private async void UpdatePublishManager(object? sender, RoutedEventArgs e)
        => await UpdatePublishManagerAsync();

    private async Task UpdatePublishManagerAsync()
    {
        if (DataContext is not MainWindowViewModel viewModel
            || viewModel.SelfUpdateProject is not { } project)
        {
            return;
        }

        if (!OperatingSystem.IsWindows())
        {
            viewModel.Status = "Self-update is only available on Windows.";
            return;
        }

        var runtime = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "win-x64",
            Architecture.Arm64 => "win-arm64",
            _ => null
        };
        if (runtime is null)
        {
            viewModel.Status = "Self-update is not configured for this processor architecture.";
            return;
        }

        var dialog = new FAContentDialog
                     {
                         Title = "Update Publish Manager?",
                         Content =
                             "The app will close while the configured Windows runtime builds are prepared. Existing runtime folders are replaced only after publishing succeeds. A separate helper will restart this app afterward.",
                         PrimaryButtonText = "Update and restart",
                         CloseButtonText = "Cancel",
                         DefaultButton = FAContentDialogButton.Close
                     };

        if (await dialog.ShowAsync(this) != FAContentDialogResult.Primary)
        {
            return;
        }

        var repositoryRoot = Directory.GetParent(project.Path)?.FullName;
        if (repositoryRoot is null)
        {
            viewModel.Status = "Could not determine the Publish Manager repository root.";
            return;
        }

        try
        {
            var helperPath = Path.Combine(project.Path, "self-update.ps1");
            using var currentProcess = Process.GetCurrentProcess();
            var startInfo = new ProcessStartInfo
                            {
                                FileName = "pwsh",
                                WorkingDirectory = project.Path,
                                UseShellExecute = true
                            };
            startInfo.ArgumentList.Add("-NoLogo");
            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-File");
            startInfo.ArgumentList.Add(helperPath);
            startInfo.ArgumentList.Add("-RepositoryRoot");
            startInfo.ArgumentList.Add(repositoryRoot);
            startInfo.ArgumentList.Add("-WaitForProcessId");
            startInfo.ArgumentList.Add(currentProcess.Id.ToString(CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add("-WaitForProcessStartTimeTicks");
            startInfo.ArgumentList.Add(
                currentProcess.StartTime.ToUniversalTime().Ticks.ToString(
                    CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add("-Runtime");
            startInfo.ArgumentList.Add(runtime);

            using var helperProcess = Process.Start(startInfo)
                                      ?? throw new InvalidOperationException("Could not start the self-update helper.");
            Close();
        }
        catch (Exception exception) when (
            exception is IOException
                or InvalidOperationException
                or Win32Exception
                or ArgumentException)
        {
            viewModel.Status = $"Could not start the self-update helper: {exception.Message}";
        }
    }

    private void SetAllSelected(bool isSelected)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.SetAllSelected(isSelected);
        }
    }

    private void LogOutputOnTextChanged(object? sender, EventArgs e)
    {
        if (sender == null)
        {
            return;
        }

        var editor = (TextEditor)sender;

        Dispatcher.UIThread.Post(() =>
                                 {
                                     var lineCount = editor.Document?.LineCount ?? 0;
                                     if (lineCount > 0)
                                     {
                                         editor.ScrollToLine(lineCount);
                                     }
                                 }, DispatcherPriority.Background);
    }
}
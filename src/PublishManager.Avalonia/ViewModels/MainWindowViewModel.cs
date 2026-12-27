using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using PublishManager.Core.Models;
using PublishManager.Core.Services;

namespace PublishManager.Avalonia.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly IPublishProjectDiscovery _projectDiscovery;
    private readonly IPublishRunHistoryReader _runHistoryReader;
    private readonly IPublishScriptRunner _scriptRunner;
    private readonly IPublishLogService _logService;
    private readonly ObservableCollection<PublishProject> _projects = [];
    private string _rootPath = @"C:\Git";
    private string _status = "Ready.";
    private string _output = string.Empty;
    private string _projectsHeading = "Discovered projects";
    private bool _isRunning;
    private bool _isDiscovering;

    public MainWindowViewModel(
        IPublishProjectDiscovery projectDiscovery,
        IPublishRunHistoryReader runHistoryReader,
        IPublishScriptRunner scriptRunner,
        IPublishLogService logService)
    {
        _projectDiscovery = projectDiscovery
                            ?? throw new ArgumentNullException(nameof(projectDiscovery));
        _runHistoryReader = runHistoryReader
                            ?? throw new ArgumentNullException(nameof(runHistoryReader));
        _scriptRunner = scriptRunner
                        ?? throw new ArgumentNullException(nameof(scriptRunner));
        _logService = logService
                      ?? throw new ArgumentNullException(nameof(logService));
        _projects.CollectionChanged += (_, _) =>
                                       {
                                           OnPropertyChanged(nameof(SelfUpdateProject));
                                           OnPropertyChanged(nameof(CanSelfUpdate));
                                           OnPropertyChanged(nameof(SelectedCount));
                                           OnPropertyChanged(nameof(SelectedCountText));
                                           OnPropertyChanged(nameof(ProjectCountText));
                                       };
    }

    public ObservableCollection<PublishProject> Projects => _projects;

    public string RootPath
    {
        get => _rootPath;
        set => SetProperty(ref _rootPath, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string Output
    {
        get => _output;
        private set => SetProperty(ref _output, value);
    }

    public string ProjectsHeading
    {
        get => _projectsHeading;
        private set => SetProperty(ref _projectsHeading, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                OnPropertyChanged(nameof(IsIdle));
            }
        }
    }

    public bool IsDiscovering
    {
        get => _isDiscovering;
        private set
        {
            if (SetProperty(ref _isDiscovering, value))
            {
                OnPropertyChanged(nameof(IsIdle));
            }
        }
    }

    public bool IsIdle => !_isRunning && !_isDiscovering;
    public int SelectedCount => _projects.Count(project => project.IsSelected);
    public string SelectedCountText => $"Publish selected ({SelectedCount})";

    public string ProjectCountText
    {
        get
        {
            var selfUpdateProject = SelfUpdateProject;
            var publishableCount = _projects.Count(project =>
                                                       !ReferenceEquals(project, selfUpdateProject));
            return $"Publish all ({publishableCount})";
        }
    }

    public PublishProject? SelfUpdateProject =>
        _projects.FirstOrDefault(IsSelfUpdateProject);

    public bool CanSelfUpdate => SelfUpdateProject is not null;

    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task DiscoverAsync()
    {
        if (!IsIdle)
        {
            return;
        }

        _projects.Clear();
        ProjectsHeading = "Discovered projects (0)";
        OnPropertyChanged(nameof(SelectedCount));

        if (string.IsNullOrWhiteSpace(RootPath))
        {
            Status = "Select a repository root folder.";
            return;
        }

        try
        {
            var fullRootPath = Path.GetFullPath(RootPath.Trim());
            if (!Directory.Exists(fullRootPath))
            {
                Status = $"Directory not found: {fullRootPath}";
                return;
            }

            IsDiscovering = true;
            Status = $"Searching for publish scripts in {fullRootPath} ...";
            var projects = await Task.Run(() =>
                                          {
                                              var discoveredProjects = _projectDiscovery.Discover(fullRootPath);
                                              _runHistoryReader.LoadFor(discoveredProjects, fullRootPath);
                                              return discoveredProjects;
                                          });

            foreach (var project in projects)
            {
                project.PropertyChanged += PublishProjectPropertyChanged;
                _projects.Add(project);
            }

            ProjectsHeading = $"Discovered projects ({_projects.Count})";
            Status = _projects.Count == 0
                ? "No sub-publish scripts found."
                : $"{_projects.Count} project(s) found.";
            AppendOutput(
                $"Search in {fullRootPath}: {_projects.Count} project(s) found.");
        }
        catch (Exception exception) when (
            exception is IOException
                or UnauthorizedAccessException
                or ArgumentException
                or System.Text.Json.JsonException
                or InvalidOperationException)
        {
            Status = $"Error searching for scripts: {exception.Message}";
            AppendOutput($"ERROR searching for scripts: {exception.Message}");
        }
        finally
        {
            IsDiscovering = false;
        }
    }

    public void SetAllSelected(bool isSelected)
    {
        foreach (var project in _projects)
        {
            project.IsSelected = isSelected;
        }
    }

    public Task PublishAsync(
        IReadOnlyList<PublishProject> projects,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(projects);
        return PublishAsyncCore(projects, cancellationToken);
    }

    private async Task PublishAsyncCore(
        IReadOnlyList<PublishProject> projects,
        CancellationToken cancellationToken)
    {
        if (!IsIdle || projects.Count == 0)
        {
            return;
        }

        var fullRootPath = Path.GetFullPath(RootPath.Trim());
        IPublishLogSession logSession;
        try
        {
            logSession = _logService.CreateSession(fullRootPath);
        }
        catch (Exception exception) when (
            exception is IOException
                or UnauthorizedAccessException
                or ArgumentException)
        {
            Status = $"Could not create log files: {exception.Message}";
            AppendOutput($"ERROR: {exception.Message}");
            return;
        }

        IsRunning = true;
        var successes = 0;
        var errors = 0;

        try
        {
            using (logSession)
            {
                AppendOutput(logSession.Write(
                    $"Publish started. Projects: {projects.Count}"));
                foreach (var project in projects)
                {
                    project.Status = "Running...";
                    Status = $"Publishing {project.Name}...";
                    AppendOutput(logSession.Write(
                        $"Starting {project.Name} (path: {project.Path})"));
                    var runStartedAt = DateTimeOffset.Now;

                    PublishScriptResult result;
                    try
                    {
                        result = await _scriptRunner.RunAsync(
                            project,
                            cancellationToken);
                    }
                    catch (Exception exception) when (
                        exception is IOException
                            or InvalidOperationException
                            or Win32Exception)
                    {
                        project.Status = "Failed";
                        project.LastRunStatus = "Failed";
                        project.LastRunAt = runStartedAt;
                        AppendOutput(logSession.Write(
                            $"ERROR: {project.Name} - {exception.Message}",
                            "ERROR"));
                        errors++;
                        continue;
                    }

                    foreach (var entry in logSession.WriteScriptOutput(
                                 project.Name,
                                 result.StandardOutput,
                                 "OUT"))
                    {
                        AppendOutput(entry);
                    }

                    foreach (var entry in logSession.WriteScriptOutput(
                                 project.Name,
                                 result.StandardError,
                                 "ERR"))
                    {
                        AppendOutput(entry);
                    }

                    if (result.ExitCode == 0)
                    {
                        project.Status = "Succeeded";
                        project.LastRunStatus = "Succeeded";
                        project.LastRunAt = runStartedAt;
                        AppendOutput(logSession.Write(
                            $"SUCCESS: {project.Name} published successfully."));
                        successes++;
                    }
                    else
                    {
                        project.Status = $"Failed ({result.ExitCode})";
                        project.LastRunStatus = $"Failed ({result.ExitCode})";
                        project.LastRunAt = runStartedAt;
                        AppendOutput(logSession.Write(
                            $"ERROR: {project.Name} exited with code {result.ExitCode}.",
                            "ERROR"));
                        errors++;
                    }
                }

                AppendOutput(logSession.Write(
                    $"Publish completed. Succeeded: {successes}, failed: {errors}"));
                AppendOutput($"Log: {logSession.LogPath}");
                if (errors > 0)
                {
                    AppendOutput($"Error log: {logSession.ErrorLogPath}");
                }
            }

            Status = $"Completed: {successes} succeeded, {errors} failed.";
        }
        catch (Exception exception) when (
            exception is IOException
                or UnauthorizedAccessException)
        {
            Status = $"Error writing log files: {exception.Message}";
            AppendOutput($"ERROR writing log files: {exception.Message}");
        }
        finally
        {
            IsRunning = false;
        }
    }

    private void PublishProjectPropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PublishProject.IsSelected))
        {
            OnPropertyChanged(nameof(SelectedCount));
            OnPropertyChanged(nameof(SelectedCountText));
        }
    }

    private static bool IsSelfUpdateProject(PublishProject project)
    {
        if (!string.Equals(project.Name, "Publish Manager", StringComparison.Ordinal)
            || !string.Equals(
                Path.GetFileName(project.Path),
                "scripts",
                StringComparison.OrdinalIgnoreCase)
            || !File.Exists(Path.Combine(project.Path, "publish.ps1"))
            || !File.Exists(Path.Combine(project.Path, "self-update.ps1")))
        {
            return false;
        }

        var repositoryRoot = Directory.GetParent(project.Path)?.FullName;
        return repositoryRoot is not null
               && File.Exists(Path.Combine(
                   repositoryRoot,
                   "src",
                   "PublishManager.Avalonia",
                   "PublishManager.Avalonia.csproj"));
    }

    private void AppendOutput(string message)
    {
        Output = string.IsNullOrEmpty(Output)
            ? message
            : $"{Output}{Environment.NewLine}{message}";
    }

    private bool SetProperty<T>(
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(
            this,
            new(propertyName));
}
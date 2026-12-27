using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace PublishManager.Core.Models;

public sealed class PublishProject : INotifyPropertyChanged
{
    private bool _isSelected = true;
    private string _status = "Ready";
    private string _lastRunStatus = "Never run";
    private DateTimeOffset? _lastRunAt;

    public PublishProject(string name, string path, string scriptPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(scriptPath);

        Name = name;
        Path = path;
        ScriptPath = scriptPath;
    }

    public string Name { get; }
    public string Path { get; }
    public string ScriptPath { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string LastRunStatus
    {
        get => _lastRunStatus;
        set => SetProperty(ref _lastRunStatus, value);
    }

    public DateTimeOffset? LastRunAt
    {
        get => _lastRunAt;
        set
        {
            if (SetProperty(ref _lastRunAt, value))
            {
                OnPropertyChanged(nameof(LastExecutionText));
            }
        }
    }

    public string LastExecutionText =>
        LastRunAt?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) ?? "—";

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

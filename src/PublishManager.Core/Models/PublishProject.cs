using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace PublishManager.Core.Models;

public sealed class PublishProject : INotifyPropertyChanged
{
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
        get;
        set => SetProperty(ref field, value);
    } = true;

    public string Status
    {
        get;
        set => SetProperty(ref field, value);
    } = "Ready";

    public string LastRunStatus
    {
        get;
        set => SetProperty(ref field, value);
    } = "Never run";

    public DateTimeOffset? LastRunAt
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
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
        PropertyChanged?.Invoke(this, new(propertyName));
}
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Tarboosh.TabbedWorkspace.Models;

/// <summary>Describes a tab without retaining a WPF visual instance.</summary>
public sealed class WorkspaceTab : INotifyPropertyChanged
{
    private string _title;
    private bool _isPinned;
    private bool _canClose;
    private bool _hasUnsavedChanges;

    public WorkspaceTab(string id, string title, string contentKey, object? state = null, bool isPinned = false, bool canClose = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentKey);
        Id = id;
        _title = title;
        ContentKey = contentKey;
        State = state;
        _isPinned = isPinned;
        _canClose = canClose;
    }

    public string Id { get; }
    public string Title
    {
        get => _title;
        private set => SetField(ref _title, value);
    }

    public string ContentKey { get; }
    public object? State { get; set; }

    public bool IsPinned
    {
        get => _isPinned;
        private set => SetField(ref _isPinned, value);
    }

    public bool CanClose
    {
        get => _canClose;
        set => SetField(ref _canClose, value);
    }

    public bool HasUnsavedChanges
    {
        get => _hasUnsavedChanges;
        set => SetField(ref _hasUnsavedChanges, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Rename(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title;
    }

    public void SetPinned(bool isPinned) => IsPinned = isPinned;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
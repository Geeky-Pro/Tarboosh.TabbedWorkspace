using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TabbedWorkspace.ConsumerSample;

public sealed class DocumentTabViewModel : INotifyPropertyChanged
{
    private string _title;
    private bool _hasUnsavedChanges;

    public DocumentTabViewModel(string id, string title, string kind, string description)
    {
        Id = id;
        _title = title;
        Kind = kind;
        Description = description;
    }

    public string Id { get; }
    public string Kind { get; }
    public string Description { get; }
    public string Title { get => _title; set => SetField(ref _title, value); }
    public bool HasUnsavedChanges { get => _hasUnsavedChanges; set => SetField(ref _hasUnsavedChanges, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace TabbedWorkspace.ConsumerSample;

public sealed class DocumentTabViewModel : INotifyPropertyChanged
{
    private string _title;
    private bool _hasUnsavedChanges;
    private string _companyName = "شركة الشرق للمحاسبة";
    private string _companyActivity = "برامج محاسبية وأنظمة إدارة";
    private string _commercialRegistration = "1010123456";
    private string _taxNumber = "310987654321";
    private string _phone = "+966 11 123 4567";
    private string _mobile = "050 123 4567";
    private string _fax = "+966 11 765 4321";
    private string _email = "info@example.com";

    private string _savedCompanyName;
    private string _savedCompanyActivity;
    private string _savedCommercialRegistration;
    private string _savedTaxNumber;
    private string _savedPhone;
    private string _savedMobile;
    private string _savedFax;
    private string _savedEmail;

    public DocumentTabViewModel(string id, string title, string kind, string description, string? tabKey = null)
    {
        Id = id;
        TabKey = tabKey ?? id;
        _title = title;
        Kind = kind;
        Description = description;

        _savedCompanyName = _companyName;
        _savedCompanyActivity = _companyActivity;
        _savedCommercialRegistration = _commercialRegistration;
        _savedTaxNumber = _taxNumber;
        _savedPhone = _phone;
        _savedMobile = _mobile;
        _savedFax = _fax;
        _savedEmail = _email;

        SaveCompanyCommand = new RelayCommand(SaveCompany);
        CancelCompanyCommand = new RelayCommand(CancelCompany);
        CloseCompanyCommand = new RelayCommand(() => CloseCompanyRequested?.Invoke(this, EventArgs.Empty));
    }

    public string Id { get; }
    public string TabKey { get; }
    public string Kind { get; }
    public string Description { get; }
    public string Title { get => _title; set => SetField(ref _title, value); }
    public bool HasUnsavedChanges { get => _hasUnsavedChanges; set => SetField(ref _hasUnsavedChanges, value); }

    public string CompanyName
    {
        get => _companyName;
        set => SetCompanyField(ref _companyName, value);
    }

    public string CompanyActivity
    {
        get => _companyActivity;
        set => SetCompanyField(ref _companyActivity, value);
    }

    public string CommercialRegistration
    {
        get => _commercialRegistration;
        set => SetCompanyField(ref _commercialRegistration, value);
    }

    public string TaxNumber
    {
        get => _taxNumber;
        set => SetCompanyField(ref _taxNumber, value);
    }

    public string Phone
    {
        get => _phone;
        set => SetCompanyField(ref _phone, value);
    }

    public string Mobile
    {
        get => _mobile;
        set => SetCompanyField(ref _mobile, value);
    }

    public string Fax
    {
        get => _fax;
        set => SetCompanyField(ref _fax, value);
    }

    public string Email
    {
        get => _email;
        set => SetCompanyField(ref _email, value);
    }

    public ICommand SaveCompanyCommand { get; }
    public ICommand CancelCompanyCommand { get; }
    public ICommand CloseCompanyCommand { get; }

    public event EventHandler? CloseCompanyRequested;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private void SetCompanyField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        SetField(ref field, value, propertyName);
        HasUnsavedChanges = true;
    }

    private void SaveCompany()
    {
        _savedCompanyName = _companyName;
        _savedCompanyActivity = _companyActivity;
        _savedCommercialRegistration = _commercialRegistration;
        _savedTaxNumber = _taxNumber;
        _savedPhone = _phone;
        _savedMobile = _mobile;
        _savedFax = _fax;
        _savedEmail = _email;
        HasUnsavedChanges = false;
    }

    public void DiscardCompanyChanges() => CancelCompany();

    private void CancelCompany()
    {
        CompanyName = _savedCompanyName;
        CompanyActivity = _savedCompanyActivity;
        CommercialRegistration = _savedCommercialRegistration;
        TaxNumber = _savedTaxNumber;
        Phone = _savedPhone;
        Mobile = _savedMobile;
        Fax = _savedFax;
        Email = _savedEmail;
        HasUnsavedChanges = false;
    }

    private sealed class RelayCommand(Action execute) : ICommand
    {
        private readonly Action _execute = execute;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute();
    }
}

using System.Collections.ObjectModel;
using Prism.Commands;
using BillingClient.Core.Models;
using BillingClient.Core.Services;

namespace BillingClient.Core.ViewModels;

/// <summary>
/// 明細 CSV 取込(#0023)。取引先を選び、CSV を選んで取り込む。成功は請求書結果、失敗は
/// 行番号付きエラー一覧を表示する(汎用メッセージで潰さない)。ファイル選択は IFilePicker に逃がす。
/// </summary>
public sealed class CsvImportViewModel : ViewModelBase
{
    private readonly IBillingApi _api;
    private readonly IFilePicker _filePicker;
    private byte[]? _fileBytes;

    public CsvImportViewModel(IBillingApi api, IFilePicker filePicker)
    {
        _api = api;
        _filePicker = filePicker;
        IssueDate = DateTime.Now.ToString("yyyy-MM-dd");
        RowErrors = [];
        LoadCommand = new DelegateCommand(async () => await LoadCustomersAsync());
        PickFileCommand = new DelegateCommand(OnPickFile);
        ImportCommand = new DelegateCommand(OnImport, CanImport)
            .ObservesProperty(() => HasSelectedCustomer)
            .ObservesProperty(() => SelectedFileName)
            .ObservesProperty(() => IsImporting);
    }

    private List<CustomerDto> _customers = [];
    public List<CustomerDto> Customers
    {
        get => _customers;
        private set => SetProperty(ref _customers, value);
    }

    private CustomerDto? _selectedCustomer;
    public CustomerDto? SelectedCustomer
    {
        get => _selectedCustomer;
        set
        {
            if (SetProperty(ref _selectedCustomer, value))
                RaisePropertyChanged(nameof(HasSelectedCustomer));
        }
    }

    public bool HasSelectedCustomer => SelectedCustomer is not null;

    private string _issueDate = string.Empty;
    public string IssueDate
    {
        get => _issueDate;
        set => SetProperty(ref _issueDate, value);
    }

    private string? _selectedFileName;
    public string? SelectedFileName
    {
        get => _selectedFileName;
        private set => SetProperty(ref _selectedFileName, value);
    }

    private bool _isImporting;
    public bool IsImporting
    {
        get => _isImporting;
        private set => SetProperty(ref _isImporting, value);
    }

    private InvoiceDto? _lastInvoice;
    public InvoiceDto? LastInvoice
    {
        get => _lastInvoice;
        private set
        {
            if (SetProperty(ref _lastInvoice, value))
                RaisePropertyChanged(nameof(HasResult));
        }
    }

    public bool HasResult => LastInvoice is not null;

    public ObservableCollection<CsvImportError> RowErrors { get; }

    private bool _hasRowErrors;
    public bool HasRowErrors
    {
        get => _hasRowErrors;
        private set => SetProperty(ref _hasRowErrors, value);
    }

    public DelegateCommand LoadCommand { get; }
    public DelegateCommand PickFileCommand { get; }
    public DelegateCommand ImportCommand { get; }

    public Task LoadCustomersAsync() =>
        RunGuardedAsync(
            async () => Customers = await _api.GetCustomersAsync(),
            "取引先の取得に失敗しました");

    private void OnPickFile()
    {
        var file = _filePicker.PickCsv();
        if (file is null) return;
        _fileBytes = file.Content;
        SelectedFileName = file.Name;
    }

    private bool CanImport() =>
        HasSelectedCustomer && SelectedFileName is not null && !IsImporting;

    private async void OnImport()
    {
        if (SelectedCustomer is null || _fileBytes is null)
            return;

        IsImporting = true;
        await RunGuardedAsync(
            async () =>
            {
                ResetOutcome();
                var result = await _api.ImportInvoiceAsync(SelectedCustomer.Id, IssueDate, _fileBytes);
                if (result.Success)
                {
                    LastInvoice = result.Invoice;
                }
                else
                {
                    foreach (var e in result.Errors) RowErrors.Add(e);
                    HasRowErrors = RowErrors.Count > 0;
                }
            },
            "CSV 取込に失敗しました");
        IsImporting = false;
    }

    private void ResetOutcome()
    {
        LastInvoice = null;
        RowErrors.Clear();
        HasRowErrors = false;
    }

    // --- UI スモーク用シーム(実ダイアログ/実サーバを使わず描画するため) ---
    public void SetCustomersForTesting(List<CustomerDto> customers) => Customers = customers;
    public void SetPickedFileForTesting(string name, byte[] content)
    {
        _fileBytes = content;
        SelectedFileName = name;
    }
    public void SetRowErrorsForTesting(IEnumerable<CsvImportError> errors)
    {
        ResetOutcome();
        foreach (var e in errors) RowErrors.Add(e);
        HasRowErrors = RowErrors.Count > 0;
    }
}

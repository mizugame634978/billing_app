using System.Collections.ObjectModel;
using Prism.Commands;
using BillingClient.Core.Models;
using BillingClient.Core.Services;

namespace BillingClient.Core.ViewModels;

/// <summary>
/// 取引先の管理(#0035): 一覧・新規登録・改名・削除・サマリ表示・CSV取込。
/// 取引先 API に対する画面が無かった欠落を埋める(実機フィードバック)。
/// </summary>
public sealed class CustomerManagementViewModel : ViewModelBase
{
    private readonly IBillingApi _api;
    private readonly IFilePicker _filePicker;

    public CustomerManagementViewModel(IBillingApi api, IFilePicker filePicker)
    {
        _api = api;
        _filePicker = filePicker;
        Customers = [];
        RowErrors = [];
        LoadCommand = new DelegateCommand(async () => await LoadAsync());
        CreateCommand = new DelegateCommand(async () => await CreateAsync(), CanCreate)
            .ObservesProperty(() => NewName);
        UpdateCommand = new DelegateCommand(async () => await UpdateAsync(), CanModifySelected)
            .ObservesProperty(() => SelectedCustomer)
            .ObservesProperty(() => EditName);
        DeleteCommand = new DelegateCommand(async () => await DeleteAsync(), CanDeleteSelected)
            .ObservesProperty(() => SelectedCustomer);
        ImportCommand = new DelegateCommand(async () => await ImportAsync());
    }

    public ObservableCollection<CustomerDto> Customers { get; }

    private CustomerDto? _selectedCustomer;
    public CustomerDto? SelectedCustomer
    {
        get => _selectedCustomer;
        set
        {
            if (SetProperty(ref _selectedCustomer, value))
            {
                EditName = value?.Name ?? string.Empty;
                Summary = null;
                _ = LoadSummaryAsync();
            }
        }
    }

    private string _newName = string.Empty;
    public string NewName
    {
        get => _newName;
        set => SetProperty(ref _newName, value);
    }

    private string _editName = string.Empty;
    public string EditName
    {
        get => _editName;
        set => SetProperty(ref _editName, value);
    }

    private CustomerSummaryDto? _summary;
    public CustomerSummaryDto? Summary
    {
        get => _summary;
        private set
        {
            if (SetProperty(ref _summary, value))
                RaisePropertyChanged(nameof(HasSummary));
        }
    }

    public bool HasSummary => Summary is not null;

    public ObservableCollection<CsvImportError> RowErrors { get; }

    private bool _hasRowErrors;
    public bool HasRowErrors
    {
        get => _hasRowErrors;
        private set => SetProperty(ref _hasRowErrors, value);
    }

    public DelegateCommand LoadCommand { get; }
    public DelegateCommand CreateCommand { get; }
    public DelegateCommand UpdateCommand { get; }
    public DelegateCommand DeleteCommand { get; }
    public DelegateCommand ImportCommand { get; }

    public Task LoadAsync() =>
        RunGuardedAsync(
            async () =>
            {
                var list = await _api.GetCustomersAsync();
                Customers.Clear();
                foreach (var c in list) Customers.Add(c);
            },
            "取引先一覧の取得に失敗しました");

    private bool CanCreate() => !string.IsNullOrWhiteSpace(NewName);

    private async Task CreateAsync()
    {
        if (string.IsNullOrWhiteSpace(NewName)) return;
        await RunGuardedAsync(
            async () =>
            {
                var created = await _api.CreateCustomerAsync(NewName.Trim());
                Customers.Add(created);
                NewName = string.Empty;
            },
            "取引先の登録に失敗しました");
    }

    private bool CanModifySelected() =>
        SelectedCustomer is not null && !string.IsNullOrWhiteSpace(EditName);

    private async Task UpdateAsync()
    {
        if (SelectedCustomer is null || string.IsNullOrWhiteSpace(EditName)) return;
        var id = SelectedCustomer.Id;
        await RunGuardedAsync(
            async () =>
            {
                var updated = await _api.UpdateCustomerAsync(id, EditName.Trim());
                var idx = IndexOf(id);
                if (idx >= 0) Customers[idx] = updated;
            },
            "取引先の更新に失敗しました");
    }

    private bool CanDeleteSelected() => SelectedCustomer is not null;

    private async Task DeleteAsync()
    {
        if (SelectedCustomer is null) return;
        var id = SelectedCustomer.Id;
        await RunGuardedAsync(
            async () =>
            {
                await _api.DeleteCustomerAsync(id);
                var idx = IndexOf(id);
                if (idx >= 0) Customers.RemoveAt(idx);
                SelectedCustomer = null;
            },
            "取引先の削除に失敗しました");
    }

    private Task LoadSummaryAsync()
    {
        if (SelectedCustomer is null) return Task.CompletedTask;
        var id = SelectedCustomer.Id;
        return RunGuardedAsync(
            async () => Summary = await _api.GetCustomerSummaryAsync(id),
            "サマリの取得に失敗しました");
    }

    private async Task ImportAsync()
    {
        var file = _filePicker.PickCsv();
        if (file is null) return;
        await RunGuardedAsync(
            async () =>
            {
                RowErrors.Clear();
                HasRowErrors = false;
                var result = await _api.ImportCustomersAsync(file.Content);
                foreach (var c in result.Imported) Customers.Add(c);
                foreach (var e in result.Errors) RowErrors.Add(e);
                HasRowErrors = RowErrors.Count > 0;
            },
            "取引先 CSV の取込に失敗しました");
    }

    private int IndexOf(int id)
    {
        for (var i = 0; i < Customers.Count; i++)
            if (Customers[i].Id == id) return i;
        return -1;
    }

    // --- UI スモーク用シーム ---
    public void SetCustomersForTesting(IEnumerable<CustomerDto> customers)
    {
        Customers.Clear();
        foreach (var c in customers) Customers.Add(c);
    }
}

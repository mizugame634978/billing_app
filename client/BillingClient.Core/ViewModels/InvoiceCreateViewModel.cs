using System.Collections.ObjectModel;
using Prism.Commands;
using Prism.Mvvm;
using BillingClient.Core.Models;
using BillingClient.Core.Services;

namespace BillingClient.Core.ViewModels;

public sealed class InvoiceLineEntry : BindableBase
{
    private string _description = string.Empty;
    private int _quantity;
    private int _unitPrice;
    private double _taxRate;  // 既定は VM が DefaultTaxRate(サーバ /tax-rates 由来)で設定する

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public int Quantity
    {
        get => _quantity;
        set => SetProperty(ref _quantity, value);
    }

    public int UnitPrice
    {
        get => _unitPrice;
        set => SetProperty(ref _unitPrice, value);
    }

    public double TaxRate
    {
        get => _taxRate;
        set => SetProperty(ref _taxRate, value);
    }

    public int Amount => Quantity * UnitPrice;
}

public sealed class InvoiceCreateViewModel : ViewModelBase
{
    private readonly IBillingApi _api;
    private List<CustomerDto> _customers = [];
    private CustomerDto? _selectedCustomer;
    private InvoiceCreateResponse? _lastInvoice;
    private bool _hasCreated;

    public InvoiceCreateViewModel(IBillingApi api)
    {
        _api = api;
        Lines = [];
        AddLineCommand = new DelegateCommand(OnAddLine, CanAddLine)
            .ObservesProperty(() => HasSelectedCustomer);
        RemoveLineCommand = new DelegateCommand<InvoiceLineEntry>(OnRemoveLine);
        CreateInvoiceCommand = new DelegateCommand(OnCreateInvoice, CanCreateInvoice)
            .ObservesProperty(() => HasSelectedCustomer)
            .ObservesProperty(() => LineCount)
            .ObservesProperty(() => IsCreating);
        // 読込: 取引先 + 税率設定の両方を取得する。
        LoadCommand = new DelegateCommand(async () =>
        {
            await LoadCustomersAsync();
            await LoadTaxRatesAsync();
        });

        PreviewSubtotal = 0;
    }

    // 税率は /tax-rates 由来。サーバ未読込時のオフライン暫定値(読込で上書きされる)。
    private List<double> _availableTaxRates = [0.10, 0.08];
    private double _defaultTaxRate = 0.10;

    public List<double> AvailableTaxRates
    {
        get => _availableTaxRates;
        private set => SetProperty(ref _availableTaxRates, value);
    }

    public double DefaultTaxRate
    {
        get => _defaultTaxRate;
        private set => SetProperty(ref _defaultTaxRate, value);
    }

    public Task LoadTaxRatesAsync() =>
        RunGuardedAsync(
            async () =>
            {
                var dto = await _api.GetTaxRatesAsync();
                AvailableTaxRates = dto.Rates;
                DefaultTaxRate = dto.Default;
            },
            "税率の取得に失敗しました");

    public List<CustomerDto> Customers
    {
        get => _customers;
        private set => SetProperty(ref _customers, value);
    }

    public void SetCustomersForTesting(List<CustomerDto> customers) => Customers = customers;

    public CustomerDto? SelectedCustomer
    {
        get => _selectedCustomer;
        set
        {
            if (SetProperty(ref _selectedCustomer, value))
            {
                RaisePropertyChanged(nameof(HasSelectedCustomer));
            }
        }
    }

    public bool HasSelectedCustomer => SelectedCustomer is not null;

    public ObservableCollection<InvoiceLineEntry> Lines { get; }

    public int LineCount => Lines.Count;

    public int PreviewSubtotal
    {
        get => _previewSubtotal;
        private set => SetProperty(ref _previewSubtotal, value);
    }
    private int _previewSubtotal;

    public bool IsCreating
    {
        get => _isCreating;
        private set => SetProperty(ref _isCreating, value);
    }
    private bool _isCreating;

    public InvoiceCreateResponse? LastInvoice
    {
        get => _lastInvoice;
        private set => SetProperty(ref _lastInvoice, value);
    }

    public bool HasCreated
    {
        get => _hasCreated;
        private set => SetProperty(ref _hasCreated, value);
    }

    public DelegateCommand LoadCommand { get; }
    public DelegateCommand AddLineCommand { get; }
    public DelegateCommand<InvoiceLineEntry> RemoveLineCommand { get; }
    public DelegateCommand CreateInvoiceCommand { get; }

    public Task LoadCustomersAsync() =>
        RunGuardedAsync(
            async () => Customers = await _api.GetCustomersAsync(),
            "取引先の取得に失敗しました");

    private bool CanAddLine() => HasSelectedCustomer;

    private void OnAddLine()
    {
        // 新しい行の税率は設定の既定値(/tax-rates 由来)。直書きしない。
        var line = new InvoiceLineEntry { TaxRate = DefaultTaxRate };
        // 追加した行だけを1回購読する(全行を再購読すると多重登録になりリークするため)。
        line.PropertyChanged += (_, _) => RecalculatePreview();
        Lines.Add(line);
        OnLinesChanged();
    }

    private void OnRemoveLine(InvoiceLineEntry line)
    {
        Lines.Remove(line);
        OnLinesChanged();
    }

    private void OnLinesChanged()
    {
        RaisePropertyChanged(nameof(LineCount));
        RecalculatePreview();
    }

    private void RecalculatePreview()
    {
        PreviewSubtotal = Lines.Sum(l => l.Amount);
    }

    private bool CanCreateInvoice() =>
        HasSelectedCustomer && LineCount > 0 && !IsCreating;

    private async void OnCreateInvoice()
    {
        if (SelectedCustomer is null || LineCount == 0)
            return;

        var request = new InvoiceCreateRequest
        {
            CustomerId = SelectedCustomer.Id,
            IssueDate = DateTime.Now.ToString("yyyy-MM-dd"),
            Lines = Lines.Select(l => new InvoiceLineRequest
            {
                Description = l.Description,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                TaxRate = l.TaxRate,
            }).ToList(),
        };

        IsCreating = true;
        await RunGuardedAsync(
            async () =>
            {
                LastInvoice = await _api.CreateInvoiceAsync(request);
                HasCreated = true;
            },
            "請求書の作成に失敗しました");
        IsCreating = false;
    }
}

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
    private string _quantityInput = "0";
    private string _unitPriceInput = "0";
    private string _quantityError = string.Empty;
    private string _unitPriceError = string.Empty;

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    /// <summary>数量(正本・整数)。Amount/送信に使う。UI からは QuantityInput を介して更新される。</summary>
    public int Quantity
    {
        get => _quantity;
        set
        {
            if (SetProperty(ref _quantity, value))
                RaisePropertyChanged(nameof(Amount));
        }
    }

    public int UnitPrice
    {
        get => _unitPrice;
        set
        {
            if (SetProperty(ref _unitPrice, value))
                RaisePropertyChanged(nameof(Amount));
        }
    }

    /// <summary>UI の数量入力(文字列)。不正なら理由を QuantityError に出し、正本(Quantity)は更新しない。</summary>
    public string QuantityInput
    {
        get => _quantityInput;
        set
        {
            if (SetProperty(ref _quantityInput, value))
                Validate(value, "数量", v => Quantity = v, e => QuantityError = e);
        }
    }

    public string UnitPriceInput
    {
        get => _unitPriceInput;
        set
        {
            if (SetProperty(ref _unitPriceInput, value))
                Validate(value, "単価", v => UnitPrice = v, e => UnitPriceError = e);
        }
    }

    public string QuantityError
    {
        get => _quantityError;
        private set
        {
            if (SetProperty(ref _quantityError, value))
                RaisePropertyChanged(nameof(HasQuantityError));
        }
    }

    public string UnitPriceError
    {
        get => _unitPriceError;
        private set
        {
            if (SetProperty(ref _unitPriceError, value))
                RaisePropertyChanged(nameof(HasUnitPriceError));
        }
    }

    public bool HasQuantityError => !string.IsNullOrEmpty(QuantityError);
    public bool HasUnitPriceError => !string.IsNullOrEmpty(UnitPriceError);

    public double TaxRate
    {
        get => _taxRate;
        set => SetProperty(ref _taxRate, value);
    }

    public int Amount => Quantity * UnitPrice;

    // 文字列入力を検証: 0以上の整数なら正本へ反映しエラー解除、不正なら理由を出す(赤枠だけにしない)。
    private static void Validate(string text, string label, Action<int> setValue, Action<string> setError)
    {
        if (int.TryParse((text ?? "").Trim(), out var n) && n >= 0)
        {
            setValue(n);
            setError(string.Empty);
        }
        else
        {
            setError($"{label}は0以上の整数で入力してください");
        }
    }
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
                RaisePropertyChanged(nameof(ShowCustomerPlaceholder));
            }
        }
    }

    public bool HasSelectedCustomer => SelectedCustomer is not null;

    /// <summary>取引先 未選択のとき、コンボに案内(プレースホルダ)を出すためのフラグ(#0037)。</summary>
    public bool ShowCustomerPlaceholder => SelectedCustomer is null;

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

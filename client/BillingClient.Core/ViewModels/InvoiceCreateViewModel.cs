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
    private double _taxRate = 0.10;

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

public sealed class InvoiceCreateViewModel : BindableBase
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
        LoadCommand = new DelegateCommand(async () => await LoadCustomersAsync());

        PreviewSubtotal = 0;
    }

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

    public async Task LoadCustomersAsync()
    {
        try
        {
            Customers = await _api.GetCustomersAsync();
        }
        catch
        {
        }
    }

    private bool CanAddLine() => HasSelectedCustomer;

    private void OnAddLine()
    {
        var line = new InvoiceLineEntry();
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

        IsCreating = true;
        try
        {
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
            LastInvoice = await _api.CreateInvoiceAsync(request);
            HasCreated = true;
        }
        catch
        {
        }
        finally
        {
            IsCreating = false;
        }
    }
}

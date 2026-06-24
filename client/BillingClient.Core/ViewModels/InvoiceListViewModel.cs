using System.Collections.ObjectModel;
using Prism.Commands;
using Prism.Mvvm;
using BillingClient.Core.Models;
using BillingClient.Core.Services;

namespace BillingClient.Core.ViewModels;

/// <summary>
/// 請求書の一覧 + 選択された1件の詳細(master-detail)。一覧は取引先名を解決して要約表示し、
/// 行を選ぶと詳細をサーバから取得する。ロジックは UI 非依存で、IBillingApi をモックしてテストする。
/// </summary>
public sealed class InvoiceListViewModel : ViewModelBase
{
    private IBillingApi _api;
    private readonly IUrlLauncher _launcher;
    private readonly INotificationService _notify;
    private Dictionary<int, string> _customerNames = new();

    public InvoiceListViewModel(IBillingApi api, IUrlLauncher launcher, INotificationService notify)
    {
        _api = api;
        _launcher = launcher;
        _notify = notify;
        Summaries = [];
        LoadCommand = new DelegateCommand(async () => await LoadAsync());
        ClearFilterCommand = new DelegateCommand(async () => await ClearFilterAsync());
    }

    public ObservableCollection<InvoiceSummary> Summaries { get; }

    // --- 絞り込み(#0017) ---
    private List<CustomerDto> _customers = [];
    public List<CustomerDto> Customers
    {
        get => _customers;
        private set => SetProperty(ref _customers, value);
    }

    private CustomerDto? _filterCustomer;
    public CustomerDto? FilterCustomer
    {
        get => _filterCustomer;
        set => SetProperty(ref _filterCustomer, value);
    }

    private string _fromInput = string.Empty;
    public string FromInput
    {
        get => _fromInput;
        set => SetProperty(ref _fromInput, value);
    }

    private string _toInput = string.Empty;
    public string ToInput
    {
        get => _toInput;
        set => SetProperty(ref _toInput, value);
    }

    public DelegateCommand ClearFilterCommand { get; }

    public Task ClearFilterAsync()
    {
        FilterCustomer = null;
        FromInput = string.Empty;
        ToInput = string.Empty;
        return LoadAsync();
    }

    private static string? NullIfBlank(string s) => string.IsNullOrWhiteSpace(s) ? null : s;

    private InvoiceSummary? _selectedSummary;
    public InvoiceSummary? SelectedSummary
    {
        get => _selectedSummary;
        set
        {
            // 行を選んだら詳細をロード(fire-and-forget。失敗時は SelectedDetail を据え置き)。
            if (SetProperty(ref _selectedSummary, value) && value is not null)
                _ = LoadDetailAsync(value.Id);
        }
    }

    private InvoiceDetailViewModel? _selectedDetail;
    public InvoiceDetailViewModel? SelectedDetail
    {
        get => _selectedDetail;
        private set => SetProperty(ref _selectedDetail, value);
    }

    public DelegateCommand LoadCommand { get; }

    public Task LoadAsync() =>
        RunGuardedAsync(
            async () =>
            {
                // 絞り込み条件は Customers(ItemsSource)貼り替えより先に確定させる。
                // 貼り替えると ComboBox は新リストに同一インスタンスが無いと判断して選択を解除し、
                // バインド経由で FilterCustomer=null を書き戻す。その後で読むと取引先絞り込みが
                // 黙って外れるため(CustomerDto は参照等価)、ここで id を退避しておく。
                var filterCustomerId = FilterCustomer?.Id;
                var from = NullIfBlank(FromInput);
                var to = NullIfBlank(ToInput);

                var customers = await _api.GetCustomersAsync();
                _customerNames = customers.ToDictionary(c => c.Id, c => c.Name);
                Customers = customers;
                // 貼り替えで失われた選択を、新リスト内の同一取引先へ復元(ComboBox 表示も維持)。
                FilterCustomer = filterCustomerId is null
                    ? null
                    : customers.FirstOrDefault(c => c.Id == filterCustomerId);

                var invoices = await _api.ListInvoicesAsync(filterCustomerId, from, to);
                Summaries.Clear();
                foreach (var inv in invoices)
                    Summaries.Add(ToSummary(inv));
            },
            "請求書一覧の取得に失敗しました");

    public Task LoadDetailAsync(int id) =>
        RunGuardedAsync(
            async () =>
            {
                var dto = await _api.GetInvoiceAsync(id);
                SelectedDetail = BuildDetail(dto);
            },
            "請求書詳細の取得に失敗しました");

    private InvoiceDetailViewModel BuildDetail(InvoiceDto dto)
    {
        var detail = new InvoiceDetailViewModel(_api, _launcher, _notify, dto, NameFor(dto.CustomerId));
        // 入金登録で残高/状態が変わったら、一覧の該当行も更新する。
        detail.PaymentRegistered += OnPaymentRegistered;
        return detail;
    }

    private void OnPaymentRegistered(InvoiceDto updated)
    {
        var row = Summaries.FirstOrDefault(s => s.Id == updated.Id);
        if (row is not null)
        {
            row.Balance = updated.Balance;
            row.Status = updated.Status;
        }
    }

    private InvoiceSummary ToSummary(InvoiceDto inv) => new()
    {
        Id = inv.Id,
        CustomerName = NameFor(inv.CustomerId),
        IssueDate = inv.IssueDate,
        Total = inv.Totals.Total,
        Balance = inv.Balance,
        Status = inv.Status,
    };

    private string NameFor(int customerId) =>
        _customerNames.TryGetValue(customerId, out var name) ? name : $"#{customerId}";

    // --- UI スモーク用シーム(サーバ非依存の desktop レーンで View を描画するため) ---

    /// <summary>
    /// API をフェイクに差し替える(スモーク用)。実 ComboBox 選択 + 実 LoadAsync を
    /// サーバ無しで通し、絞り込み条件が API に渡るかを裏取りするためのシーム(#0040)。
    /// </summary>
    public void SetApiForTesting(IBillingApi api) => _api = api;

    public void SetSummariesForTesting(IEnumerable<InvoiceSummary> summaries)
    {
        Summaries.Clear();
        foreach (var s in summaries) Summaries.Add(s);
    }

    public void SetDetailForTesting(InvoiceDto dto, string customerName)
    {
        _customerNames[dto.CustomerId] = customerName;
        SelectedDetail = BuildDetail(dto);
    }
}

using Prism.Commands;
using BillingClient.Core.Models;
using BillingClient.Core.Services;

namespace BillingClient.Core.ViewModels;

/// <summary>
/// 請求書1件の詳細表示 + 入金登録(#0018)。InvoiceDto を表示しやすい形で公開し、
/// 入金登録に成功したら最新の残高・状態に差し替える。取引先名は一覧側で解決して渡す。
/// </summary>
public sealed class InvoiceDetailViewModel : ViewModelBase
{
    private readonly IBillingApi _api;
    private readonly IUrlLauncher _launcher;
    private InvoiceDto _invoice;

    /// <summary>入金登録に成功したとき、更新後の請求書を通知する(一覧の行更新用)。</summary>
    public event Action<InvoiceDto>? PaymentRegistered;

    public InvoiceDetailViewModel(IBillingApi api, IUrlLauncher launcher, InvoiceDto invoice, string customerName)
    {
        _api = api;
        _launcher = launcher;
        _invoice = invoice;
        CustomerName = customerName;
        PaidAtInput = DateTime.Now.ToString("yyyy-MM-dd");
        RegisterPaymentCommand = new DelegateCommand(OnRegisterPayment, CanRegisterPayment)
            .ObservesProperty(() => AmountInput)
            .ObservesProperty(() => IsRegistering);
        PrintCommand = new DelegateCommand(OnPrint);
    }

    public string CustomerName { get; }

    public int Id => _invoice.Id;
    public string IssueDate => _invoice.IssueDate;
    public IReadOnlyList<InvoiceLineDetail> Lines => _invoice.Lines;
    public InvoiceTotalsDto Totals => _invoice.Totals;
    public IReadOnlyList<TaxBreakdownDto> TaxBreakdown => _invoice.TaxBreakdown;

    public int Paid => _invoice.Paid;
    public int Balance => _invoice.Balance;
    public string Status => _invoice.Status;
    public string StatusLabel => PaymentStatus.Label(_invoice.Status);

    private int _amountInput;
    public int AmountInput
    {
        get => _amountInput;
        set => SetProperty(ref _amountInput, value);
    }

    private string _paidAtInput = string.Empty;
    public string PaidAtInput
    {
        get => _paidAtInput;
        set => SetProperty(ref _paidAtInput, value);
    }

    private bool _isRegistering;
    public bool IsRegistering
    {
        get => _isRegistering;
        private set => SetProperty(ref _isRegistering, value);
    }

    public DelegateCommand RegisterPaymentCommand { get; }
    public DelegateCommand PrintCommand { get; }

    private void OnPrint() => _launcher.Open(_api.BuildInvoicePrintUrl(Id));

    private bool CanRegisterPayment() => AmountInput > 0 && !IsRegistering;

    private async void OnRegisterPayment()
    {
        if (AmountInput <= 0)
            return;

        IsRegistering = true;
        await RunGuardedAsync(
            async () =>
            {
                var updated = await _api.AddPaymentAsync(Id, AmountInput, PaidAtInput);
                SetInvoice(updated);
                AmountInput = 0;
                PaymentRegistered?.Invoke(updated);
            },
            "入金の登録に失敗しました");
        IsRegistering = false;
    }

    private void SetInvoice(InvoiceDto invoice)
    {
        _invoice = invoice;
        RaisePropertyChanged(nameof(Paid));
        RaisePropertyChanged(nameof(Balance));
        RaisePropertyChanged(nameof(Status));
        RaisePropertyChanged(nameof(StatusLabel));
        RaisePropertyChanged(nameof(Totals));
        RaisePropertyChanged(nameof(Lines));
        RaisePropertyChanged(nameof(TaxBreakdown));
    }
}

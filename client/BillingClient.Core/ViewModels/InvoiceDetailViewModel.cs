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
    private readonly INotificationService _notify;
    private InvoiceDto _invoice;

    /// <summary>入金登録に成功したとき、更新後の請求書を通知する(一覧の行更新用)。</summary>
    public event Action<InvoiceDto>? PaymentRegistered;

    public InvoiceDetailViewModel(
        IBillingApi api, IUrlLauncher launcher, INotificationService notify,
        InvoiceDto invoice, string customerName)
    {
        _api = api;
        _launcher = launcher;
        _notify = notify;
        _invoice = invoice;
        CustomerName = customerName;
        PaidAtInput = DateTime.Now.ToString("yyyy-MM-dd");
        RegisterPaymentCommand = new DelegateCommand(OnRegisterPayment, CanRegisterPayment)
            .ObservesProperty(() => AmountInput)
            .ObservesProperty(() => IsRegistering);
        PrintCommand = new DelegateCommand(OnPrint);
        DeletePaymentCommand = new DelegateCommand<PaymentDto>(OnDeletePayment);
    }

    public string CustomerName { get; }

    public int Id => _invoice.Id;
    public string IssueDate => _invoice.IssueDate;
    public IReadOnlyList<InvoiceLineDetail> Lines => _invoice.Lines;
    public InvoiceTotalsDto Totals => _invoice.Totals;
    public IReadOnlyList<TaxBreakdownDto> TaxBreakdown => _invoice.TaxBreakdown;
    public IReadOnlyList<PaymentDto> Payments => _invoice.Payments;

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

    // 印刷: 発行者未設定だと印刷HTMLが 400(生JSON)になるため、事前に確認してダイアログで案内する(#0038)。
    private async void OnPrint()
    {
        try
        {
            var issuer = await _api.GetIssuerAsync();
            if (issuer is null)
            {
                _notify.ShowError(
                    "印刷できません",
                    "発行者情報が未設定です。「発行者設定」タブで会社名・住所・登録番号を登録してください。");
                return;
            }
            _launcher.Open(_api.BuildInvoicePrintUrl(Id));
        }
        catch (Exception ex)
        {
            _notify.ShowError("印刷に失敗しました", ex.Message);
        }
    }

    public DelegateCommand<PaymentDto> DeletePaymentCommand { get; }

    // 入金の取消(#0039)。取消後の請求書で残高・状態・入金明細を更新し、一覧にも通知する。
    private async void OnDeletePayment(PaymentDto? payment)
    {
        if (payment is null) return;
        await RunGuardedAsync(
            async () =>
            {
                var updated = await _api.DeletePaymentAsync(Id, payment.Id);
                SetInvoice(updated);
                PaymentRegistered?.Invoke(updated);
            },
            "入金の取消に失敗しました");
    }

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
        RaisePropertyChanged(nameof(Payments));
    }
}

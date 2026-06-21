using Prism.Mvvm;

namespace BillingClient.Core.Models;

/// <summary>請求書一覧の1行(取引先名・入金状況を解決済み)。
/// 入金登録で残高・状態が変わるため、それらは通知プロパティにする(#0018)。</summary>
public class InvoiceSummary : BindableBase
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string IssueDate { get; set; } = string.Empty;
    public int Total { get; set; }

    private int _balance;
    public int Balance
    {
        get => _balance;
        set => SetProperty(ref _balance, value);
    }

    private string _status = string.Empty;
    public string Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
                RaisePropertyChanged(nameof(StatusLabel));
        }
    }

    public string StatusLabel => PaymentStatus.Label(Status);
}

namespace BillingClient.Core.Models;

/// <summary>サーバの入金状態コード(#0014)と表示ラベルの対応。</summary>
public static class PaymentStatus
{
    public const string Unpaid = "unpaid";
    public const string Partial = "partial";
    public const string Paid = "paid";

    public static string Label(string status) => status switch
    {
        Unpaid => "未収",
        Partial => "一部入金",
        Paid => "完済",
        _ => status,
    };
}

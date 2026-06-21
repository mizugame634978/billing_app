namespace BillingClient.Core.Models;

/// <summary>請求書一覧の1行(表示用に取引先名を解決済み)。</summary>
public class InvoiceSummary
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string IssueDate { get; set; } = string.Empty;
    public int Total { get; set; }
}

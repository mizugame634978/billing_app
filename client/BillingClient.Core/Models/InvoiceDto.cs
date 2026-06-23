namespace BillingClient.Core.Models;

/// <summary>請求書(取得・一覧)レスポンス。サーバの InvoiceOut に対応。</summary>
public class InvoiceDto
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string IssueDate { get; set; } = string.Empty;
    public List<InvoiceLineDetail> Lines { get; set; } = [];
    public InvoiceTotalsDto Totals { get; set; } = new();
    public List<TaxBreakdownDto> TaxBreakdown { get; set; } = [];
    // 入金状況(#0014)
    public int Paid { get; set; }
    public int Balance { get; set; }
    public string Status { get; set; } = string.Empty;
    // 入金明細(#0039、取消 UI 用)
    public List<PaymentDto> Payments { get; set; } = [];
}

public class PaymentDto
{
    public int Id { get; set; }
    public int Amount { get; set; }
    public string PaidAt { get; set; } = string.Empty;
}

public class InvoiceLineDetail
{
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int UnitPrice { get; set; }
    public double TaxRate { get; set; }
    public int Amount { get; set; }
}

public class TaxBreakdownDto
{
    public double TaxRate { get; set; }
    public int Taxable { get; set; }
    public int Tax { get; set; }
}

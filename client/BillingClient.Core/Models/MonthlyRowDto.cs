namespace BillingClient.Core.Models;

/// <summary>月次集計の1行(GET /reports/monthly)。</summary>
public class MonthlyRowDto
{
    public string Month { get; set; } = string.Empty;  // 'YYYY-MM'
    public int Subtotal { get; set; }
    public int Tax { get; set; }
    public int Total { get; set; }
    public List<TaxBreakdownDto> TaxBreakdown { get; set; } = [];
}

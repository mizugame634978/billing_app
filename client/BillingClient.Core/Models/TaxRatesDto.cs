namespace BillingClient.Core.Models;

/// <summary>サーバの税率設定(GET /tax-rates)。利用可能な税率と既定値。</summary>
public class TaxRatesDto
{
    public List<double> Rates { get; set; } = [];
    public double Default { get; set; }
}

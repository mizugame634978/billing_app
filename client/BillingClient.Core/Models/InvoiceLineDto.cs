namespace BillingClient.Core.Models;

public class InvoiceLineRequest
{
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int UnitPrice { get; set; }
    public double TaxRate { get; set; }
}

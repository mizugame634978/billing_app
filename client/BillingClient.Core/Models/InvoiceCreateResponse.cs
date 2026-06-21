namespace BillingClient.Core.Models;

public class InvoiceCreateResponse
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string IssueDate { get; set; } = string.Empty;
    public InvoiceTotalsDto Totals { get; set; } = new();
}

public class InvoiceTotalsDto
{
    public int Subtotal { get; set; }
    public int Tax { get; set; }
    public int Total { get; set; }
}
